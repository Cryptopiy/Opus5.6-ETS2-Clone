using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    static readonly string[] Heather={"ling","bell","crow"};
    static void Calluna(Materials mats,Instances items,Proximity detail)
    {
        ShaderMaterial shrub=mats.Custom("heather","leaves");
        shrub.SetShaderParameter("crown",mats.Tex("heath.png"));
        shrub.SetShaderParameter("balance",V(1.13f,1.044f,1.19f));
        shrub.SetShaderParameter("reach",new Vector4(0,0,66,119));
        shrub.SetShaderParameter("flexible",.59f);
        shrub.SetShaderParameter("below",.52f);
        shrub.SetShaderParameter("cut",.187f);
        for(int variant=0;variant<3;variant++){
            string key=Heather[variant];
            for(int lod=0;lod<3;lod++){
                var m=new Model();var bloom=m["heather"];
                var r=new Dice(14061+variant*149);
                int stalks=variant==0?32:variant==1?29:23;
                for(int i=0;i<stalks;i++){
                    float a=Tau*((i*.38196f)%1)+r.Range(-.26f,.26f);
                    float radius=Pow(r.Next(),.75f);
                    float c=r.Next();
                    int choice=variant switch{
                        0=>c<.31f?3:c<.81f?0:c<.88f?1:2,
                        1=>c<.39f?1:c<.66f?0:c<.76f?2:3,
                        _=>c<.67f?3:c<.86f?0:2};
                    float size=r.Range(.239f,.446f);
                    var dir=Heading(a);
                    var foot=dir*(radius*.236f)-Y*.051f;
                    var aim=Y*size*Lerp(1.04f,.52f,radius*radius)+dir*size*radius*.79f;
                    var axis=aim.Normalized();
                    var across=dir.Cross(Y).Rotated(axis,r.Range(-1.11f,1.11f));
                    float half=size*r.Range(.14f,.237f);
                    float warp=r.Range(-.67f,.83f);
                    float tone=r.Range(.71f,1.16f);
                    uint hue=choice switch{0=>0xf2eaeb,1=>0xe3d6fd,2=>0xf0f0d7,_=>0xc2d7ba};
                    if(lod==2&&i%3==2)continue;
                    if(lod==2)half*=1.24f;
                    int spans=lod==0?4:lod==1?2:1;
                    for(int j=0;j<=spans;j++){
                        float v=j/(float)spans;
                        var turn=across.Rotated(axis,warp*v);
                        var centre=foot+aim*v+(dir*.48f-Y*.34f)*size*v*(1-v);
                        for(int t=-1;t<=1;t+=2){
                            var n=(Y*(.84f+.47f*v)+dir*(.59f+.15f*radius)+turn*(.219f*t)).Normalized();
                            var uv=new Vector2((choice+.495f+t*.239f)*.25f,.916f-.849f*v);
                            var tint=Tint(hue,tone*(.37f+.654f*S(.09f,.76f,v)));
                            int k=bloom.Vert(centre+turn*t*half,n,uv,tint,new(.52f+.48f*v,v*v*.52f));
                            if(j>0&&t==1)bloom.SmartGrid(k-3,k-2,k,k-1);
                        }
                    }
                }
                items.Add(lod>0?key+lod:key,m,128,0,GeometryInstance3D.ShadowCastingSetting.On,VehicleArt.Fine);
            }
            detail.Sprigs(key,items,true);
        }
    }
    static void RiseOnRock(Scatter group,Vector3 position,Vector3 normal,float size,float dominant,ref Dice r)
    {
        var root=new Basis(new Quaternion(Y,normal.Lerp(Y,.354f).Normalized()));
        var b=root*RY(r.Next()*Tau)*Basis.FromScale(V(size,size*r.Range(.622f,1.019f),size*r.Range(.736f,1.46f)));
        int variety=dominant>.52f?(r.Coin(.73f)?1:0):dominant>.344f?(r.Coin(.56f)?0:2):2;
        group.Place(Heather[variety],position-Y*.034f,b,Blend(0xe4ddca,0xfffcf6,r.Next()));
    }
    void Ling(Piece p)
    {
        var r=new Dice(71564+p.First);
        for(int i=0;i<2103;i++){
            int side=i<1860?-1:1;
            float s=p.First+r.Range(.02f,199.98f);
            float d=side>0?r.Range(.873f,6.6f):r.Range(.756f,11.86f);
            if(Route.Depth(Route.Bridges,s)>0||Route.Depth(Route.Tunnels,s)>-11||BuildZone(s,d,side))continue;
            var g=Plot(p,s,d,side);
            if(g.Position.Y<.238f)continue;
            float edge=S(.83f,1.7f,d);
            float n=Noise(s*.173f+d*.071f,d*.413f);
            float accent=Noise(s*.039f+19f,d*.266f);
            float chance=S(.43f,.74f,n+.166f*accent)*edge;
            if(!r.Coin(chance*.716f))continue;
            float size=r.Range(.524f,1.417f)*(.453f+.783f*chance);
            var tilt=RootPlane(p,s,d,side,g.Position);
            RiseOnRock(p.Group,g.Position,tilt.Y,size,accent,ref r);
        }
    }
}
