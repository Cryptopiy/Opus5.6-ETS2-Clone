using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>Streaks follow the relative 3D velocity of camera and drops. Spatial modulo
/// keeps the storm in world space even as the lens orbits or passes a portal.</summary>
public sealed partial class Precipitation
{
    readonly Route route;
    readonly MeshInstance3D flakes;
    readonly ShaderMaterial fall;
    const uint RainLayer=2048;
    Vector3 previous,velocity;
    bool last;
    public Precipitation(Node3D world,Materials mats,Route way)
    {
        route=way;
        fall=mats.Custom("shower","shower");
        fall.RenderPriority=7;
        Model drops=new();var face=drops["shower"];
        Dice r=new(73819);
        for(int layer=0;layer<=1;layer++){
            int count=layer==0?47200:36400;
            for(int i=0;i<count;i++){
                var p=V(r.Next(),r.Next(),r.Next());
                Vector2 data=new(layer,r.Next());
                Color source=new(r.Next(),r.Next(),r.Next(),r.Next());
                int first=face.Count;
                for(int j=0;j<4;j++)face.Vert(p,Y,new(j==1||j==2?1:0,j<2?0:1),source,data);
                face.Grid(first,first+1,first+2,first+3);
            }
        }
        flakes=drops.Put(world,mats,"WeatherVolume",default,RainLayer);
        flakes.CustomAabb=new Aabb(-Vector3.One*66,Vector3.One*132);
        flakes.CastShadow=Shadow.Off;
        flashes=new Discharge(world,mats);
        Pools(world,mats);
    }
    readonly Discharge flashes;
    static Vector4 Clip(Vector3 anchor,in Passage portal,Route route,float at)
    {
        bool entry=Abs(at-portal.A)<Abs(at-portal.B);
        var q=route.Sample(entry?portal.A:portal.B);
        var inward=q.F*(entry?1:-1);
        return new(inward.X,inward.Y,inward.Z,(anchor-q.O).Dot(inward));
    }
    public void Tick(float dt,float station,Camera3D camera,Atmosphere air,Dynamics driver,Cabin cab)
    {
        spill.Visible=haze.Visible=false;
        var eye=camera.GlobalPosition;
        if((camera.CullMask&RainLayer)==0)camera.CullMask|=RainLayer;
        if(air.Mode==SkyMode.Thunder||flashes.Active||flashes.Cold)flashes.Tick(air,camera);
        Vector3 u=dt>.0002f&&(eye-previous).Length()<Max(2,dt*59)?(eye-previous)/dt:Vector3.Zero;
        velocity=last&&u.LengthSquared()<3600?velocity.Lerp(u,Damping(17,dt)):Vector3.Zero;
        previous=eye;last=true;
        float fallRate=Max(air.Rain,air.Snowfall);
        if(fallRate<.01f){ flakes.Visible=false;return; }
        float at=route.Project(eye,station);
        var clip=new Vector4(0,0,0,-200);
        foreach(var t in Route.Tunnels){
            if(t.Depth(at)>-95)clip=Clip(eye,t,route,at);
        }
        flakes.Visible=clip.W<63;
        if(!flakes.Visible)return;
        flakes.Position=eye;
        var q=route.Sample(at);
        float level=eye.Y-q.O.Y;
        var directLight=driver!=null&&driver.EngineRunning&&
            (cab.Lights==0?air.AutoLights:cab.Lights>1);
        Transform3D tx=directLight?driver.Pose:Transform3D.Identity;
        Vector3 dir=directLight?-tx.Basis.Z:Vector3.Zero;
        Vector3 front=directLight?tx*V(0,.811f,driver.Truck.Front)-eye:Vector3.Zero;
        PoolFrame(eye,clip,air,directLight,cab?.Enabled==true);
        fall.SetShaderParameter(Word.Of("cover"),clip);
        fall.SetShaderParameter(Word.Of("shower"),new Vector4(fallRate,air.Snowfall,cab?.Enabled==true?1:0,level));
        fall.SetShaderParameter(Word.Of("movement"),velocity);
        fall.SetShaderParameter(Word.Of("lamp"),front);
        fall.SetShaderParameter(Word.Of("forward"),dir);
    }
}

/// <summary>Procedural stepped leaders with tapered forks. A discharge is fixed in the world
/// for all pulses. White-hot channels go behind ridges, trees, vehicles and buildings.</summary>
public sealed class Discharge
{
    readonly Node3D cloud;
    readonly MeshInstance3D[] shapes=new MeshInstance3D[5];
    readonly ShaderMaterial mat;
    int seen=-1;
    public bool Active=>cloud.Visible;
    public bool Cold=>warm>0;
    public Discharge(Node3D root,Materials mats)
    {
        mat=mats.Custom("bolt","bolt");mat.RenderPriority=1;
        cloud=new Node3D{Name="DistantStorm",Visible=false};root.AddChild(cloud);
        for(int i=0;i<shapes.Length;i++){
            Dice r=new(1724+51927*i);
            Model m=new();
            var s=m["bolt"];
            void Branch(Vector3 origin,Vector3 dir,float length,float radius,int level)
            {
                int n=(int)(length/8.2f)+6;
                Vector3 p=origin,v=dir;
                for(int j=0;j<n;j++){
                    float a=(float)j/n,b=(j+1f)/n;
                    Vector3 drift=V(r.Range(-.57f,.57f),r.Range(-.28f,.22f),r.Range(-.35f,.35f));
                    v=(v*.56f+dir*.44f+drift*.64f).Normalized();
                    var next=p+(v+drift*.74f)*length/n;
                    float thickness=radius*(1-a*.79f);
                    var path=(next-p).Normalized();
                    float gain=level==0?.97f:level==1?.68f:.31f;
                    int first=s.Count;
                    s.Vert(p,path,new(0,0),White,new(thickness,gain));
                    s.Vert(p,path,new(1,0),White,new(thickness,gain));
                    s.Vert(next,path,new(1,1),White,new(thickness,gain));
                    s.Vert(next,path,new(0,1),White,new(thickness,gain));
                    s.Grid(first,first+1,first+2,first+3);
                    if(level<2&&a<.84f&&r.Coin(level==0?.084f:.055f)){
                        var end=(dir+V(r.Sign()*.94f,.16f,r.Range(-.3f,.3f))).Normalized();
                        Branch(next,end,length*r.Range(.107f,.361f),thickness*.63f,level+1);
                    }
                    p=next;
                }
            }
            Branch(V(0,447f,0),V(r.Range(-.24f,.24f),-1,0).Normalized(),638f,1.42f,0);
            var view=shapes[i]=m.Put(cloud,mats,"Leader"+i,default,1);
            view.CastShadow=Shadow.Off;view.Visible=false;
        }
    }
    int warm=4;
    public void Tick(Atmosphere air,Camera3D lens)
    {
        if(warm>0){
            // Drawn once without any light while the scene appears. The first strike would otherwise
            // hold the picture until the driver has its programs.
            warm--;
            cloud.Transform=new(Basis.Identity,lens.GlobalPosition-lens.GlobalBasis.Z*900);
            for(int j=0;j<shapes.Length;j++)shapes[j].Visible=warm>0;
            cloud.Visible=warm>0;mat.SetShaderParameter(Word.Of("energy"),0f);seen=air.StrikeCount;
            return;
        }
        cloud.Visible=air.Flash>.01f&&air.Mode==SkyMode.Thunder;
        if(!Active)return;
        if(air.StrikeCount!=seen){
            seen=air.StrikeCount;
            float yaw=Yaw(-lens.GlobalBasis.Z)+(Hash(seen+817)-.5f)*1.17f;
            float range=Lerp(810,1374,Hash(seen*38));
            cloud.Transform=new(RY(yaw),lens.GlobalPosition+Heading(yaw)*range);
            for(int j=0;j<shapes.Length;j++)shapes[j].Visible=j==seen%shapes.Length;
        }
        mat.SetShaderParameter(Word.Of("energy"),air.Flash);
    }
}
