using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Landscape;

namespace Kammweg;

public static partial class Arable
{
    internal record struct Loop(int A,int B,int Side,float Radius,float Speed,float Phase)
    {
        public float Length=>2*(B-A)+Tau*Radius;
        public float Centre=>(A+B)*.5f;
        public Vector2 Path(float arc){
            float n=B-A,t=arc%Length;
            if(t<0)t+=Length;
            float s,u;
            if(t<n){s=t+A;u=0;}
            else if(t<n+PI*Radius){
                float a=(t-n)/Radius;
                s=B+Radius*Sin(a);u=Radius*(1-Cos(a));
            }
            else if(t<2*n+PI*Radius){s=B-(t-n-PI*Radius);u=2*Radius;}
            else {
                float a=(t-2*n-PI*Radius)/Radius;
                s=A-Radius*Sin(a);u=Radius*(1+Cos(a));
            }
            return new(s,Side*(Lane(s,Side)+u));
        }
        public float Clearance(float s,float across){
            float u=s-Math.Clamp(s,A,B);
            float v=across-Lane(s,Side)-Radius;
            return Abs(Sqrt(u*u+v*v)-Radius);
        }
    }
    internal static readonly Loop[] Harvest=[
        new(16288,16374,1,15,5.1f,34),
        new(16964,17127,1,18,4.6f,84),
        new(17822,17988,1,16,5.2f,252),
        new(20311,20415,1,16,4.2f,139),
        new(20830,21088,-1,19,4.93f,35),
        new(23047,23136,-1,16,4.72f,119)
    ];
    internal static bool HarvestSpace(float s,int side,float d,float margin){
        foreach(var loop in Harvest){
            if(side!=loop.Side||s<loop.A-32||s>loop.B+32)continue;
            if(loop.Clearance(s,d)<margin)return true;
        }
        return false;
    }
}

public sealed partial class Landscape
{
    // Match the near-field ground triangles on a route not tied to asphalt.
    // The animation stores their vertices once at loading time.
    internal Vector3 Below(float s,float lateral){
        int block=(int)s/Block,side=Sign(lateral);
        var q=route.Sample(s);
        float beyond=Abs(lateral)-q.Half;
        int band=beyond<=112?0:1;
        float[] edge=Ring(block,band);
        int j=edge.Length-2;
        while(j>0&&edge[j]>beyond)j--;
        float u=Sat((beyond-edge[j])/(edge[j+1]-edge[j]));
        float stride=Step(block,band);
        float a=Floor(s/stride)*stride,t=(s-a)/stride;
        Vector3 Pos(float x,int k){
            var v=route.Sample(x);
            return Sample(v,v.Half+edge[k],side).Position;
        }
        var p0=Pos(a,j);
        var p1=Pos(a+stride,j+1);
        var m=t>u?Pos(a+stride,j):Pos(a,j+1);
        return p0+(m-p0)*Abs(t-u)+(p1-p0)*Min(u,t);
    }
}

// The precomputed loop is parameterised by physical distance. Fit the
// front axle chord, then integrate the trailing axle again around the seam.
internal sealed class Binding
{
    internal readonly record struct Pose(Transform3D Machine,Transform3D Cart,float Steering,float Grade,float Tilt);
    internal static readonly Vector3 Coupling=V(0,.713f,1.296f);
    internal static readonly Vector3 Ring=V(0,.713f,-4.816f);
    const float Wheelbase=2.946f;
    readonly float[] length;
    readonly Pose[] body;
    readonly Vector3[] basePos;
    readonly Vector3[] upright;
    readonly int count;
    readonly float step;
    public readonly Arable.Loop Work;
    public readonly float Total;
    public readonly float Sharpness,Remains,Lean,Slope;
    public readonly int Intersections;
    int Node(int i)=>(i+2*count)%count;
    static Vector3 Sample(Vector3[] data,int index,int next,float t)=>data[index].Lerp(data[next],t);
    (int,int,float) Place(float arc){
        arc-=(float)Floor(arc/Total)*Total;
        int i=Array.BinarySearch(length,arc);
        if(i<0)i=~i-1;
        i=Math.Clamp(i,0,count-1);
        float t=Sat((arc-length[i])/Max(.0001f,length[i+1]-length[i]));
        return (i,Node(i+1),t);
    }
    Vector3 At(float arc){
        var (i,j,t)=Place(arc);
        return Sample(basePos,i,j,t);
    }
    Vector3 Up(float arc){
        var (i,j,t)=Place(arc);
        return Sample(upright,i,j,t).Normalized();
    }
    public Binding(Arable.Loop run,Landscape land){
        Work=run;
        count=(int)Ceiling(run.Length/.535f);step=run.Length/count;
        length=new float[count+1];body=new Pose[count];
        basePos=new Vector3[count];upright=new Vector3[count];
        int errors=0;
        for(int i=0;i<count;i++){
            Vector2 station=run.Path(i*step);
            float s=station.X,d=station.Y;
            var point=land.Below(s,d);
            basePos[i]=point;
            if(i>0)length[i]=length[i-1]+point.DistanceTo(basePos[i-1]);
            var span=land.Below(s,d+1.068f)-land.Below(s,d-1.068f);
            var incline=span.Cross(land.Below(s+.946f,d)-land.Below(s-.946f,d));
            upright[i]=incline.Normalized();
            if(upright[i].Y<0)upright[i]=-upright[i];
            if(!land.Links.Clear(s,point,8.35f)||Abs(d)<Arable.Lane(s,run.Side)-.23f)errors++;
        }
        Total=length[count]=length[count-1]+basePos[0].DistanceTo(basePos[count-1]);
        Intersections=errors;
        for(int i=0;i<count;i++){
            float s=length[i];
            var back=At(s-.73f);var next=At(s+.73f);
            Vector3 foot=basePos[i];
            var chord=At(s+Wheelbase)-foot;
            var up=(Up(s)+Up(s+Wheelbase)).Normalized();
            float rad=Flat(next-foot).Normalized().SignedAngleTo(Flat(foot-back).Normalized(),Y);
            var axis=Frame(chord.Normalized(),up);
            float grade=Abs(axis.Z.Y),tilt=Abs(axis.X.Y);
            Lean=Max(Lean,tilt);Slope=Max(Slope,grade);
            body[i]=new(new(axis,foot),default,rad,grade,tilt);
        }
        Vector3 bogie=At(-6.144f);
        for(int k=0;k<2;k++)
        for(int i=0;i<count;i++){
            float s=length[i];
            var tractor=body[i].Machine;
            var hitch=tractor*Coupling;
            // Impose a non-sliding hitch along the new trailer line. Local
            // up is the interpolated grade and crossfall below the rear axle.
            var axis=Frame(Flat(hitch-bogie).Normalized(),Up(s-6.1f));
            var pivot=hitch-axis*Y*Ring.Y;
            axis=Frame((pivot-bogie).Normalized(),Up(s-6.1f));
            var heading=Flat(axis.Z).Normalized();
            bogie=pivot+heading*Abs(Ring.Z);
            var normal=Up(s-6.1f);
            bogie.Y+=normal.Dot(At(s-6.1f)-bogie)/Max(.33f,normal.Y);
            axis=Frame((pivot-bogie).Normalized(),normal);
            bogie=hitch-axis*Ring;
            var rear=new Transform3D(axis,bogie);
            var ahead=Flat(body[Node(i+4)].Machine.Basis.Z);
            var before=Flat(body[Node(i-4)].Machine.Basis.Z);
            float span=basePos[Node(i+4)].DistanceTo(basePos[Node(i-4)]);
            float steering=Atan(before.SignedAngleTo(ahead,Y)*Wheelbase/Max(span,.1f));
            Sharpness=Max(Sharpness,Abs(steering));
            Remains=Max(Remains,(rear*Ring).DistanceTo(hitch));
            body[i]=new(tractor,rear,steering,body[i].Grade,body[i].Tilt);
        }
    }
    public Pose Evaluate(float distance){
        var (i,j,t)=Place(distance);
        var a=body[i];var b=body[j];
        var cab=a.Machine.InterpolateWith(b.Machine,t);
        var cart=a.Cart.InterpolateWith(b.Cart,t);
        cart.Origin=cab*Coupling-cart.Basis*Ring;
        return new(cab,cart,Lerp(a.Steering,b.Steering,t),a.Grade,a.Tilt);
    }
    public static void Check(Route road){
        var land=new Landscape(road);
        using var file=new System.IO.StreamWriter(System.IO.Path.Combine(System.IO.Path.GetTempPath(),"headlands.csv"));
        file.WriteLine("run,index,s,d,time,x,y,z,fx,fy,fz,tx,ty,tz,steer,hitch");
        int idx=0;
        foreach(var run in Arable.Harvest){
            var loop=new Binding(run,land);
            GD.Print(FormattableString.Invariant($"Farm {run.A} {loop.Total:F2} m grade {loop.Slope:P1} lean {loop.Lean:P1} steer {loop.Sharpness*180/PI:F2}deg cut {loop.Intersections} seam {loop.body[0].Cart.Origin.DistanceTo(loop.body[^1].Cart.Origin):F3} m hitch {loop.Remains*1000:F3} mm"));
            for(int i=0;i<loop.count;i++){
                var p=loop.body[i];var v=p.Machine.Origin;var f=-p.Machine.Basis.Z;var u=p.Cart.Origin;
                float time=(loop.length[i]-run.Phase+loop.Total)%loop.Total/run.Speed;
                var st=run.Path(i*loop.step);
                file.WriteLine(FormattableString.Invariant($"{idx},{i},{st.X:F3},{st.Y:F3},{time:F4},{v.X:F4},{v.Y:F4},{v.Z:F4},{f.X:F5},{f.Y:F5},{f.Z:F5},{u.X:F4},{u.Y:F4},{u.Z:F4},{p.Steering:F5},{(p.Machine*Coupling).DistanceTo(p.Cart*Ring):F5}"));
            }
            idx++;
        }
    }
}
