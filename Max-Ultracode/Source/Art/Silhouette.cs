using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
namespace Kammweg;

/// <summary>What the sun needs to know of a body. A lorry or a house consists of up to twenty
/// materials and is drawn as often into every cascade of the shadow map, which knows none of them.
/// One closed surface without seams, simplified to less than a texel of that map, casts the same shade.</summary>
public sealed partial class Model
{
    /// <param name="tolerance">Greatest deviation of the simplified surface in metres.</param>
    /// <param name="strict">Give up when a part is cut out of a picture or moves in the wind.</param>
    public ArrayMesh Silhouette(Materials mats,string label,float tolerance,bool strict)
    {
        int parts=0,f=0;bool open=false;
        var bodies=new List<Surface>();
        foreach(var (key,s) in Parts){
            if(s.Triangles.Count==0)continue;
            char kind=mats.Shade(key);
            if(kind=='b')continue;
            if(strict&&kind!='s')return null;
            open|=mats.TwoSided(key);
            bodies.Add(s);f+=s.Triangles.Count;parts++;
        }
        if(parts<3)return null;
        // Weld the corners that only differ in colour, texture or normal.
        var points=new List<Vector3>(f/3);var order=new int[f];int k=0;
        var known=new Dictionary<(int,int,int),int>(f/3);
        foreach(var s in bodies){
            var map=new int[s.Count];
            for(int i=0;i<map.Length;i++){
                var p=s.Points[i];
                var cell=((int)MathF.Round(p.X*4096),(int)MathF.Round(p.Y*4096),(int)MathF.Round(p.Z*4096));
                if(!known.TryGetValue(cell,out int at)){at=points.Count;points.Add(p);known[cell]=at;}
                map[i]=at;
            }
            foreach(int v in s.Triangles)order[k++]=map[v];
        }
        int all=f/3;
        using(var tool=new ImporterMesh())using(var a=new Godot.Collections.Array()){
            var up=new Vector3[points.Count];Array.Fill(up,Vector3.Up);
            a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex]=points.ToArray();a[(int)Mesh.ArrayType.Normal]=up;a[(int)Mesh.ArrayType.Index]=order;
            tool.AddSurface(Mesh.PrimitiveType.Triangles,a);
            tool.GenerateLods(60,25,[]);
            for(int j=tool.GetSurfaceLodCount(0)-1;j>=0;j--)
                if(tool.GetSurfaceLodSize(0,j)<=tolerance){order=tool.GetSurfaceLodIndices(0,j);break;}
        }
        var remap=new int[points.Count];Array.Fill(remap,-1);
        var kept=new List<Vector3>();
        for(int i=0;i<order.Length;i++){
            ref int at=ref remap[order[i]];
            if(at<0){at=kept.Count;kept.Add(points[order[i]]);}
            order[i]=at;
        }
        using var final=new Godot.Collections.Array();final.Resize((int)Mesh.ArrayType.Max);
        final[(int)Mesh.ArrayType.Vertex]=kept.ToArray();final[(int)Mesh.ArrayType.Index]=order;
        var mesh=new ArrayMesh{ResourceName=label+" shade"};
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,final);
        mesh.SurfaceSetMaterial(0,mats[open?"umbra_open":"umbra"]);
        if(Footprint.On)GD.Print($"Silhouette {label}: {parts} surfaces, {all} triangles -> {order.Length/3}");
        return mesh;
    }
}
