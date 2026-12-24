using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

public sealed partial class HighCoast
{
    internal static readonly Vector3 RailwayRoot=V(-768.75f,0,-4811.23f);
    internal static readonly Vector3 HeadingToBank=V(-.276f,0,-.9611f).Normalized();
    internal const float Face=1332;
    void Bore()
    {
        // Notch behind the concrete portal. Its lip is hidden by the outer arch.
        for(int i=0;i<height.Length;i++){
            int y=i/w;float depth=v0+y*unit;
            if(Abs(depth)>240||Abs(u0+(i%w)*unit)>463)continue;
            var p=Point(i)-RailwayRoot;
            float s=p.Dot(HeadingToBank)-Face,side=Abs(p.Dot(HeadingToBank.Cross(Y)));
            if(s<-114||s>77||side>44)continue;
            float bed=Min(p.Y,46.6f);
            float lip=Max(p.Y,68.6f);
            float front=S(5,16,s);
            float m=S(-114,-31,s)*S(77,29,s)*S(44,11,side);
            height[i]=Lerp(p.Y,Lerp(bed,lip,front),m);
            if(side<14)stand[i]=0;
        }
    }
    internal static readonly (float start,float end,float x,float h)[] TreeUV=[
       (5,385,213,773),(404,851,635,880),(858,1255,1078,869),(1265,1768,1521,883)];
    Model Canopy(int x0,int y0)
    {
        var forest=new Model();
        var crown=forest[inland?"dalsforest":"coastal"];
        var dice=new Dice(14532+411*x0+923*y0);
        for(int y=y0;y<y0+Size;y++)for(int x=x0;x<x0+Size;x++){
            int i=y*w+x;
            if(height[i]<1.9f||height[i]>577||stand[i]<10)continue;
            float density=S(.9f,4.4f,stand[i]*.1f)*S(571,358,height[i]);
            if(!dice.Coin(density*.91f))continue;
            var u=u0+unit*x+dice.Range(-2.87f,2.87f);
            var v=v0+unit*y+dice.Range(-2.87f,2.87f);
            float y1=Elevation(u,v);
            if(y1<2.1f)continue;
            if(!inland){
                float a=Abs(Elevation(u-3.85f,v)-Elevation(u+3.85f,v));
                float b=Abs(Elevation(u,v-3.85f)-Elevation(u,v+3.85f));
                if(Max(a,b)>13.25f||a+b>19.87f)continue;
            }
            if(inland){
                float grade=Max(Abs(Elevation(u-4,v)-Elevation(u+4,v)),Abs(Elevation(u,v-4)-Elevation(u,v+4)));
                if(grade>10.9f||y1<5.6f||!dice.Coin(S(12.38f,6.83f,grade)))continue;
            }
            float rise=Min(19.2f,stand[i]*.086f+4.38f)*dice.Range(.75f,1.21f);
            float span=rise*dice.Range(.48f,.686f);
            var p=Out(u,v,y1-(inland?1.42f:2.13f));
            var (l,r,c,h)=TreeUV[dice.Pick(4)];
            float theta=dice.Range(-PI,PI);
            uint rgb=inland?Blend(0x556b64,0xbfcb9b,dice.Next()):Blend(0x71928b,0xf6f5c5,dice.Next());
            for(int j=0;j<2;j++){
                var right=Heading(theta+PI*j*.5f);
                var a=p-right*span*((c-l)/(r-l));
                var b=a+right*span;
                int k=crown.Vert(a,Y,new(l/1774,.99f),rgb,new(0,-1));
                crown.Vert(b,Y,new(r/1774,.99f),rgb,new(0,1));
                crown.Vert(b+Y*rise,Y,new(r/1774,(887-h)/887),rgb,new(1,1));
                crown.Vert(a+Y*rise,Y,new(l/1774,(887-h)/887),rgb,new(1,-1));
                crown.Grid(k,k+1,k+2,k+3);
            }
        }
        return forest;
    }
}

public sealed partial class Railway
{
    static void RockPortal(Model m)
    {
        const float baseS=HighCoast.Face;
        var stone=m["form"];var rim=m["slab"];var bore=m["plain"];
        Vector3 Edge(float t,float s,float radius)=>P(baseS+s,Sin(t)*radius,2.6f+Cos(t)*radius);
        for(int j=-1;j<=1;j+=2){
            float x=j*7.9f;
            stone.Box(P(baseS+8,x,-1.2f),V(3.96f,8.2f,18.3f),0x83827a,default,4.125f);
            rim.Box(P(baseS-1.25f,x*.886f,-1.11f),V(2.84f,8.79f,.69f),0xb2b1a6,default,3.8f);
            stone.Box(P(baseS+9,12.77f*j,-3.19f),V(6.6f,19.87f,20.1f),0x767871,default,4.6f);
            rim.Box(P(baseS-1.41f,12.77f*j,6.53f),V(7.7f,.917f,1.18f),0xaaa79c,default,3.8f);
        }
        var c=P(baseS+10,0,1.42f);
        for(int j=0;j<32;j++){
            float a=PI*(j/32f-.5f),b=a+PI/32;
            var e=Edge(a,0,6);var f=Edge(b,0,6);
            stone.Quad(e,e-Z*19,f-Z*19,f,0x444540,(c-e).Normalized());
            var u=Edge(a,-1.1f,6);var v=Edge(b,-1.1f,6);
            var s=Edge(a,-1.1f,8.1f);var t=Edge(b,-1.1f,8.1f);
            rim.Quad(u,v,t,s,j%2==0?0xb8b8b2u:0xa8a89fu,Z);
            stone.Quad(s,t,t-Z*20,s-Z*20,0x676863,Y);
            bore.FlatTri(c,e-Z*10,f-Z*10,0x040505,Z);
        }
        bore.Box(P(baseS+10,0,.4f),V(12.1f,4.66f,.02f),0x040505);
    }
}
