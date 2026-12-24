using Godot;
using System;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

public readonly record struct DriverInput(float Gas,float Brake,float Wheel,bool Parking=false);

public readonly record struct Clearance(float Offset=0,float Limit=100,bool Brake=false);

/// <summary>Rear axle bicycle model. Horizontal state is integrated on the plane, then sampled
/// against road grade and camber. A constrained unpowered bogie follows the moving fifth wheel.</summary>
public sealed partial class Dynamics
{
    readonly Route route;
    internal bool OnStand;
    internal Route SurfaceBelow=>OnStand||Wreck!=null?null:route;
    public Garage Build {get;private set;}
    public TruckSpec Truck=>Catalog.Vehicle(Build.Tractor);
    public float Bogie=>Catalog.PivotRear[(int)Build.Trailer];
    public float TotalMass=>Truck.Mass+5500+Catalog.Tons[(int)Build.Trailer]*1000;
    public float S, Offset, HeadingAngle, TrailAngle, TrailS, TrailOffset;
    public float Distance, TrailerDistance, Velocity, Steer, Rpm, Gas, Brake, Acceleration, Lateral, GearTime;
    public float Pitch, Roll, Vertical, BodyBounce, RoadFeedback;
    public int Gear,Changes,BrakeHiss,Contacts;
    public float Speed=>Abs(Velocity)*3.6f;
    public bool EngineRunning=true,Reverse,Handbrake,Autodrive;
    public bool Left,Right,Hazard,FlashOn;
    public bool Ramps {get;private set;}
    public bool Branch {get;private set;}
    public void TakeRamps(bool enable) { Ramps=enable; }
    public float FlashPhase;
    public float Cruise=84;
    public float CurrentGoal;
    public Transform3D Pose,TrailerPose;
    public float WheelAngle=>Steer*18.6f;
    public Vector3 King=>Pose*V(0,Truck.Hitch,Truck.Kingpin);
    public Vector3 FrontAxle=>Pose*V(0,0,-Truck.Base);
    public float FrontS=>Route.Mod(S+Truck.Base);
    public float Articulation=>Rad(HeadingAngle-TrailAngle);
    Vector3 rear,trailer,previousKing;
    float motorTarget,clutch,wait,lowV,rollVel,pitchVel,heaveVel;
    float bounceClock,brakeTank;
    static readonly float[] Ratios=[14.88f,11.73f,9.24f,7.28f,5.75f,4.53f,3.57f,2.81f,2.21f,1.74f,1.37f,1.07f,.84f];
    public Dynamics(Route path,Garage truck)
    {
        route=path;Build=truck;
        Reset(Route.Start);
    }
    public void Reset(float pos,float velocity=0,float lane=float.NaN)
    {
        if(Impacted)EngineRunning=true;
        var q=route.Sample(pos);
        S=q.S;Offset=float.IsFinite(lane)?lane:q.Lane;
        var link=Spur.At(q);
        Branch=link.Active&&Offset>q.Half;
        rear=Spur.Position(q,Offset);HeadingAngle=Yaw(q.F);
        if(Branch)HeadingAngle=RampYaw(q);
        Pose=PoseAt(q,Offset,HeadingAngle,Truck.Base);
        TrailS=Route.Mod(S-Bogie-Truck.Kingpin);
        var b=route.Sample(TrailS);
        trailer=Spur.Position(b,Branch?Spur.At(b).Center:Offset);TrailAngle=Yaw(b.F);
        Follow(0,true);
        Velocity=velocity;Steer=0;Distance=TrailerDistance=0;
        Gear=1;
        while(Gear<Ratios.Length&&Rev(velocity,Gear)>1620)Gear++;
        Rpm=EngineRunning?Max(590,Rev(velocity,Gear)):0;
        Acceleration=Lateral=GearTime=clutch=wait=0;Gas=Brake=0;
        Pitch=Roll=Vertical=heaveVel=rollVel=pitchVel=BodyBounce=RoadFeedback=0;
        Reverse=Handbrake=Hazard=Right=Left=false;FlashPhase=0;
        lowV=0;ResetImpact();
    }
    public void Configure(Garage build){Build=build;Reset(S,Velocity);}
    public void Pilot(bool value)
    {
        Autodrive=value;
        if(Impacted){Autodrive=false;return;}
        if(value){EngineRunning=true;Handbrake=Reverse=false;}
    }
    public void Direction()
    {
        if(Speed>2)return;
        Autodrive=false;Reverse=!Reverse;Gear=1;Changes++;
    }
    public void Signal(int dir)
    {
        if(dir==0)Hazard=!Hazard;
        if(dir<0){Left=!Left;Right=false;Hazard=false;}
        if(dir>0){Right=!Right;Left=false;Hazard=false;}
        FlashPhase=0;
    }
    Transform3D PoseAt(in Section q,float side,float yaw,float baseLength)
    {
        Vector3 p=Spur.Position(q,side,-.021f);
        var f=Heading(yaw);
        var front=q.S+baseLength*Cos(Rad(Yaw(q.F)-yaw));
        var b=route.Sample(front);
        var pos=p+f*baseLength;
        var end=Spur.Position(b,(pos-b.O).Dot(b.R),-.021f);
        f=(f+Y*((end.Y-p.Y)/baseLength)).Normalized();
        return new(Frame(f,q.U),p);
    }
    void Follow(float delta,bool initial)
    {
        Vector3 target=King;
        // The displacement integrated by the hinge lives at hitch height.
        // Projecting the lower bogie back up using a new road normal every tick
        // injects a lateral drift on banked curves, even with no forward motion.
        Vector3 forward=initial?Flat(target-trailer):Heading(TrailAngle)*Bogie+Flat(target-previousKing);
        previousKing=target;
        float current=HeadingAngle;
        float heading=forward.LengthSquared()>1?Yaw(forward):current;
        TrailAngle=current+Math.Clamp(Rad(heading-current),-1.28f,1.28f);
        Vector3 dir=Heading(TrailAngle),old=trailer;
        trailer=target-dir*Bogie;
        TrailS=route.Project(trailer,S-Truck.Kingpin-Bogie*Cos(Articulation));
        var b=route.Sample(TrailS);
        TrailOffset=(trailer-b.O).Dot(b.R);
        var at=Spur.Position(b,TrailOffset,-.021f);
        float grade=(target.Y-Truck.Hitch-at.Y)/Bogie;
        var basis=Frame((dir+Y*grade).Normalized(),b.U.Lerp(Pose.Basis.Y,.17f).Normalized());
        TrailerPose=new(basis,target-basis.Y*Truck.Hitch);
        trailer=TrailerPose*V(0,0,Bogie);
        TrailOffset=(trailer-b.O).Dot(b.R);
        if(!initial)TrailerDistance+=Flat(trailer-old).Dot(dir);
    }
    static float Rev(float speed,int gear)=>Abs(speed)*Ratios[gear-1]*3.05f*(60/(Tau*VehicleArt.Radius));
    void Shift(int count)
    {
        Gear=Math.Clamp(Gear+count,1,Ratios.Length);
        GearTime=.36f;wait=.76f;Changes++;
    }
    void Automatic(float dt)
    {
        GearTime=Max(0,GearTime-dt);wait=Max(0,wait-dt);
        if(!EngineRunning){Rpm=Damp(Rpm,0,6.6f,dt);clutch=0;return;}
        if(Reverse)Gear=1;
        float connected=Rev(Velocity,Gear);
        float start=590+Gas*585;
        if(!Reverse&&wait<=0){
            if(connected>1480+Gas*287&&Gear<Ratios.Length)Shift(Gear<7&&Gas>.57f?2:1);
            else if(Gear>1&&connected<790+Gas*119)Shift(connected<646&&Gear>2?-2:-1);
        }
        clutch=S(.31f,.02f,GearTime)*Sat(Rpm*.0033f);
        motorTarget=Lerp(start,Max(610,Rev(Velocity,Gear)),S(490,1200,connected));
        if(GearTime>.115f)motorTarget=Lerp(660,motorTarget,.63f);
        if(Handbrake&&Speed<.5f)motorTarget=610+Gas*1520;
        Rpm=Damp(Rpm,Math.Clamp(motorTarget,550,2310),10.7f,dt);
    }
    float RampYaw(in Section q)
    {
        Section before=route.Sample(q.S-1.6f),after=route.Sample(q.S+1.6f);
        return Yaw(Spur.Position(after,Spur.At(after).Center)-Spur.Position(before,Spur.At(before).Center));
    }
    DriverInput Guidance(Clearance traffic)
    {
        float speed=Abs(Velocity);
        float look=5.8f+speed*.81f;
        float k=route.Curve(S+look*.5f);
        float laneShift=Math.Clamp(k*Bogie*Bogie*.22f,-.21f,.21f);
        var dest=route.Sample(S+look);
        var turnout=Spur.At(dest);
        bool ramp=(Branch||Ramps&&!Spur.At(route.Sample(S)).Separate)&&turnout.Active&&!InTest;
        float offset=(InTest?TestLane(dest):dest.Lane)+traffic.Offset+laneShift;
        if(ramp){
            offset=turnout.Aim(dest.Lane);
            if(!Branch&&turnout.Sign<0&&turnout.Depth>=0)offset=dest.Lane;
        }
        Vector3 aim=Spur.Position(dest,offset);
        var delta=Flat(aim-rear);
        float error=Rad(Yaw(delta)-HeadingAngle);
        float aimSteer=Atan2(2*Truck.Base*Sin(error),Max(3,delta.Length()));
        float clamp=MaxSteer(speed);
        float curvature=Abs(k);
        for(int i=1;i<=5;i++)curvature=Max(curvature,Abs(route.Curve(S+i*(11+speed*.29f))));
        float curve=sqrtSafe(1.86f/(curvature+.00003f));
        float region=route.Sample(S).Area switch{Region.Autobahn=>32,Region.Alps=>25,Region.Fjord=>22,Region.Village=>16.7f,_=>14.5f};
        if(Route.Depth(Route.Streets,S)>-61)region=11.9f;
        if(ramp&&turnout.Depth>-124)region=turnout.Number==1?17.2f:turnout.Depth>127?11.31f:14.81f;
        if(InTest)region=33.5f;
        float target=InTest?TestSpeed>0?TestSpeed+.08f:31:Min(Min(Cruise/3.6f,region),Min(curve,traffic.Limit));
        if(traffic.Brake)target=0;
        CurrentGoal=target;
        float drive=(target-speed)*.64f+.31f+Pose.Basis.Z.Y*(-4.5f);
        return new(traffic.Brake?0:Sat(drive),traffic.Brake?1:Sat(-drive*.34f),Math.Clamp(aimSteer/clamp,-1,1));
    }
    static float sqrtSafe(float x)=>Sqrt(Max(0,x));
    static float MaxSteer(float speed)=>.624f/(1+.049f*speed+.0133f*speed*speed);
    static void Spring(ref float position,ref float rate,float target,float stiffness,float damping,float dt)
    {
        rate+=((target-position)*stiffness-rate*damping)*dt;
        position+=rate*dt;
    }
}
