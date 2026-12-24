using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
namespace Kammweg;

/// <summary>Local QA only. What the simplifier can save on a mesh and how long it takes.</summary>
public static class LodStudy
{
    static readonly float[] errors=[.002f,.005f,.01f,.02f,.04f,.08f,.16f,.32f];
    static readonly Dictionary<string,(int meshes,long tris,long[] left,double ms)> rows=[];
    public static bool On;
    public static void Try(Model model,string name)
    {
        if(!On)return;
        foreach(var (key,s) in model.Parts){
            int full=s.Triangles.Count/3;
            if(full<600)continue;
            long begin=Stopwatch.GetTimestamp();
            using var tool=new ImporterMesh();
            using var a=new Godot.Collections.Array();a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex]=s.Points.ToArray();a[(int)Mesh.ArrayType.Normal]=s.Normals.ToArray();
            a[(int)Mesh.ArrayType.TexUV]=s.Tex.ToArray();a[(int)Mesh.ArrayType.TexUV2]=s.Data.ToArray();
            a[(int)Mesh.ArrayType.Index]=s.Triangles.ToArray();
            tool.AddSurface(Mesh.PrimitiveType.Triangles,a);
            tool.GenerateLods(60,25,[]);
            double ms=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            int n=tool.GetSurfaceLodCount(0);
            var left=new long[errors.Length];
            for(int k=0;k<errors.Length;k++){
                int best=full;
                for(int j=0;j<n;j++)if(tool.GetSurfaceLodSize(0,j)<=errors[k])best=Math.Min(best,tool.GetSurfaceLodIndices(0,j).Length/3);
                left[k]=best;
            }
            string id=name+"/"+key;
            lock(rows){
                var o=rows.GetValueOrDefault(id,(0,0,new long[errors.Length],0));
                for(int k=0;k<left.Length;k++)o.Item3[k]+=left[k];
                rows[id]=(o.Item1+1,o.Item2+full,o.Item3,o.Item4+ms);
            }
        }
    }
    public static void Report()
    {
        if(!On)return;
        GD.Print($"Lod study, triangles left at an error of {string.Join(" / ",errors)} m, {rows.Values.Sum(x=>x.ms):0} ms, {rows.Values.Sum(x=>x.tris)/1000}k: {string.Join(" / ",Enumerable.Range(0,errors.Length).Select(k=>rows.Values.Sum(x=>x.left[k])/1000+"k"))}");
        foreach(var (id,x) in rows.OrderByDescending(x=>x.Value.tris).Take(130))
            GD.Print($"  {id,-34} {x.meshes,4} x {x.tris/1000,6}k -> {string.Join(" / ",x.left.Select(v=>(v*100/x.tris).ToString("0")+"%"))}  {x.ms:0} ms");
    }
}
