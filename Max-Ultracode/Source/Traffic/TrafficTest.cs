using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;
public sealed partial class Flow
{
    static int CountConflicts(System.Collections.Generic.List<Traveller> queue,out float at)
    {
        int n=0;at=-1;
        for(int i=1;i<queue.Count;i++)for(int j=i-1;j>=0;j--){
            var u=queue[j];var v=queue[i];float gap=v.Along-u.Along;
            if(gap>25)break;
            if(gap<0||gap>u.Front+v.Tail)continue;
            if(Abs(v.TravelLane-u.TravelLane)<.618f){
                n++;at=u.S;
            }
        }
        return n;
    }
    public static void Check(Route route,Options args)
    {
        if(args.Has("soak")){
            int total=args.Int("soak",1),failures=0;
            var dice=new Dice(29347+71*args.Int("sequence"));
            for(int i=0;i<total;i++){
                int part=i%4;
                int first=(int)dice.Range(part==0?16100:part==1?17820:part==2?20300:21400,
                    part==0?17560:part==1?18204:part==2?21300:21887);
                int run=part==1&&i%3!=0?19700-first:23750-first;
                string state=i%3==0?"wet=1 snow=.85":i%3==1?"wet=1":"wet=0";
                string option=$"flow={(i/4%3==2?3:4)} s={first} truck={(Tractor)(i%3)} trailer={(Body)(i/3%4)} dt={(i%2==0?".036":".022")} "+state+
                    $" length={run} "+(part==3||part==0&&i%3==1?"":"ramp")+(i%5==1?" quiet":"");
                GD.Print($"Run {i} {option}");
                try { Check(route,new Options(option.Split(' ',StringSplitOptions.RemoveEmptyEntries))); }
                catch(Exception e){failures++;GD.Print($"Incomplete {i} {e.Message}");}
            }
            GD.Print($"Soak {total-failures}/{total} complete");
            if(failures>0)throw new Exception("Traffic regressions");
            return;
        }
        int n=args.Int("flow",2);float s=args.Num("s",16200);
        var chosen=new Garage();
        chosen.Select(args.EnumOpt("truck",Tractor.Veldra));
        chosen.Trailer=args.EnumOpt("trailer",Body.Curtain);
        bool incident=!args.Has("quiet");
        var car=new Dynamics(route,chosen);
        var road=route.Sample(s);
        car.Reset(s,args.Num("v",22.02f),road.Lane-(incident?Obstruction(s)*road.Width:0));
        car.TakeRamps(args.Has("ramp"));
        car.Pilot(true);
        var flow=new Flow(route);flow.Reset(s,n,incident);flow.Trace=args.Has("trace");
        float dt=args.Num("dt",.036f);
        float length=0,last=car.S,goal=args.Num("length",7140),time=0,least=100,point=0,low=100,knot=0,conflict=0;
        float bottleneck=0,count=0,margin=100,maxAngle=0,divergence=0;
        int stops=0,seen=0,jam=0,phase=-100;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        float rain=args.Num("wet",.36f),snow=args.Num("snow",0);
        for(int tick=0;tick<(int)(goal*.279f/dt)&&length<goal;tick++){
            float where=car.S;
            flow.Move(dt,where,car,rain,snow);
            var c=flow.Guidance(car);
            if(flow.LastGap<least){least=flow.LastGap;point=car.S;}
            car.Tick(dt,default,rain,snow,c);
            flow.CheckTouches(car);
            length+=Route.Diff(car.S,last);last=car.S;
            time+=dt;
            maxAngle=Max(maxAngle,Abs(car.Articulation)/Deg);
            if(car.Speed<low){low=car.Speed;knot=car.S;}
            if(car.Speed<1){stops++;if(stops*dt>args.Num("idle",18))break;}else stops=0;
            if(flow.Trace&&((stops>0&&stops%(int)(7f/dt)==0)||(tick%16==0&&car.S>=args.Num("watch",35000)&&car.S<args.Num("until",0)))){
                string text="";
                foreach(var who in flow.Away)if(who.Along> -43&&who.Along<args.Num("span",124))
                    text+=$"  {who.Id}:{who.Kind.ToString()[0]}{who.Lane}{(who.Crossing?">"+who.To:"")}{(who.GivingWay?"g":"")} {who.S:F1} {(who.Velocity*3.6f):F1}";
                GD.Print($"Snapshot {time:F2} truck {car.S:F1} ({car.Offset:F1}/{car.TrailOffset:F1}) {car.Speed:F1} km/h {car.Branch} g {flow.LastGap:F1}: {text}");
            }
            if(incident&&where>17719&&where<17871) {
                var q=route.Sample(where);
                margin=Min(margin,q.Lane-q.Width*.46f-Max(car.Offset,car.TrailOffset)-1.289f);
            }
            if(tick%8==0){
                count+=flow.Active;seen++;
                foreach(var who in flow.Away)divergence=Max(divergence,Abs(who.Along-Route.Diff(who.S,where)));
                foreach(var who in flow.Toward)divergence=Max(divergence,Abs(who.Along+Route.Diff(who.S,where)));
                int a=CountConflicts(flow.Away,out var x);int b=CountConflicts(flow.Toward,out var y);
                if(a+b>0){
                    if(jam==0)conflict=a>0?x:y;
                    jam+=a+b;
                }
            }
            if((int)(length/1000)!=phase){
                phase=(int)(length/1000);bottleneck=Min(bottleneck,flow.LastGap);
                if(args.Has("trace"))GD.Print($"km {where:F1} t {time:F1} speed {car.Speed:F1} gap {flow.LastGap:F1} count {flow.Active} close {flow.CloseCalls} jams {jam} merges {flow.Merges} missed {flow.Missed}");
            }
        }
        GD.Print($"Flow {n} at {s} m, to {car.S:F1}, dist {length:F1} in {time:F1} s, {flow.Spawned} entries, avg {count/seen:F1}. Pilot min {low:F1} at {knot:F1}; margin {least:F2} m at {point:F1}, closure {margin:F2} angle {maxAngle:F2}; {car.Contacts} rails, side {flow.NearSide:F2} m {flow.Collisions} hits, {flow.Overtakes} passes {flow.Merges} merges {flow.Missed} misses {flow.CloseCalls} near {jam} overlaps first s={conflict:F1}, max offset {divergence*1000:F2} mm, cpu {timer.ElapsedMilliseconds}ms");
        if(divergence>.008f||length<goal-.1f||car.Contacts>0||flow.Collisions>0||least<-.2f||margin<-.06f||float.IsNaN(length))throw new Exception("Traffic check incomplete");
    }
}
