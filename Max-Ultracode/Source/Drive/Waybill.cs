using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

public readonly record struct Consignment(int From,int To,Body Freight,SkyMode Weather,Hour Time,
    bool Diversion=false,int Terminal=-1)
{
    public float Start=>Terminal>=0?Terminal:Route.Stops[From];
    public string Origin=>Terminal>=0?"Причал 7":Route.Names[From];
    public string City=>Route.Names[To];
    public string Cargo=>Catalog.Freight[(int)Freight];
    public int Tons=>Catalog.Tons[(int)Freight];
    public float Km=>Distance/1000;
    public int Duration=>Math.Max(1,(int)Math.Round(Distance/(From==To&&Terminal>=0?700:Diversion?953:1110f)));
    public float Distance=>From==To&&Terminal<0?Route.Len:Route.Ahead(Route.Stops[To],Start);
}

public enum Instruction { Forward, GentleLeft, GentleRight, Depart, Merge, Caution, Deliver, Test, Bridge, Bore }

/// <summary>One route shared by the two navigation displays and the overview.
/// Signed station increments allow backing up, crossing station zero and full-circle jobs.</summary>
public sealed class Waybill
{
    public static readonly Consignment[] Offers=[
        new(0,1,Body.Lowbed,SkyMode.Variable,Hour.Afternoon),
        new(1,2,Body.Container,SkyMode.Drizzle,Hour.Morning),
        new(2,3,Body.Curtain,SkyMode.Sunrise,Hour.Early),
        new(3,4,Body.Tanker,SkyMode.Sun,Hour.Sunset,true),
        new(4,0,Body.Curtain,SkyMode.Variable,Hour.Morning),
        new(2,2,Body.Container,SkyMode.Cloud,Hour.Noon,false,12810),
        new(0,0,Body.Lowbed,SkyMode.Sun,Hour.Afternoon)];
    readonly Route route;
    readonly Dynamics car;
    public int Index {get;private set;}=-1;
    public int Completed {get;private set;}=-1;
    public int Target {get;private set;}=-1;
    double outstanding;
    public float Remaining {get=>(float)outstanding;private set=>outstanding=value;}
    public float StartLength {get;private set;}
    public float Travel {get;private set;}
    public double Elapsed {get;private set;}
    public int StartTimeCount {get;private set;}
    public float EndStation=>Target<0?0:Route.Stops[Target];
    public int Next {get;private set;}
    public bool Active=>Index>=0;
    public bool HasTarget=>Target>=0;
    public bool Closure=true;
    public int Area=0;
    public int Limit {get;private set;}=80;
    public Instruction Hint {get;private set;}
    public float ActionIn {get;private set;}
    public float DestinationIn=>HasTarget?Remaining:Route.Ahead(Route.Stops[Next],car.S);
    public int Display=>HasTarget?Target:Next;
    public Consignment Load=>Offers[Index];
    public string Banner=>Hint switch{
        Instruction.Caution=>"ДТП  ·  Левее",
        Instruction.Depart=>"Съезд направо",
        Instruction.Merge=>"На главную",
        Instruction.Deliver=>Active?"Разгрузка":"Пункт назначения",
        Instruction.Test=>"Бетонный блок",
        Instruction.Bore=>"Тоннель",
        Instruction.Bridge=>"Мост",
        _=>Route.Names[Display]};
    public Waybill(Route path,Dynamics driver){route=path;car=driver;Update();}
    float previous,odometer;
    public void Start(int job,int mark=-1)
    {
        Index=job;
        Target=job>=0?Offers[job].To:mark;
        Completed=-1;
        Remaining=Target<0?0:job>=0?Offers[job].Distance:Route.Ahead(Route.Stops[mark],car.S);
        if(Target>=0&&Remaining<1)Remaining=Route.Len;
        StartLength=Remaining;
        Elapsed=Travel=0;
        StartTimeCount=car.Contacts+car.Scrapes;
        Register();
    }
    public void Register()
    {
        previous=car.S;odometer=car.Distance;
        Update();
    }
    public void Restore(int index,int stop,float remaining,float metres,double seconds)
    {
        Start(index,stop);
        Remaining=Math.Clamp(remaining,0,Route.Len+1000);
        Travel=metres;Elapsed=seconds;
        StartLength=index>=0?Offers[Index].Distance:Remaining+Travel;
        Register();
    }
    public bool Tick(float dt)
    {
        double change=(double)car.S-previous;
        if(change>Route.Len*.5)change-=Route.Len;
        if(change<-Route.Len*.5)change+=Route.Len;
        float distance=car.Distance-odometer;
        previous=car.S;odometer=car.Distance;
        bool arrived=false;
        if(HasTarget&&dt>0){
            if(Math.Abs(change)<15)outstanding-=change;
            if(Abs(distance)<15)Travel+=Abs(distance);
            Elapsed+=dt;
            // Do not pay out simply for approaching from the wrong direction.
            if(Remaining<=.09f&&change>0){
                Completed=Index;
                Index=Target=-1;
                Remaining=0;
                arrived=true;
            }
        }
        Update();
        return arrived;
    }
    public static float Lane(in Section q)=>q.Lane;
    public bool Alternate(in Section q)
    {
        var link=Spur.At(q);
        if(!link.Active||car.InTest)return false;
        var here=Spur.At(route.Sample(car.S));
        if(here.Number==link.Number){
            if(car.Branch)return true;
            if(here.Separate||here.Sign<0&&here.Depth>0)return false;
        }
        return car.Ramps;
    }
    public float Planned(in Section q)
    {
        if(Alternate(q))return Spur.At(q).Aim(q.Lane);
        return Lane(q)-(!car.InTest&&Closure?Flow.Obstruction(q.S)*q.Width:0);
    }
    public void Update()
    {
        var q=route.Sample(car.S);
        Area=(int)q.Area;
        Limit=Route.Find(Route.Streets,q.S,30)>=0?50:Area==3?90:Area==2?50:80;
        if(car.Branch)Limit=Spur.At(q).Number==1?60:40;
        Next=0;
        for(int i=1;i<Route.Stops.Length;i++)
            if(Route.Ahead(Route.Stops[i],q.S)<Route.Ahead(Route.Stops[Next],q.S))Next=i;
        if(car.InTest){
            Hint=Instruction.Test;ActionIn=Max(0,Route.Impact-car.S+car.Truck.Front);return;
        }
        float curve=Rad(Yaw(route.Sample(q.S+118).F)-Yaw(q.F));
        Hint=curve>.13f?Instruction.GentleLeft:curve<-.13f?Instruction.GentleRight:Instruction.Forward;
        ActionIn=DestinationIn;
        if(HasTarget&&Remaining<275){Hint=Instruction.Deliver;return;}
        if(Closure&&q.S>Route.Incident-419&&q.S<Route.Incident+55){
            Hint=Instruction.Caution;ActionIn=Max(0,Route.Incident-83-q.S);return;
        }
        var link=Spur.At(q);
        if(car.Branch&&link.Active){
            float remaining=Route.Interchanges[link.Number-1].B-q.S;
            if(remaining<285){
                Hint=Instruction.Merge;ActionIn=Max(0,remaining+16);
            }
            return;
        }
        if(car.Ramps){
            foreach(var exit in Route.Interchanges){
                float ahead=Route.Diff(exit.A,q.S);
                if(ahead<623&&ahead>-16){
                    Hint=Instruction.Depart;ActionIn=Max(0,ahead-72);
                    return;
                }
            }
        }
        foreach(var tube in Route.Tunnels){
            float d=Route.Diff(tube.A,q.S);
            if(d>0&&d<238){Hint=Instruction.Bore;ActionIn=d;return;}
        }
        foreach(var span in Route.Bridges){
            float d=Route.Diff(span.A,q.S);
            if(d>0&&d<174){Hint=Instruction.Bridge;ActionIn=d;return;}
        }
    }
    public static void Check(Route path)
    {
        // Reverse, stop short of the mark and turn around across the ring closure.
        {
            var c=new Dynamics(path,new Garage());c.Reset(1065);
            c.Direction();var ticket=new Waybill(path,c);ticket.Start(-1,1);
            float before=ticket.Remaining;
            for(int j=0;j<82;j++){
                c.Tick(1/32f,new DriverInput(1,0,0),0,0,new(0,100));
                if(ticket.Tick(1/32f))throw new InvalidOperationException("Reverse award");
            }
            if(ticket.Remaining-before<1.6f)throw new InvalidOperationException("Reverse progress");
            GD.Print($"Reverse: {c.Distance:F2} m driven, route +{ticket.Remaining-before:F2} m");
            c.Reset(Route.Len-.31f);ticket.Start(-1,0);
            for(int j=0;j<6;j++){
                c.S=Route.Mod(c.S+.15f);
                if(ticket.Tick(1/32f))throw new InvalidOperationException("Premature delivery");
            }
            if(Abs(ticket.Remaining-(1060-.59f))>.02f)throw new InvalidOperationException("Loop gap");
        }
        for(int i=0;i<Offers.Length;i++){
            var ticket=Offers[i];
            var g=new Garage{Trailer=ticket.Freight};
            g.Select((Tractor)(i%3));
            var truck=new Dynamics(path,g);
            truck.Reset(ticket.Start);
            truck.Pilot(true);truck.TakeRamps(ticket.Diversion);
            var pad=new Waybill(path,truck);pad.Start(i);
            var flow=new Flow(path);flow.Reset(truck.S,2,true);
            int merges=0;
            float old=pad.Remaining;
            bool present=false;
            for(int j=0;j<110000;j++){
                float dt=1f/32;
                float wet=ticket.Weather==SkyMode.Drizzle?.78f:0;
                flow.Move(dt,truck.S,truck,wet,0);
                truck.Tick(dt,default,wet,0,flow.Guidance(truck));
                flow.CheckTouches(truck);
                if(truck.Branch&&!present)merges++;
                present=truck.Branch;
                if(pad.Tick(dt))break;
                if(pad.Remaining-old>1.3f)throw new InvalidOperationException("GPS moved backwards");
                old=pad.Remaining;
                if(j==2814){
                    var copy=new Waybill(path,truck);
                    copy.Restore(pad.Index,pad.Target,pad.Remaining,pad.Travel,pad.Elapsed);
                    pad=copy;
                }
            }
            float err=Route.Diff(truck.S,Route.Stops[ticket.To]);
            int collisions=truck.Contacts+truck.Scrapes;
            GD.Print($"Job {i} {ticket.Origin} → {ticket.City}: {ticket.Distance:0} m GPS, {pad.Travel:F1} m measured in {pad.Elapsed:F1} s | end error {err:F2} m | slips {merges} | contacts {collisions}");
            if(Abs(err)>1.3f||pad.Completed!=i||ticket.Diversion&&merges<2||collisions>0)
                throw new InvalidOperationException("Route check failed "+i);
        }
    }
}
