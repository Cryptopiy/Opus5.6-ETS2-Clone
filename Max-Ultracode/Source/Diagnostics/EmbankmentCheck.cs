using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

/// <summary>Headless clearance test over the triangles that the renderer receives.</summary>
public static class EmbankmentCheck
{
    sealed class Site(Vector3 point,Crossways.Link way,float x,float lateral)
    {
        public readonly Vector3 Point=point;
        public readonly Crossways.Link Way=way;
        public readonly float Run=x,Width=lateral;
        public float Top=-1e6f;
    }
    static int Cell(float f)=>(int)Floor(f/9.6f);
    public static void Test(Route path)
    {
        var land=new Landscape(path);
        Dictionary<(int,int),List<Site>> ask=new();
        List<Site> all=new();
        foreach(var way in land.Links.All){
            foreach(int side in new[]{-1,1}){
                float max=way.Rail?side>0?Crossways.Link.East:Crossways.Link.West:Crossways.Link.Limit;
                for(float a=way.Span;a<=max;a+=1.34f){
                    float x=side*a;
                    for(int i=-2;i<=2;i++){
                        float w=(way.Width(x)-.27f)*i*.5f;
                        var site=new Site(way.Point(x,w),way,x,w);
                        var key=(Cell(site.Point.X),Cell(site.Point.Z));
                        if(!ask.TryGetValue(key,out var list))ask[key]=list=[];
                        list.Add(site);all.Add(site);
                    }
                }
            }
        }
        int triangles=0;
        for(int block=76;block<=121;block++){
            for(int band=0;band<=2;band++){
                var surface=land.Soil(block,band)["earth"];
                for(int k=0;k<surface.Triangles.Count;k+=3){
                    Vector3 a=surface.Points[surface.Triangles[k]],b=surface.Points[surface.Triangles[k+1]],c=surface.Points[surface.Triangles[k+2]];
                    int x0=Cell(Min(a.X,Min(b.X,c.X))),x1=Cell(Max(a.X,Max(b.X,c.X)));
                    int z0=Cell(Min(a.Z,Min(b.Z,c.Z))),z1=Cell(Max(a.Z,Max(b.Z,c.Z)));
                    if(band==2&&surface.Tex[surface.Triangles[k]].Y is >1550 or < -1550)continue;
                    triangles++;
                    var e=b-a;var f=c-a;
                    float det=e.X*f.Z-e.Z*f.X;
                    if(Abs(det)<.00001f)continue;
                    for(int i=x0;i<=x1;i++)for(int j=z0;j<=z1;j++){
                        if(!ask.TryGetValue((i,j),out var list))continue;
                        foreach(var site in list){
                            var u=site.Point-a;
                            float q=(u.X*f.Z-u.Z*f.X)/det;
                            float r=(u.Z*e.X-u.X*e.Z)/det;
                            if(q<-.00001f||r<-.00001f||q+r>1.00001f)continue;
                            float y=a.Y+q*e.Y+r*f.Y;
                            site.Top=Max(site.Top,y);
                        }
                    }
                }
            }
        }
        GD.Print($"Embankments. {all.Count} spots against {triangles} terrain faces");
        foreach(var link in land.Links.All){
            int missed=0,broken=0;
            float high=999,left=0,ag=0;
            foreach(var site in all){
                if(site.Way!=link)continue;
                if(site.Top< -9e5f){missed++;continue;}
                float d=site.Point.Y-site.Top;
                if(d<(link.Rail?.133f:.025f)){
                    broken++;
                    if(broken<4)GD.Print($"  breach x{site.Run:F2} w{site.Width:F2} d{d:F2}");
                }
                if(d<high){high=d;left=site.Run;}
                ag=Max(ag,Abs(link.Forward(site.Run).Y));
            }
            float main=1000,ramp=1000;
            for(float s=link.S-160;s<=link.S+161;s+=.41f){
                var q=path.Sample(s);
                foreach(var u in new[]{q.Inner,-q.Inner,q.Lane,-q.Lane,Spur.At(q).Center}){
                    bool branch=u==Spur.At(q).Center;
                    if(branch&&u==0)continue;
                    for(int i=-1;i<=1;i++){
                        var ground=Spur.Position(q,u+i*1.45f);
                        if(link.Plane(ground,out float x)>link.Half+.67f)continue;
                        // Deepest crossheads are 2.2 m below deck, 3.2 at the railway.
                        float d=link.Point(x).Y-ground.Y-(link.Rail?3.2f:2.2f);
                        if(branch)ramp=Min(ramp,d);else main=Min(main,d);
                    }
                }
            }
            GD.Print($"  s{link.S} maxGrade {ag*100:F1}% terrain gap {high:F2} at {left:F1}, holes {missed} intrusions {broken}, overhead {main:F2} / {(ramp<500?ramp:0):F2} m");
        }
    }
}
