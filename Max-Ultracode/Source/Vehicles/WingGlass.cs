using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;
using Update=Godot.SubViewport.UpdateMode;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>Close exterior views see the scene reflected about the mirror normal. The
/// driver uses two separate streams, with lenses adjusted to the seat position.</summary>
public sealed partial class Rig
{
    SubViewport sideView;
    Camera3D rearAngle;
    ShaderMaterial wing;
    MeshInstance3D glassPair;
    readonly Transform3D[] upperMirror=new Transform3D[2];
    bool showing;
    int sideTicks,priorWing;
    void WingPair(TruckSpec t,Tractor type)
    {
        if(sideView==null){
            sideView=new(){Name="OutsideMirror",UseHdr2D=true,Size=new(360,512),RenderTargetUpdateMode=Update.Disabled,
                PositionalShadowAtlasSize=0,OwnWorld3D=false};
            root.GetParent().AddChild(sideView);
            rearAngle=new(){Near=.112f,Far=3150,Fov=86,Name="SilveredRear",CullMask=WorldMask|Load|Outside|Return|Stratus.Veil};
            sideView.AddChild(rearAngle);rearAngle.MakeCurrent();
            wing=mats.Custom("wingmirror","wingmirror");
            wing.SetShaderParameter(Word.Of("reflected"),sideView.GetTexture());
            wing.SetShaderParameter(Word.Of("droplets"),mats.Tex("beading.png"));
            wing.SetShaderParameter(Word.Of("dust"),mats.Tex("noise.png"));
        }
        var model=new Model();var skin=model["wingmirror"];
        for(int i=0;i<2;i++){
            int side=i*2-1;
            for(int j=0;j<2;j++){
                var (center,angle,w,h)=WingPose(t,side,type,j);
                if(j==0)upperMirror[i]=new Transform3D(angle,center+angle.Z*.096f);
                Die die=new(center,angle.X,angle.Y,angle.Z);
                float r=j==0?.04f:.033f;
                Vector3[] border=die.Loop(Die.Rectangle(-w*.5f,-h*.5f,w*.5f,h*.5f),0,.093f,r,7);
                int start=skin.Vert(center+angle.Z*.097f,angle.Z,new(.5f,.5f),White,new(side,j));
                for(int k=0;k<border.Length;k++){
                    Vector3 p=border[k];
                    var v=angle.Transposed()*(p-center);
                    var xy=new Vector2(v.X/w,v.Y/h);
                    var curve=angle*V(xy.X*(j==0?.122f:.358f),xy.Y*(j==0?.187f:.268f),1).Normalized();
                    int id=skin.Vert(p,curve,xy+Vector2.One*.5f,White,new(side,j));
                    if(k>0)skin.Tri(start,id-1,id);
                }
                skin.Tri(start,skin.Count-1,start+1);
            }
        }
        glassPair=model.Put(Bulkhead,mats,"OutsideGlass",default,Fine);
        glassPair.CastShadow=Shadow.Off;
    }
    void ReflectWing(Camera3D camera,Atmosphere air,float crush,bool preview)
    {
        glassPair.Visible=(camera.CullMask&Outside)!=0&&crush<.045f;
        if(!glassPair.Visible){showing=false;sideTicks=0;return;}
        var body=Bulkhead.GlobalTransform;
        var local=body.AffineInverse()*camera.GlobalPosition;
        int j=local.X<0?0:1;
        bool VisibleFace(int i)
        {
            var tr=body*upperMirror[i];
            var d=tr.Origin-camera.GlobalPosition;
            if(d.LengthSquared()>=156.25f||d.Dot(tr.Basis.Z)>-.042f||d.Dot(camera.GlobalBasis.Z)>=-.047f)return false;
            return camera.IsPositionInFrustum(tr.Origin)||
                camera.IsPositionInFrustum(tr.Origin-tr.Basis.Y*.443f)||
                camera.IsPositionInFrustum(tr.Origin+tr.Basis.Y*.19f);
        }
        if(!VisibleFace(j))j=1-j;
        if(air.Quality<=0||!VisibleFace(j)){
            if(showing||sideTicks==0)wing.SetShaderParameter(Word.Of("gain"),0f);
            showing=false;sideTicks=1;return;
        }
        var t=body*upperMirror[j];
        Vector3 incident=t.Origin-camera.GlobalPosition;
        float dist=incident.Length();
        if(priorWing!=j){priorWing=j;showing=false;}
        var ray=incident.Normalized().Bounce(t.Basis.Z);
        if(showing&&ray.Dot(-rearAngle.GlobalBasis.Z)>.998f&&++sideTicks<(preview?4:air.Quality>=2?1:3)
            &&t.Origin.DistanceSquaredTo(rearAngle.GlobalPosition)<1.9f)return;
        showing=true;sideTicks=1;
        float fov=Lerp(58,111,S(3.21f,.31f,dist));
        var b=M.Frame(ray,Abs(ray.Y)>.95f?body.Basis.X:Y);
        rearAngle.GlobalTransform=new(b,t.Origin+t.Basis.Z*.021f);
        rearAngle.Fov=fov;rearAngle.Environment=air.Optic;
        float scale=.5f/Tan(fov*Deg*.5f);
        wing.SetShaderParameter(Word.Of("rot"),b);
        wing.SetShaderParameter(Word.Of("extent"),new Vector2(512f/360*scale,-scale));
        wing.SetShaderParameter(Word.Of("gain"),S(12.5f,8.31f,dist)*(j==0?-1:1));
        sideView.RenderTargetUpdateMode=Update.Once;
    }
}
