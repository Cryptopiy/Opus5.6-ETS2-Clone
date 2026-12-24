using Godot;
using System;
using System.Collections.Generic;
using static Kammweg.M;

namespace Kammweg;
public partial class Main:Node3D
{
    readonly Options options=new();
    FrameMonitor monitor;
    Botany.Silhouettes silhouettes;
    SoundStage sound;
    Route road;
    Atmosphere air;
    Tide sea;
    Runoff runoff;
    Precipitation clouds;
    Spray spray;
    Stratus banks;
    Aerial volume;
    Airspace skyLife;
    Streaming scenery;
    Camera3D lens;
    Director camera;
    Backlot stage;
    Materials mats;
    Garage garage;
    Rig rig;
    Dynamics car;
    Waybill way;
    Cabin cab;
    Motorcade traffic;DinTest din;
    Closure incident;
    ImpactSite wall;
    string[] views;
    float station;
    int frame;
    bool running;
    int quit;
    string[] points;
    int step;
    bool player,qa;
    IEnumerator<int> boot;
    readonly System.Diagnostics.Stopwatch clock=new();
    public override void _Ready()
    {
        try {
            clock.Start();Folio.Salt=options.Int("salt",0);Footprint.On=options.Has("memory");if(!options.Has("cold"))Tidy.Warm();Folio.Begin(!options.Has("loose"));if(options.Has("lanes"))Larder.Rule(options.Int("lanes",1),options.Int("porters",1));Larder.Begin();Footprint.On=options.Has("memory");Footprint.Peek=options.Has("peek");LodStudy.On=options.Has("lodstudy");Model.Verify=options.Has("packcheck");
            GD.Print("Kammweg | ",OS.GetUserDataDir()," | ",RenderingServer.GetVideoAdapterName());
            road=new Route(); GD.Print(road.Verify());
            if(options.Has("country")){Streaming.RecordLand(road,options.Arg("country"));GetTree().Quit();return;}
            if(options.Has("limb")){Horizon.Draw(road,options.Arg("limb"));GetTree().Quit();return;}
            if(options.Has("machinery")){Shipping.Measure(options.Arg("machinery"));GetTree().Quit();return;}
            if(options.Has("transfer")){Transfer.Write(options.Arg("transfer"),options.Arg("part"));GetTree().Quit();return;}
            if(options.Has("channels")){Pilotage.SeaTrial(road,options.Arg("channels"));GetTree().Quit();return;}
            if(options.Has("sled")){SledTest.Check(road,options);GetTree().Quit();return;}
            if(options.Has("jobs")){Waybill.Check(road);GetTree().Quit();return;}
            if(options.Has("harvest")){Binding.Check(road);GetTree().Quit();return;}
            if(options.Has("cuttings")){EmbankmentCheck.Test(road);GetTree().Quit();return;}
            if(options.Has("chart")){
                RoadTest.Littoral(road,options.Arg("chart"));GetTree().Quit();return;
            }
            if(options.Has("atlas")){
                RoadTest.Cartography(road,options.Arg("atlas"));GetTree().Quit();return;
            }
            if(options.Has("shoecheck")){
                RideCheck.Test(road,options.Int("shoecheck",4));GetTree().Quit();return;
            }
            if(options.Has("survey")){
                RoadTest.Survey(road,options.Arg("survey"));GetTree().Quit();return;
            }
            if(options.Has("flow")){
                Flow.Check(road,options);GetTree().Quit();return;
            }
            if(options.Has("steps")){FolkCheck.Run(this,road,options);GetTree().Quit();return;}
            if(options.Has("links")){
                RoadTest.Bypass(road);GetTree().Quit();return;
            }
            if(options.Has("lap")){
                var test=new Garage();
                for(int i=0;i<options.Int("lap",1);i++){
                    test.Select((Tractor)(i%3));test.Trailer=(Body)(i%4);
                    RoadTest.Lap(road,test,options.Num("wet"),options.Num("snow"));
                }
                GetTree().Quit();return;
            }
            if(options.Has("din")){din=new(this,road,options);return;}
            // "dry" drives the whole game without a renderer: load times, the managed heap and script peaks.
            if(DisplayServer.GetName()=="headless"&&!options.Has("dry")) { GetTree().Quit(); return; }
            if(options.Has("crowns")){
                silhouettes=new(this,options.Arg("crowns"));return;
            }
            qa=options.Has("shot")||options.Has("check");
            player=!qa||options.Has("play")||options.Has("check");
            GetTree().AutoAcceptQuit=false;
            GetWindow().CloseRequested+=ShutDown;
            if(player)BeginPlayer();
            if(options.Has("check"))BeginCheck();
            boot=World().GetEnumerator();
            if(!player){while(boot.MoveNext()){}boot.Dispose();boot=null;}
        }catch(Exception e){Fail(e);}
    }
    void Fail(Exception e)
    {
        GD.PrintErr(e);
        GetTree().Quit(1);
    }
    IEnumerable<int> World()
    {
        yield return 1;
        station=options.Num("s",Route.Start);
        if(options.Has("test"))station=Route.Impact-options.Num("test",596);
        points=options.Arg("points").Split(',');
        if(options.Has("points"))station=float.Parse(points[0],System.Globalization.CultureInfo.InvariantCulture);
        mats=new Materials();
        air=new Atmosphere(this,mats);
        air.Detail(options.Int("quality",profile?.Quality??2));
        if(options.Has("scale"))Resolve(GetViewport(),options.Int("scale",100)*.01f);
        air.Look(options);
        air.Set(options.EnumOpt("weather",SkyMode.Variable),options.EnumOpt("time",Hour.Afternoon),true);
        // The renderer decides at the first frame in space that it needs programs with motion vectors
        // and reflections, and then compiles them for every material at once. An empty view behind the
        // loading picture brings that forward, so later materials compile beside the loading.
        Camera3D early=null;
        if(player){early=new Camera3D{Name="FirstLight",CullMask=0,Near=.05f,Far=60};AddChild(early);early.MakeCurrent();}
        Footprint.Mark("atmosphere");
        yield return 2;
        scenery=new Streaming(this,road,mats);
        if(options.Has("yards"))scenery.HardStanding(options.Arg("yards"));
        Footprint.Mark("country");
        if(options.Has("lineup"))scenery.People_.Lineup(options.Num("lineup",25040));
        yield return 3;
        scenery.Move(station,true);
        Footprint.Mark("sectors");
        yield return 4;
        sea=new(this,mats,air,scenery.Land);
        runoff=new(this,road,air,mats);
        clouds=new(this,mats,road);
        spray=new(this,mats);
        banks=new(this,road,scenery.Land,mats);
        skyLife=new(this,road,mats);
        air.StrikeTime=options.Num("strike",air.StrikeTime);
        if(options.Has("drive")||options.Has("test")||player){
            garage=profile?.Unit.Clone()??new Garage();
            if(!player){
                garage.Select(options.EnumOpt("truck",Tractor.Veldra));
                garage.Trailer=options.EnumOpt("trailer",Body.Curtain);
                garage.Hub=options.EnumOpt("rim",Hub.Alloy);
            }
            yield return 5;
            car=new(road,garage);
            if(options.Has("listen")||player)sound=new(this);
            if((options.Has("listen")||player)&&qa)AudioServer.SetBusVolumeDb(0,-37);
            rig=new(this,mats,garage);
            cab=new Cabin(this,mats,rig,car,road,air);
            cab.Motion=!options.Has("still");
            cab.Wiping=options.Int("wipe",0);
            TestSpawn();
            way=cab.Instruments.Course=new(road,car){Closure=!options.Has("quiet")};
            way.Start(-1,options.Int("target",-1));
            car.Pilot(options.Has("auto"));
            views=options.Arg("views","chase").Split(',');
            rig.Tick(0,car,air);
        }
        Footprint.Mark("truck");
        yield return 6;
        if(car!=null||options.Has("traffic")){
            traffic=new Motorcade(this,road,scenery.Barn);
            if(cab!=null)cab.RoadUsers=traffic;
            incident=new Closure(this,mats,road,scenery.Barn);
            traffic.Reset(station,car?.InTest==true?0:options.Int("traffic",2),!options.Has("quiet")&&car?.InTest!=true);
        }
        lens=new Camera3D{Name="Lens",Fov=options.Num("fov",55),Near=.045f,Far=13400,CullMask=VehicleArt.WorldMask|VehicleArt.Lens};
        AddChild(lens);lens.MakeCurrent();early?.QueueFree();
        if(!options.Has("flatfog")&&RenderingServer.GetRenderingDevice()!=null){
            volume=new Aerial();
            Aerial.Blur=options.Num("shutter",1);Aerial.Diagram=options.Has("vectors");
            volume.Start(lens,banks.Vapour,banks.Cells);
        }
        Footprint.Mark("traffic");
        Folio.Settle();Larder.Close();Tidy.AfterLoading();
        yield return 7;
        GD.Print("Ready in ",clock.ElapsedMilliseconds," ms, ",Folio.Summary);
        if(Footprint.On)GD.Print($"Compiled on the main thread {System.Runtime.JitInfo.GetCompilationTime(true).TotalMilliseconds:0} ms, in all {System.Runtime.JitInfo.GetCompilationTime(false).TotalMilliseconds:0} ms, {System.Runtime.JitInfo.GetCompiledMethodCount(false)} methods");
        if((options.Has("film")||player)&&car!=null)camera=new Director(lens,road,car,cab,rig,scenery.Land){RoadUsers=traffic.Flow};
        if(options.Has("stand")){
            stage=new Backlot(this,road,scenery,mats,air,rig);
            stage.Show(options.Has("bay"),garage);
        }
        if(player)ReadyPlayer();
        else SetUpView();
        running=true;
        if(options.Has("litter"))Litter.Begin();
        if(Model.Verify)GD.Print($"Packed surfaces compared {Model.Compared}, fields that differ {Model.Differing}");
        if(options.Has("folio"))Folio.Dump(options.Arg("folio"));
        LodStudy.Report();
        if(options.Has("album"))mats.Album(options.Int("album",60));
        if(options.Has("programs"))ShaderStudy.Run(this,scenery,mats);
        if(Footprint.On)GD.Print("Detail ",scenery.Detail.Weight()," | terrain ",scenery.TerrainWeight());
        Footprint.Mark("ready",true);
        if(Footprint.On)Footprint.Gains();
        if(options.Has("fleet"))CarStudy();
        if(options.Has("slow"))FrameMonitor.Slow=options.Num("slow",24);
        if(options.Has("shot")&&options.Has("bench"))monitor=new FrameMonitor(this,options.Arg("shot"),options.Has("timings"),options.Has("passes"));
    }
    public override void _Process(double delta)
    {
        if(silhouettes!=null){
            try{
                if(silhouettes.Step()){silhouettes=null;ShutDown();}
            }catch(Exception e){Fail(e);}
            return;
        }
        if(din!=null){
            try{if(!din.Step((float)delta)){din.Stop();din=null;GetTree().Quit();}}
            catch(Exception e){din=null;Fail(e);}
            return;
        }
        if(photos.Count>0)FinishPictures();
        if(quit>0){
            CleanUp();
            return;
        }
        if(!running){
            if(boot!=null&&player){
                try{
                    if(boot.MoveNext()){loading=boot.Current;ui.Invalidate();}
                    else {boot.Dispose();boot=null;}
                }catch(Exception e){Fail(e);}
            }
            return;
        }
        ulong begin=Time.GetTicksUsec();
        if(!player&&car!=null&&stage?.Active!=true&&rig.Preparing(car)){Rehearse();return;}
        float dt=(float)Math.Min(.04,delta);
        if(options.Has("shot")&&options.Has("fixed"))dt=1/Math.Max(12,options.Num("fixed",60));
        frame++;Rota.Next();Folio.Settle();
        if(frame==4&&clock.IsRunning){GD.Print("First pictures after ",clock.ElapsedMilliseconds," ms, ",Time.GetTicksMsec()," ms from the start of the program");clock.Stop();}
        if(player)PlayFrame(dt,delta,begin);
        else TestFrame(dt,delta,begin);
    }
    // The wreck is prepared before the first frame of a take. The picture stands still meanwhile.
    void Rehearse()
    {
        cab.Tick(0,true);
        rig.Prepare(car,!player);
        rig.Tick(0,car,air,cab.Lights);
        cab.Tick(0,InCab);
        wall?.Tick(0,car,air,rig.Remains);
        lens.CullMask|=VehicleArt.Inside|VehicleArt.Outside|VehicleArt.Load|VehicleArt.Lens;
        if(!rig.Preparing(car)&&camera!=null)camera.Frame(0,0);
    }
    // Retire the render targets while the renderer is still servicing main-thread work.
    // In particular, keep the scene tree alive until the last viewport has released its textures.
    void ShutDown()
    {
        if(quit>0)return;
        if(player)EndSession();
        running=false;
        quit=10;
        monitor?.Close();monitor=null;
        rig?.Remains?.Close();
        sound?.Stop();sound=null;
        volume?.Retire(lens);volume=null;
        scenery?.CloseMaps();
        if(lens!=null)lens.CullMask=0;
        foreach(var n in GetChildren()){
            if(n is SubViewport sub)sub.RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled;
            if(n is Node3D part)part.Visible=false;
        }
        GetViewport().World3D.Environment=null;
        GetViewport().Disable3D=true;
    }
    // The device and texture uploads may enqueue low priority compilation tasks
    // after a viewport is retired. Fence that queue before the script server
    // detaches the worker threads. Keep time for the rendering server to drain.
    static void ClearPending()
    {
        RenderingServer.ForceSync();
        var wait=WorkerThreadPool.AddGroupTask(Callable.From<int>(static _=>{}),8,4,false,"After renders");
        WorkerThreadPool.WaitForGroupTaskCompletion(wait);
    }
    void CleanUp()
    {
        --quit;
        if(quit==9){ClearPending();GD.Print("Passes complete");}
        if(quit==8){
            foreach(var n in GetChildren())n.QueueFree();
            car=null;rig=null;cab=null;clouds=null;spray=null;banks=null;traffic=null;incident=null;wall=null;camera=null;stage=null;way=null;
            ui=null;boot=null;prior=null;skyLife=null;glass=null;
            sea=null;runoff=null;scenery=null;air=null;lens=null;mats=null;
        }
        if(quit==6){
            GC.Collect(2,GCCollectionMode.Forced,true);
            GC.WaitForPendingFinalizers();
        }
        if(quit==3){GC.Collect();ClearPending();GD.Print("Queue retired");}
        if(quit==0){ FinishPictures(true);GD.Print("Cut complete"); GetTree().Quit(verdict); }
    }
    public override void _ExitTree(){FinishPictures(true);GD.Print("Scene exit");}
}
