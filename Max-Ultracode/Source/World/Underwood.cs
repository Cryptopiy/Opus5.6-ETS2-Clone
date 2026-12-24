using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static System.MathF;
using Env=Godot.Environment;
namespace Kammweg;

// The ambient term under a hedge or on the shaded side of a crown remains present
// even on a grey day. Each worker builds one small batch of blurred footprints.
// Only the depth-independent canopy viewport can see this layer.
public sealed partial class Streaming
{
    static Model ShadeFootprints(Scatter scatter)
    {
        Model model=new();
        foreach(var (key,a) in scatter.Groups){
            int tree=Array.IndexOf(Botany.Soft,key);
            float width,weight;
            if(tree>=0){
                width=tree switch{ 2=>8.74f,3=>6.93f,4=>8.9f,5=>6.1f,6=>7.8f,_=>7.42f };
                weight=tree is 2 or 3 or 5?.83f:1;
            }else if(key.StartsWith("espalier",StringComparison.Ordinal)){width=3.41f;weight=.908f;}
            else if(key.StartsWith("fieldbrush",StringComparison.Ordinal)){width=1.94f;weight=1;}
            else if(key.StartsWith("allee",StringComparison.Ordinal)){width=7.21f;weight=.833f;}
            else if(key=="roll"){width=1.584f;weight=1;}
            else continue;
            uint colour=Blend(0,White,weight);
            var sheet=model["bower"];
            for(int i=0;i<a.Count;i+=16){
                var pos=V(a[i+3],a[i+7],a[i+11]);
                float size=Sqrt(a[i]*a[i]+a[i+4]*a[i+4]+a[i+8]*a[i+8]);
                var extent=width*size;
                if(tree>=0)extent=Lerp(extent,width*Abs(a[i+5]),.22f);
                sheet.Rect(pos,X*(2*extent),Z*(2*extent),colour,Y);
            }
        }
        return model;
    }
}

public sealed partial class Penumbra
{
    public const uint CoverLayer=32768;
    const float Diameter=1152f;
    int former=-1;
    float at;
    ShaderMaterial[] understory;

    void Prepare(Materials mats)
    {
        mats.Custom("bower","bower");
        understory=[soil,mats.ShaderMat("mould"),mats.ShaderMat("kernel"),mats.ShaderMat("awn"),
             mats.ShaderMat("greenMaize"),mats.ShaderMat("silk"),mats.ShaderMat("windrow"),
             mats.ShaderMat("haulm"),mats.ShaderMat("freshcut"),mats.ShaderMat("pasture")];
    }

    void FloorLight(float s,int level)
    {
        int quality=level;
        if(!changed&&former==quality&&Abs(Route.Diff(s,at))<208)return;
        var origin=route.Sample(Round(s/200)*200).O;
        var centre=V(Round(origin.X*.25f)*4,1500,Round(origin.Z*.25f)*4);
        var extent=V(centre.X,centre.Z,1/Diameter);
        dark.Take(roots,quality,CoverLayer,room,Frame(-Y,-Z),centre,Diameter,.27f,3150,sheet=>{
            foreach(var mat in understory){
                mat.SetShaderParameter(Word.Of("roots"),sheet);
                mat.SetShaderParameter(Word.Of("underwood"),extent);
            }
        });
        at=s;former=quality;
    }
}
