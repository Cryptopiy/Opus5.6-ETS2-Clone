using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

/// <summary>Surveyed in x, height, z, half width. Arclength is shared by the
/// earth cut, the moving whitewater, shoals and boulder scatter.</summary>
public static class Kesselbach
{
    static readonly Vector4[] Springs=[
        new(4361,300,-2080,3.8f), new(4307,292,-2043,4.7f),
        new(4250,284,-2041,5.1f), new(4214,276,-2012,4.7f),
        new(4190,249,-1966,6.6f), new(4153,202,-1955,6.1f),
        new(4120,183,-1931,7.6f), new(4103,162,-1884,8.5f),
        new(4073,157,-1866,9.3f), new(4044,137,-1860,7.6f),
        new(4014,117,-1850,6.3f), new(3992,112,-1839,8.2f),
        new(3966,103,-1812,10.3f), new(3931,101,-1805,10.7f),
        new(3909,98,-1783,9.4f), new(3890,89,-1760,10.4f),
        new(3840,64,-1752,9.3f), new(3825,52,-1748,7.3f),
        new(3807,46,-1718,10.5f), new(3778,35,-1687,10.2f),
        new(3737,30,-1681,13.3f), new(3722,25,-1643,14.4f),
        new(3705,21,-1621,12.5f)];
    public const float Tarn=33.24f;
    const int Width=47,Depth=43,Cell=18;
    const float West=3640,North=-2200;
    public record struct Reach(Vector3 P,Vector3 R,float D,float Radius,float Grade);
    public static readonly Reach[] Pool;
    static readonly List<int>[] Sections=new List<int>[Width*Depth];
    static Vector3 Point(Vector4 p)=>V(p.X,p.Y,p.Z);
    static Kesselbach()
    {
        List<Vector4> axis=[];
        for(int i=0;i<Springs.Length-1;i++){
            Vector4 a=Springs[Math.Max(i-1,0)],b=Springs[i],c=Springs[i+1],d=Springs[Math.Min(i+2,Springs.Length-1)];
            int count=(int)(Point(b).DistanceTo(Point(c))*1.18f);
            for(int j=0;j<count;j++){
                float u=(float)j/count,v=1-u;
                axis.Add((v*v*v*a+(4-6*u*u+3*u*u*u)*b+(4-6*v*v+3*v*v*v)*c+u*u*u*d)/6);
            }
        }
        Pool=new Reach[axis.Count];
        float run=0;
        for(int i=0;i<axis.Count;i++){
            Vector3 p=Point(axis[i]),prev=Point(axis[Math.Max(i-1,0)]);
            Vector3 dir=Point(axis[Math.Min(i+1,axis.Count-1)])-prev;
            run+=p.DistanceTo(prev);
            float ripple=.92f+.088f*Sin(.138f*run)+.061f*Sin(.37f*run+.43f);
            float radius=axis[i].W*ripple;
            Pool[i]=new(p,dir.Cross(Y).Normalized(),run,radius,-dir.Normalized().Y);
            if(i%5==0||i==axis.Count-1){
                int cx=(int)((p.X-West)/Cell),cz=(int)((p.Z-North)/Cell);
                for(int l=cz-4;l<=cz+4;l++)for(int k=cx-4;k<=cx+4;k++)
                    if(k>=0&&l>=0&&k<Width&&l<Depth)(Sections[l*Width+k]??=[]).Add(i);
            }
        }
    }
    static bool Nearest(Vector3 p,out Reach bed,out float distance)
    {
        int x=(int)((p.X-West)/Cell),z=(int)((p.Z-North)/Cell);
        distance=4096;bed=default;
        if(x<0||x>=Width||z<0||z>=Depth)return false;
        var list=Sections[z*Width+x];if(list==null)return false;
        int closest=-1;
        foreach(int i in list){
            float d=Flat(Pool[i].P-p).LengthSquared();
            if(d<distance){distance=d;closest=i;}
        }
        if(closest<0)return false;
        int j=Math.Max(0,closest-5),end=Math.Min(Pool.Length-1,closest+5);
        for(;j<end;j++){
            Reach a=Pool[j],b=Pool[j+1];
            var v=Flat(b.P-a.P);var delta=Flat(p-a.P);
            float t=Sat(delta.Dot(v)/Max(.0001f,v.LengthSquared()));
            float d=(v*t-delta).LengthSquared();
            if(d<=distance+.00001f){
                distance=d;
                bed=new(a.P.Lerp(b.P,t),a.R,Lerp(a.D,b.D,t),Lerp(a.Radius,b.Radius,t),a.Grade);
            }
        }
        distance=Sqrt(distance);
        return bed.Radius>0;
    }
    public static void Carve(Vector3 p,ref float y,ref float gravel,ref float trees)
    {
        if(p.Z> -2050&&p.X>3420&&p.X<4250&&p.Z< -730&&y<47){
            gravel=Max(gravel,S(Tarn+9,Tarn+1,y));
            trees*=S(Tarn+2,Tarn+10,y);
        }
        if(!Nearest(p,out var a,out float offset))return;
        float age=S(0,33,a.D)*S(25,33,a.P.Y);
        float edge=offset-a.Radius;
        float grade=S(47,7,edge)*age;
        if(y<a.P.Y+3.1f&&edge>1)grade*=S(19,1,edge);
        if(grade<=0)return;
        float grit=Fbm(p,10),boulder=Fbm(p,49);
        float bank=Max(edge,0);
        float stone=(grit-.5f)*3.49f+(boulder-.49f)*6.26f;
        float rip=Sat(.44f+.57f*boulder+.67f*grit-.35f);
        float flow=a.P.Y-1.25f+Min(edge,0)*.234f;
        float ledge=a.P.Y+bank*(.22f+.5f*rip)+stone*(1.12f+.51f*S(3,8,bank))+.09f;
        y=Lerp(y,Lerp(flow,ledge,S(-1.6f,2.1f,edge)),grade);
        float shore=age*S(9.5f,1,edge+stone*1.1f);
        gravel=Max(gravel,shore);
        trees*=S(-.8f,10.8f,edge);
    }
}
