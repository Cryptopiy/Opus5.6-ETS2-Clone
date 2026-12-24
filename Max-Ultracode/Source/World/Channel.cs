using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.HighCoast;
namespace Kammweg;

/// <summary>Periodic, curvature-continuous sailing line with an arc-length table.
/// Coordinates in the survey frame of the harbour, in metres. No turn at a seam.</summary>
public sealed class Channel
{
    readonly Vector2[] knots;
    readonly float[] distances;
    const int Steps=128;
    public float Length=>distances[^1];
    public readonly float Rate,Initial;
    public Channel(Vector2[] vertices,float speed,float offset)
    {
        knots=vertices;
        Rate=speed;
        distances=new float[knots.Length*Steps+1];
        var last=Curve(0,out _);
        for(int i=1;i<distances.Length;i++){
            var p=Curve((float)i/Steps,out _);
            distances[i]=distances[i-1]+last.DistanceTo(p);
            last=p;
        }
        Initial=Wrap(offset,Length);
    }
    Vector2 Curve(float key,out Vector2 tangent)
    {
        int i=(int)key,n=knots.Length;
        var a=knots[(i+n-1)%n];var b=knots[i%n];var c=knots[(i+1)%n];var d=knots[(i+2)%n];
        var k=(a+4*b+c)/6;
        var l=(c-a)*.5f;
        var m=(a-2*b+c)*.5f;
        var q=(-a+3*(b-c)+d)/6;
        float t=key-i;
        tangent=l+t*(2*m+t*3*q);
        return k+t*(l+t*(m+t*q));
    }
    public Vector2 At(float distance,out Vector2 heading)
    {
        float s=Wrap(distance,Length);
        int i=Array.BinarySearch(distances,s);
        if(i<0)i=~i;
        i=Math.Clamp(i,1,distances.Length-1);
        float f=(s-distances[i-1])/(distances[i]-distances[i-1]);
        var p=Curve((i-1+f)/Steps,out heading);
        heading=heading.Normalized();
        return p;
    }
    public Transform3D Pose(float seconds)
    {
        var p=At(Initial+seconds*Rate,out var tangent);
        return new(Frame(U*tangent.X+D*tangent.Y,Y),Out(p.X,p.Y));
    }
    // Keep an open lane for the islands' ferry on the shallow side.
    public static readonly Channel Local=new([
        new(4300,-1360),new(4860,-1500),new(5290,-1695),new(5680,-1610),
        new(5700,-1280),new(5410,-1175),new(4780,-1302),new(4170,-1225),new(3900,-1090),new(3800,-1410)
    ],7.62f,555);
    public static readonly Channel Freight=new([
        new(6170,-2880),new(5862,-2450),new(5436,-2170),new(5546,-1787),
        new(6037,-1736),new(6508,-1876),new(6452,-2411),new(6821,-2971),
        new(7017,-3382),new(6973,-3740),new(6565,-3845),new(6312,-3327)
    ],4.82f,-135);
}
