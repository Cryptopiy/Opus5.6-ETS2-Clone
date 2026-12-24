using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Shipping
{
    const uint Navy=0x304966,Whitener=0xddd9cb,Footway=0x776b5a;
    readonly record struct Rib(float Z,float Breadth,float Deck,float Rail);
    // Moulded half-breadths at the break of the forecastle and at deck level.
    static readonly Rib[] BodyPlan=[
        new(-15.493f,.35f,4.818f,5.778f), new(-15.321f,1.546f,4.811f,5.772f),
        new(-14.821f,2.788f,4.785f,5.756f),new(-14.119f,3.535f,4.709f,5.69f),
        new(-13.389f,4.076f,4.627f,5.551f),new(-12.2f,4.533f,4.529f,5.413f),
        new(-10.65f,4.966f,4.371f,5.258f),new(-8.961f,5.257f,4.126f,5.081f),
        new(-8.36f,5.326f,3.752f,4.53f),new(-7.262f,5.384f,3.592f,4.471f),
        new(-4.27f,5.427f,3.51f,4.407f),new(-1.9f,5.436f,3.472f,4.369f),
        new(.291f,5.438f,3.438f,4.339f),new(2.329f,5.431f,3.416f,4.303f),
        new(3.233f,5.402f,2.345f,3.229f),new(5.171f,5.34f,2.326f,3.192f),
        new(9.143f,5.264f,2.331f,3.208f),new(12.354f,5.091f,2.376f,3.261f),
        new(13.962f,4.824f,2.428f,3.318f),new(14.661f,4.396f,2.446f,3.349f),
        new(15.227f,3.718f,2.459f,3.413f),new(15.611f,2.773f,2.473f,3.466f),
        new(15.673f,1.69f,2.482f,3.49f)];

    static Rib FrameAt(float z)
    {
        if(z<BodyPlan[0].Z)return BodyPlan[0];
        for(int i=1;i<BodyPlan.Length;i++)if(z<=BodyPlan[i].Z){
            var a=BodyPlan[i-1];var b=BodyPlan[i];float t=(z-a.Z)/(b.Z-a.Z);
            return new(z,Lerp(a.Breadth,b.Breadth,t),Lerp(a.Deck,b.Deck,t),Lerp(a.Rail,b.Rail,t));
        }
        return BodyPlan[^1];
    }
    static Vector3 LoftRib(int k,int d,int j)
    {
        var r=BodyPlan[k];
        float f=S(-9.57f,-15.49f,r.Z);
        float b=S(10.73f,15.673f,r.Z);
        float x=r.Breadth*d;
        var transom=1.311f*f-.661f*b;
        return j switch{
            0=>V(x*.393f,-2.16f,r.Z+transom*1.061f),
            1=>V(x*.743f,-1.47f,r.Z+transom*.963f),
            2=>V(x*.906f,-.372f,r.Z+transom*.799f),
            3=>V(x*.931f,.256f,r.Z+transom*.708f),
            4=>V(x*.992f,r.Deck-.441f,r.Z+transom*.204f),
            5=>V(x,r.Deck,r.Z),
            6=>V(x,r.Rail,r.Z),
            7=>V(x-.138f*d,r.Rail,r.Z),
            8=>V(x-.138f*d,r.Deck,r.Z),
            _=>V(0,r.Deck,r.Z)
        };
    }

    static void StationHull(Model m,Model fine)
    {
        var plate=m["keel"];var deck=m["gunmetal"];var steel=m["lead"];
        var black=m["rubber"];var guard=fine["iron"];var rail=m["counter"];
        int last=BodyPlan.Length-1;
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<9;j++){
                var surface=j==8?deck:plate;
                for(int n=0;n<last;n++){
                    var a=LoftRib(n,side,j);var b=LoftRib(n,side,j+1);
                    var c=LoftRib(n+1,side,j+1);var d=LoftRib(n+1,side,j);
                    var normal=j switch{6 or 8=>Y,7=>-X*side,_=>X*side};
                    surface.Quad(a,b,c,d, j==8?Footway:j==7?0x333e47u:Navy,normal,1,1);
                    if(j==6)steel.Rod(a,b,.051f,0x535651,7,false);
                }
            }
            // Inner knees on the open working deck.
            for(float z=3.398f;z<=15.6f;z+=.91f){
                var rib=FrameAt(z);
                var heel=V((rib.Breadth-.128f)*side,rib.Deck,z);
                fine["comb"].Plate([heel,heel+Y*.876f,heel+V(-.273f*side,.087f,0),heel-X*(.28f*side)],Z*.068f,0x374658);
            }
            for(int n=0;n<last;n++){
                var a=LoftRib(n,side,5);var b=LoftRib(n+1,side,5);
                var c=LoftRib(n,side,6);var d=LoftRib(n+1,side,6);
                steel.Beam(c-X*side*.077f,d-X*side*.077f,.237f,.111f,0x393e42,Y);
                if(n<3)continue;
                var st=a+V(.049f*side,-.312f,0);
                var end=b+V(.049f*side,-.312f,0);
                black.Rod(st,end,.144f,0x272725,12,false);
                guard.Rod(st+Y*.159f,end+Y*.159f,.049f,0x514132,8,false);
                if(n%2==0){
                    var eye=st+Y*.57f+X*(side*.043f);
                    guard.Torus(eye,X*side,.083f,.028f,0x383836,12,6);
                    guard.Disk(eye+X*(side*.013f),X*side,.074f,0x161617,10);
                }
            }
            var eyeBow=V(side*3.632f,5.114f,-14.079f);
            var nBow=V(side*.712f,.074f,-.702f).Normalized();
            plate.Torus(eyeBow,nBow,.413f,.093f,Navy,25,7);
            guard.Disk(eyeBow+nBow*.061f,nBow,.343f,0x161717,25);
            var exit=V(4.642f*side,2.813f,14.36f);
            var nStern=V(.85f*side,.031f,.527f).Normalized();
            guard.Torus(exit,nStern,.251f,.043f,0x49443b,20,7);
            guard.Disk(exit+nStern*.014f,nStern,.229f,0x25231f,16);
            for(int count=0;count<5;count++)
                TyreFender(m,fine,side,(new float[]{-7.03f,-2.02f,3.91f,9.43f,13.07f})[count]);
            // Decals follow the curved sheer rather than projecting through it.
            int col=12;
            for(int j=0;j<col;j++){
                float sn=j/(float)col;
                Vector3 A(float u,float t){
                    var r=FrameAt(-11.821f+u*2.613f);
                    return V((r.Breadth+.017f)*side,Lerp(r.Rail-.837f,r.Rail-.091f,t),r.Z);
                }
                float next=sn+1f/col;
                float lo=side>0?next:sn,hi=side>0?sn:next;
                float s0=(side>0?1-next:sn)*.25f;
                m["towmark"].Quad(A(lo,1),A(hi,1),A(hi,0),A(lo,0),White,X*side,.25f/col,.125f,new(s0,0));
            }
            var stamp=V(5.143f*side,1.178f,.264f);
            Port.Stamp(fine,3,stamp,-Z*side*.977f,Y*.512f);
            for(int l=-1;l<=1;l+=2)
                for(int k=0;k<8;k++){
                    var ring=V(side*5.033f,.461f+.234f*k,l*6.837f);
                    guard.Box(ring,V(.2f,.043f,.203f),0xccc6a4);
                }
        }
        for(int n=0;n<last;n++)
            plate.Quad(LoftRib(n,-1,0),LoftRib(n,1,0),LoftRib(n+1,1,0),LoftRib(n+1,-1,0),Navy,-Y);
        foreach(int k in new[]{0,last}){
            var normal=k==0?-Z:Z;
            for(int j=0;j<6;j++){
                var a=LoftRib(k,-1,j);var b=LoftRib(k,1,j);
                var c=LoftRib(k,1,j+1);var d=LoftRib(k,-1,j+1);
                plate.Quad(a,b,c,d,Navy,normal);
                if(j==5){
                    var lip=.153f*normal;
                    plate.Quad(a-lip,b-lip,c-lip,d-lip,Navy,-normal);
                    plate.Quad(d-lip,d,c,c-lip,Navy,Y);
                    if(k==0)steel.Rod(d,c,.076f,0x444246,8);
                }
            }
        }
        WorkingDeck(m,fine);
        var endRib=BodyPlan[^1];
        Port.Stamp(m,1,V(0,3.042f,15.687f),X*1.943f,Y*.826f);
        steel.Rod(V(-endRib.Breadth,3.49f,15.673f),V(endRib.Breadth,3.49f,15.673f),.084f,0x64645b,9);
        black.Rod(V(-endRib.Breadth,2.169f,15.694f),V(endRib.Breadth,2.169f,15.694f),.161f,0x2d2926,13);
        for(int i=0;i<2;i++){
            // Segmented pneumatic rubbing belt at the stem.
            Vector3 Arch(float s){
                float a=1.045f*s;
                return V(3.626f*Sin(a),3.643f+.926f*i,-12.631f-3.088f*Cos(a));
            }
            for(int n=0;n<18;n++){
                var a=Arch((n-9)/9f);var b=Arch((n-8)/9f);
                var t=(b-a).Normalized();
                black.Lathe(a,t,[(-.01f,.391f),(.027f,.463f),(a.DistanceTo(b)-.031f,.463f),(a.DistanceTo(b)+.01f,.383f)],0x292827,18);
                guard.Rod(a-t*.071f,a+t*.037f,.387f,0x53432f,15);
                if(n==0||n==17){
                    var outFace=n==0?a:b;
                    guard.Disk(outFace+t*(n==0?-.023f:.025f),n==0?-t:t,.39f,0x242321,18);
                }
            }
        }
    }

    static void TyreFender(Model m,Model fine,int side,float z)
    {
        var frame=FrameAt(z);
        var centre=V(side*(frame.Breadth+.336f),frame.Deck-.301f,z);
        var tire=m["rubber"];var anchor=fine["gunmetal"];
        float skew=Atan2(FrameAt(z-.1f).Breadth-FrameAt(z+.1f).Breadth,.2f);
        var axis=V(side*Cos(skew),.016f,Sin(skew)).Normalized();
        var n=axis.Cross(Y).Normalized();
        tire.Lathe(centre,axis,[(-.201f,.398f),(-.231f,.601f),(-.179f,.727f),(-.128f,.782f),(.111f,.782f),(.191f,.727f),(.236f,.631f),(.221f,.412f),(.159f,.373f),(-.166f,.373f),(-.201f,.398f)],0x242323,30);
        tire.Torus(centre+axis*.229f,axis,.543f,.014f,0x3c3934,30,5);
        for(int f=-1;f<=1;f+=2){
            var start=centre+axis*.109f+Y*.534f+n*(f*.479f);
            var pin=centre+V(-side*.321f,1.111f,0)+n*(f*.761f);
            anchor.Rod(pin-axis*.092f,pin+axis*.071f,.098f,0x81633e,8);
            for(int k=0;k<7;k++){
                var link=start.Lerp(pin,k/6f);
                anchor.Torus(link,k%2==0?n:axis,.066f,.019f,0x67452c,9,5);
            }
        }
    }
}
