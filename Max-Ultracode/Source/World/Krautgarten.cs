using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;
public sealed partial class Streaming
{
    void Border(Piece p,Vector3 a,Vector3 b,Vector3 facing,int kind,ref Dice r)
    {
        float length=a.DistanceTo(b);
        if(length<.1f)return;
        var axis=Frame((b-a).Normalized(),Y);
        if(kind==0){
            float height=r.Range(.677f,1.053f);
            p.Built["keuper"].Beam(a+Y*(height*.41f),b+Y*(height*.41f),.425f,height*1.17f,0xe7d9be,Y,3.251f);
            p.Built["slab"].Beam(a+Y*height,b+Y*height,.458f,.081f,0xb6ab95,Y,1.658f);
            float run=r.Range(.372f,.795f);
            for(float q=.334f;q<length-.12f;q+=run){
                var pos=a.Lerp(b,q/length);
                p.Near["keuper"].Box(pos+Y*(height+.067f),V(.436f,r.Range(.09f,.166f),Min(run,length-q)),
                    Blend(0xc3b7ab,0xfffcf8,r.Next()),axis*RX(.037f*r.Sign()),1.946f);
                if(r.Coin(.264f)){
                    var front=pos+Y*(height+.178f)+facing*.175f;
                    var basis=Frame(-facing,Y)*Basis.FromScale(V(1.412f,height*.802f,1.317f));
                    p.Group.Place("rambler"+(2+r.Pick(2)),front,basis);
                }
            }
        }else if(kind==1){
            float height=r.Range(.847f,1.247f);
            var board=p.Near["oak"];
            uint hue=Blend(0x908475,0xd1c9b0,r.Next());
            board.Beam(a+Y*.341f,b+Y*.341f,.061f,.089f,hue,Y,1.821f);
            board.Beam(a+Y*height*.8f,b+Y*height*.8f,.061f,.082f,hue,Y,1.857f);
            int n=(int)Ceiling(length/.211f);
            for(int j=0;j<n;j++){
                float h=height+r.Range(-.063f,.056f);
                var site=a.Lerp(b,(j+.46f)/n)+facing*.058f; 
                board.Box(site+Y*h*.438f,V(.114f,h*1.155f,.054f),Tint(hue,r.Range(.78f,1.109f)),axis*RY(PI*.5f+.076f*r.Sign()),1.24f);
            }
        }else{
            float height=r.Range(.791f,1.359f);
            Taxus(p,a,b,height,1.08f,(int)((a.X+b.Z)*313.17f));
        }
        foreach(var pos in new[]{a,b})p.Group.Place("almPost",pos,axis,0xd6c6b5);
    }
    void Espalier(Piece p,Vector3 ground,ref Dice r,float size)
    {
        int type=r.Pick(4);
        var pose=RY(r.Next()*PI)*Basis.FromScale(V(size*r.Range(.87f,1.1f),size*r.Range(.81f,1.18f),size));
        uint shade=Blend(0xacaf7b,0xfffefa,r.Next());
        p.Group.Place(Botany.Pommiers[type],ground-Y*.062f,pose,shade);
        p.Group.Place(Botany.Cider[type%2],ground-Y*.062f,pose,shade);
        p.Near["contact_foot"].Rect(ground+Y*.122f,X*size*4.29f,Z*size*3.79f,White,Y);
    }
    void Hofgasse(Piece p,int side,float s,float width)
    {
        var q=route.Sample(s);
        var axis=Frame(Flat(q.R).Normalized()*side,Y);
        var hs=q.Half;
        var start=q.P(hs*side,.143f);
        var origin=new Transform3D(axis,start);
        Vector3 Pos(float x,float rear)=>OnSlope(p,origin*V(x,0,-rear),s);
        Dice r=new((int)s*98483);
        bool fountain=s<25240||s>26800;
        float half=width*.5f-.351f;
        var gravel=p.Built["pavement"];
        for(int i=0;i<=22;i++)for(int j=0;j<=16;j++){
            float z=1.838f+i*.479f;
            float w=Lerp(Min(half,6.52f),1.724f,S(6.104f,10.43f,z));
            float x=(j/8f-1)*w;
            var at=Pos(x,z);
            at.Y+=.079f-.161f*S(9,12.29f,z);
            float y=Lerp(start.Y,at.Y,S(1.806f,4.87f,z));
            at.Y=Max(y,at.Y);
            if(i==0)at.Y=start.Y-.002f;
            if(j==0||j==16)at.Y-=.04f;
            uint tint=Blend(0xe4d8c6,0xc0ad9c,S(3,9,z));
            int k=gravel.Vert(at,Y,new(x*.619f,z*.619f),tint);
            if(j*i>0)gravel.SmartGrid(k-18,k-17,k,k-1);
            if(i>0&&(j==0||j==16)){
                Vector3 a=gravel.Points[k-17];
                p.Near["slab"].Quad(a,at,at-Y*.34f,a-Y*.34f,0x897d6a,axis.X*(j-8),.6f,.37f);
            }
        }
        if(fountain){
            var v=Pos(3.897f,4.738f);
            p.Group.Place("spring",v+Y*.061f,axis*RY(.173f));
            p.Group.Place("bank",Pos(4.171f,6.449f)+Y*.111f,axis);
            p.Group.Place("roadster",Pos(2.336f,5.878f)+Y*.104f,axis*RY(-1.183f));
        }
        float length=Abs(Linden.Lane(s,side))-hs;
        for(int k=-1;k<=1;k+=2){
            float tx=(half-.991f)*k;
            var post=Pos(tx,3.116f);
            p.Built["keuper"].Box(post+Y*.771f,V(.539f,1.816f,.529f),0xe9dfca,axis,2.833f);
            p.Built["slab"].Box(post+Y*1.655f,V(.651f,.186f,.658f),0xbcae9c,axis,1.18f);
            p.Built["keuper"].Rod(post+Y*1.73f,post+Y*1.962f,.435f,0xf0f0d7,4,true,.23f,1.37f);
            p.Group.Place("post",post+Y*1.13f+axis.Z*.315f,axis);
            if(k==-1||!fountain){
                var sign=Pos(k*3.962f,4.262f);
                p.Group.Place("bank",sign+Y*.089f,axis*RY(-.68f*k));
                Specimen(p.Group,k==1?4:6,Pos(k*4.59f,6.767f),13.432f,9.163f,r.Next()*PI,0xe0dfca);
                p.Group.Place("roadster",Pos(k*3.395f,5.883f)+Y*.077f,axis*RY(-.78f*k));
            }
            for(float rear=9.633f;rear<length-9;rear+=7.16f){
                var a=Pos(k*5.442f,rear);
                var b=Pos(k*5.442f,rear+7.13f);
                if(r.Coin(.766f))Border(p,a,b,axis.X*-k,1,ref r);
                Espalier(p,Pos(k*7.143f,rear+3.156f),ref r,r.Range(.741f,1.064f));
            }
            for(int j=0;j<20;j++){
                var pt=Pos(tx+k*r.Range(-.121f,.16f),r.Range(3.357f,8.48f));
                var scale=r.Range(.58f,1.32f);
                p.Group.Place(j%4==0?"rose":"lavender",pt,RY(r.Next()*Tau)*Basis.FromScale(Vector3.One*scale));
            }
        }
    }
}
