using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.HighCoast;
using static Kammweg.M;
namespace Kammweg;

public sealed partial class Pilotage
{
    // Navigate a swept hull over the actual triangulated ground. Include the
    // berths, which are excluded water even when the seabed is deep enough.
    public static void SeaTrial(Route way,string path)
    {
        const int W=2200,H=1900;
        const float u0=3350,v0=-4450,side=2;
        float[] chart=new float[W*H];
        Array.Fill(chart,-52);
        Vector2 Pixel(Vector2 q)=>(q-new Vector2(u0,v0))/side;
        Vector3 Cell(Vector3 p)=>V((Along(p)-u0)/side,(Inward(p)-v0)/side,p.Y);
        void Stamp(Surface surf)
        {
            var list=surf.Triangles;var points=System.Array.ConvertAll(surf.Points.ToArray(),Cell);
            for(int i=0;i<list.Count;i+=3){
                var a=points[list[i]];var b=points[list[i+1]];var c=points[list[i+2]];
                int l=(int)Max(0,Ceiling(Min(a.X,Min(b.X,c.X)))),r=(int)Min(W-1,Max(a.X,Max(b.X,c.X)));
                int d=(int)Max(0,Ceiling(Min(a.Y,Min(b.Y,c.Y)))),u=(int)Min(H-1,Max(a.Y,Max(b.Y,c.Y)));
                if(r<l||u<d)continue;
                var e=b-a;var f=c-a;
                float det=e.X*f.Y-e.Y*f.X;
                if(Abs(det)<.00001f)continue;
                for(int y=d;y<=u;y++)for(int x=l;x<=r;x++){
                    float s=((x-a.X)*f.Y-(y-a.Y)*f.X)/det;
                    float t=(e.X*(y-a.Y)-e.Y*(x-a.X))/det;
                    if(s<0||t<0||s+t>1)continue;
                    chart[y*W+x]=Max(chart[y*W+x],a.Z+s*e.Z+t*f.Z);
                }
            }
        }
        Landscape land=new(way);
        for(int b=32;b<98;b++)for(int k=0;k<3;k++){
            if(k==0&&(b<54||b>83))continue;
            Stamp(land.Soil(b,k)["earth"]);
        }
        foreach(var bar in Bars){
            Model m=new();IsletTerrain(m,bar);Stamp(m["earth"]);
        }
        var high=new HighCoast();
        for(int y=0;y<H;y++)for(int x=0;x<W;x++)
            chart[y*W+x]=Max(chart[y*W+x],high.Elevation(u0+side*x,v0+side*y));
        for(int s=12600;s<15800;s++){
            var q=way.Sample(s);
            for(int k=0;k<135;k++){
                var pos=Cell(q.P(k));
                int x=(int)pos.X,y=(int)pos.Y;
                if(x>=0&&x<W&&y>=0&&y<H)chart[y*W+x]=35;
            }
        }
        if(!string.IsNullOrEmpty(path)&&path.Length>1){
            using var f=new System.IO.BinaryWriter(System.IO.File.Create(path));
            f.Write(W);f.Write(H);f.Write(u0);f.Write(v0);f.Write(side);
            foreach(float a in chart)f.Write(a);
            foreach(var ch in new[]{Channel.Local,Channel.Freight}){
                f.Write((int)ch.Length);
                for(int d=0;d<(int)ch.Length;d++){
                    var q=ch.At(d,out _);f.Write(q.X);f.Write(q.Y);
                }
            }
        }
        var routes=new List<Vector2>[2];
        bool ok=true;
        for(int j=0;j<2;j++){
            Channel c=j==0?Channel.Local:Channel.Freight;
            routes[j]=[];
            int beam=j==0?9:21,extent=j==0?25:94;
            float clear=100,radius=1e6f,speedError=0;
            Vector2 worst=default;
            for(int d=0;d<c.Length;d+=2){
                var origin=c.At(d,out var fore);
                var abeam=new Vector2(-fore.Y,fore.X);
                routes[j].Add(origin);
                c.At(d+2,out Vector2 next);
                radius=Min(radius,2/Max(1e-6f,next.DistanceTo(fore)));
                var start=c.Pose(d/c.Rate);
                var finish=c.Pose((d+1)/c.Rate);
                speedError=Max(speedError,Abs(1-start.Origin.DistanceTo(finish.Origin)));
                for(int x=-beam;x<=beam;x++)for(int z=-extent;z<=extent;z+=2){
                    var local=origin+abeam*x+fore*z;
                    var point=Pixel(local);
                    int k=(int)Round(point.Y)*W+(int)Round(point.X);
                    float depth=-chart[k];
                    if(depth<clear){clear=depth;worst=local;}
                }
            }
            GD.Print($"Sea test {j} course {c.Length:N1} m, Rmin {radius:F1} m, depth min {clear:F1} m at {worst}, step error {speedError*1000:F1} mm");
            ok&=clear>(j==0?2.45f:6.25f)&&radius>(j==0?56:155)&&speedError<.006;
        }
        for(int j=0;j<2;j++){
            float clearance=1e6f;
            Shipping.CheckHarbour((p,r)=>{
                Vector2 pos=new(Along(p),Inward(p));
                foreach(var q in routes[j])clearance=Min(clearance,q.DistanceTo(pos)-r);
            });
            GD.Print($"Harbour {j}: closest aid or breakwater edge to course {clearance:F1} m");
            ok&=clearance>(j==0?25:99);
        }
        float gap=1e9f;
        foreach(var a in routes[0])foreach(var b in routes[1])gap=Min(gap,a.DistanceSquaredTo(b));
        gap=Sqrt(gap);
        GD.Print($"Minimum line separation {gap:F1} m. Checks {(ok&&gap>128?"passed":"failed")}.");
    }
}
