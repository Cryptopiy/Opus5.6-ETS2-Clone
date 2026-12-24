using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

public static class RoadTest
{
    // Sample the exact generator for the shipped paper relief map. Positions remain
    // world metres, so the interactive cursor and route overlay use one projection.
    /// Height and biotope samples around the centreline at survey density for the in-cab map.
    /// The broad overview map uses an independent oblique projection.
    public static void Littoral(Route path,string filename)
    {
        var land=new Landscape(path);
        using var output=System.IO.File.Create(filename);
        const int fields=10;
        void Swath(int cell,int begin,int end)
        {
            int across=(end-begin)/cell,rows=Route.Len/cell;
            var packed=new float[across*2*rows*fields];
            System.Threading.Tasks.Parallel.For(0,rows,new System.Threading.Tasks.ParallelOptions{
                MaxDegreeOfParallelism=3},i=>{
                var q=path.Sample(i*cell);
                for(int sign=-1;sign<=1;sign+=2)
                    for(int j=0;j<across;j++){
                        float distance=begin+j*cell+.5f*cell;
                        var r=land.Sample(q,distance,sign);
                        int n=(j+across*(i*2+(sign+1)/2))*fields;
                        packed[n]=r.Position.X;packed[n+1]=r.Position.Z;packed[n+2]=r.Position.Y;
                        packed[n+3]=r.Forest;packed[n+4]=r.Crop;
                        packed[n+5]=r.Dry;packed[n+6]=r.Alpine;
                        packed[n+7]=distance*sign;
                        packed[n+8]=q.S;packed[n+9]=q.Half;
                    }
            });
            output.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(packed.AsSpan()));
            GD.Print("Mapped strip ",begin,"-",end," m, ",packed.Length/fields," observations");
        }
        Swath(2,0,208);
        Swath(4,208,624);
        Swath(8,624,1344);
    }
    public static void Cartography(Route path,string filename)
    {
        var land=new Landscape(path);
        const int spacing=10,lo=-5060,hi=5510,w=(hi-lo)/spacing,h=Route.Len/spacing;
        var packed=new float[w*h*5];
        System.Threading.Tasks.Parallel.For(0,h,new System.Threading.Tasks.ParallelOptions{
            MaxDegreeOfParallelism=4},y=>{
            var q=path.Sample(y*spacing);
            for(int x=0;x<w;x++){
                int across=lo+x*spacing;
                var cell=land.Sample(q,Abs(across),across<0?-1:1);
                int n=(y*w+x)*5;
                packed[n  ]=cell.Position.X;
                packed[n+1]=cell.Position.Z;
                packed[n+2]=cell.Position.Y;
                packed[n+3]=cell.Forest;
                packed[n+4]=across;
            }
        });
        using var output=System.IO.File.Create(filename);
        output.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(packed.AsSpan()));
        GD.Print("Map points: ",w*h);
    }
    public static void Survey(Route path,string filename)
    {
        var soil=new Landscape(path);
        using var report=System.IO.File.CreateText(filename);
        report.WriteLine("station,x,y,z,fx,fz,half,width,alt,rightx,righty,rightz");
        for(int s=0;s<Route.Len;s+=10){
            var q=path.Sample(s);
            var w=soil.Sample(s,q.Half+Landscape.Shore(s));
            report.WriteLine(FormattableString.Invariant($"{s},{q.O.X:F2},{q.O.Y:F2},{q.O.Z:F2},{q.F.X:F5},{q.F.Z:F5},{q.Half:F2},{q.Width:F2},{q.Bank:F4},{w.Position.X:F2},{w.Position.Y:F2},{w.Position.Z:F2}"));
        }
    }
    public static void Bypass(Route path)
    {
        foreach(var t in Route.Interchanges){
            GD.Print("Alternative ",t.Id+1," length ",Spur.Additional(path,t.Id)," m");
            for(int i=0;i<4;i++){
                var chosen=new Garage();chosen.Select((Tractor)(i%3));chosen.Trailer=(Body)i;
                var car=new Dynamics(path,chosen);
                car.Reset(t.A-284,23.1f);car.Pilot(true);car.TakeRamps(true);
                float max=0,clear=100,peak=0,trail=0,mark=0,gap=0;int samples=0;
                for(int j=0;j<6200&&car.S<t.B+224;j++){
                    car.Tick(.0325f,default,i*.21f,i==3?.6f:0,new Clearance(0,100));
                    var q=path.Sample(car.S);var spur=Spur.At(q);var b=path.Sample(car.TrailS);var rev=Spur.At(b);
                    if(spur.Active)max=Max(max,Abs(car.Offset-spur.Aim(q.Lane)));
                    if(rev.Separate){
                        float err=Abs(car.TrailOffset-rev.Center);
                        if(err>trail){trail=err;mark=b.S;}
                        clear=Min(clear,Spur.Width-err-1.29f);
                        peak=Max(peak,car.Pose.Origin.Y-q.O.Y);
                        gap=Max(gap,Abs((car.TrailerPose*V(0,0,car.Bogie)).Y-Spur.Position(b,car.TrailOffset,-.021f).Y));
                        samples++;
                    }
                }
                GD.Print($"Exit {chosen.Tractor} {chosen.Trailer} {car.S:F1} m gaps {clear:F2} m at {mark:F1}, axle {gap:F3} max lane {max:F2} peak {peak:F2}, {car.Contacts} contacts, {samples} samples");
                if(!(car.S>=t.B+224&&clear>.05f&&samples>900))throw new Exception("Ramp tracking");
            }
        }
    }
    public static void Lap(Route path,Garage chosen,float wet,float snow)
    {
        var car=new Dynamics(path,chosen);
        car.Reset(Route.Start);
        car.Pilot(true);
        var time=0f;
        float length=0,last=car.S,max=0,minRight=120,minLeft=120;
        float swing=0,coupling=0,tracker=0,here=0,there=0;
        var watch=System.Diagnostics.Stopwatch.StartNew();
        int lastArea=-1;
        for(int tick=0;tick<139000&&length<Route.Len+.1f;tick++){
            float dt=1/40f;
            car.Tick(dt,default,wet,snow,new Clearance(0,100));
            time+=dt;
            var q=path.Sample(car.S);
            int area=(int)q.Area;
            if(area!=lastArea){
                GD.Print($"Test {Route.Names[area]} {time:F2}s  {car.S:F1}m  {car.Speed:F1} km/h  lane err {car.Offset-q.Lane:F3}m");
                lastArea=area;
            }
            length+=Route.Diff(car.S,last);last=car.S;
            if(!float.IsFinite(length))throw new InvalidOperationException("Bad path");
            max=Max(max,car.Speed);swing=Max(swing,Abs(car.Articulation)/Deg);
            var hitch=car.TrailerPose*V(0,car.Truck.Hitch,0);
            coupling=Max(coupling,hitch.DistanceTo(car.King));
            tracker=Max(tracker,Abs(car.Offset-q.Lane));
            var axle=path.Sample(car.TrailS);
            float right=axle.Half-car.TrailOffset-1.26f;
            float left=car.TrailOffset-axle.Median-1.26f;
            if(right<minRight){minRight=right;here=axle.S;}
            if(left<minLeft){minLeft=left;there=axle.S;}
        }
        GD.Print($"Lap {chosen.Tractor} {chosen.Trailer} {length:F2} m in {time:F1}s / {max:F1} km/h / {car.Changes} shifts / {car.Contacts} contacts / max angle {swing:F2} / fifth wheel err {coupling:F5} / max lane err {tracker:F3} / min trailer gaps R {minRight:F3} at {here:F1}, L {minLeft:F3} at {there:F1} / test {watch.ElapsedMilliseconds} ms");
        if(!(length>Route.Len))throw new InvalidOperationException("Lap did not complete");
    }
}
