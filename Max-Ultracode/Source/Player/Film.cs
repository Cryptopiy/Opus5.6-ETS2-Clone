using Godot;
using System;
using System.IO;
using static Kammweg.M;
namespace Kammweg;

public partial class Main
{
    // A trip can be paused for a live look at a different area. The control state, the
    // individual road users and the position of the articulation are retained on cancel.
    sealed record Record(Dynamics Vehicle,Waybill Ticket,Director Angle,Flow Stream,
        Atmosphere.State Weather,Cabin.SweepState Windows,int Lights,int Wiper,bool Beacon,bool Motion);
    Record prior;
    SceneSetup shot;
    float previewTime=-1;
    bool peek,changeSite;
    const int FilmGo=13;
    const float Showing=23;
    void BeginFilm()
    {
        LeavePhoto();
        Remember();profile.Save();
        shot=profile.Scene.Copy();
        shot.Unit=(driving?car.Build:profile.Unit).Clone();
        if(!demonstration)shot.Motion=profile.Motion;
        ExitShowcase();
        prior=new(car,way,camera,traffic.Flow,air.Save(),cab.HoldGlass(),cab.Lights,cab.Wiping,rig.Beacons,cab.Motion);
        cab.RevertGlass(default);
        traffic.Use(new Flow(road));
        peek=false;
        changeSite=true;
        previewTime=.09f;
    }
    void Preview()
    {
        previewTime=-1;
        var chosen=shot.Spot;
        if(!changeSite&&Matching(garage,shot.Unit)){
            if(air.Mode!=shot.Weather||air.Time!=shot.Time)air.Set(shot.Weather,shot.Time,true);
            if(!chosen.Wall&&traffic.Flow.Density!=shot.Traffic)traffic.Reset(station,shot.Traffic,chosen.Incident||profile.Event);
            car.TakeRamps(shot.Ramps);
        }else{
            // The proving lane is previewed at the block, the run-up starts with the take.
            Spawn(shot.Unit,chosen.Wall?Route.Impact-Showing:shot.Start,chosen.Wall?0:shot.Initial,shot.Weather,shot.Time,
                  chosen.Wall?0:shot.Traffic,!chosen.Wall&&(chosen.Incident||profile.Event),false,shot.Ramps,chosen.Wall?shot:null);
        }
        changeSite=false;
        car.Pilot(shot.Auto);
        cab.Motion=shot.Motion;
        camera.Track(shot.Pan);
        camera.Select(shot.View);
        air.Adjust(station,camera.Inside);
        camera.Frame(0,0);
    }
    void CancelFilm()
    {
        if(prior==null)return;
        var record=prior;
        prior=null;previewTime=-1;
        bool interior=NewCab(car.Build,record.Vehicle.Build);
        car=record.Vehicle;camera=record.Angle;
        garage=car.Build;
        way=cab.Instruments.Course=record.Ticket;
        traffic.Use(record.Stream);
        station=car.S;
        if(!Matching(rig.Trim,garage))rig.Build(garage);
        cab.Connect(car,interior);cab.Wiping=record.Wiper;cab.Lights=record.Lights;cab.Motion=record.Motion;
        cab.RevertGlass(record.Windows);
        rig.Beacons=record.Beacon;
        air.Restore(record.Weather);
        rig.Tick(0,car,air,cab.Lights);
        scenery.Move(driving?station:Route.Start,true);
        if(!driving)Showcase(false,profile.Unit);
        else camera.Frame(0,0);
        sound.MuteTruck();
    }
    void Action()
    {
        // Start on the chosen mark with full control. Do not retain the orbit angle from preview.
        if(previewTime>=0)Preview();
        prior=null;
        profile.Scene=shot.Copy();
        profile.Save();
        if(shot.Spot.Wall)Arm(shot);
        air.Set(shot.Weather,shot.Time,true);
        camera.Select(shot.View);
        camera.Track(shot.Pan);
        air.Adjust(station,camera.Inside);
        ReadyToDrive(true);
        if(shot.Spot.Wall)Announce();
        else Notify(shot.Spot.Name,shot.Auto?"Автопилот   ·   O  взять управление":"Ручное управление");
    }
    void TakePhoto()
    {
        if(photoDelay>0)return;
        photoDelay=3;
        ui.Invalidate();
    }
    void Snapshot()
    {
        try{
            string folder=ProjectSettings.GlobalizePath("user://Фотографии");
            Directory.CreateDirectory(folder);
            string file=System.DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss_fff")+".png";
            CaptureFrame(Path.Combine(folder,file),true);
        }catch(Exception e){Notify("Недоступна папка фотографий",e.Message);}
    }
}
