using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.VehicleArt;
namespace Kammweg;

public sealed partial class Director
{
    // Clamp a tracking arm to the section of a bore or the shoulder. This also
    // shortens the arm before its tip meets the arch of a portal.
    public Flow RoadUsers;
    float Clearance(in Section q,float side,float floor)
    {
        if(RoadUsers==null||car.InTest)return floor;
        // A wide, continuous buffer keeps a tracking camera clear of high-sided vehicles.
        foreach(var group in new[]{RoadUsers.Away,RoadUsers.Toward}){
            foreach(var who in group){
                float along=Route.Diff(who.S,q.S)*who.Dir;
                if(Abs(along)>72)continue;
                float lateral=Abs(RoadUsers.Offset(who,q,.18f)-side)-who.Width*.5f;
                if(lateral>2.66f)continue;
                float gap=Max(who.Size.Front-along,along-who.Tail);
                float longitudinal=1-S(3.76f,who.Dir<0?48:25,gap);
                float margin=(1-S(.756f,2.66f,lateral))*longitudinal;
                float headroom=Fleet.Long(who.Kind)?4.08f:who.Size.Height;
                floor=Max(floor,(headroom+.608f)*margin);
            }
        }
        return floor;
    }
    float overlook,tick;
    // A van in the next lane must not stand between the lens and the trailer. Climb until the
    // sight line to the tail lamps passes over its roof, and come down slowly as it drops away.
    Vector3 Overlook(Vector3 eye,float tail)
    {
        float want=0;
        if(RoadUsers!=null&&!car.InTest){
            var rear=car.TrailerPose*V(0,1.62f,tail);
            float s0=route.Project(eye,car.S),s1=route.Project(rear,car.S),span=Route.Diff(s1,s0);
            var q0=route.Sample(s0);var q1=route.Sample(s1);
            float x0=(eye-q0.O).Dot(q0.R),x1=(rear-q1.O).Dot(q1.R);
            float y0=(eye-q0.O).Dot(q0.U),y1=(rear-q1.O).Dot(q1.U);
            if(span>4)foreach(var group in new[]{RoadUsers.Away,RoadUsers.Toward})foreach(var who in group){
                if(Abs(Route.Diff(who.S,s0))>60)continue;
                for(int end=0;end<2;end++){
                    float at=Route.Mod(who.S-(end==0?who.Size.Front:who.Tail)*who.Dir);
                    float t=Route.Diff(at,s0)/span;
                    if(t<-.4f||t>1.02f)continue;
                    float coming=S(-.4f,0,t);
                    t=Math.Clamp(t,0,.93f);
                    float gap=Abs(RoadUsers.Offset(who,route.Sample(at),.18f)-Lerp(x0,x1,t))-who.Width*.5f;
                    float roof=(Fleet.Long(who.Kind)?4.08f:who.Size.Height)+.42f;
                    float need=(roof-y1*t)/(1-t)-y0;
                    want=Max(want,Math.Clamp(need,0,6.8f)*(1-S(.5f,2.1f,gap))*coming);
                }
            }
        }
        overlook=tick<=0?want:Damp(overlook,want,want>overlook?2.4f:.85f,tick);
        return eye+Y*overlook;
    }
    Vector3 KeepClear(Vector3 eye,float floor=.57f)
    {
        float s=route.Project(eye,car.S);
        var q=route.Sample(s);
        float offset=(eye-q.O).Dot(q.R);
        float rise=(eye-q.O).Dot(q.U);
        floor=Clearance(q,offset,floor);
        var spur=Spur.At(q);
        int tunnel=Route.Find(Route.Tunnels,s,17);
        if(tunnel>=0){
            float opacity=S(-17,-2,Route.Tunnels[tunnel].Depth(s));
            float axis=tunnel==0?5.62f:0;
            float m=Math.Clamp(offset-axis,-4.07f,4.07f);
            float peak=2.614f+3.74f*Sqrt(1-m*m/21.7f);
            return eye.Lerp(q.P(axis+m,Math.Clamp(rise,Min(floor,peak-.03f),peak)),opacity);
        }
        float urban=S(-43,-9,Route.Depth(Route.Streets,s));
        if(urban>0){
            float sideLimit=q.Line-.33f;
            float clear=6.47f;
            float target=Math.Clamp(offset,-sideLimit,sideLimit);
            eye+=q.R*(target-offset)*urban*(1-S(clear,clear+5.25f,rise));
        }
        float lateral=Abs(offset);
        if(car.Branch&&spur.Active){
            float road=spur.Floor(offset);
            if(spur.Lift>1.3f)road=Max(road,spur.Lift-.55f);
            return eye+q.U*Max(0,road+floor-rise);
        }
        if(lateral<q.Half)return eye+q.U*Max(0,floor-rise);
        float above=relief.Sample(s,offset).Position.Y+floor;
        if(eye.Y<above)eye.Y=above;
        if(Route.Depth(Route.Bridges,s)>0||q.Area==Region.Fjord)eye.Y=Max(.514f,eye.Y);
        return eye;
    }
    void Tripod()
    {
        sideTime=0;
        float headway=car.InTest?Max(6,Min(55,Route.Diff(Route.Impact,car.S)-14)):Max(53,3.55f*car.Velocity);
        float place=Route.Mod(car.S+headway);
        var q=route.Sample(place);
        var spur=Spur.At(q);
        bool inBore=Route.Find(Route.Tunnels,place,10)>=0;
        bool branch=car.Branch&&spur.Active;
        float at=branch?spur.Center+Spur.Width-.417f:q.Half+(inBore?-.381f:.29f);
        float above=inBore?1.54f:1.393f;
        fixedPoint=Spur.Position(q,at,above);
        if(!branch&&!inBore)fixedPoint=KeepClear(fixedPoint,1.31f);
        var look=route.Sample(place-22.15f);
        var aim=Spur.Position(look,branch?Spur.At(look).Aim(look.Lane):look.Lane,1.816f);
        locked=M.Frame((aim-fixedPoint).Normalized(),Y);
    }
    public void Track(bool active)
    {
        AutoPan=active;
        if(Kind==Viewpoint.Roadside&&!active){
            locked=lens.GlobalBasis;turn=tilt=horizontal=vertical=0;
        }
    }
    void Position(Vector3 from,Basis axes,float fov,float near=.054f)
    {
        lens.Near=near;lens.Fov=Math.Clamp(fov/zoom,6.43f,104);
        lens.GlobalTransform=new(axes.Orthonormalized(),from);
    }
    void Look(Vector3 from,Vector3 target,float fov,Vector3 up=default,bool manual=true)
    {
        var heading=target-from;
        if(heading.LengthSquared()<.0001f)return;
        var axis=M.Frame(heading.Normalized(),up==default?Y:up);
        if(manual)axis=axis*RY(Heading)*RX(tilt);
        Position(from,axis,fov);
    }
    void Place()
    {
        var pose=car.Pose;
        var cabPose=unit.Bulkhead.GlobalTransform;
        lens.CullMask=WorldMask|Outside|Load;
        float tail=Catalog.Tail[(int)car.Build.Trailer];
        switch(Kind){
            case Viewpoint.Seat:
                cab.Position(lens,Heading,tilt,lean,Math.Clamp(CabFov/zoom,13,83));
                break;
            case Viewpoint.Follow:
            {
                var joint=car.TrailerPose;
                var reference=M.Frame((-pose.Basis.Z).Lerp(-joint.Basis.Z,.57f).Normalized(),Y);
                var pivot=joint*V(0,2.411f,3.25f);
                float d=(tail+8.67f)*range;
                float angle=-.236f+Heading;
                float pitch=Math.Clamp(.157f-tilt-.057f*S(-55,-27,Route.Depth(Route.Tunnels,car.S)),-.08f,1.217f);
                var offset=V(Sin(angle)*Cos(pitch),Sin(pitch),Cos(angle)*Cos(pitch))*d;
                float fov=42.7f;
                var origin=Overlook(Travelling(pivot+reference*offset,pivot,ref fov,.934f),tail);
                var target=pose*V(-.13f,2.355f,-4.22f);
                target=target.Lerp(pivot,S(.23f,1.58f,Abs(Rad(Heading))));
                Framed(origin,target,fov,reference*offset);
                break;
            }
            case Viewpoint.Lead:
            {
                var pivot=pose*V(0,1.876f,.34f);
                float d=18.41f*range,angle=-2.793f+Heading;
                float pitch=Math.Clamp(.104f-tilt,-.083f,1.214f);
                var offset=V(Sin(angle)*Cos(pitch),Sin(pitch),Cos(angle)*Cos(pitch))*d;
                float fov=28;
                var origin=Travelling(pivot+pose.Basis*offset,pivot,ref fov,.59f);
                Framed(origin,pivot,fov,pose.Basis*offset);
                break;
            }
            case Viewpoint.Axle:
            {
                var arm=pose*V(1.775f*Side,.654f,-car.Truck.Base-1.228f);
                Look(arm,arm+pose.Basis*V(-Side*.045f,-.044f,1),57.6f,pose.Basis.Y);
                break;
            }
            case Viewpoint.Roof:
            {
                var eye=cabPose*V(-.011f,car.Truck.Height+.759f,.737f);
                Position(eye,cabPose.Basis*RY(Heading)*RX(-.195f+tilt),55.7f);
                break;
            }
            case Viewpoint.Roadside:
            {
                if(AutoPan){
                    var aim=pose*V(0,1.67f,-1.62f);
                    float len=aim.DistanceTo(fixedPoint);
                    float fov=Lerp(63,15,S(4,37,len));
                    Look(fixedPoint,aim,fov);
                }else Position(fixedPoint,locked*RY(Heading)*RX(tilt),23.56f);
                break;
            }
            case Viewpoint.Circle:
            {
                float angle=spin+Heading;
                float cradle=4.46f+1.53f*Sin(spin*.977f+4);
                float radius=(16.64f+4.81f*Abs(Cos(angle)))*range;
                float pitch=Math.Clamp(tilt,-1.1f,.29f);
                var pivot=car.TrailerPose*V(0,1.936f,(tail+car.Truck.Front)*.493f);
                var offset=V(Sin(angle)*Cos(pitch)*radius,cradle-1.916f-Sin(pitch)*radius,Cos(angle)*Cos(pitch)*radius);
                float bore=S(-51,-17,Route.Depth(Route.Tunnels,car.S));
                float street=S(-45,-8,Route.Depth(Route.Streets,car.S));
                float tight=Max(bore,.83f*street);
                offset.X*=1-.834f*tight;
                offset.Y+=Pow(Sin(angle),4)*Max(bore*2.868f,street*6.92f);
                float fov=32f+(13.8f+7*street+9*bore)*Sin(angle)*Sin(angle)+24*tight;
                var eye=Travelling(pivot+pose.Basis*offset,pivot,ref fov,1.08f);
                if(Abs(offset.Z)<10.3f&&Abs(offset.X)<2.47f)eye.Y=Max(pivot.Y+3.186f,eye.Y);
                Framed(eye,pivot,fov,pose.Basis*V(Sin(angle),0,Cos(angle)));
                break;
            }
            case Viewpoint.Free:
                Position(freePoint,RY(turn)*RX(tilt)*RZ(roll),38,.034f);
                break;
            case Viewpoint.Tail:
            {
                var t=car.TrailerPose;
                var origin=t*V(-2.864f,1.63f,tail+6.812f);
                Look(KeepClear(origin),t*V(-.18f,1.87f,tail-1.27f),39.7f,t.Basis.Y);
                break;
            }
            case Viewpoint.Impact:
            {
                // The tripod stands on the open side of every arrangement and pans after the wreck.
                var site=car.Site;
                var (at,aim,fov)=car.Hit switch{
                    Strike.Full=>(V(-8.7f,2.25f,.9f),V(0,1.6f,2.3f),52f),
                    Strike.Offset=>(V(5.6f,3.1f,-8.2f),V(-.2f,1.35f,2f),47f),
                    Strike.Oblique=>(V(9.8f,3.8f,-4.6f),V(1.2f,1.3f,1.2f),46f),
                    _=>(V(9.6f,2.7f,-15f),V(0,1.4f,1f),47f)};
                if(car.Wreck is {Struck:true} w){
                    var front=w.TractorPose*V(0,1.4f,w.Datum+2.2f);
                    var start=V(0,1.4f,2.2f);
                    aim+=(front-start)*V(.85f,.2f,.85f);
                    // Forty tons against the foundation: the tripod trembles for half a second.
                    float t=w.Since,shock=Sat(w.Entry/25)*S(0,.018f,t)*Exp(-t*6.5f)*(car.Hit==Strike.Glance?.3f:1);
                    at+=V(Sin(t*151),Sin(t*173+1),Sin(t*127+2))*(.014f*shock);
                    aim+=V(Sin(t*139+3)+.5f*Sin(t*67),Sin(t*167)+.6f*Sin(t*79+2),Sin(t*119+1))*(.075f*shock);
                }
                Look(site*at,site*aim,fov);
                break;
            }
        }
        lens.CullMask|=Lens;
    }
}
