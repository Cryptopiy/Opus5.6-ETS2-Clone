using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Landscape;
using static Kammweg.Palette;
namespace Kammweg;

public sealed partial class Streaming
{
    static readonly int[] Groves=[6408,6537,6591,6647,6754,6870,6937,7245,7377,7587,7742,7866,8153,8205,8323,8561,8622,8710,
        9521,9546,9667,9726,10301,10422,10791,10845,10978,11102,11327,11519,11672,11991,12088,12242];
    void StoneBeach(Piece p)
    {
        var r=new Dice(466204+p.First);
        for(int i=0;i<2744;i++){
            float s=p.First+r.Range(.01f,199.996f);
            float d=r.Range(4.1f,s<6460?174:67);
            var spot=Plot(p,s,d,1).Position;
            if(spot.Y< -4||spot.Y>23.1f||s<6310)continue;
            float patch=Fbm(spot,24.5f);
            float broken=S(21,3,spot.Y);
            if(!r.Coin(.35f+.48f*broken+.92f*(patch-.45f)))continue;
            if(spot.Y>4.6f&&spot.Y<21&&d>11&&patch>.57f&&i%13==2){
                float h=r.Range(.54f,1.19f);
                var b=RY(-.54f+r.Range(-.57f,.24f))*Basis.FromScale(Vector3.One*h);
                p.Group.Place(Botany.Salt[r.Pick(4)],spot-Y*.34f,b,0xdbe0cb);
                continue;
            }
            float k=Min(d*.46f,r.Range(.57f,4.52f)*(1.33f-.37f*broken));
            Vector3 scale=V(r.Range(.86f,1.73f),r.Range(.44f,.98f),r.Range(.84f,1.43f))*k;
            Pilotage.Stones(p.Built,spot-Y*.47f*scale.Y,scale,Rot(r.Range(-.35f,.48f),
                        -.6f+r.Range(-.47f,.27f),r.Range(-.27f,.33f)),i*78);
        }
    }
    void Foreland(Piece p)
    {
        var r=new Dice(89951+p.First*33);
        var scatter=p.Group;
        foreach(int s0 in Groves){
            if(!p.Contains(s0))continue;
            int n=s0==7742?2:r.Pick(3)+1;
            for(int j=0;j<n;j++){
                float s=s0+(j==0?0:Min(p.First+199.985f-s0,j*6.92f));
                float d=s0==7742?(j==0?3.77f:4.71f):r.Range(2.94f,6.51f);
                var a=route.Sample(s);
                var spot=Plot(p,s,d,1).Position;
                if(spot.Y<.738f)continue;
                int type=s0==7742?(j==0?0:1):r.Pick(4);
                float size=j==0?1.18f:r.Range(.57f,.94f);
                var tilt=RY(Yaw(Flat(a.F))+r.Range(-.56f,.58f))*Basis.FromScale(Vector3.One*size);
                scatter.Place(Botany.Salt[type],spot-Y*.13f,tilt,Blend(0xe5e6cf,0xfffcf4,r.Next()));
                for(int l=0;l<7;l++){
                    float offset=r.Range(-.81f,2.52f);
                    var pos=Plot(p,Min(p.First+199.996f,Max(p.First+.01f,s+r.Range(-2.2f,2.2f))),d+offset,1).Position;
                    float k=Min(d*.6f,r.Range(.55f,1.82f));
                    scatter.Place(Rocks[r.Pick(Rocks.Length)],pos-Y*.46f*k,RY(r.Next()*PI)*Basis.FromScale(V(k,k*.81f,k)),0xc3bba4);
                }
            }
        }
        // Scoured granite cuts beneath each abutment. The width of each slab
        // is limited by the distance to the safety rail.
        if(p.First>=9600&&p.First<=10200)Bedrock(p);
        if(p.First!=8600&&p.First!=8800&&p.First!=9400&&p.First!=9600)return;
        for(int i=0;i<2043;i++){
            int side=r.Coin(.65f)?1:-1;
            float s=p.First+r.Range(.01f,199.996f);
            float e=Abs(s-(p.First<9000?8770:9500));
            if(e>126||e>67&&r.Coin(.502f))continue;
            float d=r.Range(4.4f,129);
            var position=Plot(p,s,d,side).Position;
            if(position.Y < -1.65f||position.Y>52.5f||Route.Depth(Route.Bridges,s)>0&&d<14)continue;
            float patch=Fbm(position,21.63f);
            if(position.Y>6.41f&&patch>.57f)continue;
            float size=Min((d-.84f)*.46f,r.Range(1.11f,5.92f))*r.Range(.6f,1f);
            var b=V(size*r.Range(1.1f,1.64f),size*r.Range(.63f,1.14f),size);
            var lay=Rot(r.Range(-.39f,.39f),.31f+r.Range(-.27f,.25f),r.Range(-.39f,.47f));
            Pilotage.Stones(p.Built,position-Y*.44f*b.Y,b,lay,i+321);
            if(i%16==3&&position.Y>6&&d>21&&patch>.36f&&side>0&&e>13){
                float h=r.Range(.53f,1.27f);
                scatter.Place(Botany.Salt[r.Pick(4)],position-Y*.37f,RY(.76f+r.Range(-.46f,.64f))*Basis.FromScale(Vector3.One*h),0xc7c8b7);
            }
        }
    }
}
