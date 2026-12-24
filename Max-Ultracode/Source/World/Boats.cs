using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;
public static partial class Nautical
{
    // Hull in transverse sections at increasing Z from bow to stern. For ships,
    // height is the freeboard and beam is full waterline breadth.
    public static void Body(Model m,float beam,float length,float height,uint side,uint boot,uint top,bool blunt=false)
    {
        float w=beam*.5f;
        float z=length*.5f;
        float lower=-Max(1.6f,height*.76f);
        const int steps=24;
        Vector3 Point(float u,float level,int sign){
            float bow=Pow(1-u,7),stern=Pow(u,7);
            float x=w*(1-(1-u)*(1-u)*(1-u)*(1-u)-(blunt?.08f:.21f)*stern);
            x*=1-Pow(1-level,3)*.61f;
            float y=Lerp(lower,height*(1+.35f*bow+.089f*stern),level);
            float at=(u*2-1)+(1-level)*(bow*.25f-stern*.145f);
            return V(sign*x,y,z*at);
        }
        var hull=m["enamel"];
        float line=Abs(lower)/(height-lower)+.056f;
        for(int i=0;i<steps;i++){
            float a=i/(float)steps,b=(i+1)/(float)steps;
            for(int j=-1;j<=1;j+=2){
                void Rows(float from,float to,uint col){
                    Vector3 p=Point(a,from,j),q=Point(b,from,j),r=Point(b,to,j),s=Point(a,to,j);
                    hull.Quad(p,q,r,s,col,X*j);
                }
                Rows(0,line,boot);Rows(line,.957f,side);Rows(.957f,1,top);
                var edge=Point(a,1,j);var next=Point(b,1,j);
                m["iron"].Beam(edge,next,height*.054f,height*.085f,0x413b30);
            }
            if(i==0)m["plain"].FlatTri(Point(0,1,-1),Point(b,1,-1),Point(b,1,1),top,Y);
            else m["plain"].Quad(Point(a,1,-1),Point(b,1,-1),Point(b,1,1),Point(a,1,1),top,Y);
        }
        hull.Quad(Point(1,0,-1),Point(1,0,1),Point(1,1,1),Point(1,1,-1),side,Z);
    }
    public static Model FishingBoat(int seed,bool small)
    {
        Model m=new();Dice r=new(seed);
        var deck=m["enamel"];var mast=m["iron"];var glass=m["window"];
        const uint light=0xf5ebd6;
        uint paint=small?0xfff9ecu:r.Coin(.72f)?0xb43c29u:0x225b75u;
        uint rail=0x9ca7a5;
        Body(m,small?2.16f:3.88f,small?5.3f:12.06f,small?.54f:1.28f,paint,0xa04d3b,0xaca38a);
        if(small){
            for(int i=-1;i<=1;i++)m["planks"].Box(V(0,.62f,.95f*i),V(1.72f,.08f,.37f),0xdda055);
            m["poly"].Round(V(0,.55f,2.77f),V(.51f,.79f,.47f),.132f,0x373a38);
            return m;
        }
        deck.Round(V(0,1.81f,-1.24f),V(2.94f,1.12f,4.42f),.14f,light,1);
        deck.Round(V(0,2.91f,-1.37f),V(2.87f,1.31f,2.93f),.18f,light,1);
        deck.Round(V(0,3.54f,-1.396f),V(3.21f,.164f,3.37f),.076f,paint,1);
        for(int i=-1;i<=1;i+=2){
            for(int j=-1;j<=1;j++){
                glass.Box(V(.83f*j,2.921f,-1.37f+i*1.467f),V(.738f,.913f,.074f),0x223739);
                glass.Box(V(1.432f*i,2.92f,-1.37f+j*.854f),V(.079f,.913f,.746f),0x28373e);
            }
            mast.Beam(V(i*1.66f,1.93f,-3.2f),V(i*1.76f,1.93f,4.51f),.055f,.05f,rail);
            for(int j=0;j<=7;j++){
                float s=-3.2f+1.092f*j;
                mast.Box(V(i*1.72f,1.57f,s),V(.038f,.75f,.051f),rail);
            }
            mast.Rod(V(i*1.71f,1.45f,-3.1f),V(0,7.23f,-.27f),.019f,0x605a4f,5);
            mast.Rod(V(i*1.59f,1.45f,4.16f),V(0,7.23f,-.27f),.018f,0x574e44,5);
            mast.Rod(V(i*.17f,4.1f,-.27f),V(i*1.09f,4.82f,-.27f),.036f,rail,6);
        }
        mast.Rod(V(0,2.23f,-.27f),V(0,7.7f,-.27f),.088f,rail,9,false,.047f);
        mast.Box(V(0,4.85f,-.27f),V(2.35f,.078f,.09f),rail);
        m["marker"].Box(V(0,7.752f,-.27f),V(.139f,.178f,.145f),0xe0b669);
        deck.Box(V(0,3.86f,-1.95f),V(.832f,.26f,.45f),light);
        mast.Rod(V(0,1.13f,2.9f),V(0,2.07f,2.91f),.41f,0x675d53,12);
        for(int i=0;i<6;i++)m["rubber"].Torus(V(0,1.77f+i*.096f,2.9f),Y,.51f,.065f,0x807460,12,5);
        return m;
    }
}
