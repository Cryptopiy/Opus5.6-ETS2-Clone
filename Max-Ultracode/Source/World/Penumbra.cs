using System;
using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
using Env=Godot.Environment;
namespace Kammweg;

/// <summary>An additional sunlight pass for fields beyond the native cascades.
/// Only the sets of static occluders are bound to this camera. It holds references
/// to their existing vertex and instance buffers. The snapped projection changes
/// every few sectors, never with the player's head movement.</summary>
public sealed partial class Penumbra
{
    const uint Layer=131072;
    const float Span=2432;
    readonly Darkroom dark;
    readonly Darkroom.Plate sundial=new(true),roots=new(false);
    readonly Env room;
    (Basis Axis,Vector3 Eye) held;
    readonly ShaderMaterial canopy,branch,cover,soil,upright,leaf,malus;
    readonly Route route;
    int detail=-1,phase=-1;
    float previous;
    Vector3 pole;
    bool changed=true;
    public Penumbra(Node3D owner,Route path,Materials mats)
    {
        route=path;
        soil=mats.ShaderMat("earth");
        ShaderMaterial Mask(string key,string texture=null){
            var mask=mats.Custom(key,"solar");
            if(texture!=null){
                mask.SetShaderParameter(Word.Of("masked"),true);
                mask.SetShaderParameter(Word.Of("opacity"),mats.Tex(texture));
            }
            return mask;
        }
        cover=Mask("shadowSolid");
        branch=Mask("shadowLeaves","fl2_arboretum.res");
        branch.SetShaderParameter(Word.Of("tree_form"),true);
        upright=Mask("shadowPoplar","avenue.png");
        leaf=Mask("shadowSloe","sloe.png");
        malus=Mask("shadowFruit","espalier.png");
        room=new Env{BackgroundMode=Env.BGMode.Color,BackgroundColor=Colors.Black,
            AmbientLightSource=Env.AmbientSource.Disabled,TonemapMode=Env.ToneMapper.Linear,
            ReflectedLightSource=Env.ReflectionSource.Disabled};
        dark=new Darkroom(owner);
        canopy=mats.ShaderMat("canopy");
        Prepare(mats);
    }
    public void Close()=>dark.Close(sundial,roots);
    public void Include(Node3D block)
    {
        foreach(Node n in block.GetChildren()){
            if(n is not MultiMeshInstance3D x)continue;
            string id=x.Name;
            int type=Array.IndexOf(Botany.Soft,id);
            bool building=id.StartsWith("cottage")||id.StartsWith("loft")||id.StartsWith("farm")||id=="belfry"||id=="zwiebel";
            bool narrow=id.StartsWith("allee"),bush=id.StartsWith("fieldbrush");
            bool orchard=id.StartsWith("espalier");
            if(type<0&&!orchard&&!narrow&&!bush&&!building&&id!="roll"&&id!="hedges")continue;
            var nature=orchard?malus:narrow?upright:bush?leaf:type<0?cover:branch;
            // The single dark surface of a house is all that the sun needs to see of it.
            using var set=(building?block.GetNodeOrNull<MultiMeshInstance3D>(Instances.Dark+id):null)?.Multimesh??x.Multimesh;
            var mask=new MultiMeshInstance3D{Name="Cast"+id,Multimesh=set,
                Layers=Layer,CastShadow=Shadow.Off,MaterialOverride=nature};
            block.AddChild(mask);
        }
        changed=true;
    }
    public void Tick(float s,Atmosphere air)
    {
        dark.Tick();
        FloorLight(s,air.Quality);
        bool vivid=air.Mode is SkyMode.Sun or SkyMode.Variable or SkyMode.Sunrise;
        int key=vivid&&air.Time!=Hour.Night?air.Quality:0;
        if(key==0){
            if(detail!=0){
                soil.SetShaderParameter(Word.Of("penumbra"),new Vector4());
                canopy.SetShaderParameter(Word.Of("penumbra"),new Vector4());
            }
            detail=0;changed=false;return;
        }
        if(!changed&&detail==key&&air.LightDir.Dot(pole)>.999997f&&Abs(Route.Diff(s,previous))<262)return;
        // A shallow actual sun would cast kilometre-long streaks down a hill. Keep
        // a minimum angle to represent integration across the limb and low haze.
        var sun=air.LightDir;
        sun.Y=Max(.195f,sun.Y);
        sun=sun.Normalized();
        var axis=Frame(-sun,Y);
        int resolution=Darkroom.Size(key);
        float step=Span/resolution;
        float station=Round(s/200)*200;
        var centre=axis.Transposed()*route.Sample(station).O;
        centre.X=Round(centre.X/step)*step;
        centre.Y=Round(centre.Y/step)*step;
        centre.Z=Round((centre.Z+2016)*8)*.125f;
        Vector3 eye=axis*centre;
        dark.Take(sundial,key,Layer,room,axis,eye,Span,.27f,4032,sheet=>{
            if(detail==0)return;
            held=(axis,eye);
            foreach(var (mat,weight) in new[]{(soil,.68f),(canopy,.773f)}){
                mat.SetShaderParameter(Word.Of("sundial"),sheet);
                mat.SetShaderParameter(Word.Of("sunFrame"),axis);
                mat.SetShaderParameter(Word.Of("sunEye"),eye);
                mat.SetShaderParameter(Word.Of("penumbra"),new Vector4(Span,resolution,air.Sun.DirectionalShadowMaxDistance,weight));
            }
        });
        pole=air.LightDir;detail=key;previous=s;changed=false;phase++;
    }
}
