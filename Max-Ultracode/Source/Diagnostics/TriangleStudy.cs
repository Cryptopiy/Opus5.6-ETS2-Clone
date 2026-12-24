using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Kammweg;

public static class TriangleStudy
{
    // Every batch below one node with its instance and triangle counts, without any culling.
    public static void Census(Node root,string parent,int limit=70)
    {
        var node=root.FindChild(parent,true,false);
        if(node==null)return;
        List<(string name,int count,int unit,string cast,uint mask)> rows=[];
        foreach(var child in node.GetChildren()){
            if(child is not MultiMeshInstance3D m||!m.Visible||m.Multimesh?.Mesh is not ArrayMesh mesh)continue;
            int count=m.Multimesh.VisibleInstanceCount<0?m.Multimesh.InstanceCount:m.Multimesh.VisibleInstanceCount,unit=0;
            for(int i=0;i<mesh.GetSurfaceCount();i++)unit+=Math.Max(mesh.SurfaceGetArrayIndexLen(i),mesh.SurfaceGetArrayLen(i))/3;
            rows.Add((m.Name,count,unit,m.CastShadow.ToString(),m.Layers));
        }
        GD.Print($"Census {parent} {rows.Count} batches {rows.Sum(x=>(double)x.count*x.unit)/1e6:F2} M, casting {rows.Where(x=>x.cast!="Off").Sum(x=>(double)x.count*x.unit)/1e6:F2} M");
        foreach(var x in rows.OrderByDescending(x=>(double)x.count*x.unit).Take(limit))
            GD.Print($"  {x.name,-18}{x.count,7} x {x.unit,6} = {x.count*(double)x.unit/1e6,6:F2} M  {x.cast,-11} {x.mask}");
    }
    // The same estimate for the lens and for every auxiliary view of the last frames.
    // What the renderer itself counted for every camera, the visible passes and the shadow passes apart.
    public static void Draws(Node root)
    {
        void Row(Viewport v,string name)
        {
            var id=v.GetViewportRid();
            long N(RenderingServer.ViewportRenderInfoType t,RenderingServer.ViewportRenderInfo i)=>RenderingServer.ViewportGetRenderInfo(id,t,i);
            long a=N(RenderingServer.ViewportRenderInfoType.Visible,RenderingServer.ViewportRenderInfo.DrawCallsInFrame),b=N(RenderingServer.ViewportRenderInfoType.Shadow,RenderingServer.ViewportRenderInfo.DrawCallsInFrame),
                c=N(RenderingServer.ViewportRenderInfoType.Canvas,RenderingServer.ViewportRenderInfo.DrawCallsInFrame);
            if(a+b+c==0)return;
            GD.Print($"Draws | {name,-18} | visible {a,5} {N(RenderingServer.ViewportRenderInfoType.Visible,RenderingServer.ViewportRenderInfo.PrimitivesInFrame)/1e6:0.00} M, objects {N(RenderingServer.ViewportRenderInfoType.Visible,RenderingServer.ViewportRenderInfo.ObjectsInFrame)} | shadow {b,5} {N(RenderingServer.ViewportRenderInfoType.Shadow,RenderingServer.ViewportRenderInfo.PrimitivesInFrame)/1e6:0.00} M, objects {N(RenderingServer.ViewportRenderInfoType.Shadow,RenderingServer.ViewportRenderInfo.ObjectsInFrame)} | canvas {c}");
        }
        Row(root.GetViewport(),"Lens");
        foreach(var n in root.GetChildren())if(n is SubViewport v)Row(v,v.Name);
    }
    public static void Everywhere(Node root,Camera3D lens,int limit)
    {
        Draws(root);
        Collect(root,lens,limit);
        foreach(var node in root.GetChildren())
            if(node is SubViewport view&&!view.Disable3D&&view.GetCamera3D() is {} eye)Collect(root,eye,limit);
    }
    // At one measured pose, estimate the upper bound per geometry family with
    // distance and conservative AABB frustum rejection. Includes shadow-only.
    public static void Collect(Node root,Camera3D view,int limit=16)
    {
        Dictionary<string,(int count,int triangles,int unit)> costs=[];
        Dictionary<string,int> calls=[];
        var planes=view.GetFrustum();
        var camera=view.GlobalPosition;
        void Walk(Node node)
        {
            if(node is VisualInstance3D vis&&!vis.IsVisibleInTree())return;
            if(node is GeometryInstance3D geo){
                if((geo.Layers&view.CullMask)==0)return;
                int count=1;
                ArrayMesh mesh=null;
                if(geo is MeshInstance3D m)mesh=m.Mesh as ArrayMesh;
                else if(geo is MultiMeshInstance3D mult){
                    var data=mult.Multimesh;
                    if(data==null)return;
                    count=data.VisibleInstanceCount<0?data.InstanceCount:data.VisibleInstanceCount;
                    mesh=data.Mesh as ArrayMesh;
                }
                if(mesh==null||count==0)return;
                var box=geo.GlobalTransform*geo.GetAabb();
                float dist=box.GetCenter().DistanceTo(camera);
                if(dist<geo.VisibilityRangeBegin||geo.VisibilityRangeEnd>0&&dist>geo.VisibilityRangeEnd)return;
                var half=box.Size*.5f;
                foreach(var plane in planes)
                    if(plane.DistanceTo(box.GetCenter())>half.Dot(plane.Normal.Abs())+geo.ExtraCullMargin)return;
                string group=geo.Name.ToString().TrimEnd("0123456789".ToCharArray());
                calls[group]=calls.GetValueOrDefault(group)+mesh.GetSurfaceCount();
                int n=0;
                for(int i=0;i<mesh.GetSurfaceCount();i++)n+=Math.Max(mesh.SurfaceGetArrayIndexLen(i),mesh.SurfaceGetArrayLen(i))/3;
                var old=costs.GetValueOrDefault(group);
                costs[group]=(old.count+count,old.triangles+count*n,Math.Max(old.unit,n));
                return;
            }
            foreach(var child in node.GetChildren())Walk(child);
        }
        Walk(root);
        string title=view.GetViewport() is SubViewport own?own.Name:view.Name;
        GD.Print($"Batches | {title} | {calls.Values.Sum()} | "+
            string.Join(" / ",calls.OrderByDescending(x=>x.Value).Take(Math.Max(12,limit)).Select(x=>$"{x.Key} {x.Value}")));
        GD.Print($"Geometry | {title} | {costs.Values.Sum(x=>x.triangles)/1e6:F2} M | "+
            string.Join(" / ",costs.OrderByDescending(x=>x.Value.triangles).Take(limit)
                .Select(x=>$"{x.Key} {x.Value.triangles/1000}k {x.Value.count}×{x.Value.unit}")));
    }
}
