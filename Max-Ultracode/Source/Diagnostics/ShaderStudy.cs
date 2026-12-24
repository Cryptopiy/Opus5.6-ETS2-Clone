using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace Kammweg;

public sealed partial class Materials
{
    internal string[] Programs(){string[] names=[..shaders.Keys];Array.Sort(names,StringComparer.Ordinal);return names;}
    internal int Count{get{lock(library)return library.Count;}}
    /// <summary>Video memory of the pictures by size.</summary>
    internal void Album(int limit)
    {
        var rows=new List<(string name,double mb,string text)>();
        foreach(var (name,t) in textures){
            using var img=t.GetImage();
            if(img==null)continue;
            rows.Add((name,img.GetData().Length/1048576d,$"{t.GetWidth()}x{t.GetHeight()} {img.GetFormat()}{(img.HasMipmaps()?"":" without mips")}"));
        }
        GD.Print($"Album {rows.Count} pictures, {rows.Sum(x=>x.mb):0} MB");
        foreach(var x in rows.OrderByDescending(x=>x.mb).Take(limit))GD.Print($"   {x.mb,6:0.0} MB {x.name,-26} {x.text}");
    }
}
public sealed partial class Proximity
{
    /// <summary>Plants and stones of the loaded sectors and the managed memory they hold.</summary>
    internal string Weight()
    {
        long rows=0,batches=0;foreach(var list in active.Values)foreach(var row in list)rows+=row.Spots.Length;
        foreach(var kind in kinds.Values)foreach(var bin in kind.Bins)if(bin!=null)batches+=bin.Room4;
        return $"{rows} instances, {rows*(64+System.Runtime.CompilerServices.Unsafe.SizeOf<Spot>())/1048576} MB, batches {batches/1048576} MB";
    }
    internal IEnumerable<Mesh> Shapes(){foreach(var list in active.Values)foreach(var row in list)foreach(var (mesh,_) in row.Target.Forms)yield return mesh;}
}
/// <summary>Local QA only. Which shader programs a stretch of the road really needs. Every program
/// costs tens of megabytes of compiled variants, whether it is drawn or not.</summary>
public static class ShaderStudy
{
    static string Program(Material m)=>m switch{ShaderMaterial s=>Folio.Path(s),
        StandardMaterial3D b=>$"standard {b.Transparency} {b.CullMode} {b.ShadingMode}",_=>null};
    static void Gather(Mesh mesh,HashSet<string> set)
    {
        if(mesh==null)return;
        for(int i=0;i<mesh.GetSurfaceCount();i++)if(Program(mesh.SurfaceGetMaterial(i)) is {} p)set.Add(p);
    }
    static void Walk(Node node,HashSet<string> set)
    {
        if(node is GeometryInstance3D geo){
            if(Program(geo.MaterialOverride) is {} over)set.Add(over);
            else if(geo is MeshInstance3D m)Gather(m.Mesh,set);
            else if(geo is MultiMeshInstance3D mm)Gather(mm.Multimesh?.Mesh,set);
        }
        foreach(var child in node.GetChildren(true))Walk(child,set);
    }
    public static void Run(Node root,Streaming scenery,Materials mats)
    {
        var all=mats.Programs();
        GD.Print($"Programs loaded {all.Length}, materials {mats.Count}");
        HashSet<string> union=[],fixedSet=[];
        float[] stops=[1100,2580,4438,5600,7750,9500,11300,13680,15300,16650,18148,20300,21269,22700,25180,26400,27700,29300];
        var counts=new Dictionary<string,int>();
        foreach(float s in stops){
            scenery.Move(s,true);
            var set=new HashSet<string>();
            for(int i=0;i<Landscape.Blocks;i++)if(scenery.Sector(i) is {} zone)Walk(zone,set);
            foreach(var mesh in scenery.Detail.Shapes())Gather(mesh,set);
            foreach(var p in set)counts[p]=counts.GetValueOrDefault(p)+1;
            int before=union.Count;union.UnionWith(set);
            GD.Print($"  {s,6:0} m: {set.Count} programs in the sectors, {union.Count-before} new");
        }
        Walk(root,fixedSet);
        GD.Print($"Whole scene {fixedSet.Count}, sectors of all stops {union.Count}, both {fixedSet.Union(union).Count()}");
        GD.Print("Only in one or two stops: "+string.Join(" ",counts.Where(x=>x.Value<=2).Select(x=>x.Key).Order()));
        GD.Print("In most stops: "+string.Join(" ",counts.Where(x=>x.Value>=12).Select(x=>x.Key).Order()));
        GD.Print("Between: "+string.Join(" ",counts.Where(x=>x.Value is >2 and <12).Select(x=>x.Key+":"+x.Value).Order()));
        GD.Print("Never seen: "+string.Join(" ",all.Where(x=>!union.Contains(x)&&!fixedSet.Contains(x))));
        GD.Print("Outside the sectors only: "+string.Join(" ",fixedSet.Where(x=>!union.Contains(x)).Order()));
    }
}
