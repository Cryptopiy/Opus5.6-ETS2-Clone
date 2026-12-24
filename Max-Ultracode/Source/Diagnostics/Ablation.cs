using Godot;
using System;
using System.Collections.Generic;
namespace Kammweg;

/// <summary>Local QA only. Takes whole families of objects out of every camera, or only out of
/// the shadow passes, so the benchmark can price them. Several name prefixes are joined with +,
/// a parent's name covers all of its children.</summary>
public static class Ablation
{
    static readonly List<(GeometryInstance3D node,uint layers,GeometryInstance3D.ShadowCastingSetting cast)> removed=[];
    public static void Apply(Node root,string hide,string flat)
    {
        foreach(var (node,layers,cast) in removed)if(GodotObject.IsInstanceValid(node)){node.Layers=layers;node.CastShadow=cast;}
        removed.Clear();
        var solid=hide.Split('+',StringSplitOptions.RemoveEmptyEntries);
        var shade=flat.Split('+',StringSplitOptions.RemoveEmptyEntries);
        if(solid.Length+shade.Length==0)return;
        static bool Match(string name,string[] keys)
        {
            foreach(var key in keys)if(name.StartsWith(key,StringComparison.Ordinal))return true;
            return false;
        }
        void Walk(Node node,bool gone,bool dim)
        {
            string name=node.Name;
            gone|=Match(name,solid);dim|=Match(name,shade);
            if((gone||dim)&&node is GeometryInstance3D geo){
                removed.Add((geo,geo.Layers,geo.CastShadow));
                if(gone)geo.Layers=0;
                else if(geo.CastShadow==GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)geo.Layers=0;
                else geo.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            }
            foreach(var child in node.GetChildren(true))Walk(child,gone,dim);
        }
        Walk(root,false,false);
        GD.Print($"Ablation {hide} | {flat} | {removed.Count} nodes");
    }
    // Stages of the renderer that one take does without: ssil+ssao+ssr+glow+vfog+taa+shade+aerial+shutter
    // or the name of an auxiliary view, for example MirrorL+WaterFilm.
    static readonly List<SubViewport> idle=[];
    static bool dull;
    // Programs whose only discard belongs to the mirrored cameras, without it.
    static readonly Dictionary<Shader,Shader> plain=[];
    static readonly List<(ShaderMaterial m,Shader s)> stripped=[];
    // The full triangle lists everywhere.
    static readonly Dictionary<Viewport,float> limits=[];
    static void Whole(Node root,Viewport window,bool full)
    {
        void Set(Viewport v){if(!limits.ContainsKey(v))limits[v]=v.MeshLodThreshold;v.MeshLodThreshold=full?0:limits[v];}
        Set(window);
        foreach(var n in root.GetChildren())if(n is SubViewport v)Set(v);
    }
    static void Discards(Node root,bool off)
    {
        foreach(var (m,s) in stripped)m.Shader=s;
        stripped.Clear();
        if(!off)return;
        var seen=new HashSet<ShaderMaterial>();
        void Walk(Node node)
        {
            Mesh mesh=node is MeshInstance3D a?a.Mesh:node is MultiMeshInstance3D b?b.Multimesh?.Mesh:null;
            if(mesh!=null)for(int i=0;i<mesh.GetSurfaceCount();i++)
                if(mesh.SurfaceGetMaterial(i) is ShaderMaterial{Shader:{} s} m&&seen.Add(m)&&s.Code.Contains("discard;")&&!s.Code.Contains("ALPHA")){
                    if(!plain.TryGetValue(s,out var bare))plain[s]=bare=new Shader{Code=System.Text.RegularExpressions.Regex.Replace(s.Code,@"\bdiscard;","{}")};
                    stripped.Add((m,s));m.Shader=bare;
                }
            foreach(var c in node.GetChildren())Walk(c);
        }
        Walk(root);
        GD.Print($"Discards removed from {plain.Count} programs, {stripped.Count} materials");
    }
    static Atmosphere sky;
    public static void Without(Node root,string list,Atmosphere air,Camera3D lens)
    {
        var set=new HashSet<string>(list.Split('+',StringSplitOptions.RemoveEmptyEntries));
        sky=air;idle.Clear();dull=set.Contains("shade");
        SideSun.Bare=set.Contains("sideshade");Atmosphere.Far=set.Contains("farshade");
        air.Detail(air.Quality);
        var w=air.World;var view=lens.GetViewport();
        if(set.Contains("ssil"))w.SsilEnabled=false;
        if(set.Contains("ssao"))w.SsaoEnabled=false;
        if(set.Contains("ssr"))w.SsrEnabled=false;
        if(set.Contains("vfog"))w.VolumetricFogEnabled=false;
        w.GlowEnabled=!set.Contains("glow");
        view.UseTaa=!set.Contains("taa");
        Discards(root,set.Contains("discard"));
        Whole(root,view,set.Contains("lods"));
        view.DebugDraw=set.Contains("light")?Viewport.DebugDrawEnum.Unshaded:Viewport.DebugDrawEnum.Disabled;
        if(lens.Compositor!=null)foreach(var effect in lens.Compositor.CompositorEffects)
            effect.Enabled=!set.Contains(effect is Shutter?"shutter":"aerial");
        foreach(var n in root.GetChildren())if(n is SubViewport v&&(set.Contains(v.Name)||set.Contains("views")))idle.Add(v);
        GD.Print($"Without {list} | {idle.Count} views");
    }
    public static void Rest()
    {
        foreach(var v in idle)v.RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled;
        if(dull&&sky.Sun.ShadowEnabled)sky.Sun.ShadowEnabled=false;
    }
}
