using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;
namespace Kammweg;

/// <summary>Two full-size sets for the title and configurator. The display model has
/// its own kinematic state, so the active trip is unchanged when looking in the garage.</summary>
public sealed partial class Backlot
{
    readonly Node3D root,terrace,bay;
    readonly Materials mats;
    readonly Dynamics stand;
    public Dynamics Stationary=>stand;
    readonly Rig unit;
    readonly Atmosphere sun;
    readonly Instances models;
    public bool Active=>root.Visible;
    public bool Inside {get;private set;}
    public float Angle,Elevation,Dolly=1;
    public int Framing;
    float clock;
    bool built;
    public readonly Transform3D Summit=new(RY(2.637f),V(4110,306,-1592));
    public readonly Transform3D Hangar=new(RY(2.791f),V(3840,411,-1540));
    public Backlot(Node3D owner,Route path,Streaming corridor,Materials surfaces,Atmosphere light,Rig rig)
    {
        models=corridor.Models;sun=light;unit=rig;mats=surfaces;stand=new Dynamics(path,rig.Trim){OnStand=true};
        root=new(){Name="Showroom",Visible=false};owner.AddChild(root);
        terrace=new(){Name="Overlook",Transform=Summit};root.AddChild(terrace);
        bay=new(){Name="Depot",Transform=Hangar,Visible=false};root.AddChild(bay);
        Overlook();
    }
    public void Show(bool indoor,Garage chosen)
    {
        Inside=indoor;
        root.Visible=true;bay.Visible=indoor;terrace.Visible=!indoor;
        if(!built&&indoor){Workshop();built=true;}
        sun.AzimuthOffset=indoor?.64f:-.711f;
        sun.Set(SkyMode.Variable,indoor?Hour.Afternoon:Hour.Morning,true);
        Refresh(chosen);
        Framing=0;Home();
    }
    public void Home(){Angle=Elevation=0;Dolly=1;}
    public void Refresh(Garage chosen)
    {
        stand.Configure(chosen);
        stand.Pose=Inside?Hangar:Summit;
        stand.TrailerPose=stand.Pose.TranslatedLocal(Z*stand.Truck.Kingpin);
        stand.EngineRunning=true;
        unit.Tick(0,stand,sun,1);
    }
    public void Leave()
    {
        root.Visible=false;
        sun.AzimuthOffset=0;
        Home();
    }
    public void Drag(Vector2 delta)
    {
        Angle-=delta.X*.0048f;Elevation=Math.Clamp(Elevation+delta.Y*.0049f,-.2f,.74f);
    }
    public void Wheel(float count){Dolly=Math.Clamp(Dolly*Exp(-count*.095f),.21f,1.52f);}
    public void Frame(float dt,Camera3D camera)
    {
        clock+=dt;
        var scene=Inside?Hangar:Summit;
        sun.Tick(dt,Route.Start,false);
        if(!Inside){
            sun.Sun.LightColor=C(0xffdaae);
            sun.World.TonemapExposure=.93f;
            sun.World.FogDensity=.000093f;
            sun.World.AmbientLightEnergy=.698f;
        }
        unit.Tick(dt,stand,sun,1);
        Vector3 eye,target;
        float fov;
        float skip=Sin(clock*.187f);
        if(Inside){
            (eye,target,fov)=Framing switch {
                1=>(V(-13.163f,3.791f,-6.43f),V(0,1.91f,1.47f),37.4f),
                2=>(V(-3.336f,.725f,-stand.Truck.Base-.673f),V(-.96f,.562f,-stand.Truck.Base-.295f),39.4f),
                3=>(V(-4.83f,3.54f,19.81f),V(-1.386f,2.1f,10.48f),35.2f),
                4=>(V(-2.913f,4.87f,-7.215f),V(.47f,3.328f,stand.Truck.Front+.94f),30.1f),
                _=>(V(-5.32f,1.28f,-13.746f),V(2.954f,1.93f,-1.03f),32.18f)};
            if(Framing==0&&Abs(Angle)>.0001f){
                var pivot=V(0,1.984f,3.47f);
                var b=RY(Angle);
                eye=pivot+b*(eye-pivot);
                var aim=pivot+b*(target-pivot);
                Vector3 side=Flat(eye-pivot).Normalized();
                float turn=S(.01f,.86f,Abs(Angle));
                target=aim.Lerp(pivot+side.Cross(Y)*2.71f,turn);
                fov+=turn*15.46f*Abs(side.X);
                eye.X=Math.Clamp(eye.X,-16.2f,16.2f);
                eye.Y=Math.Clamp(eye.Y+Elevation*10.51f,.272f,9.3f);
            }else if(Framing!=2){
                var pivot=Framing==3?V(0,1.77f,8.31f):Framing==4?V(0,2.86f,-3.9f):V(0,1.968f,2.97f);
                var b=RY(Angle);
                eye=pivot+b*(eye-pivot);
                eye.Y=Math.Clamp(eye.Y+Elevation*10.51f,.272f,9.3f);
                target=pivot+b*(target-pivot);
            }else{
                eye=target+RY(Math.Clamp(Angle,-.591f,1.098f))*(eye-target);
                eye.Y=Math.Clamp(eye.Y+Elevation*3.4f,.132f,3.88f);
            }
            fov*=Dolly;
        }else{
            eye=V(-4.657f+skip*.116f,1.044f+Sin(clock*.1461f)*.033f,-12.47f);
            target=V(2.959f,1.881f,-1.85f);
            fov=35.12f;
            var pivot=V(0,1.82f,-2.14f);
            eye=pivot+RY(Angle)*(eye-pivot)+Y*Elevation;
            target=pivot+RY(Angle)*(target-pivot);
            fov*=Dolly;
        }
        camera.CullMask=WorldMask|Load|Outside|Lens;
        camera.GlobalTransform=scene*new Transform3D(M.Frame((target-eye).Normalized(),Y),eye);
        camera.Near=.057f;
        float aspect=camera.GetViewport().GetVisibleRect().Size.Aspect();
        camera.Fov=2*Atan(Tan(fov*Deg*.5f)*Math.Clamp((16f/9)/aspect,1,1.67f))/Deg;
        if(Inside)BayLight(camera);
    }
    partial void Workshop();
    partial void BayLight(Camera3D camera);
}
