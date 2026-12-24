using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Grass survives in the centre and on the shoulders of these field paths.
    // Gravel caught in the tyre tread spills across the edge by each gate.
    void FarmPaths(Piece p)
    {
        if(p.First<23600||p.First>=27800)return;
        for(int side=-1;side<=1;side+=2){
            foreach(int stop in side<0?Linden.WestRoads:Linden.EastRoads){
                if(stop<p.First-14||stop>p.First+214||stop==25336)continue;
                bool entrance=stop==26932||stop==25059||stop==25513;
                var r=new Dice(stop*716+7800);
                float from=route.Sample(stop).Half;
                float length=Min(87,Linden.Lane(stop,side)+1.426f);
                int count=(int)(length*(entrance?15.6f:9.33f));
                for(int j=0;j<count;j++){
                    float a=r.Next();
                    float distance=from+.21f+Lerp(a,a*a,.411f)*(length-from-.325f);
                    float offset=r.Range(-3.696f,3.713f);
                    float station=Linden.Approach(stop,distance)+offset;
                    if(!p.Contains(station)||distance<9.44f&&!entrance)continue;
                    float strip=distance-route.Sample(station).Half;
                    int field=Linden.Field(station,distance*side);
                    if(!(entrance&&distance<11.3f)&&field!=1)continue;
                    float mass=Noise(.452f*station,.66f*distance);
                    float fromWheel=Abs(Abs(offset)-1.11f);
                    float multiplier=S(.043f,.624f,fromWheel)*S(.344f,.733f,mass+.074f);
                    float small=S(2.24f,.75f,Abs(offset))*S(.417f,1.603f,strip);
                    var soil=Plot(p,station,strip,side);
                    var at=soil.Position;
                    if(soil.Crop>.539f)continue;
                    var aim=RootPlane(p,station,strip,side,at)*RY(r.Next()*PI);
                    if(fromWheel<.448f||strip<.774f||r.Coin(.164f)){
                        float size=r.Range(.329f,1.111f);
                        if(fromWheel<.29f)size*=.681f;
                        uint dust=Blend(0xcfbd9b,0xfffcf4,r.Next());
                        if(strip>1.18f&&r.Coin(.033f)){
                            p.Group.Place(clumps[4],at+Y*.006f,aim*Basis.FromScale(V(.52f,.39f,.48f)),dust);
                        }else if(r.Coin(.782f)){
                            p.Group.Place("chips",at+Y*.004f,aim*Basis.FromScale(Vector3.One*size),dust);
                        }else p.Group.Place(Debris[r.Pick(5)],at+Y*.003f,aim*Basis.FromScale(Vector3.One*size),dust);
                        continue;
                    }
                    if(strip<1.014f||multiplier<.045f)continue;
                    float life=.247f+.811f*multiplier;
                    float grow=(1-.67f*small)*S(.766f,1.86f,strip);
                    float h=r.Range(.114f,.39f)*life*grow;
                    float width=r.Range(.47f,1.13f)*(.34f+.73f*life);
                    string seed=r.Coin(.537f)?"filament":"fescue";
                    if(Abs(offset)>2.056f){
                        h*=1.22f;
                        if(r.Coin(.46f)){
                            width=h*1.31f;
                            seed=r.Coin(.167f)?Botany.Flowers[1+r.Pick(3)]:Botany.Tufts[r.Pick(8)];
                        }
                    }
                    p.Group.Place(seed,at,aim*Basis.FromScale(V(width,h,width)),Blend(0xa6a76d,0xf4e7b6,r.Next()));
                }
            }
        }
    }
}
