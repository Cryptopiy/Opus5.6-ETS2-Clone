using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.VehicleArt;
namespace Kammweg;

public enum Viewpoint { Seat, Follow, Lead, Axle, Roof, Roadside, Circle, Free, Tail, Impact }

/// <summary>Camera movement is clocked independently of truck dynamics. A frozen
/// photograph can still be reframed and a slow truck can be followed at full speed.</summary>
public sealed partial class Director
{
    readonly Camera3D lens;
    readonly Route route;
    readonly Rig unit;
    readonly Dynamics car;
    readonly Cabin cab;
    readonly Landscape relief;
    public Viewpoint Kind {get;private set;}
    public bool Inside=>Kind==Viewpoint.Seat;
    public bool Drone=>Kind==Viewpoint.Free;
    public static readonly string[] Names={"Из кабины","За фурой","Спереди","У колеса","На крыше",
        "У дороги","Облёт","Свободная","У прицепа","У барьера"};
    public static readonly float[] Speeds={.35f,.83f,1.8f,4f,9f,18f,34f,67f};
    public int Speed=4;
    public float Rate=1, Sensitivity=1, CabFov=Cabin.DefaultFov;
    public bool AutoPan=false;
    public bool CloseUp,Window,Rearward;
    public int Side=-1;
    public float SpeedMs=>Speeds[Speed];
    float horizontal,vertical,turn,tilt;
    float focal=1,zoom=1,lean,outYaw,height;
    float spin,age,roll,bank,wantRange,range;
    float sideTime;
    Vector3 fixedPoint,freePoint,anchor;
    Vector2 pan;
    Basis locked;
    bool fresh;
    public Vector3 Target=>car.Pose*V(0,1.9f,-1.7f);
    public float Heading=>turn+outYaw;
    public float Lean=>lean;
    public float Zoom=>zoom;
    public Director(Camera3D camera,Route path,Dynamics driver,Cabin interior,Rig vehicle,Landscape land)
    {
        lens=camera;route=path;car=driver;cab=interior;unit=vehicle;relief=land;
        Select(Viewpoint.Seat);
    }
    public void Select(Viewpoint kind)
    {
        bool depart=Inside||Drone;
        bool repeat=kind==Kind;
        Kind=kind;
        Centre(true);
        ResetOrbit();
        age=0;fresh=true;
        if(kind==Viewpoint.Roadside)Tripod();
        if(kind==Viewpoint.Free){
            if(depart||repeat||lens.GlobalPosition.DistanceSquaredTo(Target)>220*220){
                freePoint=car.Pose*V(-4.84f,2.351f,-12.1f);
                Face(Target);
            }else{
                freePoint=lens.GlobalPosition;
                Face(freePoint-lens.GlobalBasis.Z);
                zoom=focal=38/lens.Fov;
            }
        }
        if(kind==Viewpoint.Impact&&!car.InTest){Kind=Viewpoint.Roadside;Tripod();}
    }
    void ResetOrbit()
    {
        spin=-2.583f;
        anchor=car.Pose.Origin;
        pan=Vector2.Zero;
    }
    public void Centre(bool cut=false)
    {
        horizontal=vertical=bank=0;
        focal=1;Window=Rearward=CloseUp=false;
        wantRange=1;
        if(Drone)Face(Target);
        if(Kind==Viewpoint.Circle)spin=-2.583f;
        if(cut){
            turn=horizontal;tilt=vertical;outYaw=lean=roll=height=0;
            zoom=focal;range=1;
        }
    }
    void Face(Vector3 target)
    {
        var v=(target-freePoint).Normalized();
        turn=horizontal=Yaw(v);
        tilt=vertical=Asin(Math.Clamp(v.Y,-1,1));
    }
    public void SetFree(in Transform3D view,float fov)
    {
        Select(Viewpoint.Free);
        freePoint=view.Origin;
        Face(freePoint-view.Basis.Z);
        focal=zoom=Math.Clamp(38/fov,.46f,5.25f);
    }
    public void Mouse(Vector2 delta)
    {
        if(delta.LengthSquared()>2200*2200)return;
        float gain=Sensitivity*.00315f/Max(1,zoom);
        horizontal-=delta.X*gain;vertical-=delta.Y*gain;
        if(Inside)horizontal=Math.Clamp(horizontal,-2.873f,2.914f);
        float maxElevation=Inside?1.248f:1.524f;
        vertical=Math.Clamp(vertical,-maxElevation,maxElevation);
        if(Kind==Viewpoint.Roadside&&AutoPan){
            locked=lens.GlobalBasis;AutoPan=false;
        }
    }
    public void Optical(float delta,bool dolly=false)
    {
        if(dolly&&(Kind==Viewpoint.Follow||Kind==Viewpoint.Lead||Kind==Viewpoint.Circle)){
            wantRange=Math.Clamp(wantRange*Exp(-delta*.076f),.61f,2.94f);
            return;
        }
        focal=Math.Clamp(focal*Exp(delta*.109f),Inside?.766f:.474f,5.25f);
    }
    public void SetSpeed(int delta)=>Speed=Math.Clamp(Speed+delta,0,Speeds.Length-1);
    public Vector3 Movement;
    public Vector2 Arrow;
    public float Twist,Multiplier=1,Elevate;
    public void ClearInput()
    {
        Movement=Vector3.Zero;Twist=Elevate=0;Arrow=Vector2.Zero;
        Window=CloseUp=Rearward=false;
    }
    public void Frame(float seconds,float rolling)
    {
        float dt=Math.Clamp(seconds,0,.063f);
        age+=dt;
        if(Arrow.LengthSquared()>.01f)Mouse(Arrow*dt*424);
        float response=Damping(17,dt);
        tick=fresh?0:dt;
        if(fresh){response=1;fresh=false;}
        turn=Lerp(turn,horizontal,response);
        tilt=Lerp(tilt,vertical,response);
        lean=Lerp(lean,Inside&&Window?1:0,Damping(12,dt));
        outYaw=Lerp(outYaw,Rearward?(Inside?2.492f:PI):Inside&&Window?2.883f:0,Damping(9.71f,dt));
        if(lean<.0004f&&!Window)lean=0;
        if(!Window&&!Rearward&&Abs(outYaw)<.0004f)outYaw=0;
        if(Abs(horizontal)<.00001f&&Abs(turn)<.00008f)turn=0;
        if(Abs(vertical)<.00001f&&Abs(tilt)<.00008f)tilt=0;
        zoom=Lerp(zoom,focal*(CloseUp?2.413f:1),Damping(11,dt));
        height=Math.Clamp(height+Elevate*dt*.154f,-.175f,.193f);
        range=Lerp(range,wantRange,response);
        if(Drone){
            bank=Math.Clamp(bank+Twist*dt*.712f,-1.274f,1.274f);
            roll=Lerp(roll,bank,response);
            var view=RY(turn)*RX(tilt)*RZ(roll);
            var travel=Movement.LimitLength()*dt*SpeedMs*Multiplier;
            freePoint+=view.X*travel.X+view.Z*travel.Z+Y*travel.Y;
        }
        if(Kind==Viewpoint.Circle)spin+=dt*Rate*.271f;
        if(Kind==Viewpoint.Roadside)sideTime+=rolling;
        cab.HeadHeight=height;
        cab.Tick(rolling,Inside,Heading);
        Place();
    }
    public void PoseForTest(float yaw,float pitch,float optical,bool leanOut)
    {
        turn=horizontal=yaw*Deg;tilt=vertical=pitch*Deg;
        zoom=focal=optical;
        Window=leanOut;lean=leanOut?1:0;outYaw=leanOut?2.883f:0;
        Place();
    }
}
