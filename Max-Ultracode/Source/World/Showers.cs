using Godot;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public sealed partial class Precipitation
{
    ShaderMaterial caught,scatter;
    MultiMesh shaft;
    MultiMeshInstance3D haze;
    MultiMesh spraylet;
    MultiMeshInstance3D spill;
    static readonly StringName EyeMovement="movement",Inner="cockpit",Cover="cover";
    void Pools(Node3D world,Materials mats)
    {
        caught=mats.Custom("caught","caught");
        caught.RenderPriority=6;
        Model drops=new();var quad=drops["caught"];
        Dice r=new(47713);
        const int streaks=14256;
        for(int i=0;i<streaks;i++){
            Vector3 p=V(r.Next(),r.Next(),r.Next());
            var c=new Color(r.Next(),r.Next(),r.Next(),r.Next());
            int a=quad.Count;
            for(int j=0;j<4;j++)quad.Vert(p,Y,new(j==1||j==2?1:0,j<2?0:1),c);
            quad.Grid(a,a+1,a+2,a+3);
        }
        var mesh=drops.Bake(mats,"LightVolumes");
        mesh.CustomAabb=new Aabb(-Vector3.One*102,Vector3.One*204);
        spraylet=new MultiMesh{ TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=mesh,
            InstanceCount=lamps+1,VisibleInstanceCount=0 };
        for(int i=0;i<=lamps;i++)spraylet.SetInstanceTransform(i,Transform3D.Identity);
        spill=new MultiMeshInstance3D{Name="PracticalRain",Multimesh=spraylet,CastShadow=Shadow.Off,Layers=RainLayer,Visible=false};
        world.AddChild(spill);
        scatter=mats.Custom("backscatter","backscatter");
        scatter.SetShaderParameter("fine",mats.Tex("noise.png"));
        scatter.RenderPriority=5;
        Model beam=new();beam["backscatter"].Rect(Vector3.Zero,X,Y,White,Z);
        var pane=beam.Bake(mats,"LightRayBounds");
        pane.CustomAabb=mesh.CustomAabb;
        shaft=new(){ TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=pane,
            InstanceCount=lamps,VisibleInstanceCount=0 };
        for(int i=0;i<lamps;i++)shaft.SetInstanceTransform(i,Transform3D.Identity);
        haze=new(){Name="Plumes",Multimesh=shaft,CastShadow=Shadow.Off,Layers=RainLayer,Visible=false};
        world.AddChild(haze);
    }
    void PoolFrame(Vector3 eye,Vector4 clip,Atmosphere air,bool lit,bool cab)
    {
        int count=used+(lit?1:0);
        if(air.Quality==0||air.Rain<=.13f||count<1||clip.W>47)return;
        spill.Visible=true;
        spill.Position=eye;
        spraylet.VisibleInstanceCount=count;
        Apply(caught);
        if(used>0&&air.Quality>0&&clip.W<2){
            haze.Visible=true;
            haze.Position=eye;
            shaft.VisibleInstanceCount=used;
            Apply(scatter);
        }
        caught.SetShaderParameter(Cover,clip);
        caught.SetShaderParameter(EyeMovement,velocity);
        caught.SetShaderParameter(Inner,cab?1f:0f);
    }
}
