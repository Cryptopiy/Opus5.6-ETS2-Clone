using Godot;
using System;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;
public sealed partial class Streaming
{
    internal void SolarCheck(Camera3D camera,string path)
        =>distantLight.Study(root,camera,path);
}

public sealed partial class Penumbra
{
    internal void Study(Node3D root,Camera3D camera,string path)
    {
        if(detail<1){GD.Print("Solar unavailable");return;}
        // One 16-bit number per texel, eighths of a metre plus one.
        int side=sundial.Size;
        using var img=Image.CreateFromData(side,side,false,Image.Format.R16,dark.Read(sundial));
        var axis=held.Axis.Transposed();
        var cell=img.GetSize();
        string file=System.IO.Path.ChangeExtension(path,"sun.png");
        if(System.IO.Path.GetFileNameWithoutExtension(path).EndsWith("Field"))img.SavePng(file);
        GD.Print($"Solar {file} {img.GetFormat()} scale {Span/cell.X:F3} frame {phase} pole {pole}");
        int count=0,under=0,bright=0,flipped=0,printed=0;
        var viewport=camera.GetViewport().GetVisibleRect();
        foreach(Node zone in root.GetChildren()){
            if(zone is not Node3D||!zone.Name.ToString().StartsWith("Sector"))continue;
            foreach(Node n in zone.GetChildren()){
                if(n is not MultiMeshInstance3D geo||Array.IndexOf(Botany.Soft,geo.Name.ToString())<0)continue;
                var multi=geo.Multimesh;
                for(int i=0;i<multi.InstanceCount;i++){
                    var t=geo.GlobalTransform*multi.GetInstanceTransform(i);
                    var centre=t.Origin;
                    float dist=centre.DistanceTo(camera.Position);
                    if(dist>590||camera.IsPositionBehind(centre))continue;
                    var point=camera.UnprojectPosition(centre);
                    if(!viewport.HasPoint(point))continue;
                    float height=t.Basis.Y.Length()*16;
                    var p=axis*(centre+Y*height*.591f-held.Eye);
                    Vector2 grid=new(.5f+p.X/Span,.5f-p.Y/Span);
                    var px=(Vector2I)(grid*cell);
                    if(px.X<2||px.Y<2||px.X>=cell.X-2||px.Y>=cell.Y-2)continue;
                    float value(int x,int y){
                        float code=Round(img.GetPixel(x,y).R*65535);
                        return code<1?-999:-p.Z-(code-1)*.125f;
                    }
                    float hit=-999,flip=-999;
                    int covered=0,reverse=0;
                    for(int j=-1;j<2;j++)for(int k=-1;k<2;k++){
                        float a=value(px.X+j,px.Y+k);
                        float b=value(px.X+j,cell.Y-1-px.Y+k);
                        if(a>hit)hit=a;
                        if(b>flip)flip=b;
                        if(Abs(a)<height)covered++;
                        if(Abs(b)<height)reverse++;
                    }
                    if(covered>0)under++;
                    if(reverse>0)flipped++;
                    if(hit>0)bright++;
                    if(printed++<12)GD.Print($"Tree {geo.Name} d={dist:F1} h={height:F1} at {point} unit {px} depth={-p.Z:F1} hits {covered} dz={hit:F1} other {reverse} dz={flip:F1}");
                    count++;
                }
            }
        }
        GD.Print($"Shadow test {count} in view, {under} correctly near depth, {flipped} flipped, {bright} lit projections");
    }
}
