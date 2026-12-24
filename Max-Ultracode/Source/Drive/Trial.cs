using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

public enum Strike { Full, Offset, Oblique, Glance }

/// <summary>One cast block, or a length of steel rail, in the frame of the proving lane.
/// Local +Z is the face that looks at the lorry. The origin is the centre of the casting.</summary>
public readonly struct Slab
{
    public readonly Transform3D Pose;
    readonly Transform3D inverse;
    public readonly Vector3 Half;
    public readonly bool Rail;
    public Slab(Transform3D pose,Vector3 half,bool rail=false)
    {
        Pose=pose;Half=half;Rail=rail;inverse=pose.AffineInverse();
    }
    public Vector3 Local(Vector3 p)=>inverse*p;
    /// <summary>Signed distance to the casting, negative inside.</summary>
    public float Gap(Vector3 p)
    {
        var q=(inverse*p).Abs()-Half;
        return q.Max(Vector3.Zero).Length()+Min(0,Max(q.X,Max(q.Y,q.Z)));
    }
    /// <summary>Distance along a ray to the first face, with the face normal. A ray which starts
    /// inside the casting, or misses it, has no entry.</summary>
    public bool Enter(Vector3 from,Vector3 dir,out float range,out Vector3 normal)
    {
        var o=inverse*from;var d=inverse.Basis*dir;
        float near=-1e9f,far=1e9f;int axis=-1;
        range=0;normal=default;
        for(int i=0;i<3;i++){
            float v=d[i];
            if(Abs(v)<1e-6f){
                if(Abs(o[i])>Half[i])return false;
                continue;
            }
            float a=(-Half[i]-o[i])/v,b=(Half[i]-o[i])/v;
            if(a>b)(a,b)=(b,a);
            if(a>near){near=a;axis=i;}
            far=Min(far,b);
        }
        if(near>far||near<=0||axis<0)return false;
        range=near;
        normal=Pose.Basis[axis]*-Sign(d[axis]);
        return true;
    }
}

/// <summary>Four arrangements of the same concrete on the closed section of the A 82. The lane
/// frame starts at station 20300 with +Z back towards the approaching lorry.</summary>
public static class Trial
{
    public static readonly string[] Names=["В лоб","Половина ширины","Косой, 30°","Касательный, 12°"];
    public static readonly int[] Speeds=[30,40,50,60,70,80,90];
    public static readonly string[] Starts=["С ходу","С места"];
    // Enough room to gain the chosen speed under the engine. A tow cable in the
    // lane makes up what a heavy tank lorry is missing at the top end.
    static readonly float[] runs=[95,135,200,290,440,660,819];
    public const float Reach=819,Skew=30*Deg,Graze=12*Deg;
    public const float WallLong=13.5f,WallHigh=.98f,WallThick=.36f;
    public static float Run(int gear,int start)=>start==1?runs[gear]:Max(38,Speeds[gear]/3.6f*4.4f);
    // Lanes to the left of the running lane. The wrecks need room beside the block.
    public static int Shift(Strike hit)=>hit switch{Strike.Full=>0,Strike.Offset or Strike.Oblique=>1,_=>2};
    public static float Lane(in Section q,Strike hit)=>q.LaneAt(Shift(hit));
    public static Transform3D Site(Route route,Strike hit)
    {
        var q=route.Sample(Route.Impact);
        return new(q.Basis,q.P(Lane(q,hit),-.021f));
    }
    public static readonly Vector3 Block=V(2.42f,1.6285f,.8785f);
    /// <summary>Origin on the road below the middle of the face, +Z out of the face.</summary>
    public static Transform3D Face(Strike hit)
    {
        switch(hit){
            case Strike.Offset:return new(Basis.Identity,V(-2.42f,0,0));
            case Strike.Oblique:
            {
                var turn=RY(Skew);
                return new(turn,turn.X*.83f);
            }
            case Strike.Glance:
            {
                var turn=RY(PI*.5f-Graze);
                return new(turn,V(-1.27f,0,0)+turn.X*(WallLong-6.4f));
            }
            default:return Transform3D.Identity;
        }
    }
    public static Slab[] Walls(Route route,Strike hit)
    {
        var face=Face(hit);
        var half=hit==Strike.Glance?V(WallLong,WallHigh,WallThick):Block;
        var q=route.Sample(Route.Impact);
        float axis=Lane(q,hit);
        float right=q.Half-.245f-axis,left=.27f+.22f*q.Extra-axis;
        // The beams of the carriageway give way, the block does not.
        return [new(face*new Transform3D(Basis.Identity,V(0,half.Y-.047f,-half.Z)),half),
            new(new(Basis.Identity,V(right+.21f,.61f,-40)),V(.2f,.23f,160),true),
            new(new(Basis.Identity,V(left-.21f,.61f,-40)),V(.2f,.23f,160),true)];
    }
}
