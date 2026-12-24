using Godot;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Two extra routes, parametrized by the same longitudinal station as the mainline.
/// Each has a taper, a shared woven section, a protected slip and a second merge.</summary>
public readonly record struct Spur(int Number,float Depth,float Center,float Outer,float Lift,float Sign)
{
    public const float Nose=64, Approach=146, Width=3.36f;
    public bool Separate=>Depth>=Nose;
    public bool Active=>Number>0&&Depth>-Approach;
    public bool Near(float side)=>Active&&side>Center-Width-.5f;
    public float Floor(float side)=>Lift*S(Center-8.6f,Center-4.1f,side);
    public float Aim(float lane)=>Lerp(lane,Center,S(-118,-21,Depth));
    public static Spur At(in Section q)
    {
        if(q.S<18200||q.S>22500)return default;
        var link=Route.Interchanges[q.S<20800?0:1];
        float t=link.Depth(q.S);
        if(t< -Approach-.01f)return default;
        float direction=q.S<(link.A+link.B)*.5f?1:-1;
        float path=link.Id==0 ? 49.2f*S(0,289,t)+9.1f*S(276,417,t)+direction*5.49f*Band(t,204,290,153)
                              : 31.7f*S(-4,226,t)+5.48f*S(221,328,t);
        float lane=q.Line+2.145f+path;
        float horizontal=Lerp(q.Half,lane+Width,S(-Approach,-63,t));
        float alt=link.Id==0?8.23f*S(61,331,t):.88f*S(67,246,t);
        return new Spur(link.Id+1,t,lane,horizontal,alt,direction);
    }
    public static float Height(in Section q,float side)=>side<q.Half-.038f?0:At(q).Floor(side);
    public static Vector3 Position(in Section q,float side,float height=0)=>q.P(side,height+Height(q,side));
    public static bool Mouth(float s)
    {
        foreach(var b in Route.Interchanges)if(b.In(s,Approach)&&b.Depth(s)<Nose)return true;
        return false;
    }
    public static float Additional(Route route,int index)
    {
        var b=Route.Interchanges[index];
        Vector3 p=default;float length=0;
        for(int s=b.A-118;s<=b.B+118;s++){
            var q=route.Sample(s);
            var point=Position(q,At(q).Aim(q.Lane));
            if(s>b.A-118)length+=point.DistanceTo(p);
            p=point;
        }
        return length;
    }
}
