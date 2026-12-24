using Godot;
using System;
using static System.MathF;
namespace Kammweg;

public static class Pick
{
    internal static Transform3D FindModel(Node tree,string key,Vector3 position)
    {
        float closest=100000;
        var selected=Transform3D.Identity;
        void Walk(Node node){
            if(node is VisualInstance3D vis&&!vis.IsVisibleInTree())return;
            if(node is MultiMeshInstance3D geo){
                string name=geo.Name;
                if(name!=key&&!(key=="fleck"&&(name=="fleckD1"||name=="fleckD2")))return;
                var m=geo.Multimesh;
                int count=m.VisibleInstanceCount<0?m.InstanceCount:m.VisibleInstanceCount;
                for(int i=0;i<count;i++){
                    var t=geo.GlobalTransform*m.GetInstanceTransform(i);
                    float d=t.Origin.DistanceSquaredTo(position);
                    if(d>=closest)continue;
                    closest=d;
                    selected=t;
                }
                return;
            }
            foreach(var child in node.GetChildren())Walk(child);
        }
        Walk(tree);
        return selected;
    }

    /// <summary>Everything that stands in batches and is taller than two metres: name, distance, height, place in the picture.</summary>
    public static void Stand(Node tree,Camera3D lens,float radius,float least=2)
    {
        var view=lens.GetViewport().GetVisibleRect().Size;
        void Walk(Node node)
        {
            if(node is VisualInstance3D vis&&!vis.IsVisibleInTree())return;
            if(node is MultiMeshInstance3D geo&&geo.Multimesh is {} multi&&(geo.Layers&lens.CullMask)!=0&&geo.CastShadow!=GeometryInstance3D.ShadowCastingSetting.ShadowsOnly){
                float tall=multi.Mesh?.GetAabb().Size.Y??0;
                int n=multi.VisibleInstanceCount<0?multi.InstanceCount:multi.VisibleInstanceCount;
                for(int i=0;i<n;i++){
                    var t=geo.GlobalTransform*multi.GetInstanceTransform(i);
                    float h=tall*t.Basis.Scale.Y,far=t.Origin.DistanceTo(lens.Position);
                    if(h<least||far>radius||lens.IsPositionBehind(t.Origin))continue;
                    var a=lens.UnprojectPosition(t.Origin)/view;var b=lens.UnprojectPosition(t.Origin+Vector3.Up*h)/view;
                    if(a.X<-.1f||a.X>1.1f)continue;
                    GD.Print(FormattableString.Invariant($"Stand {geo.Name} far {far:F0} high {h:F1} scale {t.Basis.Scale.Y:F2} at {a.X:F2} {b.Y:F2}..{a.Y:F2}"));
                }
            }
            foreach(var child in node.GetChildren())Walk(child);
        }
        Walk(tree);
    }
    public static void Copse(Node tree,Camera3D lens,Route road,float station,float radius)
    {
        void Walk(Node node)
        {
            if(node is VisualInstance3D vis&&!vis.IsVisibleInTree())return;
            if(node is MultiMeshInstance3D geo){
                string key=geo.Name;
                bool bush=Array.Exists(Botany.Brake,name=>key.StartsWith(name,StringComparison.Ordinal));
                if(!bush&&!Array.Exists(Botany.Sharp,name=>key.StartsWith(name,StringComparison.Ordinal)))return;
                var multi=geo.Multimesh;
                if(multi.VisibleInstanceCount<0)return;
                for(int i=0;i<multi.VisibleInstanceCount;i++){
                    var t=geo.GlobalTransform*multi.GetInstanceTransform(i);
                    var centre=t.Origin;
                    if(centre.DistanceSquaredTo(lens.Position)>radius*radius)continue;
                    float s=road.Project(centre,station);
                    var q=road.Sample(s);
                    var diff=centre-q.O;
                    var size=t.Basis.Scale*(bush?1.83f:16);
                    GD.Print(FormattableString.Invariant($"Bole {key} {s:F2} {q.R.Dot(diff):F2} {q.U.Dot(diff):F2} {size.X:F3} {size.Y:F3}"));
                }
                return;
            }
            foreach(var child in node.GetChildren())Walk(child);
        }
        Walk(tree);
    }

    // Geometry-only ray diagnostic for matching a captured screen coordinate to the
    // authored surface. Ignores foliage instances and transparent effects.
    public static void At(Node tree,Camera3D lens,float nx,float ny)
    {
        var pixel=lens.GetViewport().GetVisibleRect().Size*new Vector2(nx,ny);
        var point=lens.ProjectRayOrigin(pixel);
        var ray=lens.ProjectRayNormal(pixel);
        float depth=15621;
        string hit="—";
        void Trace(Node node)
        {
            if(node is VisualInstance3D vis&&!vis.IsVisibleInTree())return;
            if(node is MeshInstance3D obj&&obj.Mesh is ArrayMesh mesh&&
                obj.CastShadow!=GeometryInstance3D.ShadowCastingSetting.ShadowsOnly&&(obj.Layers&lens.CullMask)!=0){
                var toLocal=obj.GlobalTransform.AffineInverse();
                var u0=toLocal*point;
                var dir=toLocal.Basis*ray;
                var box=obj.GetAabb();
                if(!box.IntersectsSegment(u0,u0+dir*depth))return;
                for(int s=0;s<mesh.GetSurfaceCount();s++){
                    var mat=mesh.SurfaceGetMaterial(s);
                    if(mat==null||mat.ResourceName is "sky" or "glare" or "mist" or "veil" or "blast")continue;
                    using var info=mesh.SurfaceGetArrays(s);
                    var pts=info[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var idx=info[(int)Mesh.ArrayType.Index].AsInt32Array();
                    for(int j=0;j+2<idx.Length;j+=3){
                        int a=idx[j],b=idx[j+2],c=idx[j+1];
                        Vector3 edge=pts[b]-pts[a],side=pts[c]-pts[a];
                        Vector3 r=dir.Cross(side);
                        float det=edge.Dot(r);
                        if(Abs(det)<.000001f)continue;
                        Vector3 offset=u0-pts[a];
                        float u=offset.Dot(r)/det;
                        if(u<0||u>1)continue;
                        Vector3 t=offset.Cross(edge);
                        float v=dir.Dot(t)/det;
                        if(v<0||v+u>1)continue;
                        float z=side.Dot(t)/det;
                        if(z<.01f||z>depth)continue;
                        depth=z;
                        hit=$"{obj.Name} {mat.ResourceName} {a},{b},{c} at {point+ray*z} cross {edge.Cross(side).Normalized()} lengths {edge.Length():F2}+{side.Length():F2}";
                    }
                }
            }
            foreach(var child in node.GetChildren())Trace(child);
        }
        Trace(tree);
        GD.Print($"Pick {nx:F4} {ny:F4} : {hit}");
    }
}
