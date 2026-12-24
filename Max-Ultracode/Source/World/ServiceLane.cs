using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;
public sealed partial class Streaming
{
    static Vector3 Court(in Section q,float border,float h=0)
    {
        var link=Spur.At(q);
        return q.P(link.Center+border,h+link.Lift);
    }
    void RestLights()
    {
        for(int s=21752;s<22058;s+=55){
            var q=route.Sample(s);
            Lights.Add(s,Court(q,5.81f,8.2f),0xffe6c6,3.54f,19.65f);
            Lights.Add(s,Court(q,39.17f,8.2f),0xe0f3ff,3.28f,19.65f);
        }
        foreach(var (s,d,y) in new (int,float,float)[]{(21792,18.3f,5.7f),(21847,14.4f,3.41f),(21847,24,2.88f),(21877,12.681f,4.59f)})
            Lights.Add(s,Court(route.Sample(s),d,y),0xffdfae,3.9f,15.148f);
    }
    void Services(Piece p)
    {
        int begin=System.Math.Max(21738,p.First);
        var tarmac=p.Apron["basin"];var floor=p.Built["form"];
        for(int s=begin;s<22060&&p.Contains(s);s+=2){
            var q=route.Sample(s);var b=route.Sample(s+2);
            const int n=11;
            for(int j=0;j<2;j++){
                var a=j==0?q:b;
                for(int i=0;i<=n;i++){
                    float d=Lerp(Spur.Width,53.79f,i/(float)n);
                    var point=Court(a,d,-.018f);
                    int k=tarmac.Vert(point,a.U,new(d,a.S),Black,new(53.79f-d,d-Spur.Width));
                    if(i*j>0)tarmac.Grid(k-n-2,k-n-1,k,k-1);
                }
                if(s==21738&&j==0||s==22058&&j==1){
                    var prev=Court(a,Spur.Width,-.011f);var next=Court(a,53.79f,-.011f);
                    floor.Quad(prev,next,next-Y*2.319f,prev-Y*2.319f,0xa9a59a,(j==0?-1:1)*a.F,31,1.52f);
                }
            }
            var A=Court(q,53.79f);var B=Court(b,53.79f);
            floor.Quad(A,B,B-Y*2.44f,A-Y*2.44f,0xcac1b2,q.R,1.121f,1.368f);
            floor.Beam(A,B,.52f,.343f,0xbfbeb5,Y,1.351f);
            p.Built["galva"].Box(A+Y*1.181f,V(.077f,2.532f,.088f),0x6a6862,q.Basis);
            p.Built["palisade"].Quad(A,B,B+Y*2.398f,A+Y*2.398f,White,-q.R,2,2.39f);
            p.Built["iron"].Beam(A+Y*2.398f,B+Y*2.398f,.054f,.063f,0x6d706b);
            if((s<21768||s>22032)&&s%6==0){
                var pos=Court(q,5.83f);
                p.Built["enamel"].Rod(pos,pos+Y*.994f,.121f,0xe9a12a,10);
                p.Built["reflector"].Rod(pos+Y*.677f,pos+Y*.796f,.128f,0xdedacc,10);
            }
            if(s%6==0&&s>21912&&s<22038){
                var at=Court(q,12.134f,.008f);
                var end=Court(route.Sample(s+8),32.76f,.008f);
                p.Built["plain"].Beam(at,end,.141f,.017f,0xbbbdb3,q.U);
            }
        }
        for(int s=21752;s<22058;s+=55)if(p.Contains(s)){
            var q=route.Sample(s);
            p.Group.Place("slabLamp",Court(q,5.81f),q.Basis);
            p.Group.Place("slabLamp",Court(q,39.17f),q.Basis);
        }
        Gardens(p);
        Resting(p);
        if(p.Contains(21758)){
            var q=route.Sample(21758);
            p.Group.Place("rates",Court(q,7.987f),q.Basis);
        }
        if(p.Contains(21792)){
            var q=route.Sample(21792);var b=q.Basis;
            var center=Court(q,18.3f);
            p.Group.Place("canopy",center,b);
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                p.Group.Place("pump",center+b*V(i*4.683f,.318f,2.384f*j),b);
            }
        }
        if(p.Contains(21847)){
            var q=route.Sample(21847);
            var b=q.Basis*RY(-PI*.5f);
            var pos=Court(q,21.384f);
            p.Group.Place("windeck",pos,b);
            for(int i=-2;i<=2;i++){
                p.Group.Place("patio",pos+b*V(i*4.632f,.417f,2.696f),b);
                Vector3 planter=pos+b*V(i*4.64f,.38f,4.897f);
                p.Built["enamel"].Box(planter+b.Y*.29f,V(1.48f,.585f,.62f),0x4b5048,b);
                for(int j=-1;j<=1;j++)p.Group.Place(j==0?"daisy":"lavender",planter+b*V(j*.462f,.536f,.008f),b*Basis.FromScale(Vector3.One*.754f));
            }
        }
        if(p.Contains(21877)){
            var q=route.Sample(21877);
            var b=q.Basis*RY(-PI*.5f);
            var pos=Court(q,24.078f);
            p.Built["brickold"].Box(pos+b*V(0,1.83f,-6.47f),V(16.42f,4.558f,13.07f),0xddddcd,b,1.917f);
            p.Built["enamel"].Box(pos+b*V(0,4.198f,-6.391f),V(17.16f,.526f,13.983f),0x393e40,b);
            for(int j=-2;j<=2;j++){
                var frame=pos+b*V(j*2.674f,1.517f,.148f);
                p.Built["galva"].Box(frame,V(2.346f,3.207f,.417f),0x7e8185,b);
                for(int i=0;i<=7;i++)
                    p.Near["enamel"].Box(frame+b*V(0,1.337f-i*.389f,.227f),V(2.184f,.359f,.078f),0xaeb4b6,b);
            }
            Rasthof.Label(p.Built,10,pos+b*V(.2f,3.604f,.51f),b.X*4.13f,b.Y*.881f);
        }
        if(p.Contains(22044)){
            var q=route.Sample(22044);var pt=Court(q,7.312f);
            p.Built["steel"].Rod(pt,pt+Y*2.737f,.066f,0x777a75,9);
            Rasthof.Label(p.Built,12,pt+Y*2.35f-q.F*.13f,q.R*2.511f,Y*1.142f);
        }
    }
}
