using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using Bus=Godot.AudioServer;
namespace Kammweg;

public sealed partial class SoundStage
{
    float audioDelta,timePitch=1,envelope;
    bool started,engine,horn,indicator,parking;
    int changes,valve,thunder,mishap,crash,passes;
    float boost,starter,load,previous,passTimer,clap=-1,bump,slip,beep;
    float moving,roadPitch=1,lastRail;
    float engineRate;
    Vector3 lastEar;
    public uint BridgeNotes{get;private set;}
    public void MuteTruck(){
        foreach(var v in voices.Values)if(!v.Loop&&v.Player.Playing)v.Player.Stop();
        started=false;starter=clap=0;envelope=boost=load=0;
    }
    void Sync(Atmosphere air,Dynamics c,Cabin cab)
    {
        engine=c.EngineRunning;parking=c.Handbrake;horn=false;
        indicator=c.FlashOn&&(c.Left||c.Right||c.Hazard);
        valve=c.BrakeHiss;changes=c.Changes;passes=cab.Passes;
        thunder=air.StrikeCount;crash=c.Hits;mishap=c.Contacts+c.Scrapes;
        starter=0;clap=-1;started=true;previous=c.Gas;moving=0;load=c.Gas;
        engineRate=Max(610,c.Rpm);lastRail=c.S;
    }
    public void Tick(float dt,float travel,Camera3D camera,Dynamics c,Cabin cabin,Atmosphere air,Motorcade traffic)
    {
        audioDelta=Math.Clamp(dt,.0005f,.097f);
        bool inCab=cabin.Enabled;
        var ear=camera.GlobalPosition;
        if(!started){Sync(air,c,cabin);lastEar=ear;}
        float jump=lastEar.DistanceTo(ear);
        Vector3 velocity=jump>6||travel<.0005f?Vector3.Zero:(ear-lastEar)/travel;
        lastEar=ear;
        if(velocity.LengthSquared()>6400)velocity=velocity.Normalized()*80;
        var source=c.FrontAxle+Y*1.03f;
        Vector3 rel=source-ear;
        float range=rel.Length();
        var axis=rel/Max(.001f,range);
        float closeness=inCab?1:1/(1+Pow(Max(range-3.1f,0)*.036f,1.44f));
        float radial=axis.Dot(-c.Pose.Basis.Z*c.Velocity-velocity);
        float pitch=inCab?1:343/Math.Clamp(343+radial,245,465);
        float side=inCab?0:axis.Dot(camera.GlobalBasis.X);
        var instant=inCab?1:0;
        Booth=Damp(Booth,instant,16,audioDelta);
        Reflection=Damp(Reflection,air.Tunnel,11,audioDelta);
        Bearing=Damp(Bearing,side,13,audioDelta);vehicle.Pan=Bearing*.89f;
        Closeness=Damp(Closeness,closeness,17,audioDelta);
        roadPitch=Damp(roadPitch,pitch,21,audioDelta);
        timePitch=Damp(timePitch,Lerp(1,Pow(Max(Scale,.024f),.61f),.91f),24,audioDelta);
        float mix=Muted?0:Level;
        float show=FrontEnd?.087f:Paused?0:1;
        envelope=Damp(envelope,show,10,audioDelta);
        Bus.SetBusVolumeDb(scene,Db(mix));
        Bus.SetBusVolumeDb(unit,Db(Closeness*Motor*(1-.264f*Booth)));
        Bus.SetBusVolumeDb(local,Db(.086f+.914f*Booth));
        Bus.SetBusVolumeDb(rain,Db(Weather));
        shut.CutoffHz=17452*Pow(.0847f,Booth);
        stone.Wet=.028f+.285f*Reflection;
        stone.RoomSize=.54f+Reflection*.326f;
        tube.Tap1LevelDb=Db(.002f+Reflection*.261f);
        tube.Tap2LevelDb=Db(.001f+Reflection*.174f);
        tube.FeedbackLevelDb=Db(.14f+.112f*Reflection);
        if(!Paused&&!FrontEnd)Events(travel,c,cabin,air);
        if(!Paused&&!FrontEnd)Collide(travel,c,Scene(cabin,c,air));
        Mechanical(travel,c,cabin,air);
        Road(travel,c,cabin,air);
        if(traffic!=null)Others(traffic,ear,velocity,camera.GlobalBasis.X,air.Wet);
    }
    /// <summary>Block of the proving lane, for fire, steam and leaks.</summary>
    public ImpactSite Site;
    Crash Scene(Cabin cab,Dynamics c,Atmosphere air)
    {
        var r=cab.Remains;
        if(r?.Active!=true)return new(){Cab=cab.Enabled};
        return new(){Cab=cab.Enabled,ScreenOut=r.ScreenOut,Bag=r.Loot.Fired,Windows=(r.Gone(Piece.PaneLeft)?1:0)+(r.Gone(Piece.PaneRight)?1:0),
            Fire=Site?.Burning??0,Pour=Site?.Pouring??0,Steam=Site?.Steaming??0,Flap=r.Flutter};
    }
    void Events(float dt,Dynamics c,Cabin cab,Atmosphere air)
    {
        bool on=c.EngineRunning;
        bool towing=c.Truck.Tandem;
        if(on!=engine){
            var crank=voices["starter"].Player;
            crank.Stop();voices["kill"].Player.Stop();
            engine=on;
            if(on){
                One("starter",.708f,towing?.967f:1.04f);
                starter=towing?4.7f:4.34f;
            }else{
                starter=0;
                if(!c.Impacted)One("kill",.683f,towing?.93f:1.04f);
            }
        }
        starter=Max(0,starter-dt);
        if(starter>0&&c.Speed>1.3f){
            starter=Min(starter,1.35f);
            voices["starter"].Player.VolumeDb=Db(starter*.39f);
        }
        if(Horn!=horn){One("trumpet_tip",Horn?.236f:.293f,Horn?1.13f:.923f);horn=Horn;}
        if(changes!=c.Changes){
            changes=c.Changes;
            One("change",.249f,.96f+Hash(changes)*.14f);
            One("shiftvent",.162f,.81f+Hash(changes+43)*.21f);
        }
        if(valve!=c.BrakeHiss||parking!=c.Handbrake){
            parking=c.Handbrake;valve=c.BrakeHiss;
            One("vent",parking?.57f:.393f,.934f+.163f*Hash(valve+13));
            One("latch",.162f,.772f);
        }
        if(c.Reverse&&on){
            beep-=dt;
            if(beep<=0){beep+=1.105f;One("reverse",.214f,.942f);}
        }else beep=0;
        bool edge=c.FlashOn&&(c.Left||c.Right||c.Hazard);
        if(indicator!=edge){One("relay",.091f,edge?1.07f:.837f);indicator=edge;}
        if(passes!=cab.Passes||cab.Frequency>.01f&&passTimer<=0){
            passes=cab.Passes;
            float rate=Math.Clamp(cab.Frequency*1.213f,.70f,1.26f);
            if(cab.Frequency>.02f)One(passes%2==0?"sweep0":"sweep1",.137f+air.Rain*.052f,rate);
            passTimer=.21f;
        }else if(cab.Frequency<.01f)passTimer=0;
        if(thunder!=air.StrikeCount){
            thunder=air.StrikeCount;clap=.435f+Hash(thunder+3)*1.14f;
        }
        if(clap>0&&(clap-=dt)<=0)One("storm",.718f,.853f+.27f*Hash(thunder-20));
        Knocked(c);
        if(crash!=c.Hits){crash=c.Hits;One("rattle",.12f+.4f*c.Damage,.518f);}
        bump=Max(0,bump-dt);
        float strike=Min(Route.Expansion(c.S),Route.Expansion(c.S+c.Truck.Base));
        bool ahead=Route.Expansion(c.S+c.Truck.Base)<1.76f;
        bool bridge=c.Speed>15&&strike<.84f;
        if((Abs(c.RoadFeedback)>.018f||bridge)&&Abs(Route.Diff(lastRail,c.S))>2.6f&&bump==0){
            if(bridge)BridgeNotes++;
            lastRail=c.S;
            bump=bridge?.081f:.242f;
            float k=.167f+S(36,105,c.Speed)*.146f;
            One("bump",k*(ahead?1:.87f),ahead?1.06f:.87f);
            One("rattle",ahead?.173f:.124f,1.03f);
        }
    }

    // A touch with another road user or a rail.
    void Knocked(Dynamics c)
    {
        if(mishap==c.Contacts+c.Scrapes)return;
        mishap=c.Contacts+c.Scrapes;
        float level=.13f+S(0,56,c.Speed)*.398f,touch=Sat(c.Thud/14);
        if(c.Thud>1){
            // Bodywork of a car: a nudge is a dull click, a ram folds sheet and breaks the lamps.
            One("bump_car",.03f+.40f*Pow(touch,1.5f),1.14f-.22f*touch);
            if(c.Thud>4)One(c.Thud>9?"crunch1":"crunch0",.3f*Pow(touch,1.8f),1.22f);
            if(c.Thud>5)One("crumbs",.3f*touch,1.05f);
            level*=.14f+.8f*Pow(touch,1.4f);c.Thud=0;
        }
        One("scrape",level*.79f,.766f+.12f*Hash(mishap));
        One("bump",level*1.13f,.64f);
        One("rattle",.06f+.3f*level,.782f);
    }

    void Mechanical(float dt,Dynamics c,Cabin cab,Atmosphere air)
    {
        bool v8=c.Truck.Cylinders==8;
        float on=c.EngineRunning?1:0;
        var tone=c.Build.Tractor switch {Tractor.Brannar=>.953f,Tractor.Rovant=>1.043f,_=>1};
        float rpm=Max(562,c.Rpm);
        engineRate=Damp(engineRate,rpm,25,audioDelta);
        float speed=S(540,1800,engineRate);
        float idle=1-S(602,1360,engineRate);
        float pedal=c.Gas*(1-S(.013f,.18f,c.GearTime));
        load=Damp(load,pedal,pedal>load?9:15,audioDelta);
        boost=Damp(boost,c.EngineRunning?load*(.23f+.77f*speed):0,load>boost?2.16f:4.7f,audioDelta);
        float shift=starter<=0?1:S(2.07f,.04f,starter);
        float level=on*shift;
        float r=roadPitch*engineRate;
        float bearing=.62f+.38f*load;
        Run("cold",level*(.612f*idle+.075f)*(v8?1.12f:.95f),tone*Min(r,1670)/604,11);
        Run("iron",level*(.068f+.121f*idle+.033f*speed)*(v8?.72f:1),Min(r,1880)/1270*tone);
        Run("pull",level*(.097f+speed*.098f+load*(.345f+.159f*speed))*(1-idle*.55f),r/1440*tone);
        float fuel=(.158f+.213f*speed+.19f*load)*bearing*level;
        Run("knock6",v8?0:fuel,r/1200);
        Run("knock8",v8?fuel*1.143f:0,r/1200);
        Run("blower",(.002f+boost*.166f)*level,(.455f+.359f*speed+.863f*boost)*roadPitch,5.1f);
        Run("fan",(.021f+.09f*speed+.026f*boost)*level,(.63f+.65f*speed)*roadPitch);
        Run("servo",.056f*level*(.8f+.76f*load)*Motor,.56f+speed*.827f);
        Run("trumpets",Horn?1.37f:0,tone*roadPitch,41);
        previous=c.Gas;
    }
    void Road(float dt,Dynamics c,Cabin cab,Atmosphere air)
    {
        float speed=Math.Clamp(c.Speed/95,0,1.35f);
        moving=Damp(moving,speed,10,audioDelta);
        float gain=S(0,.134f,moving);
        float wet=air.Wet;
        float wind=air.Wind;
        float inOpen=1-air.Tunnel;
        float weather=air.Rain*inOpen;
        float tarmac=S(.002f,1.22f,moving);
        float wheels=gain*(.043f+tarmac*.301f);
        slip=Damp(slip,Sat(c.Brake*speed-.36f)*.18f,9f,audioDelta);
        Run("asphalt",wheels,roadPitch*(.55f+moving*.71f));
        Run("rubber",wheels*(.242f+.639f*wet)+slip,roadPitch*(.66f+.48f*moving));
        Run("axle",wheels*.183f,roadPitch*Max(.25f,moving*1.12f));
        Run("resonance",gain*(.041f+.103f*tarmac),.46f+.387f*moving);
        float outWind=inOpen*(.023f+wind*.037f)+S(0,1,moving)*.082f*Closeness;
        Run("wind",outWind,.87f+.294f*moving);
        Run("trees",inOpen*(.013f+.027f*wind),.91f+.19f*wind);
        Run("wet",weather*.254f,.867f+.156f*air.Rain);
        Run("roof",Pow(weather,.73f)*Weather*.29f,.84f+.23f*weather);
    }
    void Others(Motorcade traffic,Vector3 ear,Vector3 listener,Vector3 axis,float wet)
    {
        float loudL=0,loudR=0,truckL=0,truckR=0,shiftL=1,shiftR=1,panL=0,panR=0;
        foreach(var car in traffic.Near){
            var d=car.Driver;
            Vector3 disp=car.Pose.Origin-ear;
            float radius=disp.Length();
            bool heavy=Fleet.Large(d.Kind);
            if(radius>95)continue;
            var dir=disp/Max(.01f,radius);
            float across=axis.Dot(dir);
            float closeness=1/(1+Pow(radius*(heavy?.13f:.184f),1.81f));
            float rolling=.41f+S(0,31,d.Velocity)*.59f;
            float size=closeness*rolling;
            float pitch=343/Math.Clamp(343+dir.Dot(-car.Pose.Basis.Z*d.Velocity-listener),245,479);
            if(d.Dir<0){
                if(size<=loudL)continue;
                loudL=size;panL=across;shiftL=pitch;truckL=heavy?1:0;
            }else{
                if(size<=loudR)continue;
                loudR=size;panR=across;shiftR=pitch;truckR=heavy?1:0;
            }
        }
        left.Pan=Damp(left.Pan,.944f*panL,24,audioDelta);
        right.Pan=Damp(right.Pan,.944f*panR,24,audioDelta);
        float road=.18f+wet*.49f;
        Run("nearby",loudL*.693f,shiftL,24);
        Run("opposite",loudR*.615f,shiftR,24);
        Run("trackL",road*loudL,shiftL,24);
        Run("trackR",road*loudR,shiftR,24);
        Run("nearL",loudL*truckL*.627f,.844f*shiftL,17);
        Run("nearR",loudR*truckR*.621f,.915f*shiftR,17);
    }
}
