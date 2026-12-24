using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;

namespace Kammweg;
public sealed partial class Streaming
{
    static readonly string[] clumps=["Scholle0","Scholle1","Scholle2","Scholle3","Scholle4"];
    static void Clods(Materials mats,Instances items,Proximity detail)
    {
        ShaderMaterial mat=mats.Custom("humus","humus");
        mat.SetShaderParameter(Word.Of("clay"),mats.Tex("schollen.png"));
        mat.SetShaderParameter(Word.Of("gravel_nr"),mats.Tex("gravel_nr.png"));
        for(int i=0;i<clumps.Length;i++){
            string key=clumps[i];
            Model patch=new();
            var skin=patch["humus"];
            Dice r=new(1041+6823*i);
            int count=i==4?24:56;
            for(int j=0;j<count;j++){
                float along=r.Range(-.772f,.76f);
                float slide=r.Range(-.232f,.232f);
                float phase=slide/.469f;
                float z=Cos(phase*PI);
                float height=.035f+.118f*z*z;
                float width=r.Range(.037f,.117f);
                float x=(r.Pick(3)-1)*.469f+slide;
                if(i==4){x=r.Range(-.723f,.742f);width*=.684f;height=-.008f;}
                var size=V(width,r.Range(.366f,.952f)*width,r.Range(.611f,1.43f)*width);
                var a=RY(r.Next()*PI);
                var o=V(x,height-.27f*width,along);
                var top=o+Y*size.Y*r.Range(.78f,1.1f)+a.Z*width*r.Range(-.34f,.34f);
                int n=5+r.Pick(3);
                uint tint=Blend(0x9e8d81,0xfffcf4,r.Next());
                int start=skin.Count;
                for(int l=0;l<n;l++){
                    float t=(l+r.Range(-.253f,.253f))*Tau/n;
                    var circle=a*V(Cos(t),0,Sin(t));
                    var axis=circle*size;
                    var p=o+axis*r.Range(.776f,1.332f);
                    var crown=o+axis*r.Range(.472f,1.009f)+Y*size.Y*r.Range(.37f,.968f);
                    var outward=(circle+Y*.412f).Normalized();
                    skin.Vert(p-Y*size.Y*r.Range(.832f,1.539f),outward,Vector2.Zero,Tint(tint,.696f));
                    skin.Vert(crown,(outward+Y*.772f).Normalized(),Vector2.One,Tint(tint,r.Range(.741f,1.164f)));
                }
                skin.Vert(top,Y,new(.5f,1),tint);
                for(int l=0;l<n;l++){
                    int k=start+l*2,end=start+((l+1)%n)*2;
                    skin.SmartGrid(k,k+1,end+1,end);
                    skin.Tri(start+n*2,end+1,k+1);
                }
            }
            // The dark soil contains green roots and broken stubble at random angles.
            var debris=patch["strawblade"];
            for(int j=0;j<147;j++){
                float x=r.Range(-.681f,.687f),d=r.Range(-.768f,.75f);
                float above=i==4?.012f:.066f+.058f*Cos(x*Tau/.469f);
                var start=V(x,above-.018f,d);
                var b=RY(r.Next()*Tau);
                var bend=start+b.X*r.Range(.021f,.112f)+Y*r.Range(.007f,.092f);
                var end=bend+b.X*r.Range(.013f,.115f)-Y*r.Range(.019f,.084f);
                var strip=b.Z*r.Range(.0021f,.0051f);
                uint straw=r.Coin(.11f)?0x76783f:Blend(0x90623d,0xc3a372,r.Next());
                debris.Quad(start-strip,start+strip,bend+strip,bend-strip,straw,Y);
                debris.FlatTri(bend-strip,bend+strip,end,straw,Y);
            }
            items.Add(key,patch,113,0,GeometryInstance3D.ShadowCastingSetting.Off,VehicleArt.Fine,.48f);
            detail.Filter(key,items[key],88);
        }
    }

    void ScatterLoam(Piece p,int side,int a,int b)
    {
        var dice=new Dice(p.First*2137+side*781);
        for(float s=a+.624f;s<b;s+=1.46f){
            float x=s-26000;
            float reference=Headland(x);
            float slope=(Headland(x+.47f)-Headland(x-.47f))/.94f;
            var q=route.Sample(s);
            for(int v=0;v<19;v++){
                float station=Math.Clamp(s+dice.Range(-.704f,.714f),a,b);
                float fromRoad=dice.Range(2.15f,6.835f);
                float swath=Noise(station*.267f,fromRoad*.587f);
                if(dice.Coin(.141f+S(.286f,.099f,swath)*.67f))continue;
                int crop=Linden.Field(station,side*(fromRoad+q.Half));
                if(crop is 1 or 12 or 9||crop==7&&Linden.Edge(station,side*(fromRoad+q.Half))>1.92f)continue;
                float height=dice.Range(.247f,.79f)*(.373f+.856f*swath);
                float width=height*dice.Range(1.11f,2.4f);
                var pos=Plot(p,station,fromRoad,side).Position;
                int plant=dice.Pick(8);
                var name=v%8==0?Botany.Flowers[1]:Botany.Tufts[plant];
                p.Group.Place(name,pos-Y*.022f,RY(dice.Next()*Tau)*Basis.FromScale(V(width,height,width)),
                     Blend(0x9ca66c,0xffefd2,dice.Next()));
            }
            for(int j=-3;j<105;j+=3){
                float across=reference+(j+1.5f)*.469f;
                if(across<q.Half+3.1f||Linden.Field(s,side*across)!=7||Linden.Edge(s,side*across)<1.9f)continue;
                float beyond=across-q.Half;
                var point=Plot(p,s,beyond,side).Position;
                var line=Plot(p,s+.48f,beyond+slope*.48f,side).Position-Plot(p,s-.48f,beyond-slope*.48f,side).Position;
                var lateral=Plot(p,s,beyond+.41f,side).Position-Plot(p,s,beyond-.41f,side).Position;
                var up=(lateral*side).Cross(line).Normalized();
                var axis=Frame(line.Normalized(),up);
                float contrast=Noise(s*.52f,across*.47f);
                float scale=.87f+.113f*contrast+dice.Range(-.062f,.069f);
                if(dice.Coin(.15f))continue;
                int index=j<0?4:dice.Pick(4);
                if(dice.Coin(.5f))axis*=RY(PI);
                var basis=axis*Basis.FromScale(V(1,scale,1));
                p.Group.Place(clumps[index],point,basis,Blend(0xbfada6,0xfffcf3,dice.Range(.14f,.938f)));
            }
        }
    }
}
