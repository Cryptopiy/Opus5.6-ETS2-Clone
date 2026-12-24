using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;
namespace Kammweg;

public sealed partial class Backlot
{
    ShaderMaterial sealer;
    SubViewport bounce;
    Camera3D ground;
    int delay;
    partial void FitLights()
    {
        for(int i=-1;i<=1;i++)for(int j=0;j<4;j++){
            float z=-11.54f+9.5f*j;
            Vector3 from=V(i*8.34f,8.448f,z);
            Vector3 dir=V(-i*.37f,-1,.19f).Normalized();
            var spot=new SpotLight3D{
                Name="Bank",SpotAngle=49,SpotRange=19,SpotAttenuation=1.34f,SpotAngleAttenuation=.63f,
                LightColor=C(i==0?0xffefe0u:0xf0f6ffu),LightEnergy=i==0?3.7f:3.98f,
                LightIndirectEnergy=0,LightVolumetricFogEnergy=0,LightSpecular=.89f,
                ShadowEnabled=i==0&&j is 1 or 2,ShadowBlur=2.5f,
                ShadowBias=.036f,ShadowNormalBias=.68f,
                Transform=new(M.Frame(dir,Z),from)
            };
            bay.AddChild(spot);
        }
        // Broad soft return from the painted walls and the open rolling door behind the viewer.
        foreach(int sign in new[]{-1,1}){
            bay.AddChild(new OmniLight3D{Name="WhiteCard",Position=V(9*sign,3.8f,-9),
                LightEnergy=1.58f,LightColor=C(0xe9eff7),OmniRange=19,OmniAttenuation=1.07f,
                LightVolumetricFogEnergy=0,LightSpecular=.6f});
        }
    }
    partial void Polish()
    {
        bounce=new SubViewport{Name="EpoxyReflection",UseHdr2D=true,Size=new(800,450),OwnWorld3D=false,
            PositionalShadowAtlasSize=0,RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled};
        root.GetParent().AddChild(bounce);
        ground=new Camera3D{Name="FloorPlane",Near=.116f,Far=110,Environment=sun.Optic,CullMask=1|Outside|Load|Return};
        bounce.AddChild(ground);ground.MakeCurrent();
        sealer=mats.Custom("resin","resin",true);
        sealer.SetShaderParameter(Word.Of("puddle_tex"),bounce.GetTexture());
        sealer.SetShaderParameter(Word.Of("puddle_mix"),1f);
        sealer.SetShaderParameter(Word.Of("concrete"),mats.Tex("floor.jpg"));
        sealer.SetShaderParameter(Word.Of("dings"),mats.Tex("floor_nr.png"));
        sealer.SetShaderParameter(Word.Of("patch"),mats.Tex("oxidation.jpg"));
        sealer.SetShaderParameter(Word.Of("noise_tex"),mats.Tex("noise.png"));
        var m=new Model();m["resin"].Rect(V(0,-.013f,4.44f),37.71f*X,49*Z,White,Y);
        var obj=m.Put(bay,mats,"Floor",default,128);
        obj.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
    }
    partial void BayLight(Camera3D camera)
    {
        sun.World.FogDensity=.00089f;
        sun.World.TonemapExposure=.932f;
        sun.World.AmbientLightEnergy=.551f;
        Vector3 p=camera.GlobalPosition;
        Vector3 Flip(Vector3 v)=>V(v.X,-v.Y,v.Z);
        Vector3 plane=bay.GlobalPosition-Y*.013f;
        Vector3 eye=plane+Flip(p-plane);
        Basis b=camera.GlobalBasis;
        var view=new Basis(Flip(b.X),-Flip(b.Y),Flip(b.Z));
        if(++delay<16&&ground.GlobalBasis.Z.Dot(view.Z)>.9999999f&&Abs(ground.Fov-camera.Fov-16)<.0001f&&
           ground.Position.DistanceSquaredTo(eye)<.00001f)return;
        delay=0;
        ground.GlobalTransform=new(view,eye);
        ground.Fov=Min(128,camera.Fov+16);
        float h=Tan(.5f*ground.Fov*Deg),w=h*bounce.Size.X/bounce.Size.Y;
        sealer.SetShaderParameter(Word.Of("puddle_eye"),eye);
        sealer.SetShaderParameter(Word.Of("puddle_camera"),p);
        sealer.SetShaderParameter(Word.Of("puddle_extent"),new Vector2(.5f/w,-.5f/h));
        sealer.SetShaderParameter(Word.Of("puddle_view"),view);
        bounce.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
    }
}
