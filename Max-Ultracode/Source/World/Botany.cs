using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static System.MathF;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>Designed in metres around a 16 m specimen. Individual whorls, twigs,
/// limb collars and tapered branch forks for trees that can be approached.</summary>
public static partial class Botany
{
    internal static readonly string[] Sharp={"fichte","tanne","kiefer","larch","oak","birch","maple"};
    internal static readonly string[] Soft={"fichteD","tanneD","kieferD","larchD","oakD","birchD","mapleD"};
    internal static readonly string[] Grass={"verge","wheat","yarrow","gold","fern","thistle","briar","hedge"};
    public static void Register(Materials mats,Instances items)
    {
        void Mat(string key,string texture,Vector3 c,Vector4 range,float cut,float wind,float back)
        {
            var m=mats.Custom(key,"leaves");
            m.SetShaderParameter("crown",mats.Tex(texture+".png"));
            m.SetShaderParameter("balance",c);
            m.SetShaderParameter("reach",range);
            m.SetShaderParameter("flexible",wind);
            m.SetShaderParameter("cut",cut);
            m.SetShaderParameter("below",back);
        }
        mats.Custom("hips","hips");
        Mat("tall","avenue",V(.94f,1.01f,.78f),new(96,150,1246,1620),.439f,1.28f,.61f);
        Mat("regrowth","sloe",V(1.34f,1.32f,1.60f),new(163,239,628,808),.40f,.7f,.65f);
        mats.ShaderMat("regrowth").SetShaderParameter("crown",mats.Tex("fl2_busch.res"));
        mats.Custom("fieldwire","fieldwire");
        RegisterPoplars(items);
        RegisterHedges(items);
        var apple=mats.Custom("appleleaf","laub");
        apple.SetShaderParameter("crown",mats.Tex("fl2_malus.res"));
        apple.SetShaderParameter("relief",mats.Tex("fl2_malus_d.res"));
        apple.SetShaderParameter("balance",V(.44f,.45f,.40f));
        apple.SetShaderParameter("gloss",.11f);
        apple.SetShaderParameter("tiers",true);
        apple.SetShaderParameter("horizon",new Vector2(85,134));
        Mat("fruitfield","espalier",V(1.13f,1.26f,1.094f),new(76,119,823,1192),.419f,.91f,.64f);
        RegisterOrchard(mats,items);
        var bark=mats.Custom("silver","silver",true);
        bark.SetShaderParameter("fibres",mats.Tex("bark.jpg"));
        bark.SetShaderParameter("normals",mats.Tex("bark_nr.png"));
        bark.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        // Branches of the conifers as painted, with the slope of every twig and the shade between
        // them taken out into a second map.
        foreach(var (key,sheet,tone,gloss,glow) in new[]{
            ("picea","picea",V(.88f,.79f,.73f),.16f,.42f),("pinetail","needles",V(.88f,.79f,.73f),.16f,.42f),
            ("larix","larix",V(.70f,.72f,.70f),.12f,.90f),("fascicle","tips",V(.89f,.80f,.73f),.18f,.44f),
            ("pinus","tips",V(1.12f,1.03f,.86f),.18f,.44f)}){
            var m=mats.Custom(key,"laub");
            m.SetShaderParameter("crown",mats.Tex("fl2_"+sheet+".res"));
            m.SetShaderParameter("relief",mats.Tex("fl2_"+sheet+"_d.res"));
            m.SetShaderParameter("balance",tone);
            m.SetShaderParameter("gloss",gloss);
            m.SetShaderParameter("glow",glow);
            m.SetShaderParameter("tiers",true);
            m.SetShaderParameter("horizon",key=="pinus"?new Vector2(2220,2450):new Vector2(94,140));
        }
        // The cliff pines have no painted stand-in, they are drawn as they are.
        RegisterExposed(items);
        RegisterConifers(mats,items);
        RegisterDeciduous(mats,items);
        RegisterKraut(mats,items);
        RegisterBunches(mats,items);
        var canopy=mats.Custom("canopy","farleaf");
        canopy.SetShaderParameter("cover",mats.Tex("fl2_arboretum.res"));
        canopy.SetShaderParameter("needles",mats.Tex("fl2_arboretum_d.res"));
        for(int i=0;i<Sharp.Length;i++){
            items.Add(Soft[i],Distant(i),2120,0,Shadow.Off,1,.5f);
        }
    }
    static void Card(Surface s,Vector3 root,Vector3 along,Vector3 width,Vector3 normal,uint tint,
        float u0,float v0,float u1,float v1,float anchor=.5f,float light=.78f,float flex=1,float baseFlex=0)
    {
        var a=root-anchor*width;
        var b=a+width;
        var lo=normal.Lerp(Y,.15f).Normalized();
        var hi=normal.Lerp(Y,.43f).Normalized();
        int n=s.Vert(a,lo,new(u0,v1),tint,new(light*.49f,baseFlex));
        s.Vert(b,lo,new(u1,v1),tint,new(light*.49f,baseFlex));
        s.Vert(b+along,hi,new(u1,v0),tint,new(light,flex));
        s.Vert(a+along,hi,new(u0,v0),tint,new(light,flex));
        s.Grid(n,n+1,n+2,n+3);
    }
    // Each of the 54 tiles is rendered in a common 20.48 metre orthographic
    // square. Share one 3-plane envelope per species to keep the per-sector
    // batches compact. Instance alpha selects the same tree as the live twigs.
    internal static readonly int[] FamilyOffset=[0,3,5,7,9,12,15];
    static readonly float[][] Envelopes=[
        [4.85f,4.85f,4.49f,4.30f,3.62f,2.34f,1.38f],
        [3.89f,4.53f,4.53f,4.35f,3.43f,2.61f,1.42f],
        [1.47f,3.30f,4.58f,8.19f,8.19f,7.59f,3.94f],
        [3.80f,4.81f,4.81f,4.62f,3.07f,2.61f,1.10f],
        [4.67f,7.00f,8.14f,8.14f,7.69f,6.41f,4.07f],
        [2.52f,4.12f,4.76f,4.76f,4.76f,4.12f,2.25f],
        [6.22f,6.36f,6.95f,6.95f,6.86f,5.77f,2.93f]
    ];
    internal static Vector2 CrownUv(int cell,float x,float y)
        =>new((cell%Cells+.5f+x/Width)/Cells,(cell/Cells+.5f+(Centre-y)/Width)/Rows);
    static Model Distant(int species)
    {
        Model m=new();
        var surface=m["canopy"];
        ReadOnlySpan<float> bands=[-1.6f,1.8f,4.7f,8.5f,12,15.39f,18.3f];
        var half=Envelopes[species];
        for(int i=0;i<3;i++){
            int cell=3*FamilyOffset[species]+i;
            var rot=RY(i*PI/3);
            for(int j=0;j<bands.Length;j++){
                float h=bands[j],w=half[j];
                var data=new Vector2(Sat(h/16.6f),species);
                int k=surface.Vert(Y*h-rot.X*w,rot.Z,CrownUv(cell,-w,h),White,data);
                surface.Vert(Y*h+rot.X*w,rot.Z,CrownUv(cell,w,h),White,data);
                if(j>0)surface.Grid(k-2,k-1,k+1,k);
            }
        }
        return m;
    }
    static void Spray(Surface sheet,Vector3 root,Vector3 delta,Vector3 tangent,Vector3 outward,
          int cell,uint rgb,float brightness,float flex)
    {
        float u=cell%2*.5f,v=cell/2*.5f;
        Vector3 end=root+delta;
        for(int j=0;j<3;j++){
            float side=j-1;
            var flange=tangent*side;
            var droop=-Y*(Abs(side)*tangent.Length()*.34f);
            var n=(outward*.7f+Y*.63f+flange.Normalized()*.38f).Normalized();
            float x=u+.25f+.243f*side;
            int k=sheet.Vert(root+flange+droop,n,new(x,v+.49f),rgb,new(brightness*.53f,flex*.62f));
            sheet.Vert(end+flange+droop,n,new(x,v+.01f),rgb,new(brightness,flex));
            if(j>0)sheet.Grid(k-2,k,k+1,k-1);
        }
    }
}
