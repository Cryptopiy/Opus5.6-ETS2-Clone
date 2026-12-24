using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Only the quay stays in the static sector. All moving pieces use the
    // boat's transform, and both mooring lines terminate on actual bollards.
    readonly record struct Berth(int Address,int Style,Transform3D Home,Transform3D Dock,Vector3 Port,Vector3 Starboard);
    sealed partial class Piece
    {
        public readonly System.Collections.Generic.List<Berth> Sund=[];
    }
    sealed class Launch
    {
        public Berth Site;
        public Node3D Boat;
        public Node3D[] Warps;
        public Vector3[] Eyes;
    }
    readonly System.Collections.Generic.Dictionary<int,System.Collections.Generic.List<Launch>> fleet=[];
    readonly ArrayMesh[] hulls=new ArrayMesh[4],hardware=new ArrayMesh[4];
    ArrayMesh warp;
    byte[] swell;
    void LittleShips()
    {
        swell=Godot.FileAccess.GetFileAsBytes("res://Textures/mooring.dat");
        Nautical.Coating(mats);
        for(int i=0;i<4;i++){
            Nautical.Inshore(i,out Model boat,out Model details);
            hulls[i]=boat.Bake(mats,"Cutter"+i);
            hardware[i]=details.Bake(mats,"Rigging"+i);
        }
        Model line=new();
        Span<Vector3> t=stackalloc Vector3[26];
        for(int j=0;j<t.Length;j++){
            float u=j/(t.Length-1f);
            t[j]=V(.011f*Sin(u*PI),-.236f*4*u*(1-u),-u);
        }
        line["layrope"].Tube(t,.019f,0xcca26e,7);
        warp=line.Bake(mats,"BreastLine");
    }
    void Afloat(int block,Piece p,Node3D zone)
    {
        if(p.Sund.Count==0)return;
        var list=new System.Collections.Generic.List<Launch>();
        foreach(var berth in p.Sund){
            int style=berth.Style;
            var boat=new MeshInstance3D{Mesh=hulls[style],Name="Faering"+berth.Address,Transform=berth.Home,ExtraCullMargin=.68f};
            zone.AddChild(boat);
            var fine=new MeshInstance3D{Mesh=hardware[style],Name="Hardware",VisibilityRangeEnd=214,Layers=VehicleArt.Fine};
            boat.AddChild(fine);
            var shore=berth.Home.AffineInverse()*berth.Dock;
            int side=shore.Origin.X>0?1:-1;
            var rig=new Launch{Site=berth,Boat=boat,Warps=new Node3D[2],Eyes=new Vector3[2]};
            for(int j=0;j<2;j++){
                var line=new MeshInstance3D{Name="Moor"+j,Mesh=warp,VisibilityRangeEnd=173,Layers=VehicleArt.Fine};
                rig.Warps[j]=line;
                bool forward=(shore.Basis.X.Z<0)==(j==1);
                rig.Eyes[j]=Nautical.Fairlead(style,forward,side);
                zone.AddChild(line);
            }
            list.Add(rig);
        }
        fleet[block]=list;
    }
    // Same bilinear field and travelling phases used by tide.gdshader.
    float Ripple(Vector3 p,float phase,float force){
        float Sample(float u,float v)
        {
            float x=Wrap(u,1)*512-.5f,z=Wrap(v,1)*512-.5f;
            int a=(int)Floor(x),b=(int)Floor(z);
            float mix=x-a;
            float At(int i,int j)=>swell[(i&511)+512*(j&511)]*(1/255f)-.5f;
            return Lerp(Lerp(At(a,b),At(a+1,b),mix),Lerp(At(a,b+1),At(a+1,b+1),mix),z-b);
        }
        return (.55f+.58f*force)*(.51f*Sample(p.X/236+.007f*phase,p.Z/236-.002f*phase)+
                                    .265f*Sample(p.X/48-.016f*phase,p.Z/48+.005f*phase));
    }
    void Swell(Atmosphere air)
    {
        float t=air.Clock,force=air.Wind;
        foreach(var dock in fleet.Values)foreach(var launch in dock){
            var site=launch.Site;
            var at=site.Home;
            bool small=site.Style==0;
            float drift=site.Address*.461f+t*.782f;
            float wind=(.47f+.58f*force)*(small?1:.71f);
            var centre=at*V(.056f*Sin(drift*1.871f)*wind,0,.117f*Sin(drift)*wind);
            float length=small?1.602f:3.37f,beam=small?.771f:1.291f;
            var across=at.Basis.X*beam;
            var along=at.Basis.Z*length;
            float port=0,stbd=0,stem=0,stern=0;
            for(int i=-1;i<=1;i++){
                var offset=along*(i*.823f);
                port+=Ripple(centre-across+offset,t,force);
                stbd+=Ripple(centre+across+offset,t,force);
                stem+=Ripple(centre-along+across*(i*.74f),t,force);
                stern+=Ripple(centre+along+across*(i*.74f),t,force);
            }
            float roll=(stbd-port)/beam*.127f;
            float pitch=(stem-stern)/length*.156f;
            centre.Y=(port+stbd+stem+stern)/12f;
            var body=at.Basis*Rot(pitch,.0114f*Cos(drift*1.17f)*wind,roll);
            var pose=new Transform3D(body,centre);
            launch.Boat.Transform=pose;
            for(int i=0;i<2;i++){
                var p=i==0?site.Port:site.Starboard;
                var dir=pose*launch.Eyes[i]-p;
                var line=Frame(dir.Normalized(),Y)*Basis.FromScale(V(1,1,dir.Length()));
                launch.Warps[i].Transform=new(line,p);
            }
        }
    }
    public Transform3D Wharf(int s,bool shed){
        foreach(var stand in fleet.Values)foreach(var m in stand)
            if(m.Site.Address==s)return shed?m.Site.Dock:m.Site.Home;
        return Transform3D.Identity;
    }
}
