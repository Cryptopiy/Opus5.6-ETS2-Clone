using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
namespace Kammweg;

public sealed partial class Streaming
{
    void Marsh(Piece p)
    {
        var r=new Dice(1809+p.First*7);
        var g=p.Group;
        // A cap over the cut face at the end of the piled embankment.
        if(p.First==15800){
            var q=route.Sample(p.First);
            float length=Quay(p.First);
            p.Built["form"].Box(q.P((length+q.Half)*.5f,-3.17f,-.11f),
              V(length-q.Half+.65f,6.41f,.825f),0x9d9793,q.Basis,3.54f);
            for(float b=7;b<length;b+=3.14f){
                p.Built["steel"].Box(q.P(b,1.08f,-.12f),V(.106f,2.18f,.104f),0x676863,q.Basis);
                if(b>7){
                    p.Built["steel"].Beam(q.P(b,2.08f,-.12f),q.P(b-3.14f,2.08f,-.12f),.084f,.076f,0x939089);
                    p.Near["palisade"].Quad(q.P(b,.08f),q.P(b-3.14f,.08f),q.P(b-3.14f,2.07f),q.P(b,2.07f),White,q.F,3.14f,1.99f);
                }
            }
        }
        for(int i=0;i<1829;i++){
            float s=p.First+r.Range(.01f,199.996f);
            if(s>16100)continue;
            float d=r.Range(1.46f,128);
            var point=Plot(p,s,d,1).Position;
            if(point.Y< -1.7f)continue;
            if(point.Y<1.46f||i%4==0&&point.Y<4.2f){
                float k=Min(d*.54f,r.Range(.91f,4.7f));
                g.Place(Rocks[r.Pick(Rocks.Length)],point-Y*k*.284f,
                    Rot(r.Range(-.52f,.34f),r.Next()*Tau,r.Range(-.34f,.45f))*Basis.FromScale(V(k,k*.81f,k)),Blend(0x735e4d,0xc0c0ad,r.Next()));
            }else if(d>5&&s>15803&&i%3==0){
                float group=Fbm(point,51);
                bool big=group>.37f&&d>9;
                if(d<48&&s>15817&&s<15868)big=false;
                if(!big&&r.Coin(.46f))continue;
                float high=r.Range(4.2f,9.3f)*(big?1.34f:.39f);
                Specimen(g,4+r.Pick(3),point-Y*.23f,high,high*r.Range(.92f,1.47f),r.Next()*Tau,
                    Blend(0x85a076,0xf6db98,r.Next()),d>96);
            }
            if(point.Y>-.1f&&point.Y<3.92f&&d<81){
                float w=r.Range(1,2.1f);
                g.Place("rush",point,RY(r.Next()*PI)*Basis.FromScale(V(w,1.6f*w,w)),Blend(0x7d8652,0xdfb66f,r.Next()));
            }
        }
        var foam=p.Built["lace"];
        int last=-1;
        for(int s=p.First;s<=p.First+Block;s+=2){
            var p0=Datum(p,s,false);
            var q=route.Sample(s);
            if(q.O.DistanceTo(p0)>101){last=-1;continue;}
            int k=foam.Vert(p0-q.R*2.7f,Y,new(s,0),White);
            foam.Vert(p0+q.R*8.15f,Y,new(s,1),White);
            if(last>=0)foam.Grid(k-2,k-1,k+1,k);
            last=k;
        }
    }
}
