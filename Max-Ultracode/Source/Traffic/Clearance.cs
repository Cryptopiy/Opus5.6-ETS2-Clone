using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

public sealed partial class Dynamics
{
    public int Scrapes;
    /// <summary>Closing speed of the last touch, for the sound.</summary>
    public float Thud;
    float thump;
    public void Contact(float movement,float pace,float force,float away=0)
    {
        if(InTest||Impacted)return;
        if(thump<.1f&&force>1.17f){Scrapes++;thump=.51f;Thud=force;}
        Velocity=pace;
        Steer*=.35f;
        pitchVel-=Math.Clamp(force*.028f,0,.392f);
        rollVel-=Math.Clamp(away*.4f,-.3f,.3f);
        Gear=1;while(Gear<Ratios.Length&&Rev(Velocity,Gear)>1550)Gear++;
        if(Abs(movement)+Abs(away)<.001f)return;
        S=Route.Mod(S+movement);
        Section q=route.Sample(S);
        Offset=Math.Clamp(Offset+away,q.Split>.6f?1.693f:-q.Half+1.53f,q.Half-1.534f);
        Pose=PoseAt(q,Offset,HeadingAngle,Truck.Base);
        rear=Pose.Origin;
        Distance+=movement;
        Follow(0,false);
    }
}

public sealed partial class Flow
{
    public int Collisions;
    public float NearSide=99;
    public bool Trace;
    // Test the two bodies against the road user's swept interval in the curved road frame.
    // In a merge, longitudinal overlap in two different lanes is normal.
    float PlayerSide(Dynamics car,float d,in Section q)
    {
        float hitch=-car.Truck.Kingpin;
        if(d>hitch)return (car.Pose*V(0,0,-d)-q.O).Dot(q.R);
        return (car.TrailerPose*V(0,0,hitch-d)-q.O).Dot(q.R);
    }
    public void CheckTouches(Dynamics car)
    {
        if(car==null||car.InTest)return;
        if(Event&&Abs(car.S-Route.Incident)<147){
            foreach(var obstruction in Closure.Cars){
                var spec=Fleet.Size(obstruction.Kind);
                float d=Route.Diff(obstruction.S,car.S);
                if(Abs(d)>27)continue;
                Touch(car,d,1,spec.Width*.5f+.037f,-spec.Front,spec.End,null,obstruction);
            }
            float sign=Route.Incident-73-car.S;
            if(Abs(sign)<24)Touch(car,sign,1,.97f,1.52f,1.24f,null,new(Route.Incident-73,.89f,0,Vehicle.Panel));
        }
        foreach(var other in Away)if(Abs(other.Along)<35)
            Touch(car,Route.Diff(other.S,car.S),1,other.Width*.5f,other.Front,other.Tail,other,default);
        if(car.Offset>2.31f)return;
        foreach(var other in Toward)if(Abs(other.Along)<35)
            Touch(car,Route.Diff(other.S,car.S),-1,other.Width*.5f,other.Front,other.Tail,other,default);
    }
    void Touch(Dynamics car,float center,int sign,float width,float front,float rear,Traveller other,Stopped stationary)
    {
        float tractor=MaxFront(car),trailer=MinRear(car);
        float start=center-(sign==1?rear:front),end=center+(sign==1?front:rear);
        float lo=Max(start,-trailer),hi=Min(end,tractor);
        if(lo>hi)return;
        float clear=100,direction=0;
        for(float t=lo;;t=Min(hi,t+1.55f)){
            var q=route.Sample(car.S+t);
            float ourSide=PlayerSide(car,t,q);
            float theirSide=other!=null?Offset(other,q,sign*(t-center)/Max(4,other.Velocity)):
                q.Lane+stationary.Offset-Sin(stationary.Turn)*(t-center);
            float gap=Abs(ourSide-theirSide)-width-1.217f;
            if(gap<clear){clear=gap;direction=Sign(ourSide-theirSide);}
            if(t>=hi-.001f)break;
        }
        NearSide=Min(NearSide,clear);
        if(clear>-.038f)return;
        float speed=car.Velocity,opponent=other?.Velocity*sign??0;
        float force=Abs(speed-opponent);
        Collisions++;
        if(Trace&&Collisions<10)GD.Print($"Hit {car.S:F1}, overlap {clear:F2}, man {car.Offset:F2} m {car.Speed:F1} km/h, along {center:F2} other {other?.Kind} {opponent:F1}");
        bool side=hi-lo>Max(.89f,.051f*force);
        if(side||start>0||speed<0||opponent>speed)Mark(car,center,sign,other,stationary,lo,hi,direction,-clear,force,side,start>0);
        if(side){
            float spread=Min(.41f,-clear+.024f);
            car.Contact(0,speed*.86f,Max(1.7f,Abs(speed)*.21f),direction*spread);
        }else if(start>0){
            float pace=Max(0,Min(speed,opponent)*.84f);
            car.Contact(-Min(1.77f,tractor-start+.048f),pace,force);
        }else if(speed<0){
            car.Contact(Min(1.48f,trailer+end+.045f),0,force);
        }
        if(other!=null&&(!side||other.Dir<0)){
            other.Velocity=Min(Max(0,speed*sign),other.Velocity)*.72f;
            other.Acceleration=-3;other.BrakeAlert=.79f;
            if(start<0&&!side){
                float shift=Min(2.16f,trailer+end+.035f);
                other.S=Route.Mod(other.S-shift);other.Along-=shift*sign;
            }
        }
    }
}

public readonly record struct Stopped(int S,float Offset,float Turn,Vehicle Kind);
public sealed partial class Closure
{
    /// <summary>Prints of the player on the parked cars, the counter tells when to show them.</summary>
    public static readonly Bruise[] Dents=new Bruise[4];public static int Marks;
    public static readonly Stopped[] Cars=[
        new(Route.Incident-39,.573f,.121f,Vehicle.Police),
        new(Route.Incident-2,.487f,-.131f,Vehicle.DamageCar),
        new(Route.Incident+3,.851f,-.117f,Vehicle.DamageVan),
        new(Route.Incident+23,1.26f,-.124f,Vehicle.Police)];
}
