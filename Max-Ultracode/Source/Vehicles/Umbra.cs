using Godot;
using System.Collections.Generic;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>The five large bodies of the combination have seventy materials. While they are whole, the
/// sun sees one dark surface of each instead. The crash model takes the originals over with their own
/// shadows, so they get those back before the test is prepared.</summary>
public sealed partial class Rig
{
    const float ShadeTolerance=.007f;
    readonly List<(MeshInstance3D Part,MeshInstance3D Dark)> umbra=[];
    bool eclipsed;
    (ArrayMesh Full,ArrayMesh Dark) Press(Model body,string name)
    {
        var dark=body.Silhouette(mats,name,ShadeTolerance,false);
        return (body.Bake(mats,name,levels:true),dark);
    }
    void Eclipse(MeshInstance3D part,ArrayMesh dark)
    {
        if(dark==null)return;
        // Outside the branches that the crash model walks through.
        var node=new MeshInstance3D{Name=part.Name+"Umbra",Mesh=dark,Layers=part.Layers,CastShadow=Shadow.ShadowsOnly,Visible=false};
        root.AddChild(node);umbra.Add((part,node));
    }
    void Eclipse(bool whole)
    {
        if(whole!=eclipsed)foreach(var (part,dark) in umbra){dark.Visible=whole;part.CastShadow=whole?Shadow.Off:Shadow.On;}
        eclipsed=whole;
    }
    void FollowUmbra()
    {
        if(eclipsed)foreach(var (part,dark) in umbra){
            dark.GlobalTransform=part.GlobalTransform;
            bool seen=part.IsVisibleInTree();
            if(dark.Visible!=seen)dark.Visible=seen;
        }
    }
}
