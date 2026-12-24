using Godot;
using System;
using System.Collections.Generic;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Records the noise of the crashes without a window: every kind of blow at three speeds, in
/// real time, from the road and from the seat. din=folder [cab] [trailer=] [hit=] [only=kmh].
/// knock=2,5,9,14 records touches with a car of the traffic at these speeds, m/s.</summary>
public sealed class DinTest
{
    readonly Route road;readonly SoundStage sound;readonly string folder;readonly bool cab;
    readonly Queue<(Strike hit,int kmh,Body load)> plan=[];
    readonly Tractor type;
    (Strike hit,int kmh,Body load) now;
    readonly Queue<float> knocks=[];float knock;int touches;
    Dynamics car;Shape shape;Breakage broken;Laminate pane;Loot loot;float clock=-1,length;TruckSpec truck;Vector3 eye;
    public DinTest(Node owner,Route path,Options options)
    {
        road=path;folder=options.Arg("din");cab=options.Has("cab");type=options.EnumOpt("truck",Tractor.Brannar);length=options.Num("time",4);
        System.IO.Directory.CreateDirectory(folder);
        foreach(var hit in Enum.GetValues<Strike>())if(!options.Has("hit")||hit==options.EnumOpt("hit",hit))
            foreach(int v in new[]{30,60,90})if(!options.Has("only")||options.Int("only",v)==v)
                foreach(var load in Enum.GetValues<Body>())if(options.Has("loads")||load==options.EnumOpt("trailer",Body.Curtain))plan.Enqueue((hit,v,load));
        if(options.Has("knock")){plan.Clear();foreach(var k in options.Arg("knock").Split(','))knocks.Enqueue(float.Parse(k,System.Globalization.CultureInfo.InvariantCulture));}
        sound=new(owner);
    }
    bool Begin()
    {
        if(knocks.TryDequeue(out knock)){
            car=SledTest.Car(road,type,Body.Curtain);truck=car.Truck;car.Velocity=20;car.Contacts=touches;
            clock=0;sound.Capture(System.IO.Path.Combine(folder,$"Knock{knock:0}{(cab?"_cab":"")}.wav"));return true;
        }
        if(!plan.TryDequeue(out now))return false;
        car=SledTest.Car(road,type,now.load);truck=car.Truck;eye=V(truck.DriverX,truck.Eye,truck.EyeZ+truck.Base);
        float v=now.kmh/3.6f;car.StartTest(now.hit,MathF.Max(14,v*.7f+8),v,v);car.Pilot(true);
        for(int i=0;i<900&&!car.Impacted&&(car.Wreck==null);i++)car.Tick(1/240f,default,0,0,new(0,100));
        shape=new();broken=new(truck,type);foreach(var p in broken.Parts.Values){p.Low=V(-.4f,.6f,truck.Front);p.High=V(.3f,1.1f,truck.Front+.2f);}
        pane=new(truck,type);loot=new();
        clock=0;sound.Capture(System.IO.Path.Combine(folder,$"{now.hit}{now.kmh}_{now.load}{(cab?"_cab":"")}.wav"));
        return true;
    }
    /// <summary>False when all of the takes are on disk.</summary>
    public bool Step(float delta)
    {
        if(clock<0&&!Begin())return false;
        delta=MathF.Min(delta,.04f);clock+=delta;
        if(knock>0){
            if(clock>.4f&&car.Thud==0&&clock-delta<=.4f){car.Contacts=++touches;car.Thud=knock;}
            sound.Bench(delta,car,new(){Cab=cab});
            if(clock>=length){sound.EndTake();clock=-1;}
            return true;
        }
        car.Tick(delta,default,0,0,new(0,100));
        var s=new SoundStage.Crash{Cab=cab};
        if(car.Impacted){
            var w=car.Wreck;shape.Take(w,truck,eye);broken.Step(shape);pane.Step(shape,delta,Vector3.Zero);loot.Step(shape,delta);
            bool L=broken.Parts[Piece.PaneLeft].Body!=null,R=broken.Parts[Piece.PaneRight].Body!=null;
            float burn=S(20.5f,24.5f,w.Entry)*S(1.15f,1.6f,w.Depth)*(w.Hit==Strike.Glance?0:1)*S(.5f,5.5f,w.Since);
            s.ScreenOut=pane.Live;s.Bag=loot.Fired;s.Windows=(L?1:0)+(R?1:0);s.Fire=burn;s.Pour=now.load==Body.Tanker&&w.Parted(0)?S(.2f,1.4f,w.Since):0;
            s.Steam=w.Depth>.3f?S(.25f,1.1f,w.Since):0;s.Flap=Sat((w.Ripped[0]?.5f:0)+(w.Ripped[1]?.5f:0))*Sat(.12f+w.Trailer.V.Length()*.09f);
        }
        sound.Bench(delta,car,s);
        if(clock<length)return true;
        sound.EndTake();clock=-1;
        return true;
    }
    public void Stop()=>sound.Stop();
}
