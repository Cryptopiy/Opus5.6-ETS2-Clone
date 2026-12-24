using Godot;
using System;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

// Simultaneous bounds of two independently moving bodies. Keep the driver's
// optical zoom separate. The margin applies to the camera's starting focal
// length, so the operator remains free to zoom into the parts of either unit.
public sealed partial class Director
{
    internal static void Corners(Dynamics truck,Span<Vector3> corners)
    {
        int type=(int)truck.Build.Trailer;
        var spec=truck.Truck;
        for(int i=0;i<8;i++){
            int side=(i&1)*2-1;
            float y=(i&2)==2?spec.Height+.135f:.008f;
            corners[i]=truck.Pose*V(1.364f*side,y,(i&4)==0?spec.Front-.19f:spec.Rear);
            float top=type switch{1=>3.884f,3=>3.255f,_=>4.156f};
            corners[8+i]=truck.TrailerPose*V(1.335f*side,(i&2)==0?.008f:top,(i&4)==0?-1.625f:Catalog.Tail[type]+.238f);
        }
    }
    static Vector4 Bounds(Vector3 from,Basis axes,ReadOnlySpan<Vector3> hull)
    {
        var inv=axes.Transposed();
        Vector4 b=new(50,50,-50,-50);
        foreach(var v in hull){
            var local=inv*(v-from);
            float d=Max(.02f,-local.Z);
            float x=local.X/d,y=local.Y/d;
            b.X=Min(b.X,x);b.Y=Min(b.Y,y);
            b.Z=Max(b.Z,x);b.W=Max(b.W,y);
        }
        return b;
    }
    internal static Vector4 Composition(Camera3D camera,Dynamics truck)
    {
        Span<Vector3> hull=stackalloc Vector3[16];
        Corners(truck,hull);
        var b=Bounds(camera.GlobalPosition,camera.GlobalBasis,hull);
        Vector2 extent=camera.GetViewport().GetVisibleRect().Size;
        float fy=Tan(.5f*camera.Fov*Deg),fx=fy*extent.X/Max(1,extent.Y);
        return new(b.X/fx,b.Y/fy,b.Z/fx,b.W/fy);
    }
    static float CentreCorrection(float edgeA,float edgeB,float halfAngle)
    {
        float a=Atan(edgeA),b=Atan(edgeB);
        float centre=(a+b)*.5f;
        float allowance=Max(0,halfAngle-(b-a)*.5f);
        return centre-Math.Clamp(centre,-allowance,allowance);
    }
    void Framed(Vector3 from,Vector3 aim,float degrees,Vector3 radial)
    {
        Span<Vector3> hull=stackalloc Vector3[16];
        Corners(car,hull);
        var lensSize=lens.GetViewport().GetVisibleRect().Size;
        float aspect=lensSize.X/Max(1,lensSize.Y);
        float height=Tan(.5f*degrees*Deg);
        var forward=(aim-from).Normalized();
        // Near a vertical view the azimuth of the compressed arm is
        // ill-conditioned. Transport the horizontal axis from the requested
        // position, and keep it through the small reframing corrections.
        Vector3 ideal=Y.Cross(radial).Normalized();
        Vector3 right=forward.Cross(Y);
        var normal=right.LengthSquared()>.00001f?right.Normalized():ideal;
        float weight=S(.486f,.906f,Abs(forward.Y));
        Vector3 horizon=normal.Lerp(ideal,weight);
        var axis=M.Frame(forward,horizon.Cross(forward).Normalized());
        var upright=axis.Y;
        var b=Bounds(from,axis,hull);
        for(int k=0;k<3;k++){
            float x=CentreCorrection(b.X,b.Z,Atan(.87f*aspect*height));
            float y=CentreCorrection(b.Y,b.W,Atan(.856f*height));
            if(Abs(x)+Abs(y)<.00015f)break;
            Vector3 look=(axis*V(Tan(x),Tan(y),-1)).Normalized();
            axis=M.Frame(look,upright);
            b=Bounds(from,axis,hull);
        }
        float room=Max(Max(-b.X,b.Z)/(.914f*aspect),Max(-b.Y,b.W)/.894f);
        float lensAngle=Max(degrees,Atan(room)*2/Deg);
        Position(from,axis,lensAngle);
    }
}
