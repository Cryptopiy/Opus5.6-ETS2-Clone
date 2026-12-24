using Godot;
using System;
using System.Globalization;
using System.Text;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Headless proof of the proving lane. The matrix drives the last metres of every run
/// with the road model, lets the solver take over and watches the wreck until it lies still.</summary>
public static class SledTest
{
    public readonly record struct Result(float Speed,float Depth,float Flank,float Peak,float Yaw,float Semi,float Fold,
        float Lift,float High,float Sink,string At,float Travel,float Rest,float Left,bool Asleep,int Lost,int Flat,float Slip,bool Breach);
    static float Tilt(Basis b)=>Acos(Math.Clamp(b.Y.Y,-1,1))/Deg;
    internal static Dynamics Car(Route path,Tractor type,Body trailer)
    {
        Garage g=new();g.Select(type);g.Trailer=trailer;
        return new Dynamics(path,g);
    }
    internal static Result Hit(Dynamics sim,Strike hit,float kmh,float seconds=8,StringBuilder trace=null)
    {
        sim.StartTest(hit,Max(14,kmh/3.6f*.7f+8),kmh/3.6f,kmh/3.6f);
        sim.Pilot(true);
        float clock=0,after=0;
        const float dt=1/60f;
        while(clock<12&&!sim.Impacted){sim.Tick(dt,default,0,0,new(0,100));clock+=dt;}
        if(!sim.Impacted)throw new Exception($"No contact {hit} {kmh} {sim.S} {sim.Speed}");
        if(sim.Autodrive||sim.EngineRunning||!sim.Hazard)throw new Exception("Impact state");
        var w=sim.Wreck;
        float link=0,lift=0,high=0,sink=0,fold=0,slip=0;string at="";
        float next=0;
        var start=w.TractorPose.Origin;
        while(after<seconds){
            if(trace!=null&&after>=next-.0001f){next+=.05f;Trace(trace,sim,after);}
            sim.Tick(dt,default,0,0,new(0,100));after+=dt;
            var a=w.TractorPose;var b=w.TrailerPose;
            if(!a.IsFinite()||!b.IsFinite()||!sim.Pose.IsFinite()||!sim.TrailerPose.IsFinite())
                throw new Exception($"Not a number {hit} {kmh} after {after:F2}");
            link=Max(link,(a*V(0,w.Truck.Hitch,w.Truck.Kingpin)).DistanceTo(b*V(0,w.Truck.Hitch,0)));
            lift=Max(lift,a.Origin.Y);
            high=Max(high,Max((a*V(0,0,-w.Truck.Base)).Y,(b*V(0,0,sim.Bogie)).Y));
            fold=Max(fold,Abs(Rad(Yaw(-a.Basis.Z)-Yaw(-b.Basis.Z))));
            float d=w.Intrusion(out string place);
            if(d>sink){sink=d;at=place+" "+after.ToString("F2",CultureInfo.InvariantCulture);}
            if(Max(Tilt(a.Basis),Tilt(b.Basis))>58)throw new Exception($"Overturned {hit} {kmh} {after:F2}");
            if(a.Origin.Y>1.75f||b.Origin.Y>1.9f)throw new Exception($"Take-off {hit} {kmh} {after:F2} {a.Origin.Y:F2} {b.Origin.Y:F2}");
        }
        if(link>.004f)throw new Exception($"Kingpin {1000*link:F1} mm");
        for(int i=0;i<w.Cargo.Count;i++)slip=Max(slip,w.Slip(i));
        int lost=0,flat=0;
        foreach(var t in w.Treads){if(t.Lost)lost++;if(t.Flat)flat++;}
        var end=w.TractorPose;
        return new(sim.ImpactSpeed*3.6f,w.Depth,w.Flank,w.Peak,Yaw(-end.Basis.Z)/Deg,Yaw(-w.TrailerPose.Basis.Z)/Deg,fold/Deg,lift,high,sink,at,
            start.DistanceTo(end.Origin),w.Tractor.V.Length()+w.Trailer.V.Length(),end.Origin.X,w.Asleep,lost,flat,slip,w.Breached);
    }
    static string F(float v,string f="F2")=>v.ToString(f,CultureInfo.InvariantCulture);
    static void Trace(StringBuilder s,Dynamics sim,float t)
    {
        var w=sim.Wreck;
        void Pose(Transform3D p)=>s.Append($",{F(p.Origin.X,"F3")},{F(p.Origin.Y,"F3")},{F(p.Origin.Z,"F3")},{F(Yaw(-p.Basis.Z),"F4")},{F(Asin(p.Basis.Z.Y),"F4")},{F(Asin(p.Basis.X.Y),"F4")}");
        s.Append(F(t,"F3"));Pose(w.TractorPose);Pose(w.TrailerPose);
        s.Append($",{F(w.Tractor.V.Length())},{F(w.Trailer.V.Length())},{F(w.Depth,"F3")},{F(w.Flank,"F3")},{F(w.CabShift.Z,"F3")},{F(w.CabSwing.X,"F3")}");
        foreach(var c in w.Cargo){var p=c.Pose;Pose(p);}
        for(int i=0;i<2;i++){if(w.Wheels[i]!=null)Pose(w.Wheels[i].Pose);else s.Append(",0,0,0,0,0,0");}
        s.Append('\n');
    }
    public static void Check(Route path,Options options)
    {
        string mode=options.Arg("sled");
        if(mode=="trace"){
            var log=new StringBuilder();
            var car=Car(path,options.EnumOpt("truck",Tractor.Brannar),options.EnumOpt("trailer",Body.Lowbed));
            var r=Hit(car,options.EnumOpt("hit",Strike.Full),options.Num("kmh",90),options.Num("time",6),log);
            GD.Print("Sled ",Line(car,options.EnumOpt("hit",Strike.Full),options.Num("kmh",90),r));
            System.IO.File.WriteAllText(options.Arg("out"),log.ToString());
            return;
        }
        if(mode=="repeat"){Repeat(path);return;}
        if(mode=="cloth"){Cloth(path,options.EnumOpt("hit",Strike.Full),options.Num("kmh",90),options.EnumOpt("truck",Tractor.Veldra));return;}
        if(mode=="run"){RunUp(path);return;}
        int count=0,faults=0;float deepest=0,sink=0,lift=0;
        foreach(var hit in Enum.GetValues<Strike>())if(!options.Has("hit")||hit==options.EnumOpt("hit",hit))foreach(int speed in new[]{30,60,90}){
            float least=9,most=0;
            foreach(var type in Enum.GetValues<Tractor>())foreach(var trailer in Enum.GetValues<Body>()){
                var car=Car(path,type,trailer);
                try{
                    var r=Hit(car,hit,speed);
                    GD.Print("Sled ",Line(car,hit,speed,r));
                    if(Abs(r.Speed-speed)>1.2f)throw new Exception($"Entry speed {r.Speed:F1}");
                    if(r.Rest>.35f)throw new Exception($"Still moving {r.Rest:F2} m/s");
                    if(r.Sink>.09f)throw new Exception($"Inside the concrete by {r.Sink:F3} m, {r.At} yaw {r.Yaw:F0}");
                    count++;deepest=Max(deepest,r.Depth);sink=Max(sink,r.Sink);lift=Max(lift,r.Lift);
                    float d=hit==Strike.Glance?r.Flank:r.Depth;least=Min(least,d);most=Max(most,d);
                    car.Reset(Route.Start);
                    if(car.Impacted||car.InTest||!car.EngineRunning||car.FrameCrush!=0||car.Wreck!=null)throw new Exception("Re-arm");
                }catch(Exception e){faults++;GD.PrintErr($"Sled {hit} {speed} {type} {trailer}: {e.Message}");}
            }
            GD.Print($"Sled {hit} {speed} km/h, crush {least:F2}..{most:F2} m");
        }
        GD.Print($"Sled matrix {count} of {count+faults} passed, deepest {deepest:F2} m, concrete {1000*sink:F0} mm, rear lift {lift:F2} m");
        if(faults>0)throw new Exception(faults+" sled runs failed");
    }
    static string Line(Dynamics car,Strike hit,float speed,Result r)=>
        $"{hit,-7} {speed,3:F0} {car.Build.Tractor,-7} {car.Build.Trailer,-9} | {F(r.Speed,"F1"),5} km/h crush {F(r.Depth)} flank {F(r.Flank)} peak {F(r.Peak,"F1"),4} g | yaw {F(r.Yaw,"F0"),4} semi {F(r.Semi,"F0"),4} fold {F(r.Fold,"F0"),3} | lift {F(r.Lift)} high {F(r.High)} travel {F(r.Travel,"F1"),5} x {F(r.Left,"F1"),5} | slip {F(r.Slip)}{(r.Breach?" breach":"")} flat {r.Flat} lost {r.Lost} | in {F(r.Sink*1000,"F0")} mm {r.At}{(r.Asleep?"":" awake")}";
    /// <summary>Posts and curtains of the semitrailer without a picture: how far they are stretched and
    /// where they stand out of the box.</summary>
    static void Cloth(Route path,Strike hit,float kmh,Tractor type)
    {
        var sim=Car(path,type,Body.Curtain);
        sim.StartTest(hit,Max(14,kmh/3.6f*.7f+8),kmh/3.6f,kmh/3.6f);sim.Pilot(true);
        for(int i=0;i<900&&!sim.Impacted;i++)sim.Tick(1/60f,default,0,0,new(0,100));
        var shape=new Shape();var tarp=new Tarpaulin(Catalog.Tail[0]);var posts=new Stakes(Catalog.Tail[0]);posts.Torn=tarp.Torn;
        var broken=new Breakage(sim.Truck,type){Torn=tarp.Torn};var w=sim.Wreck;
        for(int i=0;i<200;i++){
            sim.Tick(1/60f,default,0,0,new(0,100));
            shape.Take(w,sim.Truck,V(-.6f,2.6f,0));broken.Step(shape);
            if(!posts.Loose)posts.Start(w);if(!tarp.Loose)tarp.Start(w);
            posts.Step(w,1/60f,Vector3.Zero);tarp.Step(w,1/60f,Vector3.Zero,p=>shape.Bend(Host.Trailer,p,0,out _),posts,k=>broken.Parts[Piece.Slat+k].Body!=null);
            if(i%12!=0)continue;
            string s=$"{i/60f:F2} s swell {w.Swell[0]:F2} {w.Swell[1]:F2} ripped {w.Ripped[0]} {w.Ripped[1]}";
            var x=posts.Net.Shown;
            for(int b=0;b<2*Stakes.Posts;b++){
                float wide=0,out_=0,row=0,z0=99,z1=-99;
                for(int q=0;q<11;q++){
                    Vector3 At(int n){var v=x[2*(b*33+3*q+n)];return V(v.X,v.Y,v.Z);}
                    var p=At(0);wide=Max(wide,p.DistanceTo(At(1)));out_=Max(out_,Abs(p.X));z0=Min(z0,p.Z);z1=Max(z1,p.Z);
                    if(q>0){var u=x[2*(b*33+3*q-3)];row=Max(row,p.DistanceTo(V(u.X,u.Y,u.Z)));}
                }
                s+=$" | {b}{(posts.Down[b]?"*":"")} w {wide:F2} x {out_:F2} row {row:F2} z {z0:F1}..{z1:F1}";
            }
            GD.Print("Cloth ",s);
        }
    }
    static void RunUp(Route path)
    {
        foreach(var type in Enum.GetValues<Tractor>())foreach(var trailer in new[]{Body.Curtain,Body.Tanker}){
            var car=Car(path,type,trailer);string s="";
            for(int i=0;i<Trial.Speeds.Length;i++){
                float goal=Trial.Speeds[i]/3.6f,clock=0;
                car.StartTest(Strike.Full,Trial.Run(i,1),0,goal);car.Pilot(true);
                while(clock<140&&!car.Impacted){car.Tick(1/60f,default,0,0,new(0,100));clock+=1/60f;}
                s+=$"  {Trial.Speeds[i]}: {F(car.ImpactSpeed*3.6f,"F1")} in {F(clock,"F1")} s";
                if(Abs(car.ImpactSpeed*3.6f-Trial.Speeds[i])>.6f)throw new Exception($"Run-up {type} {trailer} {Trial.Speeds[i]} {car.ImpactSpeed*3.6f}");
            }
            GD.Print($"Sled run-up {type} {trailer}{s}");
        }
    }
    static void Repeat(Route path)
    {
        var car=Car(path,Tractor.Brannar,Body.Lowbed);
        Result first=default;
        for(int i=0;i<12;i++){
            var r=Hit(car,(Strike)(i%4),90,5);
            var again=Hit(car,Strike.Full,60,5);
            if(i==0)first=again;
            if(Abs(first.Depth-again.Depth)+Abs(first.Yaw-again.Yaw)+Abs(first.Travel-again.Travel)>.0005f)
                throw new Exception($"Repeat {i} differs: {first} / {again}");
            car.Reset(Route.Start);
            if(car.Impacted||car.InTest||car.Wreck!=null||car.FrameCrush!=0)throw new Exception("Re-arm");
        }
        GD.Print($"Sled repeat 12 of 12, crush {first.Depth:F3} m each time");
    }
}
