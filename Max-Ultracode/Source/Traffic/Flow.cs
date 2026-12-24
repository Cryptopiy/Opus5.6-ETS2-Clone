using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

/// <summary>Traffic is streamed beyond the draw radius. Station coordinates are in the
/// direction of the survey. "Along" points in the direction of this vehicle's travel.
/// Channels count leftwards from the through lane, including on the opposite carriageway.</summary>
public sealed class Traveller
{
    public Vehicle Kind;
    public Motor Size;
    public int Id,Dir,Lane,To;
    double metre;
    public float S {get=>(float)metre;set=>metre=value;}
    public float Along,Velocity,Distance,Acceleration,Performance,Width,Front,Tail;
    public float Ease,Rate,Patience,Hold,Drift,TravelLane,Slope,LastBrake,BrakeAlert;
    public float YieldSpeed;
    /// <summary>Prints of collisions on the body and on the semitrailer.</summary>
    public Bruise Dented,Aft;public int Marks;
    public bool GivingWay=>YieldSpeed<90;
    public float LeftRoom,RightRoom;
    public bool Crossing=>Lane!=To;
    public bool Covers(int channel)=>Lane==channel||To==channel;
    public float Signal=>Crossing?(Lane<To?-1:1):0;
    public void StartChange(int target)
    {
        To=target;Ease=0;
        Rate=1/((Fleet.Large(Kind)?4.85f:3.475f)*Math.Clamp(Velocity/16,.52f,1.14f));
        Hold=6.284f;
    }
    public void Move(float dt)
    {
        Hold=Max(Hold-dt,0);
        if(Crossing){
            Ease=Min(1,Ease+Rate*dt);
            float old=TravelLane;
            TravelLane=Lerp(Lane,To,S(.143f,.981f,Ease));
            Slope=(TravelLane-old)/dt;
            if(Ease>=1){Lane=To;Slope=0;}
        }
        BrakeAlert=Max(0,BrakeAlert-dt);
        if(Acceleration<-.94f&&Velocity>1.3f)BrakeAlert=.41f;
        float speed=Max(0,Velocity+Acceleration*dt);
        float dx=(Velocity+speed)*(.5f*dt);
        Distance=Wrap(Distance+dx,Tau*Size.Radius*510f);
        // Keep the full integrated distance on long trips. Accumulating tiny
        // changes at the precision of drawing coordinates can move a queue
        // metres apart from its logical headway over several minutes.
        metre+=dx*Dir;
        if(metre>=Route.Len)metre-=Route.Len;
        if(metre<0)metre+=Route.Len;
        Along+=dx;
        Velocity=speed;
    }
}

public sealed partial class Flow
{
    public const float Horizon=1540;
    public static readonly string[] Names=["Пустая дорога","Редкий","Обычный","Оживлённый","Плотный"];
    public readonly List<Traveller> Away=new(112),Toward=new(112);
    readonly Stack<Traveller> unused=new(75);
    readonly Route route;
    Dice dice=new(15071);
    float center=40000;
    int serial;
    public int Density{get;private set;}
    public int Spawned,Overtakes,Merges,Missed,CloseCalls;
    public bool Event=true;
    public float Friction=1;
    public float LastGap=999;
    public int Active=>Away.Count+Toward.Count;
    readonly float[] gate=new float[12];
    float clock;
    public Flow(Route route){this.route=route;}
    public static float Obstruction(float s)=>Band(s,17705,17885,136);
    public float Shift(float s,int dir)=>Event&&dir>0?Obstruction(s):0;
    public static float Side(in Section q,float lane,int dir,float blocked,float drift)
        =>(q.Lane-q.Width*Min(q.Split+q.Extra,lane+blocked)+drift)*dir;
    public float Offset(Traveller unit,in Section q,float anticip=0)
        =>Side(q,unit.TravelLane+anticip*unit.Slope,unit.Dir,Shift(q.S,unit.Dir),unit.Drift);
    public float Offset(Traveller unit)=>Offset(unit,route.Sample(unit.S));
    static float EndOf(float s,int dir,float a,float b)
    {
        if(s<a||s>b)return -1;
        return dir>0?b-s:s-a;
    }
    public float Open(float s,int dir,int lane)
    {
        if(lane==0)return 5e4f;
        if(lane==1){
            float d=EndOf(s,dir,16270,23000);
            if(d>=0)return d;
            return EndOf(s>28000?s-Route.Len:s,dir,-580,3290);
        }
        if(lane>2)return -1;
        if(dir<0||!Event)return EndOf(s,dir,16600,22700);
        if(s<=17511)return EndOf(s,dir,16600,17511);
        return EndOf(s,dir,18045,22700);
    }
    public void Reset(float station,int density=2,bool incident=true)
    {
        Event=incident;center=Route.Mod(station);Friction=1;
        Density=Math.Clamp(density,0,4);clock=0;
        NearSide=99;Collisions=0;
        Spawned=Overtakes=Merges=CloseCalls=Missed=0;
        foreach(var c in Away)unused.Push(c);
        foreach(var c in Toward)unused.Push(c);
        Away.Clear();Toward.Clear();Blows.Clear();
        if(Closure.Marks>0){Array.Clear(Closure.Dents);Closure.Marks++;}
        dice=new(720688+(int)center*71+Density*15);
        if(Density==0)return;
        for(int dir=-1;dir<=1;dir+=2){
            var queue=dir<0?Toward:Away;
            for(int lane=0;lane<3;lane++){
                if(Density>=2&&center>=16270&&center<=23000){
                    FillMotorway(queue,dir,lane);
                    continue;
                }
                for(float x=-Horizon+dice.Range(15,107);x<Horizon;){
                    float s=Route.Mod(center+x*dir);
                    if(Open(s,dir,lane)>198){
                        bool clear=dir<0?Abs(x)>10:lane==0?x>61||x< -82:Abs(x)>24;
                        if(clear)Add(queue,s,x,dir,lane);
                    }
                    x+=Pitch(s,lane);
                }
            }
            queue.Sort(Compare);
        }
        for(int j=0;j<gate.Length;j++)gate[j]=dice.Range(19,81);
    }
    // At a jump or handover, reserve sufficient braking space for a stopped
    // lorry in its own lane. Space the other lanes independently. Working out
    // from the player prevents an additional doubled headway at the insertion.
    void FillMotorway(List<Traveller> queue,int dir,int lane)
    {
        float scale=Density==2?1:Density==3?.88f:.76f;
        for(int way=-1;way<=1;way+=2){
            float first;
            if(dir<0)first=way<0?dice.Range(29,91):dice.Range(22,52);
            else if(lane==0)first=way<0?dice.Range(105,138):dice.Range(66,94);
            else if(way>0)first=lane==1?dice.Range(33,54):dice.Range(46,102);
            else first=dice.Range(43,85);
            if(dir<0||lane>0)first*=scale;
            float x=first;
            while(x<Horizon){
                float s=Route.Mod(center+x*dir*way);
                if(Open(s,dir,lane)>198)Add(queue,s,x*way,dir,lane);
                x+=Pitch(s,lane);
            }
        }
    }
    static int Compare(Traveller a,Traveller b)=>a.Along.CompareTo(b.Along);
    float Pitch(float s,int lane)
    {
        float count=Density switch{1=>2.04f,2=>1.15f,3=>.807f,_=>.628f};
        float nominal=Route.Area(s) switch{
            Region.Autobahn=>72,Region.Alps=>Route.Divide(s)>.3f?126:167,
            Region.Fjord=>183,Region.Harbour=>139,_=>191};
        float baseGap=lane>0?1.044f:1;
        // The last section continues into a single country lane. Space arrivals
        // progressively, particularly in the express lane, before the double taper.
        baseGap+=(.401f+lane*.168f)*Max(Band(s,21610,23280,846),Band(s,15960,16740,524));
        float gap=12+nominal*baseGap*count*dice.Range(.57f,1.53f);
        return Max(gap,41+lane*4.5f);
    }
    void Add(List<Traveller> queue,float s,float x,int dir,int lane)
    {
        var choice=dice.Next();
        float trucks=lane==0?Route.Docks(s)>.58f?.52f:Route.Area(s)==Region.Autobahn?.411f:.289f:lane==1?.038f:0;
        Vehicle kind=choice<trucks?(dice.Coin(.27f)?Vehicle.Reefer:dice.Coin(.51f)?Vehicle.Longhaul:Vehicle.Freight):
            lane<2&&dice.Coin(.161f)?Vehicle.Panel:(Vehicle)dice.Pick(4);
        // A matched wheelbase and a secondary hash leave the longitudinal
        // simulation and the sequence of traffic arrivals unchanged.
        if(kind==Vehicle.Longhaul&&Hash((serial+1)*277+19)<.396f)kind=Vehicle.ColdChain;
        var size=Fleet.Size(kind);
        if(unused.Count==0)unused.Push(new());
        Traveller u=unused.Pop();
        u.Dented=u.Aft=default;u.Marks=0;
        u.Id=++serial;u.Kind=kind;u.Dir=dir;u.Lane=u.To=lane;u.TravelLane=lane;
        u.Front=-size.Front;u.Tail=Fleet.Tail(kind);u.Width=size.Width;u.Size=size;
        u.S=s;u.Along=x;u.Performance=dice.Range(.901f,1.087f);u.Patience=dice.Range(1.038f,1.73f);
        u.Distance=dice.Range(0,3.718f);u.Acceleration=u.BrakeAlert=u.Slope=u.Ease=0;
        u.Hold=dice.Range(.76f,8.85f);u.Drift=dice.Range(-.117f,.083f);u.YieldSpeed=100;
        u.Velocity=Desired(u)*dice.Range(.905f,1.022f);
        queue.Add(u);Spawned++;
    }
    void Gate(List<Traveller> queue,int dir,float moved,float dt)
    {
        for(int i=queue.Count-1;i>=0;i--){
            var u=queue[i];u.Along=dir*Route.Diff(u.S,center);
            if(Abs(u.Along)>Horizon+125){
                unused.Push(u);queue.RemoveAt(i);
            }
        }
        for(int j=-1;j<=1;j+=2){
            float s=Route.Mod(center+dir*j*Horizon);
            for(int lane=0;lane<3;lane++){
                int k=(dir>0?6:0)+(j>0?3:0)+lane;
                float relative=(dir*moved/dt-(lane==0?20:lane==1?28:35))*j;
                if(relative<=0)continue;
                gate[k]-=relative*dt;
                if(gate[k]>0)continue;
                gate[k]=Pitch(s,lane);
                if(Open(s,dir,lane)<235)continue;
                float nearest=1000;
                foreach(var u in queue)if(u.Covers(lane))nearest=Min(nearest,Abs(u.Along-j*Horizon)-Max(u.Front,u.Tail));
                if(nearest>Max(31,gate[k]*.56f))Add(queue,s,Horizon*j,dir,lane);
                else gate[k]*=.38f;
            }
        }
    }
    public void Move(float dt,float station,Dynamics player,float wet,float snow)
    {
        if(dt<=0)return;
        float d=Route.Diff(station,center);
        if(Abs(d)>139)Reset(station,Density,Event);
        d=Route.Diff(station,center);center=Route.Mod(station);
        if(Density==0)return;
        Friction=1-.112f*wet-.231f*snow;
        clock-=dt;
        bool plan=clock<=0;
        if(plan)clock+=.103f;
        Gate(Away,1,d,dt);Gate(Toward,-1,d,dt);
        if(plan){
            Think(Away,player);Think(Toward,player);
        }
        foreach(var u in Away)u.Move(dt);
        foreach(var u in Toward)u.Move(dt);
    }
}
