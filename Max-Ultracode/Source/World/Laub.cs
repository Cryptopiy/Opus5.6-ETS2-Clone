using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using static Kammweg.M;
using static System.MathF;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>Broadleaf trees grown by Resources/claude-flora/baum.py. The file holds nine
/// specimens of sixteen metres with three sets of foliage each: shoots of 0.9 m, branches of
/// 1.7 m and boughs of 3.2 m, all with leaves of their true size. The light that a crown lets
/// through is baked per vertex and evaluated against the sun of the day.</summary>
public static partial class Botany
{
    static readonly string[] Laub=["eiche","buche","birke","ahorn","linde"];
    // Shrubs are the same cards at six tenths. Their levels change sooner, but they have no
    // painted stand-in and stay until they are a few pixels tall.
    internal const float Haste=1.6f;
    static readonly Vector2 Verge=new(236,284);
    static readonly string[][] Wild=[
        ["sambucus","sambucusLight"],["blackthorn","blackthornBroad"],
        ["silverleaf","silverleafTall"],["dogrose","dogroseOpen"]];
    // The same plants one metre high for the places that stretch a unit bush to measure.
    static readonly (string key,string from)[] Tame=[("briar","blackthorn"),("hedge","sambucus")];
    static Model Reduced(Model source,float k)
    {
        var small=new Model();
        foreach(var (key,s) in source.Parts){
            if(key=="hips")continue;
            var t=small[key];
            for(int i=0;i<s.Count;i++)t.Vert(s.Points[i]*k,s.Normals[i],s.Tex[i],s.Tints[i],key=="shrubwood"?new(s.Data[i].X,s.Data[i].Y*k):s.Data[i]);
            t.Triangles.AddRange(s.Triangles);t.Extra.AddRange(s.Extra);
        }
        return small;
    }
    internal static string Brier(int kind,Vector3 position)
    {
        int seed=(int)(position.X*681.3f+position.Z*523.811f+position.Y*121.3f);
        return Wild[kind][Hash(seed)>.51f?1:0];
    }
    internal static void LiveScrub(Proximity visible,Instances models){
        foreach(var family in Wild)foreach(var key in family)visible.Grove(key,models,286,Haste);
        foreach(var (key,_) in Tame)visible.Grove(key,models,410,Haste);
    }
    static void RegisterFoliage(Materials mats)
    {
        // Warmth and brightness of a species, wax on the leaf, light passing through it.
        (Vector3 tone,float gloss,float glow)[] look=[
            (V(1.02f,1.00f,.98f),.20f,.86f),(V(.99f,1.02f,1.00f),.22f,1.02f),(V(1.00f,.98f,1.00f),.16f,1.12f),
            (V(1.02f,1.00f,.98f),.18f,1.06f),(V(1.00f,1.00f,1.00f),.16f,1.14f)];
        for(int i=0;i<Laub.Length;i++)for(int shrub=0;shrub<2;shrub++){
            var m=mats.Custom((shrub>0?"busch_":"laub_")+Laub[i],"laub");
            m.SetShaderParameter("crown",mats.Tex("fl2_"+Laub[i]+".res"));
            m.SetShaderParameter("relief",mats.Tex("fl2_"+Laub[i]+"_d.res"));
            // Sky in the wax of the leaves and light passed on from leaf to leaf. Measured against
            // the photographs: a crown has a third to a half of the brightness of the meadow.
            // farleaf, sylvan and the far thickets carry the same gain.
            m.SetShaderParameter("balance",look[i].tone*V(1.28f,1.28f,1.65f));
            m.SetShaderParameter("gloss",look[i].gloss);
            m.SetShaderParameter("glow",look[i].glow);
            if(shrub==0)continue;
            m.SetShaderParameter("haste",Haste);
            m.SetShaderParameter("horizon",Verge);
        }
    }
    /// <summary>A tree for the small scenes of the garage, which have no selection by distance.
    /// All levels stand there and the shader shows the right one.</summary>
    internal static void Exhibit(Scatter group,int type,Vector3 at,Basis pose,uint tint)
    {
        var t=new Transform3D(pose,at);
        group.Place(Sharp[type],t,Palette.C(tint));
        if(type>=4)for(int level=1;level<3;level++)group.Place(Sharp[type]+level,t,Palette.C(tint));
        group.Place(Soft[type],t,Palette.C(tint,.5f));
    }
    static readonly float[] LevelCode=[1,.66f,.33f];
    /// <summary>Models by key and level: "oak", "oak1", "oak2" and so on.</summary>
    static Dictionary<string,(Model model,bool shrub)> Nursery()
    {
        var result=new Dictionary<string,(Model,bool)>();
        using var file=new BinaryReader(new MemoryStream(Godot.FileAccess.GetFileAsBytes("res://Textures/fl2_baum.dat")));
        if(file.ReadInt32()!=0x42324c47)throw new InvalidDataException("fl2_baum.dat");
        int forms=file.ReadInt32();
        float F()=>(float)file.ReadHalf();
        float S()=>file.ReadSingle();
        Vector3 P()=>V(F(),F(),F());
        for(int k=0;k<forms;k++){
            string name=file.ReadString(),foliage=file.ReadString();
            int bark=file.ReadInt32();
            bool shrub=file.ReadInt32()!=0;
            var fruit=new Vector3[file.ReadInt32()];
            for(int i=0;i<fruit.Length;i++)fruit[i]=V(S(),S(),S());
            for(int level=0;level<3;level++){
                var model=new Model();
                var wood=model[shrub?"shrubwood":GrainKeys[bark]];
                int n=file.ReadInt32(),t=file.ReadInt32();
                for(int i=0;i<n;i++){
                    var p=V(S(),S(),S());var normal=V(S(),S(),S()).Normalized();Vector2 uv=new(S(),S());
                    float tone=S(),flex=S(),radius=S();
                    // The shade of the crown lies on the limbs as well.
                    wood.Vert(p,normal,uv,new Color(tone,tone,tone,LevelCode[level]),new(flex,radius));
                }
                for(int i=0;i<t;i++)wood.Tri(file.ReadUInt16(),file.ReadUInt16(),file.ReadUInt16());
                var leaves=model[(shrub?"busch_":"laub_")+foliage];
                n=file.ReadInt32();t=file.ReadInt32();
                for(int i=0;i<n;i++){
                    var p=P();var normal=P().Normalized();Vector2 uv=new(F(),F());
                    Color c=new(F(),F(),F(),LevelCode[level]);
                    float flex=F(),sky=F();
                    leaves.Vert(p,normal,uv,c,new(sky,flex));
                    // A vector and a constant for the transmission towards the sun.
                    for(int j=0;j<3;j++)leaves.Extra.Add((byte)Math.Clamp((int)Round((F()*.5f+.5f)*255),0,255));
                    leaves.Extra.Add((byte)Math.Clamp((int)Round(F()*255),0,255));
                }
                for(int i=0;i<t;i++)leaves.Tri(file.ReadUInt16(),file.ReadUInt16(),file.ReadUInt16());
                for(int i=0;i<fruit.Length&&level<2;i++)Berries(model,fruit[i],k*977+i,foliage=="ahorn",level);
                result[name+(level==0?"":level.ToString())]=(model,shrub);
            }
        }
        return result;
    }
    // A bunch hangs from a short stalk. The stalk's own motion is stored in every vertex, the
    // smaller berries retire first, see hips.gdshader.
    static void Berries(Model plant,Vector3 at,int seed,bool rowan,int level)
    {
        var g=plant["hips"];
        var rnd=new Dice(seed+71192);
        var outwards=Flat(at).Normalized();
        var tip=at+outwards*rnd.Range(.03f,.08f)+Y*rnd.Range(.01f,.04f);
        var low=tip-Y*rnd.Range(.05f,.09f);
        float phase=rnd.Next()*Tau;
        int init=g.Count;
        g.Rod(at,tip,.0036f,0x927341,4,false,.0026f);
        int count=rowan?9:3;
        for(int i=0;i<count;i++){
            bool extra=i>(rowan?2:0);
            if(extra&&level>0)break;
            var radial=RY(i*2.39f+phase).Z;
            float fraction=(i+.5f)/count,length=.052f*Sqrt(fraction);
            var centre=low+radial*length+Y*(.026f*fraction+rnd.Range(-.011f,.013f));
            var axis=(centre-tip).Normalized();
            g.Rod(tip,centre,.0016f,0x9a6a39,3,false,.0011f);
            var basis=new Basis(new Quaternion(-Y,axis));
            var scale=(rowan?V(.0105f,.0110f,.0103f):V(.0115f,.0195f,.0120f))*rnd.Range(.862f,1.128f);
            uint tint=Palette.Blend(rowan?0xdc4012u:0xbb210bu,0xff6821,rnd.Range(.039f,1));
            g.Ellipsoid(centre,scale,tint,level>0?6:extra?6:9,level>0?3:extra?4:6,basis);
            float spring=S(.184f,1.98f,at.Y)*.345f;
            for(int j=init;j<g.Count;j++){
                g.Tex[j]=new(at.X,at.Y);g.Data[j]=new(at.Z,spring);
                var c=g.Tints[j];c.A=extra?.57f:1;g.Tints[j]=c;
            }
            init=g.Count;
        }
    }
}
