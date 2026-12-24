using Godot;
using System;
using static Kammweg.M;

namespace Kammweg;
public partial class Main:Node3D
{
    void TestSpawn()
    {
        if(options.Has("test")){
            // One process can film several takes: plan=Full:90,Offset:60 with takes=5 frames each.
            wall??=new(this,road,mats);
            var plan=options.Arg("plan",options.Arg("hit","Full")+":"+options.Arg("kmh","0")).Split(',');
            var take=plan[step/Math.Max(1,options.Int("takes",999))%plan.Length].Split(':');
            if(take.Length>3)ExchangeUnit(Enum.Parse<Tractor>(take[2],true),Enum.Parse<Body>(take[3],true));
            var hit=Enum.Parse<Strike>(take[0],true);
            float goal=float.Parse(take[1],System.Globalization.CultureInfo.InvariantCulture)/3.6f;
            float run=options.Num("jump",options.Num("test",596));
            if(options.Has("lead"))run=goal*options.Num("lead")+car.Truck.Base+car.Truck.Tip;
            car.StartTest(hit,run,options.Has("lead")||options.Has("jump")?options.Num("v",goal):options.Num("v"),goal);
            station=car.S;
            return;
        }
        var q=road.Sample(station);var link=Spur.At(q);
        bool side=options.Has("ramp");
        float center=side&&link.Active?link.Aim(q.Lane):
            q.Lane-(options.Has("quiet")?0:Flow.Obstruction(station)*q.Width);
        car.Reset(station,options.Num("v"),center);
        car.TakeRamps(side);
    }
    // plan=Full:90:Rovant:Tanker films every take with a unit of its own.
    void ExchangeUnit(Tractor type,Body body)
    {
        if(traffic==null||garage.Tractor==type&&garage.Trailer==body)return;
        var unit=garage.Clone();unit.Select(type);unit.Trailer=body;
        bool interior=NewCab(car.Build,unit);
        garage=unit;car=new Dynamics(road,garage);
        if(!Matching(rig.Trim,garage))rig.Build(garage);
        cab.Connect(car,interior);
        way=cab.Instruments.Course=new(road,car){Closure=!options.Has("quiet")};
        way.Start(-1,options.Int("target",-1));
        if(camera!=null)camera=new Director(lens,road,car,cab,rig,scenery.Land){RoadUsers=traffic.Flow};
    }
    bool InCab=>camera?.Inside??(car!=null&&views[step%views.Length]=="cab");
    void SetUpView()
    {
        if(car!=null){
            cab.Lights=(int)ViewArg("lamps");
            if(options.Has("gap")){
                var kind=(Vehicle)(int)ViewArg("pace",6);
                traffic.Flow.GapStudy(station,kind,ViewArg("gap"),ViewArg("slow",options.Num("v")),ViewArg("beside",99)<90?ViewArg("beside"):null);
            }
        }
        if(options.Has("batter"))traffic?.Flow.Batter(options.Num("batter"));
        if(options.Has("sunaz")){
            int hr=(int)ViewArg("hours",(int)air.Time);
            air.AzimuthOffset=ViewArg("sunaz")*Deg-Atmosphere.Azimuths[hr];
            air.Tilt=ViewArg("sunel")*Deg-Atmosphere.Heights[hr]*Deg;
        }
        if(options.Has("blockU"))scenery.Dock.Phase=ViewArg("blockU");
        if(options.Has("hoist"))scenery.Dock.Pace=ViewArg("hoist");
        if(options.Has("hide")||options.Has("flat"))Ablation.Apply(this,ViewText("hide"),ViewText("flat"));
        if(options.Has("skies"))air.Set((SkyMode)(int)ViewArg("skies"),(Hour)(int)ViewArg("hours",(int)air.Time),true);
        if(camera!=null){
            string name=views[step%views.Length];
            if(!Enum.TryParse<Viewpoint>(name,true,out var type))type=name=="chase"?Viewpoint.Follow:Viewpoint.Seat;
            camera.AutoPan=options.Has("pan");
            camera.Select(type);
            camera.Rate=ViewArg("orbit",1);
            camera.PoseForTest(ViewArg("yaw"),ViewArg("pitch"),ViewArg("optical",1),ViewArg("lean")>.5f);
            camera.Frame(0,0);
        }else {cab?.Tick(0,InCab);Place();}
        if(options.Has("scales"))Resolve(GetViewport(),ViewArg("scales",100)*.01f);
        if(options.Has("without"))Ablation.Without(this,ViewText("without"),air,lens);
    }
    string ViewText(string key){var a=options.Arg(key).Split(',');return a[step%a.Length];}
    float ViewArg(string key,float fallback=0){
        if(!options.Has(key))return fallback;
        var a=options.Arg(key).Split(',');
        return float.TryParse(a[step%a.Length],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float x)?x:fallback;
    }
    void Place()
    {
        if(stage?.Active==true){
            stage.Angle=ViewArg("yaw")*Deg;stage.Elevation=ViewArg("pitch")*Deg;
            stage.Framing=(int)ViewArg("kind");stage.Dolly=ViewArg("optical",1);
            return;
        }
        if(options.Has("fleet"))return;
        var q=road.Sample(station);
        if(car!=null){
            var pose=car.Pose;
            string shot=views[step%views.Length];
            if(shot=="cab"){
                cab.Position(lens,ViewArg("yaw")*Deg,ViewArg("pitch")*Deg,ViewArg("lean"),ViewArg("fov",Cabin.DefaultFov));return;
            }
            lens.CullMask=VehicleArt.WorldMask|VehicleArt.Outside|VehicleArt.Load;
            lens.Near=.045f;
            if(wall!=null&&shot.StartsWith("wall")){
                var (eye,subject,angle)=shot switch {
                    "wallclose"=>(V(-5.38f,1.48f,1.22f),V(0,1.53f,1.422f),31f),
                    "wallaxle"=>(V(-3.15f,.326f,3.717f),V(-1.3f,.839f,.833f),44f),
                    "wallrear"=>(V(4.102f,2.369f,12.62f),V(-.142f,1.591f,.65f),32f),
                    "wallplate"=>(V(-1.324f,1.595f,4.553f),V(.27f,1.404f,0),47f),
                    "wallfar"=>(V(7.5f,1.8f,-5.7f),V(0,1.653f,10.48f),21.1f),
                    "walltower"=>(V(-5.8f,9.3f,4.16f),V(0,1.38f,3.97f),57.6f),
                    "wallside"=>(V(-12.4f,1.531f,3.659f),V(0,1.669f,4.631f),32.7f),
                    _=>(V(-21.18f,2.75f,9.44f),V(0,1.66f,7.411f),31.4f)
                };
                lens.Position=wall.Pose*eye;lens.Fov=ViewArg("fov",angle);
                lens.LookAt(wall.Pose*subject,Y);return;
            }
            var (offset,target,fov)=shot switch{
                "face"=>(V(-5.44f,2.1f,-13.1f),V(0,1.94f,-2.14f),27f),
                "low"=>(V(-2.144f,.66f,-5.569f),V(-1.06f,.79f,-3.9f),56f),
                "side"=>(V(-12.2f,2.58f,-3.62f),V(0,1.79f,-1.78f),25f),
                "front"=>(V(-6.19f,3.98f,-18.46f),V(0,1.85f,.2f),26f),
                "rear"=>(V(-4.27f,3.15f,18.93f),V(0,2.04f,10f),36f),
                "back"=>(V(1.02f,2.25f,18.211f),V(0,1.944f,11.02f),42f),
                "bump"=>(V(-7.4f,2.5f,-4.4f),V(.2f,.9f,-9.4f),46f),
                "bumpr"=>(V(6.6f,2.5f,-3.4f),V(-.2f,.9f,-8.8f),48f),
                "rim"=>(V(-2.38f,.675f,-3.85f),V(-1,.582f,-3.52f),48f),
                _=>(V(-4.83f,5.25f,23.24f),V(-.12f,2.31f,-4f),43f)
            };
            lens.Fov=options.Num("fov",fov);
            lens.Position=pose*offset;
            lens.LookAt(pose*target,Y);
            return;
        }
        lens.Position=q.P(ViewArg("x",q.Lane-.53f),ViewArg("h",2.63f));
        if(options.Has("altitude"))lens.Position=new Vector3(lens.Position.X,ViewArg("altitude"),lens.Position.Z);
        lens.Basis=q.Basis*RY(ViewArg("yaw")*Deg)*RX(ViewArg("pitch",-6)*Deg);
        lens.Fov=ViewArg("fov",55);
    }
    int lastRim=-1;
    float patchAir,patchDown,patchUp,patchFlex;
    void GaugeAxles()
    {
        void Count(WheelSet w){
            patchAir=MathF.Max(patchAir,w.AirGap);
            patchDown=MathF.Min(patchDown,w.Drop);
            patchUp=MathF.Max(patchUp,w.Lift);
            patchFlex=MathF.Max(patchFlex,w.Compression);
        }
        Count(rig.Axles);Count(rig.Bogie);
    }
    // trace prints the stages of every frame whose own work took longer than ten milliseconds, and of
    // every frame longer than thirty.
    bool tracing=>options.Has("trace");
    ulong split;string stages="";double paused;long given;
    void Traced(string last,string where,double delta)
    {
        Stage(last);float all=0;foreach(var p in stages.Split(' ',StringSplitOptions.RemoveEmptyEntries))if(float.TryParse(p,out float x))all+=x;
        double pause=GC.GetTotalPauseDuration().TotalMilliseconds;long made=GC.GetTotalAllocatedBytes();
        if(all>10||delta>.03)GD.Print($"Long tick {where} frame {delta*1000:F1} ms, own {all:F1}:{stages} | collector {pause-paused:F1} ms, {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}, new {(made-given)/1024} KB");
        paused=pause;given=made;
    }
    void Stage(string name)
    {
        ulong now=Time.GetTicksUsec();
        if(now-split>900)stages+=$" {name} {(now-split)*.001f:F1}";
        split=now;
    }
    void TestFrame(float dt,double delta,ulong begin)
    {
        Trace.Start();Sampler.Phase=0;
        if(options.Has("sample")){
            if(frame==60)Sampler.Begin();
            else if(frame==(int)ViewArg("frames",100)-4)Sampler.Report($"take {step} at {station:0} m, {views[step%views.Length]}");
        }
        bool trace=tracing;
        if(trace){split=begin;stages="";Wreckage.Watch??=Stage;Stage("before");}
        if(sound!=null){
            if(options.Has("listen")){
                if(step==0&&frame==12)sound.Capture(System.IO.Path.ChangeExtension(options.Arg("shot"),"wav"));
                if(options.Has("audit")){
                    sound.Horn=step==0&&frame>=44&&frame<75;
                    if(step==0&&frame==19)car.Signal(1);
                    if(step==1&&frame==39)car.Signal(1);
                    if(step==1&&frame==61)car.BrakeHiss++;
                }else if(options.Has("motor")){
                    if(step==0&&frame==13)car.EngineRunning=false;
                    if(step==0&&frame==152)car.EngineRunning=true;
                    if(step==1&&frame==16)car.Pilot(true);
                    if(step==2&&frame==84)car.Signal(0);
                }
            }else sound.Horn=Input.IsPhysicalKeyPressed(Key.H);
        }
        traffic?.Flow.Move(dt,station,car,air.Wet,air.Snow);
        Trace.Lap("flow");
        if(car!=null){
            float KeyVal(Key k)=>Input.IsPhysicalKeyPressed(k)?1:0;
            var input=new DriverInput(KeyVal(Key.W),KeyVal(Key.S),KeyVal(Key.A)-KeyVal(Key.D),KeyVal(Key.Space)>0);
            if(options.Has("pedal")){
                float pedal=ViewArg("pedal");
                input=new DriverInput(MathF.Max(0,pedal),MathF.Max(0,-pedal),ViewArg("steering"),false);
                int signal=(int)ViewArg("signal");
                if(frame==1&&signal!=0)car.Signal(signal==2?0:signal);
                if(frame==1&&ViewArg("backward")>0)car.Reverse=true;
            }
            car.Tick(dt,input,air.Wet,air.Snow,traffic.Flow.Guidance(car));if(trace)Stage("solver");
            traffic.Flow.CheckTouches(car);
            way?.Tick(dt);
            if(stage?.Active!=true)rig.Tick(dt,car,air,cab.Lights);if(trace)Stage("rig");
            if(options.Has("shoes"))GaugeAxles();
            station=car.S;
        }else station=Route.Mod(station+dt*options.Num("v"));
        Trace.Lap("truck");
        scenery.Move(station);
        Trace.Lap("sectors");
        if(camera!=null)camera.Frame(dt,dt);
        else cab?.Tick(dt,InCab,ViewArg("yaw")*Deg);
        Trace.Lap("cab");
        scenery.Animate(dt,station,air,traffic?.Flow.Density??0);
        Trace.Lap("animate");
        if(camera==null)Place();
        if(!options.Has("localx")&&!options.Has("coastu"))air.Observe(dt,dt,station,InCab,lens.Position,road);
        if(stage?.Active==true)stage.Frame(dt,lens);
        if(options.Has("coastu")){
            var target=HighCoast.Out(ViewArg("coastu"),ViewArg("coastv"),ViewArg("coasty"));
            if(options.Has("wateru"))lens.Position=HighCoast.Out(ViewArg("wateru"),ViewArg("waterv"),ViewArg("watery"));
            lens.LookAt(target,Y);
        }
        // attach=-1 leaves this take to its usual camera.
        if(options.Has("localx")&&ViewArg("attach")>-1){
            Transform3D anchor=Transform3D.Identity;
            if(options.Has("attach")){
                if(ViewArg("attach")==1)anchor=car.Pose.TranslatedLocal(-Z*car.Truck.Base);
                if(ViewArg("attach")==2)anchor=rig.LoadNode.GlobalTransform;
                if(ViewArg("attach")==3){
                    var section=road.Sample(ViewArg("fixture",station));
                    anchor=section.T(ViewArg("shore",1)*section.Half);
                }
                if(ViewArg("attach")==7){
                    var section=road.Sample(ViewArg("fixture",station));
                    float d=ViewArg("side",13);
                    if(options.Has("creek"))d=Linden.Creek(section.S).At(Linden.Creek(section.S).Radius+d);
                    anchor=new Transform3D(M.Frame(M.Flat(section.F).Normalized(),Y),scenery.Land.Sample(section.S,d).Position);
                }
                if(ViewArg("attach")==6){
                    var section=road.Sample(ViewArg("fixture",station));
                    anchor=Pick.FindModel(this,options.Arg("sample"),section.P(ViewArg("side",13)));
                }
                if(ViewArg("attach")==8)anchor=scenery.Dock.CabAt((int)ViewArg("fixture"));
                if(ViewArg("attach") is 4 or 5)anchor=scenery.Wharf((int)ViewArg("fixture",station),ViewArg("attach")==5);
            }
            lens.Position=anchor*V(ViewArg("localx"),ViewArg("localy"),ViewArg("localz"));
            if(options.Has("pull")){
                float w=(float)car.Distance*options.Num("pull");
                lens.Position+=anchor.Basis*V(-w,w*.129f,w*.202f);
            }
            lens.LookAt(anchor*V(ViewArg("aimx"),ViewArg("aimy"),ViewArg("aimz")),anchor.Basis.Y);
            lens.Fov=ViewArg("fov",55);
        }
        if(options.Has("localx")||options.Has("coastu"))air.Observe(dt,dt,station,InCab,lens.Position,road);
        if(options.Has("binder")){
            int i=(int)ViewArg("binder");
            var pose=scenery.Harvester(System.Math.Abs(i),i<0);
            lens.Position=pose*V(ViewArg("localx"),ViewArg("localy"),ViewArg("localz"));
            lens.LookAt(pose*V(ViewArg("aimx"),ViewArg("aimy"),ViewArg("aimz")),Y);
            lens.Fov=ViewArg("fov",51);
        }
        if(options.Has("flycam"))skyLife.LookAtFlight(lens,air,(int)ViewArg("flycam"));
        Trace.Lap("view");
        if(trace)Stage("scene");
        scenery.Detail.Shaken=car?.Impacted==true&&car.ImpactTime<4;
        scenery.Detail.Move(lens,air,InCab?cab:null);
        Trace.Lap("detail");
        rig?.Glass(lens,air,cab.Sweep,car.FrameCrush,stage?.Active==true,cab.VisibleReturns);
        if(options.Has("pull")&&car!=null){
            int detail=rig.Axles.All[0].Level;
            if(lastRim!=detail){
                lastRim=detail;
                GD.Print($"Rim transition at step {step}/{frame}, level {detail}, distance {car.Distance}, aperture {lens.Fov}");
            }
        }
        Trace.Lap("glass");
        traffic?.Render(dt,lens,air);
        Trace.Lap("traffic");
        incident?.Tick(station,air,traffic.Flow.Event);
        if(trace)Stage("detail");
        wall?.Tick(dt,car,air,rig?.Remains);if(trace)Stage("block");
        sea.Tick(station,lens);
        runoff.Tick(station,lens,traffic,car,cab,scenery.Lights,incident);
        clouds.Illuminate(lens,air,car,cab,traffic,scenery.Lights,incident,mats.ShaderMat("mist"));
        clouds.Tick(dt,station,lens,air,car,cab);
        spray.Tick(air,car,cab,traffic);
        banks.Tick(air,lens);
        volume?.SetAir(air,lens,stage?.Active!=true);
        skyLife.Tick(air,lens);
        if(trace)Stage("effects");
        if(sound!=null)sound.Site=wall;
        sound?.Tick((float)delta,dt,lens,car,cab,air,traffic);
        Trace.Lap("weather");
        lens.CullMask|=VehicleArt.Lens;
        if(options.Has("nobanks"))lens.CullMask&=~Stratus.Veil;
        if(options.Has("without"))Ablation.Rest();
        if(options.Has("peel")&&step==points.Length-1)Footprint.Peel(this,air,lens,frame);
        if(options.Has("viewcost"))Footprint.Views(this,mats,frame);
        if(trace)Traced("sound",$"{step}/{frame}",delta);
        monitor?.Add(begin,delta,step,frame,station,car,air,sound);
        if(options.Has("litter")&&frame%300==0)Litter.Report($"at {station:0} m");
        if(Footprint.On&&step==0&&options.Has("marks")&&Array.IndexOf(options.Arg("marks").Split(','),frame.ToString())>=0)Footprint.Mark($"frame {frame}",true);
        if(Footprint.On&&frame==(int)ViewArg("frames",50)-1)Footprint.Mark($"take {step}",options.Has("pages"));
        if(options.Has("shot")&&frame==(int)ViewArg("frames",50)){
            if(car?.InTest==true)GD.Print($"Impact {car.Hit} {car.ImpactTime:F3} sec {car.ImpactSpeed*3.6f:F1} km/h at {car.S:F2}, crush {car.Wreck?.Depth??0:F2}, flank {car.Wreck?.Flank??0:F2}, lift {car.WheelLift:F3}, folds {rig?.Remains?.Folds} mean {rig?.Remains?.Spent/Math.Max(1,rig?.Remains?.Folds??1):F1} max {rig?.Remains?.Slowest:F1} ms");
            if(options.Has("shoes")){
                GD.Print($"Contact {step} at {station:F3} max air {1000*patchAir:F2} mm, spring {1000*patchDown:F2} to {1000*patchUp:F2} mm, max deflection {1000*patchFlex:F2} mm");
                patchAir=patchDown=patchUp=patchFlex=0;
            }
            if(sound!=null&&options.Has("listen"))GD.Print($"Acoustics {step}, attenuation {sound.Closeness:F3}, cutoff {sound.OutsideCutoff:F0}, tube {sound.PipeLevel:F2}, booth {sound.Booth:F2}, turbo {sound.Turbo:F2}");
            if(Folio.Audit() is {Length:>0} late)GD.PushError("Pictures set too late:",late);
            if(options.Has("copse"))Pick.Copse(this,lens,road,station,ViewArg("copse",70));
            if(options.Has("stand"))Pick.Stand(this,lens,ViewArg("stand",60),ViewArg("least",2));
            if(options.Has("pickx"))Pick.At(this,lens,ViewArg("pickx"),ViewArg("picky",.5f));
            if(options.Has("budget")){
                if(options.Arg("budget")=="all")TriangleStudy.Everywhere(this,lens,options.Int("rows",24));
                else TriangleStudy.Collect(this,lens);
            }
            if(options.Has("census"))TriangleStudy.Census(this,options.Arg("census"),options.Int("rows",70));
            if(InCab&&options.Has("silver")){
                GD.Print($"Silver visible={cab.VisibleReturns} drawn={cab.Drawn} lens={lens.Fov:F1} at={station:F2}");
                if(options.Has("budget"))
                    for(int i=0;i<2;i++)if((cab.Drawn&(1<<i))!=0)TriangleStudy.Collect(this,cab.Looking(i));
            }
            if(InCab)GD.Print($"Hub {lens.UnprojectPosition(cab.HubPosition)} / {GetViewport().GetVisibleRect().Size}  steer {car.Steer} | {car.Speed:F1} km/h");
            if(options.Has("flock"))skyLife.Tally(lens,air);
            if(options.Has("meter"))GD.Print($"EV {station:F1} {air.Tunnel:F3} tunnel  {air.Exposure:F3} x    {air.Sun.LightEnergy:F3} sun    {air.Wet:F2} wet   {air.Snow:F2} snow   {air.Flash:F2} flash");
            var dir=options.Arg("shot");
            if(step!=0)dir=System.IO.Path.ChangeExtension(dir,null)+"-"+step+".png";
            if(options.Has("suncheck"))scenery.SolarCheck(lens,dir);
            if(options.Has("specimen"))runoff.Inspect(dir);
            if(options.Has("pool"))sea.Inspect(dir,ViewArg("poolx",-1),ViewArg("pooly",.5f),this);
            var err=CaptureFrame(dir);
            GD.Print($"Shot {err} {dir} at {station:F2}, {Engine.GetFramesPerSecond()} fps, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} calls");
            if(++step<System.Math.Max(points.Length,views?.Length??options.Arg("fleet").Split(',').Length)){
                if(points.Length>1)station=float.Parse(points[step%points.Length],System.Globalization.CultureInfo.InvariantCulture);
                if(car!=null&&points.Length>1){
                    TestSpawn();way.Start(-1,options.Int("target",-1));car.Pilot(options.Has("auto"));rig.Tick(0,car,air);
                }
                if(points.Length>1)traffic?.Reset(station,options.Int("traffic",2),!options.Has("quiet"));
                frame=0;
                if(options.Has("takes")){
                    if(step%options.Int("takes")==0){TestSpawn();car.Pilot(options.Has("auto"));rig.Tick(0,car,air);scenery.Move(station,true);SetUpView();}
                    return;
                }
                if(options.Has("continuous")&&points.Length<=1)return;
                scenery.Move(station,true);
                SetUpView();
                if(options.Has("fleet"))CarStudy();
            }else{
                ShutDown();
            }
        }
    }
}
