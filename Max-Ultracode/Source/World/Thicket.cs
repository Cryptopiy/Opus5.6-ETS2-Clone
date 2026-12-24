using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public static partial class Botany
{
    internal static readonly string[] Brake={"sambucus","blackthorn","silverleaf","dogrose"};
}

public sealed partial class Streaming
{
    static float Copse(float s,float d,int side)
    {
        float grove=Fbm(s*.031f,d*.071f+side*319f);
        float lane=Noise(s*.0101f,side*332.14f+11f);
        float band=3.128f+6.6f*lane;
        float narrow=S(6.11f,1.35f,Abs(d-band));
        return S(.527f,.687f,grove+.22f*narrow-.053f)*S(3.21f,5.61f,d);
    }
    void ShoulderPlants(Piece p)
    {
        if(p.First<16000||p.First>=23600)return;
        var r=new Dice(668409+p.First*693);
        for(int side=-1;side<=1;side+=2){
            for(int i=0;i<1195;i++){
                float s=p.First+r.Range(.04f,199.956f);
                if(BuildZone(s,4,side)||GapForSlip(s)&&side>0)continue;
                float d=1.03f+Pow(r.Next(),1.72f)*12.4f;
                float territory=Noise(s*.0193f+side*88,d*.13f+17);
                float fleck=Fbm(.044f*s,d*.132f+side*67);
                float bramble=Copse(s,d,side);
                float density=S(.278f,.672f,fleck+.17f*territory);
                if(!r.Coin(density*(1-.86f*bramble)))continue;
                float pick=Noise(.052f*s,side*48+d*.28f);
                int type=pick<.27f?2:pick<.44f?0:pick<.753f?1:3;
                float hand=Noise(.067f*s+29,d*.136f);
                int bud=hand<.24f?7:hand<.45f?4:hand<.74f?5:6;
                float root=r.Range(.594f,.964f)*Lerp(.6f,1.11f,density);
                int patches=3+r.Pick(4);
                for(int l=0;l<patches;l++){
                    float spot=s+r.Range(-1.69f,1.63f);
                    float away=d+r.Range(-1.05f,1.19f);
                    if(!p.Contains(spot)||away<.917f)continue;
                    float mown=S(.71f,3.54f,away);
                    float size=root*(.183f+.931f*mown)*r.Range(.74f,1.19f);
                    float width=size*r.Range(.74f,1.359f);
                    int species=r.Coin(.37f*territory)?bud:r.Coin(.21f)?r.Pick(4):type;
                    if(species>=4)size*=.87f;
                    var point=Plot(p,spot,away,side);
                    if(point.Position.Y<1.6f)continue;
                    uint hue=Blend(0xa6a165,0xf6ebc6,r.Range(.136f,.978f));
                    if(species>=4)hue=Blend(hue,0xfffaf7,.56f);
                    var shape=Rot(r.Range(-.174f,.132f),r.Next()*Tau,r.Range(-.168f,.124f))*Basis.FromScale(V(width,size,width));
                    p.Group.Place(Botany.Tufts[species],point.Position,shape,hue);
                }
            }
            // Shrubs clump in the ditch and beside fences. A dry, continuous
            // strip remains visible behind the crash barrier itself.
            for(int i=0;i<1332;i++){
                float s=p.First+r.Range(.04f,199.956f);
                float d=r.Range(3.11f,30.284f);
                if(BuildZone(s,d,side)||GapForSlip(s)&&side>0)continue;
                float grove=Copse(s,d,side);
                if(!r.Coin(grove*.82f))continue;
                int type=Noise(s*.01713f+140,d*.067f+side*47) switch{<.26f=>2,<.512f=>1,<.727f=>0,_=>3};
                float size=(.32f+.68f*grove)*r.Range(.74f,1.416f);
                if(type==2)size*=1.33f;
                size*=Lerp(.61f,1.13f,S(3.6f,11.1f,d));
                float reach=size*r.Range(.83f,1.526f);
                var shape=Rot(r.Range(-.23f,.16f),r.Next()*Tau,r.Range(-.227f,.178f))*Basis.FromScale(V(reach,size,reach));
                var point=Plot(p,s,d,side);
                if(point.Position.Y<.701f||point.Crop>.45f||d+route.Sample(s).Half>Arable.Lane(s,side)-10.53f)continue;
                p.Group.Place(Botany.Brier(type,point.Position),point.Position-Y*.22f*size,shape,Blend(0xbdc09e,0xfffce6,r.Next()));
            }
        }
    }
}
