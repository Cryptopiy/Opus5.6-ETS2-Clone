using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static System.MathF;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public static partial class Botany
{
    static readonly string[][] GroveKeys=[
        ["oak","oakManor","oakPasture"],["birch","birchSisters","birchAutumn"],
        ["maple","mapleHill","maplePark"]];
    static readonly string[] GrainKeys=["quercus","betula","acer"];
    static void RegisterDeciduous(Materials mats,Instances items){
        RegisterFoliage(mats);
        for(int i=0;i<4;i++){
            var bark=mats.Custom(i==3?"shrubwood":GrainKeys[i],"arbor",true);
            bark.SetShaderParameter("kind",Math.Min(i,2));
            if(i==3){
                bark.SetShaderParameter("haste",Haste);
                bark.SetShaderParameter("horizon",Verge);
            }
            bark.SetShaderParameter("heart",mats.Tex("quercus.png"));
            bark.SetShaderParameter("skin",mats.Tex("betula.png"));
            bark.SetShaderParameter("streak",mats.Tex("bark.jpg"));
            bark.SetShaderParameter("moss",mats.Tex("bryum.png"));
            bark.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
            bark.SetShaderParameter("micro",mats.Tex("bark_nr.png"));
        }
        var plants=Nursery();
        foreach(var (key,(model,shrub)) in plants)
            items.Add(key,model,shrub?411:241,0,Shadow.On,VehicleArt.Fine,shrub?.417f:.916f);
        foreach(var (key,from) in Tame)foreach(var level in new[]{"","1","2"})
            items.Add(key+level,Reduced(plants[from+level].model,.52f),410,0,Shadow.On,VehicleArt.Fine,.26f);
    }
}
