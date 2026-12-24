using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;

namespace Kammweg;

public sealed partial class Streaming
{
    void Flowers(Piece p)
    {
        if(p.First>=12600&&p.First<16000)return;
        Dice r=new(p.First*343+913724);
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<196;j++){
                float s=p.First+r.Range(.02f,199.996f);
                if(Route.Depth(Route.Bridges,s)>-.5f||Route.Depth(Route.Tunnels,s)>-8||BuildZone(s,4,side))continue;
                if(side>0&&GapForSlip(s))continue;
                float stand=Noise(s*.086f+side*496,side*27.8f);
                if(!r.Coin(stand+.01f))continue;
                float d=r.Range(.87f,4.27f);
                var b=Plot(p,s,d,side);
                if(b.Position.Y<.5f||b.Crop>.07f)continue;
                float heath=Fbm(.04f*s+side*76,d*.14f);
                int type=heath>.602f?1:heath<.304f?3:r.Coin(.12f)?2:0;
                for(int l=0;l<4;l++){
                    float spot=s+r.Range(-1.3f,1.3f),delta=d+r.Range(-.6f,.68f);
                    if(!p.Contains(spot)||delta<.61f)continue;
                    float size=r.Range(.36f,.81f)*(.66f+.76f*stand)*(.27f+.69f*S(.55f,1.74f,delta));
                    float spread=size*(type==0?.87f:1.04f)*r.Range(.72f,1.48f);
                    var soil=Plot(p,spot,delta,side);
                    Vector3 pos=soil.Position;
                    if(pos.Y<1.3f)continue;
                    int species=r.Coin(.22f)?0:type;
                    // The sward has flowers of its own, single tufts stand between them.
                    if(Sown(spot,delta)&&(species==0||r.Coin(.52f)))continue;
                    uint tint=Blend(0x9ca67c,0xeee9d5,Sat((1-b.Forest)*.27f+r.Range(.08f,.89f)));
                    var shape=Rot(r.Range(-.128f,.136f),r.Range(-PI,PI),r.Range(-.119f,.13f))*Basis.FromScale(V(spread,size,spread));
                    if(!GateRun((int)spot,side))p.Group.Place(Botany.Flowers[species],pos,shape,tint);
                }
            }
        }
    }
}
