using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

public enum Page{Loading,Home,Drive,Pause,Garage,Dispatch,Map,Shoot,Settings,Help,Credits,Arrival,Exit,Abandon}
public partial class Main
{
    Profile profile;
    Overlay ui;
    Page page=Page.Loading;
    int row,loading,lastJob,requestedJob;
    readonly Stack<(Page page,int selection)> history=new(6);
    float elapsed,sinceSave,sinceStart;
    float messageTime;
    string message="",secondLine="";
    bool driving,demonstration,photo,frozen,slow,clean;
    bool stageDriving=>stage?.Active==true;
    bool ReadyToRoll=>page==Page.Drive&&!(frozen||photo);
    float Rate=>slow?Speeds[profile.TimeRate]:1;
    static readonly float[] Speeds=[.5f,.25f,.125f,.05f];
    int photoDelay;
    int helpSheet;
    void BeginPlayer()
    {
        Tidy.Prefer();
        profile=Profile.Read(qa,options.Has("resume"));
        ui=new Overlay(this,DisplayPage);
        GetWindow().FocusExited+=LostFocus;
        if(!qa&&profile.Fullscreen)Full(true);
        var bounds=DisplayServer.ScreenGetUsableRect(GetWindow().CurrentScreen).Size;
        if(!qa&&!profile.Fullscreen&&(bounds.X<GetWindow().Size.X+16||bounds.Y<GetWindow().Size.Y+42)){
            float ratio=Min((bounds.X-16)/1600f,(bounds.Y-48)/900f);
            var extent=new Vector2I((int)(1600*ratio),(int)(900*ratio));
            GetWindow().Size=extent;
            GetWindow().Position=DisplayServer.ScreenGetUsableRect(GetWindow().CurrentScreen).Position+(bounds-extent)/2;
        }
    }
    void ReadyPlayer()
    {
        stage=new Backlot(this,road,scenery,mats,air,rig);
        stage.Show(false,garage);
        Configure();
        SetPage(Page.Home);
        SetupTest();
    }
    void Configure()
    {
        if(profile.Quality!=air.Quality)air.Detail(profile.Quality);
        sound.Level=profile.Sound/100f;sound.Motor=profile.Motor/100f;sound.Weather=profile.Rain/100f;
        car.Cruise=profile.Limit;
        camera.CabFov=profile.Field;
        camera.Sensitivity=profile.Mouse*.01f;
        cab.Motion=demonstration?profile.Scene.Motion:profile.Motion;
        Resolve(GetViewport(),Scales[profile.Render]);
    }
    // Below the native size FSR 2 rebuilds the picture from several jittered frames and
    // replaces the ordinary temporal filter.
    static void Resolve(Viewport view,float ratio)
    {
        if(Abs(view.Scaling3DScale-ratio)>.0001f)view.Scaling3DScale=ratio;
        bool rebuild=ratio<.999f;
        var mode=rebuild?Viewport.Scaling3DModeEnum.Fsr2:Viewport.Scaling3DModeEnum.Bilinear;
        if(view.Scaling3DMode!=mode)view.Scaling3DMode=mode;
        if(view.UseTaa==rebuild)view.UseTaa=!rebuild;
        view.FsrSharpness=.35f;
    }
    static readonly float[] Scales=[.6f,.77f,.88f,1,1.25f];
    static readonly string[] ScaleNames=["Быстро","Игра","Чётко","Съёмка","Запас"];
    void Full(bool full)
    {
        profile.Fullscreen=full;
        if(!qa)GetWindow().Mode=full?Window.ModeEnum.Fullscreen:Window.ModeEnum.Windowed;
    }
    void Notify(string headline,string detail="",float seconds=2.15f)
    {
        message=headline;secondLine=detail;messageTime=seconds;
    }
    void Remember()
    {
        if(profile==null||!running||!driving||demonstration||prior!=null||car.InTest)return;
        var state=displayState??air.Save();
        profile.Last=new(){
            Station=car.S,Job=way.Index,Target=way.Target,Remaining=way.Remaining,Metres=way.Travel,
            Elapsed=way.Elapsed,Branch=car.Branch,TakeExit=car.Ramps,Incident=traffic.Flow.Event,
            Traffic=traffic.Flow.Density,Weather=state.Mode,Time=state.Time,Wet=state.Wet,Snow=state.Snow
        };
        profile.Unit=car.Build.Clone();
        sinceSave=0;
    }
    void EndSession()
    {
        ReleaseControls();
        Remember();
        if(running)profile?.Save();
    }
    void PlayFrame(float dt,double delta,ulong begin)
    {
        elapsed+=dt;armed=Max(0,armed-dt);
        if(tracing){split=begin;stages="";Wreckage.Watch??=Stage;Stage("before");}
        if(qa)RunTestInput();
        if(quit>0)return;
        if(page==Page.Shoot&&previewTime>=0){
            previewTime-=dt;
            if(previewTime<=0)Preview();
        }
        if(photoDelay>0&&--photoDelay==0)Snapshot();
        bool inShowroom=stageDriving;
        // The run waits until the metal is cut. The settings page only lets the long work start early.
        bool arming=driving&&!stageDriving&&rig.Preparing(car);
        if(arming&&(page is Page.Drive or Page.Pause||rig.Remains?.Rehearsing!=true))Arrange(page is Page.Drive or Page.Pause);
        float roll=ReadyToRoll&&!arming?dt*Rate:0;
        sound.Scale=Rate;
        sound.Horn=ReadyToRoll&&Down(Key.H);
        sound.Paused=roll==0;
        sound.FrontEnd=inShowroom;
        if(inShowroom){
            stage.Frame(dt,lens);
            InspectInterior();
            scenery.Detail.Move(lens,air);
            rig.Glass(lens,air,.049f,0,true);
        }else{
            if(page==Page.Drive){
                ListenMotion(dt);
                sinceStart+=dt;
                messageTime=Max(0,messageTime-dt);
            }
            if(roll>0)AdvanceTrip(roll);
            if(tracing)Stage("solver");
            if(page==Page.Shoot&&prior!=null)roll=dt;
            RoadPicture(roll,dt);
        }
        sound.Site=wall;
        sound.Tick((float)delta,roll,lens,car,cab,air,inShowroom?null:traffic);
        ui.Invalidate();
        if(tracing)Traced("sound",$"play {car?.ImpactTime??0:F2} s",delta);
        monitor?.Add(begin,delta,step,frame,station,car,air,sound);
        if(qa)EndTestFrame();
    }
    bool Arming=>page==Page.Drive&&driving&&!stageDriving&&rig?.Preparing(car)==true;
    float armed;
    void Arrange(bool shown)
    {
        if(rig.Interior==null)cab.Tick(0,true);
        rig.Prepare(car,false);
        if(!shown)return;
        // Behind the page the whole wreck is drawn from both sides once.
        lens.CullMask|=VehicleArt.Inside|VehicleArt.Outside|VehicleArt.Load;
        if(!rig.Preparing(car)){camera.Select(camera.Kind);armed=.45f;}
    }
    void RoadPicture(float rolling,float dt)
    {
        bool viewing=page is Page.Drive or Page.Shoot;
        rig.Tick(rolling,car,air,cab.Lights);if(tracing)Stage("rig");
        scenery.Move(station);
        camera.Frame(viewing?dt:0,rolling);if(tracing)Stage("camera");
        air.Observe(rolling,viewing?dt:0,station,InCab,lens.Position,road);
        if(page==Page.Shoot&&!peek&&!camera.Inside){
            // Preserve the eye position and rotate only the external preview clear of the option panel.
            float cut=camera.Kind switch{Viewpoint.Follow=>.068f,Viewpoint.Tail=>.043f,Viewpoint.Lead=>.199f,
                Viewpoint.Axle or Viewpoint.Roof=>.03f,_=>.145f};
            float angle=Atan(Tan(lens.Fov*Deg*.5f)*lens.GetViewport().GetVisibleRect().Size.Aspect()*2*cut);
            lens.Basis=lens.Basis*RY(angle);
        }
        scenery.Animate(rolling,station,air,traffic.Flow.Density);
        scenery.Detail.Shaken=car.Impacted&&car.ImpactTime<4;
        scenery.Detail.Move(lens,air,InCab?cab:null);if(tracing)Stage("detail");
        rig.Glass(lens,air,cab.Sweep,car.FrameCrush,false,cab.VisibleReturns);
        traffic.Render(rolling,lens,air);
        incident.Tick(station,air,traffic.Flow.Event);
        wall?.Tick(rolling,car,air,rig.Remains);if(tracing)Stage("block");
        sea.Tick(station,lens);
        runoff.Tick(station,lens,traffic,car,cab,scenery.Lights,incident);
        clouds.Illuminate(lens,air,car,cab,traffic,scenery.Lights,incident,mats.ShaderMat("mist"));
        clouds.Tick(rolling,station,lens,air,car,cab);
        spray.Tick(air,car,cab,traffic);
        banks.Tick(air,lens);
        volume?.SetAir(air,lens,stage?.Active!=true);
        skyLife.Tick(air,lens);
        lens.CullMask|=VehicleArt.Lens;if(tracing)Stage("effects");
        if(rig.Remains?.Rehearsing==true&&page is Page.Drive or Page.Pause)lens.CullMask|=VehicleArt.Inside|VehicleArt.Outside|VehicleArt.Load;
    }
    void AdvanceTrip(float seconds)
    {
        float old=car.Distance;
        traffic.Flow.Move(seconds,station,car,air.Wet,air.Snow);
        car.Tick(seconds,ReadPedals(),air.Wet,air.Snow,traffic.Flow.Guidance(car));
        traffic.Flow.CheckTouches(car);
        station=car.S;
        if(!demonstration){
            profile.TotalMetres+=Math.Clamp(Abs(car.Distance-old),0,8);
            sinceSave+=seconds;
            if(sinceSave>18){Remember();profile.Save();}
        }
        if(way.Tick(seconds)){
            sound.Delivered();
            if(way.Completed>=0){
                lastJob=way.Completed;
                profile.Delivered++;
                Remember();profile.Save();
                if(!clean)Open(Page.Arrival);
                else Notify("Груз доставлен",Waybill.Offers[lastJob].City);
            }else Notify("Пункт назначения достигнут");
        }
    }
}
