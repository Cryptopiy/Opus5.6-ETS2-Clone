using Godot;
using static System.MathF;
namespace Kammweg;

/// <summary>A level mirror shows only what stands above its own horizon. The camera below the road
/// or below the sea therefore renders two thirds of its picture, cut at that horizon, instead of the
/// whole field of the lens. From a steep view the window widens until it holds everything again.</summary>
public static class Waterline
{
    public const float Share=.66f;
    /// <summary>Point the camera, fit its frustum and return the window: corner and inverse size in the full picture.</summary>
    public static Vector4 Aim(Camera3D camera,Basis view,Vector3 eye,Vector3 up,float fov,float aspect,float margin=.035f)
    {
        float h=Tan(.5f*fov*M.Deg),w=h*aspect;
        var ahead=-view.Z;var flat=ahead-up*ahead.Dot(up);
        float from=0,need=1;
        if(flat.LengthSquared()>.03f){
            flat=flat.Normalized();
            var side=flat.Cross(up);
            float Row(Vector3 d){var c=d*view;return .5f-.5f*c.Y/(h*Max(.02f,-c.Z));}
            // The horizon tilts with the lens, so both ends of the line count.
            float a=Row(flat+side*w*.8f),b=Row(flat-side*w*.8f),c0=Row(flat);
            bool below=Row(flat+up*.2f)>c0;
            float low=Min(a,Min(b,c0))-margin,high=Max(a,Max(b,c0))+margin;
            if(below){from=System.Math.Clamp(low,0,1);need=1-from;}
            else need=System.Math.Clamp(high,0,1);
            if(need<Share){if(below)from=1-Share;need=Share;}
        }
        float scale=need/Share;
        var corner=new Vector2(.5f-.5f*scale,from);
        float near=camera.Near;
        camera.SetFrustum(2*h*near*need,new Vector2(0,(1-2*from-need)*h*near),near,camera.Far);
        camera.GlobalTransform=new Transform3D(view,eye);
        return new(corner.X,corner.Y,1/scale,1/need);
    }
    public static Vector2I Size(int width,int height)=>new(width,(int)(height*Share*.5f+.5f)*2);
}
