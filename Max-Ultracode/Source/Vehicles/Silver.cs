using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;
using Update=Godot.SubViewport.UpdateMode;
namespace Kammweg;

/// <summary>A narrow reflected frustum from the curved glass. The angular map is
/// recomputed per pixel and has no dependency on the main framebuffer or SSR.</summary>
public sealed partial class Rig
{
    readonly MeshInstance3D[] washers=new MeshInstance3D[2];
    readonly Vector3[] hinges=new Vector3[2];
    SubViewport skyAbove;
    Camera3D lookingGlass;
    ShaderMaterial silver;
    Vector3 panePoint,normal;
    Basis frontTilt;
    int tickGlass,sideCount,previousDoor;
    SubViewport skySide;
    Camera3D reflectingSide;
    Vector3 rightGlass;
    bool seenSide;
    bool seen;
    void Washers(TruckSpec t,Tractor type)
    {
        if(skyAbove==null){
            silver=mats.ShaderMat("windscreen");
            skyAbove=new(){Name="Vitreous",UseHdr2D=true,Size=new(768,432),RenderTargetUpdateMode=Update.Disabled,
                PositionalShadowAtlasSize=0,OwnWorld3D=false};
            root.GetParent().AddChild(skyAbove);
            lookingGlass=new(){Near=.43f,Far=7610,Fov=53.1f,Name="Silver",
                CullMask=1|16|1024|Return|Stratus.Veil};
            skyAbove.AddChild(lookingGlass);lookingGlass.MakeCurrent();
            silver.SetShaderParameter(Word.Of("reflected"),skyAbove.GetTexture());
            skySide=new(){Name="Sidelight",UseHdr2D=true,Size=new(512,384),RenderTargetUpdateMode=Update.Disabled,
                PositionalShadowAtlasSize=0,OwnWorld3D=false};
            root.GetParent().AddChild(skySide);
            reflectingSide=new(){Name="SideSpecular",Near=.24f,Far=3890,Fov=66,CullMask=1|16|1024|Return|Stratus.Veil};
            skySide.AddChild(reflectingSide);reflectingSide.MakeCurrent();
            silver.SetShaderParameter(Word.Of("side_image"),skySide.GetTexture());
        }
        bool a=type==Tractor.Veldra,b=type==Tractor.Rovant;
        float foot=a?2.012f:b?1.96f:1.918f;
        float height=a?1.115f:b?1.08f:1.05f;
        float rake=a?.231f:b?.166f:.109f;
        float span=a?1.14f:b?1.123f:1.131f;
        frontTilt=RX(Atan2(rake,height));
        rightGlass=V(a?1.187f:b?1.17f:1.178f,foot+height*.5f,-.486f);
        panePoint=V(0,foot+height*.56f,-t.Tip+.015f+rake*.56f);
        normal=frontTilt*(-Z);
        var blade=Scraper(false);
        for(int i=0;i<2;i++){
            float side=(i==0?-.104f:.868f)*span;
            hinges[i]=V(side,foot+.008f,-t.Tip-.069f);
        }
        var rubber=blade.Bake(mats,"Scraper");
        for(int i=0;i<2;i++){
            var mesh=washers[i]=new(){Name="ScreenBlade"+i,Mesh=rubber,Layers=Outside};
            Bulkhead.AddChild(mesh);
            mesh.Transform=new(frontTilt*RZ(-.049f),hinges[i]);
        }
        seen=seenSide=false;
        silver.SetShaderParameter(Word.Of("side_gain"),0f);
        silver.SetShaderParameter(Word.Of("glint"),0f);
    }
    void ReflectDoor(Camera3D camera,Atmosphere air,bool preview)
    {
        if((camera.CullMask&Outside)==0||air.Quality<2){
            if(seenSide)silver.SetShaderParameter(Word.Of("side_gain"),0f);
            seenSide=false;return;
        }
        var body=Bulkhead.GlobalTransform;
        var local=body.AffineInverse()*camera.GlobalPosition;
        int side=local.X<0?-1:1;
        var center=body*V(side*rightGlass.X,rightGlass.Y,rightGlass.Z);
        var outward=body.Basis*V(side,.033f,0).Normalized();
        var to=center-camera.GlobalPosition;
        float dist=to.Length();
        float incidence=-to.Dot(outward)/Max(.001f,dist);
        bool show=dist<17&&incidence>.13f&&to.Dot(camera.GlobalBasis.Z)<.085f
            &&(camera.IsPositionInFrustum(center)||dist<2.1f);
        if(!show){
            if(seenSide)silver.SetShaderParameter(Word.Of("side_gain"),0f);
            seenSide=false;return;
        }
        Vector3 direction=to.Normalized().Bounce(outward);
        bool jump=!seenSide||previousDoor!=side||direction.Dot(-reflectingSide.GlobalBasis.Z)<.999f||
            center.DistanceSquaredTo(reflectingSide.GlobalPosition)>4;
        if(!jump&&++sideCount<(preview?6:air.Quality==3?1:2))return;
        seenSide=true;sideCount=0;previousDoor=side;
        reflectingSide.Environment=air.Optic;
        float fov=Lerp(43f,107f,S(4.64f,.08f,dist));
        reflectingSide.Fov=fov;
        float halfY=Tan(fov*Deg*.5f);
        Basis slope=M.Frame(direction,Abs(direction.Y)>.95f?body.Basis.X:Y);
        reflectingSide.GlobalTransform=new(slope,center+outward*.059f);
        silver.SetShaderParameter(Word.Of("side_axis"),slope);
        silver.SetShaderParameter(Word.Of("side_extent"),new Vector2(.375f/halfY,-.5f/halfY));
        silver.SetShaderParameter(Word.Of("side_gain"),.887f*side*S(17,9,dist)*S(.13f,.365f,incidence));
        skySide.RenderTargetUpdateMode=Update.Once;
    }
    /// <param name="returns">Wing mirrors that the driver can see, a bit for each side.</param>
    public void Glass(Camera3D camera,Atmosphere air,float sweep,float crush,bool preview,int returns=0)
    {
        Axles.Detail(camera);Bogie.Detail(camera);
        BarrelReflection(camera,air,preview,returns);
        ReflectWing(camera,air,crush,preview);
        ReflectDoor(camera,air,preview);
        sweep=Max(.049f,sweep);
        for(int i=0;i<2;i++){
            if(Remains?.Active!=true)washers[i].Transform=new(frontTilt*RZ(-sweep),hinges[i]);
        }
        var body=Bulkhead.GlobalTransform;
        var center=body*panePoint;
        var eye=center-camera.GlobalPosition;
        var n=body.Basis*normal;
        float dist=eye.Length();
        bool show=(camera.CullMask&Outside)!=0&&dist<70&&air.Quality>0&&eye.Dot(n)<-.17f&&eye.Dot(camera.GlobalBasis.Z)<0;
        if(!show){
            if(seen)silver.SetShaderParameter(Word.Of("glint"),0f);
            seen=false;return;
        }
        Vector3 direction=eye.Normalized().Bounce(n);
        bool jump=!seen||direction.Dot(-lookingGlass.GlobalBasis.Z)<.997f||center.DistanceSquaredTo(lookingGlass.GlobalPosition)>13;
        if(!jump&&++tickGlass<(preview?7:air.Quality==3?1:air.Quality==2?2:4))return;
        seen=true;tickGlass=0;
        lookingGlass.Environment=air.Optic;
        lookingGlass.CullMask=1|16|1024|Return|Stratus.Veil|(preview?Fine:0);
        float fov=44+41*S(9,1,dist);
        lookingGlass.Fov=fov;
        float halfY=Tan(fov*Deg*.5f);
        Basis slope=M.Frame(direction,Abs(direction.Y)>.95f?body.Basis.X:Y);
        lookingGlass.GlobalTransform=new(slope,center+n*.07f);
        silver.SetShaderParameter(Word.Of("ref_axis"),slope);
        silver.SetShaderParameter(Word.Of("ref_extent"),new Vector2(.5f*.5625f/halfY,-.5f/halfY));
        silver.SetShaderParameter(Word.Of("glint"),.95f*S(70,49,dist));
        skyAbove.RenderTargetUpdateMode=Update.Once;
    }
}
