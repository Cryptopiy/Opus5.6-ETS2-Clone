using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Shipping
{
    static readonly Vector3 RadarBase=V(.056f,12.743f,-3.768f);
    static void Wheelhouse(Model m,Model fine)
    {
        var shell=m["counter"];var dark=m["gunmetal"];var wall=m["keel"];var steel=m["lead"];
        var rail=fine["counter"];var zinc=fine["galva"];var ochre=m["flame"];
        const uint copper=0xd57124;
        Vector3[] Saloon(float w,float y,float a,float b,float bevel)=>
            [V(-w,y,a+bevel),V(-w+bevel,y,a),V(w-bevel,y,a),V(w,y,a+bevel),
             V(w,y,b-bevel),V(w-bevel,y,b),V(-w+bevel,y,b),V(-w,y,b-bevel)];
        var forward=Saloon(3.802f,2.38f,-7.821f,3.951f,.981f);
        shell.Plate(forward,Y*3.794f,Whitener);
        dark.Plate(Saloon(3.92f,6.077f,-7.93f,4.118f,.979f),Y*.144f,0x535147);
        shell.Plate(Saloon(4.09f,6.146f,-8.187f,4.286f,1.016f),Y*.167f,Whitener);
        // Polygonal bridge. The raked glass is fitted between a sill and
        // a wider upper profile, with individual seals and windscreen wipers.
        Vector3[] outline=[
            V(-2.127f,0,-6.34f),V(2.127f,0,-6.34f),V(3.334f,0,-4.508f),
            V(3.334f,0,-1.364f),V(2.511f,0,-.038f),V(-2.511f,0,-.038f),
            V(-3.334f,0,-1.364f),V(-3.334f,0,-4.508f)];
        int[] panes=[5,2,4,2,5,2,4,2];
        Vector3 W(int i,float y,float scale=1){
            var v=outline[i%8]+Z*3.19f;
            return v*scale+V(0,y,-3.19f);
        }
        void Rim(float y,float scale,float dy,uint color,Surface skin){
            var points=new Vector3[8];
            for(int i=0;i<8;i++)points[i]=W(i,y,scale);
            skin.Plate(points,Y*dy,color);
        }
        void WrapRoom(float y,float factor,float top,float crown,Surface skin,uint paint){
            for(int i=0;i<8;i++){
                var a=W(i,y,factor);var b=W(i+1,y,factor);
                var c=W(i+1,top,crown);var d=W(i,top,crown);
                skin.Quad(a,b,c,d,paint,Y.Cross(b-a));
            }
        }
        Rim(6.237f,1,.972f,Whitener,shell);
        Rim(7.167f,1.017f,.089f,0x625e55,dark);
        Rim(8.948f,1.154f,.163f,Whitener,shell);
        WrapRoom(9.105f,1.167f,9.529f,.964f,ochre,copper);
        Rim(9.497f,.971f,.094f,copper,ochre);
        var glass=m["glass"];
        for(int i=0;i<8;i++){
            Vector3 a=W(i,7.218f),b=W(i+1,7.218f),c=W(i+1,8.981f,1.141f),d=W(i,8.981f,1.141f);
            var n=Y.Cross(b-a).Normalized();
            int number=panes[i];
            shell.Beam(a,d,.159f,.163f,Whitener,n);
            for(int k=0;k<number;k++){
                float next=(k+1f)/number,start=(float)k/number;
                var p0=a.Lerp(b,start);var p1=a.Lerp(b,next);
                var p2=d.Lerp(c,next);var p3=d.Lerp(c,start);
                glass.Quad(p0,p1,p2,p3,0x1e363f,n);
                dark.Beam(p0,p1,.14f,.091f,0x2d312d,Y);
                dark.Beam(p3,p2,.116f,.091f,0x383731,Y);
                if(k>0){
                    dark.Beam(p0,p3,.149f,.116f,0x282e2a,n);
                    rail.Beam(p0+n*.048f,p3+n*.048f,.104f,.114f,Whitener,n);
                }
                if(i==0||i==4||k==0){
                    var motor=p3.Lerp(p2,.782f)+n*.116f;
                    var latch=p0.Lerp(p1,.371f).Lerp(p3.Lerp(p2,.358f),.239f)+n*.118f;
                    var blade=(p3-p0).Normalized();
                    zinc.Box(motor,V(.131f,.126f,.128f),0x6d6a5e);
                    fine["iron"].Rod(motor,latch,.021f,0x232422,7);
                    fine["rubber"].Rod(latch-blade*.339f,latch+blade*.781f,.031f,0x23221f,7);
                }
            }
            var lower=W(i,9.140f,1.163f).Lerp(W(i,9.53f,.974f),.5f);
            var upper=W(i+1,9.140f,1.163f).Lerp(W(i+1,9.53f,.974f),.5f);
            var axis=(upper-lower).Normalized();
            for(int k=0;k<panes[i];k++){
                var vent=lower.Lerp(upper,(k+.5f)/panes[i])+n*.044f;
                dark.Beam(vent-axis*.282f,vent+axis*.282f,.065f,.203f,0x202728,n);
            }
            var outA=W(i,9.559f,.92f);var outB=W(i+1,9.559f,.92f);
            ShipGuard(fine,outA,outB,1.027f,0xbfb5a4);
        }
        // Interior furnishings, chart cabinets, bridge wing and overhead.
        var rubber=m["rubber"];
        dark.Box(V(0,8.817f,-3.17f),V(4.95f,.358f,5.714f),0x4c4940);
        for(int i=-1;i<=1;i+=2){
            dark.Box(V(i*1.117f,7.209f,-5.796f),V(2.084f,.475f,.852f),0x35434b,RX(.141f));
            var seat=V(i*1.049f,7.21f,-4.766f);
            rubber.Round(seat,V(.677f,.19f,.652f),.051f,0x1f2928,2);
            rubber.Round(seat+V(0,.334f,.223f),V(.663f,.837f,.206f),.106f,0x222b28,2,RX(.14f));
            var screen=V(i*.834f,7.55f,-5.842f);
            dark.Box(screen,V(.78f,.431f,.086f),0x272b2c);
            m["inlet_window"].Box(screen+Z*.047f,V(.71f,.389f,.022f),0x55b2b8);
            shell.Box(V(i*1.339f,8.637f,-3.22f),V(.47f,.17f,4.287f),0x837969);
            m["inlet_window"].Box(V(i*1.342f,8.537f,-3.847f),V(.286f,.046f,1.85f),0xffbd76);
        }
        for(int side=-1;side<=1;side+=2){
            var axis=X*side;
            var aft=V(3.854f*side,4.63f,2.71f);
            var sideB=Frame(-axis,Y);
            dark.Box(aft,V(.161f,2.147f,1.253f),0x33302a);
            ochre.Round(aft+axis*.107f,V(.109f,2.067f,1.158f),.051f,0x9e4228,2);
            dark.Box(aft+Y*.341f+axis*.159f,V(.047f,.667f,.696f),0x2c3639);
            zinc.Rod(aft+axis*.207f-Z*.496f-Y*.087f,aft+axis*.222f-Z*.169f-Y*.087f,.038f,0xccc6af,9);
            for(int k=0;k<6;k++){
                var p=V(side*3.844f,5.159f,-6.178f+k*1.432f);
                steel.Round(p,V(.123f,.704f,.561f),.053f,0x544d42,2);
                m[k%3==1?"inlet_window":"window"].Round(p+axis*.061f,V(.032f,.509f,.424f),.015f,k%3==1?0xe2a451u:0x283a42u,2);
                var hinge=p+Y*.387f;
                rail.Box(hinge,V(.26f,.047f,.646f),0xe2dbc3);
                if(k%2==1){
                    var b=p+V(.117f*side,.681f,.521f);
                    dark.Box(b,V(.294f,.241f,.369f),0x47473e);
                    m["street_lamp"].Box(b+V(.127f*side,-.057f,0),V(.065f,.132f,.314f),0xffdfa4,RZ(-side*.213f));
                    Glare.Sprite(m["glare"],b+axis*.229f,axis,1.084f,0xffd69a,-12);
                }
            }
            // Twin exhaust casings rise behind the wheelhouse.
            var stack=V(side*2.347f,7.431f,1.92f);
            wall.Round(stack,V(1.694f,2.442f,2.686f),.114f,Navy,2);
            rubber.Box(stack+axis*.851f,V(.043f,1.377f,1.843f),0x202323);
            for(int k=-5;k<=5;k++)
                zinc.Box(stack+axis*.926f+Y*(.123f*k),V(.132f,.054f,1.904f),0x343b3c,RZ(.281f*side));
            for(int i=-1;i<=1;i+=2){
                var stem=stack+V(0,1.094f,i*.551f);
                var elbow=stem+Y*1.797f;
                var tip=elbow+V(0,.406f,.36f);
                dark.Tube([stem,elbow-Y*.13f,elbow-Y*.015f+Z*.053f,tip],.251f,0x3f3c38,17);
                var n=(tip-elbow).Normalized();
                zinc.Disk(tip,n,.257f,0x4c4640,18,.214f);
                rubber.Disk(tip-n*.021f,n,.216f,0x171917,18);
                zinc.Rod(elbow-Y*.58f,elbow-Y*.521f,.265f,0x676151,16);
            }
            var ring=V(side*4.022f,6.874f,.49f);
            fine["flame"].Torus(ring,axis,.329f,.099f,0xde5521,29,8);
            for(int k=0;k<4;k++)
                rail.Torus(ring,axis,.333f,.105f,White,4,6,PI*.5f*k,.146f);
            ShipGuard(fine,V(side*3.978f,6.284f,-7.112f),V(side*3.978f,6.284f,3.27f),1.061f,Whitener);
            ShipGuard(fine,V(side*3.978f,6.284f,-7.112f),V(side*3.046f,6.284f,-8.115f),1.061f,Whitener);
            ShipGuard(fine,V(side*3.978f,6.284f,3.27f),V(side*2.661f,6.284f,4.144f),1.061f,Whitener);
            var logo=V(side*3.393f,6.787f,-2.61f);
            Port.Stamp(fine,29,logo,-side*Z*1.867f,Y*.606f);
        }
        ShipGuard(fine,V(-3.046f,6.284f,-8.115f),V(3.046f,6.284f,-8.115f),1.061f,Whitener);
        ShipGuard(fine,V(-2.661f,6.284f,4.144f),V(2.661f,6.284f,4.144f),1.061f,Whitener);
        RadarTree(m,fine);
    }
    static void ShipGuard(Model m,Vector3 a,Vector3 b,float h,uint paint)
    {
        var rail=m["counter"];
        int n=(int)Ceiling(a.DistanceTo(b)/1.339f);
        for(int i=0;i<=n;i++){
            var p=a.Lerp(b,(float)i/n);
            rail.Rod(p,p+Y*h,.032f,paint,7);
            rail.Rod(p,p+Y*.104f,.06f,0x766956,8);
        }
        for(int i=1;i<=3;i++)
            rail.Rod(a+Y*(h*i/3f),b+Y*(h*i/3f),i==3?.039f:.026f,paint,7);
    }
}
