using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;
public sealed partial class Flow
{
    float Desired(Traveller u)
    {
        float s=u.S;
        bool large=Fleet.Large(u.Kind);
        float lane=u.TravelLane;
        float limit=Route.Area(s) switch{
            Region.Autobahn=>26.4f+5.73f*lane,
            Region.Harbour=>14.7f,
            Region.Alps=>22+Route.Divide(s)*(4.51f+5.24f*lane),
            Region.Fjord=>22.27f,
            _=>19.23f};
        if(large)limit=Min(limit,24.38f+lane*1.03f);
        if(u.Kind==Vehicle.Panel)limit=Min(limit,29.3f);
        float village=Route.Depth(Route.Streets,s);
        if(village>-172)limit=Lerp(limit,12.148f,S(-172,-12,village));
        float harbour=Route.Docks(s);
        if(harbour>.0f)limit=Lerp(limit,14.7f,harbour);
        float around=Max(Abs(route.Curve(s)),Max(Abs(route.Curve(s+u.Dir*31)),Abs(route.Curve(s+u.Dir*65))));
        float track=Min(limit,Sqrt((large?1.937f:2.619f)/Max(.0001f,around)));
        if(Event&&u.Dir>0)track=Lerp(track,Min(track,19.04f+2.38f*lane),Band(s,17677,17865,308));
        return track*u.Performance*Friction;
    }
    readonly record struct Leader(float Gap,float Speed);
    readonly record struct Opening(Leader Front,Traveller Behind,float Room,bool Clear);
    static bool TouchesPlayer(Traveller u,Dynamics car)
    {
        if(car==null||car.InTest||Abs(u.Along)>202)return false;
        if(car.Branch&&u.Dir>0){
            var link=Route.Interchanges[car.S<20700?0:1];
            if(car.S<link.B-87&&car.S>link.A+81)return false;
        }
        return true;
    }
    bool PlayerAt(int lane,Traveller u,Dynamics car)
    {
        if(!TouchesPlayer(u,car))return false;
        var q=route.Sample(car.S);
        // The protected spur ends before lateral clearance from the main
        // carriageway does. Reserve a place as far as the end of the taper,
        // including for traffic still making a lane change from the left.
        if(u.Dir>0&&lane==0){
            float deltaS=car.S-Route.Interchanges[car.S<20700?0:1].B;
            if(deltaS>=-87&&deltaS<122)return true;
        }
        var b=route.Sample(car.TrailS);
        var delta=Side(q,lane,u.Dir,Shift(car.S,u.Dir),0);
        var tail=Side(b,lane,u.Dir,Shift(car.TrailS,u.Dir),0);
        float front=car.Offset-Sin(Rad(car.HeadingAngle-Yaw(q.F)))*(car.Truck.Base+1.293f);
        float radius=u.Width*.5f+1.505f;
        return Abs(delta-car.Offset)<radius||Abs(tail-car.TrailOffset)<radius||Abs(delta-front)<radius;
    }
    // Until the two paths coincide allow a longitudinal run-in, on the
    // main road as well as on the slip. Cars already beside a lorry start
    // adjusting while they are still separated by a guardrail.
    static float Prepare(float gap,float speed,float headway,float station)
    {
        if(station<=19162||station>=22375)return gap;
        float reach=station-Route.Interchanges[station<20700?0:1].B;
        if(reach< -87||reach>=25)return gap;
        float allowance=.733f*S(25,-71,reach);
        return Lerp(gap,Max(gap,3.54f+speed*headway),allowance);
    }
    static bool Overlap(Traveller u,Traveller v)=>u.Covers(v.Lane)||u.Covers(v.To);
    static float MinRear(Dynamics car)=>Catalog.Tail[(int)car.Build.Trailer]+car.Truck.Kingpin;
    static float MaxFront(Dynamics car)=>car.Truck.Base+car.Truck.Tip;
    Leader Look(List<Traveller> stream,int index,Dynamics car)
    {
        var u=stream[index];
        float space=600,speed=100;
        for(int j=index+1;j<stream.Count;j++){
            var lead=stream[j];float d=lead.Along-u.Along;
            if(d>247)break;
            if(!Overlap(u,lead))continue;
            space=d-u.Front-lead.Tail;
            speed=lead.Velocity;
            break;
        }
        if(u.Along<0&&car!=null&&(PlayerAt(u.Lane,u,car)||u.Crossing&&PlayerAt(u.To,u,car))){
            float gap=-u.Along-u.Front-(u.Dir==1?MinRear(car):MaxFront(car));
            if(u.Dir==1&&(car.Branch||car.Offset>13.79f))gap=Prepare(gap,u.Velocity,u.Patience,car.S);
            if(gap<space){space=gap;speed=Max(0,car.Velocity*u.Dir);}
        }
        return new(space,speed);
    }
    Opening Adjacent(List<Traveller> stream,int index,int target,Dynamics car,bool soon)
    {
        var u=stream[index];
        Traveller after=null;float head=600,tail=600,quick=100;
        for(int j=index-1;j>=0;j--){
            var other=stream[j];float d=u.Along-other.Along;
            if(d>174)break;
            if(other.Covers(target)){
                tail=d-u.Tail-other.Front;
                after=other;
                break;
            }
        }
        for(int j=index+1;j<stream.Count;j++){
            var other=stream[j];float d=other.Along-u.Along;
            if(d>237)break;
            if(other.Covers(target)){
                head=d-u.Front-other.Tail;quick=other.Velocity;break;
            }
        }
        float follow=after?.Velocity??0;
        if(PlayerAt(target,u,car)){
            if(u.Along>0){
                float gap=u.Along-u.Tail-(u.Dir==1?MaxFront(car):MinRear(car));
                if(gap<tail){follow=Max(0,car.Velocity*u.Dir);tail=gap-6.64f-follow*1.03f;after=null;}
            }else{
                float gap=-u.Along-u.Front-(u.Dir==1?MinRear(car):MaxFront(car));
                if(gap<head){head=gap;quick=Max(0,car.Velocity*u.Dir);}
            }
        }
        bool frontFree=head>3.64f+u.Velocity*(soon?.69f:1.04f)+Max(0,u.Velocity-quick)*2.22f;
        bool backFree=tail>3.25f+follow*(soon?.58f:.901f)+Max(0,follow-u.Velocity)*2.07f;
        return new(new(head,quick),after,tail,frontFree&&backFree);
    }
    static float Pace(float v,float target,float time,float distance,float speed)
    {
        if(distance>213)return target;
        float gap=Max(0,distance-3.1f);
        float follow=speed+(gap-time*v)*.576f;
        float safe=Sqrt(speed*speed+gap*5.388f);
        if(distance<2.1f)follow=0;
        return Math.Clamp(Min(safe,follow),0,target);
    }
    void Think(List<Traveller> stream,Dynamics car)
    {
        stream.Sort(Compare);
        foreach(var u in stream)u.YieldSpeed=100;
        for(int i=stream.Count-1;i>=0;i--){
            var u=stream[i];float v=u.Velocity;
            float target=Desired(u);
            float remaining=Open(u.S,u.Dir,u.Lane);
            bool pinch=remaining<Max(352,v*13.4f);
            var lead=Look(stream,i,car);
            if(!u.Crossing){
                if(pinch&&u.Lane>0){
                    var room=Adjacent(stream,i,u.Lane-1,car,true);
                    if(room.Clear){u.StartChange(u.Lane-1);Merges++;}
                    else{
                        float stopAt=Max(0,remaining-46);
                        target=Min(target,Sqrt(stopAt*4.74f));
                        float gap=room.Room;
                        if(gap>0&&room.Behind is Traveller host&&remaining<255){
                            // Open one gap behind the merging car. Approach its
                            // speed with a buffer instead of braking to zero
                            // whenever somebody in the next lane is waiting.
                            float buffer=gap-6.1f-host.Velocity*1.12f;
                            float accept=Max(0,v+buffer*.448f);
                            host.YieldSpeed=Min(host.YieldSpeed,accept);
                        }
                        if(room.Front.Gap>0&&remaining<290)
                            target=Pace(v,target,.984f,room.Front.Gap,room.Front.Speed);
                        if(gap<0&&room.Behind!=null&&remaining<235)
                            target=Min(target,Max(3,room.Behind.Velocity-2.61f));
                        if(remaining<15&&v>.1f)Missed++;
                    }
                }else if(u.Hold<=0){
                    bool delayed=lead.Gap<Max(31,v*2.39f)&&lead.Speed+1.019f<target;
                    if(delayed&&Open(u.S,u.Dir,u.Lane+1)>451&&(!Fleet.Large(u.Kind)||u.Lane==0)){
                        var room=Adjacent(stream,i,u.Lane+1,car,false);
                        if(room.Clear&&(room.Front.Gap>lead.Gap+19||room.Front.Speed>lead.Speed+3.1f)){
                            u.StartChange(u.Lane+1);Overtakes++;
                        }
                    }else if(u.Lane>0&&!pinch){
                        var room=Adjacent(stream,i,u.Lane-1,car,false);
                        if(room.Clear&&(room.Front.Gap>Max(89,v*4.81f)||room.Front.Speed>v-2.03f)){
                            u.StartChange(u.Lane-1);
                        }
                    }
                }
            }
            if(u.GivingWay)target=Min(target,Max(v-3.31f,u.YieldSpeed));
            target=Pace(v,target,u.Patience,lead.Gap,lead.Speed);
            float acceleration=(target-v)*1.216f;
            float braking=lead.Gap<Max(6,v*.888f)?7.447f:4.22f;
            u.Acceleration=Math.Clamp(acceleration,-braking,Fleet.Large(u.Kind)?1.277f:2.451f);
            if(lead.Gap<2.16f&&lead.Speed<v){u.Velocity=lead.Speed;u.Acceleration=Min(u.Acceleration,0);CloseCalls++;}
        }
    }
    public Clearance Guidance(Dynamics car)
    {
        if(car.InTest)return new(0,100);
        float v=Max(0,car.Velocity);
        float dest=Route.Mod(car.S+5.8f+v*.81f);
        float shift=Shift(dest,1);
        float limit=Event?Lerp(85,17.614f,Band(car.S,17647,17862,276)):85;
        float nearest=1000;
        bool warning=false;
        var q=route.Sample(car.S);
        bool exit=car.Branch;
        var link=Route.Interchanges[car.S<20700?0:1];
        bool returnSoon=exit&&car.S>link.B-87;
        // The front axle has left first. A car moving into the vacated
        // lane ahead is not a leader once the cab is fully to its right.
        // Look and CheckTouches still protect the trailer as it follows.
        bool leaving=car.S>link.A-90&&car.S<link.A+88&&
            car.Offset>q.Lane+2.874f&&car.TrailOffset>q.Lane+2.04f;
        if(!exit&&!leaving||returnSoon)foreach(var other in Away){
            float d=Route.Diff(other.S,car.S);
            if(d<=0||d>193)continue;
            if(other.Covers(0)||!exit&&Abs(car.Offset-Offset(other,q))<(1.548f+other.Width*.5f)){
                float gap=d-MaxFront(car)-other.Tail;
                if(returnSoon||car.S>link.B-87&&car.S<link.B+28&&car.Offset>q.Lane+3)
                    gap=Prepare(gap,v,1.836f,car.S);
                else nearest=Min(nearest,gap);
                float dv=Max(0,v-other.Velocity);
                if(gap<5.4f+dv*(.51f+dv/(2.91f*Friction)))warning=true;
                float pace=Pace(v,limit,1.836f,gap,other.Velocity);
                limit=Min(limit,pace);
            }
        }
        LastGap=returnSoon?1000:nearest;
        return new(-q.Width*shift,limit,warning);
    }
}
