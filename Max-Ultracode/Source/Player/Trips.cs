using Godot;
using System;
using static Kammweg.M;
namespace Kammweg;

public partial class Main
{
    Garage draft;
    Atmosphere.State? displayState;
    bool LockedTrailer=>driving&&way.Active;
    void Showcase(bool workshop,Garage source)
    {
        EndInspection();
        if(!stage.Active){
            displayState=air.Save();
            cab.Tick(0,false);
            sound.MuteTruck();
        }
        // Display builds are disposable. Paint and option changes never affect the trip on Cancel.
        draft=source.Clone();
        if(!Matching(rig.Trim,draft))rig.Build(draft);
        else if(workshop)rig.Build(draft);
        stage.Show(workshop,draft);
    }
    void ExitShowcase()
    {
        if(!stage.Active)return;
        EndInspection();
        stage.Leave();
        if(displayState is {} state){air.Restore(state);displayState=null;}
        if(!Matching(rig.Trim,car.Build))rig.Build(car.Build);
        rig.Tick(0,car,air,cab.Lights);
        sound.MuteTruck();
    }
    static bool Matching(Garage a,Garage b)=>a.Tractor==b.Tractor&&a.Trailer==b.Trailer&&a.Paint==b.Paint&&
        a.Hub==b.Hub&&a.RoofLamps==b.RoofLamps&&a.Beacon==b.Beacon&&a.Bar==b.Bar&&a.Personal==b.Personal;
    static bool NewCab(Garage a,Garage b)=>a.Tractor!=b.Tractor||a.Personal!=b.Personal;
    void AcceptTrim()
    {
        EndInspection();
        var trimmed=draft.Clone();
        if(demonstration&&driving)profile.Scene.Unit=trimmed.Clone();
        else profile.Unit=trimmed.Clone();
        if(driving){
            bool rebuild=NewCab(car.Build,trimmed);
            bool assist=car.Autodrive;
            float x=car.Offset,v=car.Velocity;
            garage=trimmed;
            bool test=car.InTest;
            car.Configure(garage);
            if(test){Arm(profile.Scene);assist=profile.Scene.Auto;}
            else car.Reset(station,v,x);
            station=car.S;
            car.Pilot(assist);
            scenery.Move(station,true);
            way.Register();
            cab.Connect(car,rebuild);
            rig.Beacons=true;
            camera.Select(camera.Kind);
            Remember();
        }else garage=trimmed;
        profile.Save();
        Back();
    }
    void ReturnHome()
    {
        LeavePhoto();
        Remember();profile.Save();
        driving=demonstration=clean=frozen=slow=photo=false;
        garage=profile.Unit.Clone();
        rig.Beacons=true;
        Showcase(false,garage);
        scenery.Move(Route.Start,true);
        history.Clear();SetPage(Page.Home);
    }
    void Launch(int job=-1,bool resume=false)
    {
        LeavePhoto();
        Remember();
        ExitShowcase();
        var last=resume?profile.Last:null;
        if(last!=null)job=last.Job;
        var unit=profile.Unit.Clone();
        float start=Route.Start;
        var climate=SkyMode.Variable;var hour=Hour.Afternoon;
        bool bypass=false,branch=false;
        if(job>=0){
            var offer=Waybill.Offers[job];
            unit.Trailer=offer.Freight;
            start=offer.Start;climate=offer.Weather;hour=offer.Time;bypass=offer.Diversion;
        }
        if(last!=null){
            start=last.Station;climate=last.Weather;hour=last.Time;branch=last.Branch;bypass=last.TakeExit;
        }
        Spawn(unit,start,0,climate,hour,profile.Traffic,profile.Event,branch,bypass);
        if(last!=null){
            way.Restore(job,last.Target,last.Remaining,last.Metres,last.Elapsed);
            air.Wet=last.Wet;air.Snow=last.Snow;
        }else way.Start(job);
        ReadyToDrive(false);
        camera.Select(Viewpoint.Seat);
        air.Adjust(station,true);
        if(job>=0)Notify(way.Load.Origin+"   →   "+way.Load.City,way.Load.Cargo+"  ·  "+way.Load.Tons+" т",3.9f);
        else if(last!=null)Notify("Поездка восстановлена",Route.Names[(int)Route.Area(station)]);
        Remember();profile.Save();
    }
    void Spawn(Garage unit,float s,float v,SkyMode weather,Hour time,int density,bool eventAtRoad,bool branch=false,bool ramps=false,SceneSetup crash=null)
    {
        station=Route.Mod(s);
        bool interior=NewCab(car.Build,unit);
        garage=unit.Clone();
        car=new Dynamics(road,garage){Cruise=profile.Limit};
        if(crash!=null){
            wall??=new(this,road,mats);
            car.StartTest(crash.Hit,Route.Impact-station,v,crash.Goal);
        }else{
            var q=road.Sample(station);var link=Spur.At(q);
            float lane=branch&&link.Active?link.Aim(q.Lane):q.Lane-(eventAtRoad?Flow.Obstruction(s)*q.Width:0);
            car.Reset(s,v,lane);car.TakeRamps(ramps);
        }
        if(!Matching(rig.Trim,garage))rig.Build(garage);
        cab.Connect(car,interior);cab.Wiping=cab.Lights=0;
        rig.Beacons=true;
        way=cab.Instruments.Course=new(road,car){Closure=eventAtRoad};
        way.Start(-1);
        traffic.Reset(station,density,eventAtRoad);
        scenery.Move(station,true);
        air.Set(weather,time,true);
        rig.Tick(0,car,air);
        camera=new(lens,road,car,cab,rig,scenery.Land){RoadUsers=traffic.Flow};
        Configure();
        sound.MuteTruck();
    }
    void ReadyToDrive(bool demo)
    {
        history.Clear();
        driving=true;demonstration=demo;
        Configure();
        messageTime=sinceStart=0;
        photo=slow=frozen=false;
        clean=demo&&profile.Scene.Clear;
        rig.Beacons=true;
        sound.MuteTruck();
        SetPage(Page.Drive);
        camera.Frame(0,0);
    }
    void RestartSection()
    {
        bool auto=car.Autodrive;
        if(car.InTest){
            Arm(profile.Scene);auto=profile.Scene.Auto;
        }else{
            var q=road.Sample(station);var link=Spur.At(q);
            float lane=car.Branch&&link.Active?link.Aim(q.Lane):q.Lane-traffic.Flow.Shift(station,1)*q.Width;
            car.Reset(station,0,lane);
        }
        station=car.S;
        car.EngineRunning=true;car.Pilot(auto);
        traffic.Reset(station,traffic.Flow.Density,traffic.Flow.Event);
        scenery.Move(station,true);
        way.Register();
        rig.Tick(0,car,air);
        camera.Select(camera.Kind);
        sound.MuteTruck();
        photo=frozen=slow=false;
        history.Clear();SetPage(Page.Drive);
        if(car.InTest)Announce();else Notify("Машина на полосе");
    }
    // One take on the proving lane. The same unit runs again, nothing of the last wreck is kept.
    void Arm(SceneSetup plan)
    {
        car.StartTest(plan.Hit,plan.Run,plan.Initial,plan.Goal);
        station=car.S;
        car.Pilot(plan.Auto);
        scenery.Move(station,true);
        rig.Tick(0,car,air);
    }
    void Announce()=>Notify($"{Trial.Names[(int)profile.Scene.Hit]}   ·   {Trial.Speeds[profile.Scene.Force]} км/ч",
        "Backspace   Повторить     M   Удар     J   Скорость",3.3f);
    void NextTake(int hit,int speed)
    {
        profile.Scene.Hit=(Strike)Cycle((int)profile.Scene.Hit+hit,4);
        profile.Scene.Force=Cycle(profile.Scene.Force+speed,Trial.Speeds.Length);
        LeavePhoto();profile.Save();
        RestartSection();
    }
    void SelectDestination(int index)
    {
        if(car.InTest||way.Active)return;
        way.Start(-1,index);
        Notify(index>=0?"Маршрут в "+Route.Names[index]:"Метка снята");
        Remember();profile.Save();
        history.Clear();SetPage(Page.Drive);
    }
    void RequestTrip(int job)
    {
        if(!demonstration&&(driving?way.Active:profile.Last?.Job>=0)){
            requestedJob=job;
            Open(Page.Abandon,1);
        }else Launch(job);
    }
}
