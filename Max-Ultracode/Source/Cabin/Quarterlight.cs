using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{

    // One mirrored eye at the door currently in view. Its near plane starts
    // inside the glass, beyond the mirror arm and the upper external frame.
    SubViewport sideBounce;
    Camera3D flank;
    ShaderMaterial doorGlass;
    int lastSide;

    float GlassX(int side)=>center+side*(Half-.033f);
    void DoorLights()
    {
        if(doorGlass==null){
            sideBounce=new(){Name="QuarterReflection",Size=new(448,256),OwnWorld3D=false,
                PositionalShadowAtlasSize=0,TransparentBg=true,
                RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled};
            root.GetParent().AddChild(sideBounce);
            flank=new(){Name="QuarterEye",Near=.9f,Far=5.1f,Fov=72,CullMask=Inside|Indirect,Environment=air.Mirror};
            sideBounce.AddChild(flank);flank.MakeCurrent();
            doorGlass=mats.Custom("sidelight","sidelight");
            doorGlass.RenderPriority=-10;
            doorGlass.SetShaderParameter(Word.Of("dust"),mats.Tex("noise.png"));
            doorGlass.SetShaderParameter(Word.Of("interior"),sideBounce.GetTexture());
        }
        var model=new Model();
        for(int i=-1;i<=1;i+=2){
            float bottom=-.397f,top=Header-.019f;
            var a=V(GlassX(i),top,Wind(i,1).Z-.031f);
            var b=V(GlassX(i),top,.132f);
            var c=V(GlassX(i),bottom,.132f);
            var d=V(GlassX(i),bottom,Wind(i,0).Z-.037f);
            model["sidelight"].Quad(a,b,c,d,White,-X*i);
        }
        var screen=model.Put(root,mats,"Side glazing",default,Lamination);
        screen.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        lastSide=0;
    }

    void PaneReflections(float yaw)
    {
        bool on=air.Quality>0;
        if(on&&(frame<=2||Rota.Turn(8,5))){
            interior.GlobalTransform=root.GlobalTransform*virtualEye;
            reflect.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
        }
        pane.SetShaderParameter(Word.Of("gain"),on?1f:0f);
        int side=yaw<-.432f?1:-1;
        if(!on)side=0;
        if(on&&(side!=lastSide||frame<=2||Rota.Turn(8,1))){
            var offset=V(2*GlassX(side),0,0);
            var axes=Frame(V(-side,-.036f,side>0?-.279f:-.574f).Normalized(),Y);
            flank.Near=Abs(offset.X)*.459f;
            flank.GlobalTransform=root.GlobalTransform*new Transform3D(axes,offset);
            sideBounce.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
            doorGlass.SetShaderParameter(Word.Of("virtual_eye"),offset);
            doorGlass.SetShaderParameter(Word.Of("ref_axes"),axes);
        }
        lastSide=side;
        doorGlass.SetShaderParameter(Word.Of("coat"),new Vector4(Max(moisture,air.Mode==SkyMode.Sunrise?air.Wet*.54f:0),
            wash,car.Speed/100f,side));
    }
}
