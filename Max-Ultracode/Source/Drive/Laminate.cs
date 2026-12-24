using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>The windscreen after the blow: a cracked pane which its plastic film holds together. It
/// follows the bent frame, comes off it from the pressed side and sags over the dashboard.</summary>
public sealed class Laminate
{
    public const int Nu=26,Nv=13,Fine=3;
    public readonly Fabric Net=new(){Drag=.25f,Thick=.014f,Damp=1.6f};
    readonly TruckSpec truck;readonly float foot,top,half,lean;
    readonly (int node,float crush,bool gone)[] rim;
    /// <summary>How far the web of cracks has run, 0 to 1.</summary>
    public float Growth {get;private set;}
    public bool Live {get;private set;}
    float carry,growing;Transform3D room;
    public Laminate(TruckSpec spec,Tractor type)
    {
        truck=spec;
        foot=type==Tractor.Brannar?1.918f:type==Tractor.Rovant?1.96f:2.012f;
        top=type==Tractor.Brannar?2.968f:type==Tractor.Rovant?3.04f:3.127f;
        half=type==Tractor.Veldra?1.224f:type==Tractor.Rovant?1.207f:1.215f;
        lean=type==Tractor.Brannar?.109f:type==Tractor.Veldra?.231f:.166f;
        for(int j=0;j<=Nv;j++)for(int i=0;i<=Nu;i++)Net.Node(Place((float)i/Nu,(float)j/Nv));
        int At(int i,int j)=>j*(Nu+1)+i;
        for(int j=0;j<=Nv;j++)for(int i=0;i<=Nu;i++){
            if(i<Nu)Net.Tie(At(i,j),At(i+1,j),1,9);
            if(j<Nv)Net.Tie(At(i,j),At(i,j+1),1,9);
            if(i<Nu&&j<Nv){
                Net.Tie(At(i,j),At(i+1,j+1),.7f,9);Net.Tie(At(i+1,j),At(i,j+1),.7f,9);
                Net.Cell(At(i,j),At(i+1,j),At(i,j+1),At(i+1,j+1));
            }
            if(i+2<=Nu)Net.Tie(At(i,j),At(i+2,j),.45f,9);
            if(j+2<=Nv)Net.Tie(At(i,j),At(i,j+2),.45f,9);
        }
        // The glue holds longest along the scuttle. Every point of the rim has its own strength.
        var list=new System.Collections.Generic.List<(int,float,bool)>();
        for(int j=0;j<=Nv;j++)for(int i=0;i<=Nu;i++){
            if(i>0&&i<Nu&&j>0&&j<Nv)continue;
            float r=Hash(i*37+j*101);
            float hold=j==0?1.25f+.9f*r:j==Nv?.4f+.55f*r:.5f+.7f*r+.5f*(1-(float)j/Nv);
            list.Add((At(i,j),hold,false));Net.Hang(At(i,j),0,9);
        }
        rim=list.ToArray();
    }
    /// <summary>Point of the whole pane in the axes of the tractor. Across from the driver's side, up from the scuttle.</summary>
    public Vector3 Place(float a,float v)
    {
        float u=2*a-1,width=Lerp(half-.084f,half-.142f,v);
        return V(width*u,Lerp(foot,top,v),truck.Front+.012f+lean*v+.061f*u*u+.035f*Pow(Abs(u),10));
    }
    /// <summary>Steering wheel in the axes of the cab, its axis is Z. The pane lies on the rim.</summary>
    public Transform3D? Wheel;
    public void Stop(){Live=false;Growth=growing=0;Wheel=null;}
    public bool Step(Shape s,float dt,Vector3 wind){bool began=Load(s,dt);if(Live)Solve(dt,wind);return began;}
    public void Solve(float dt,Vector3 wind)
    {
        carry=Min(carry+dt,.05f);
        while(carry>=1/240f){carry-=1/240f;Net.Step(1/240f,wind,5);}
        Net.Ahead=carry*240;Net.Shade();Net.Publish(room);
    }
    /// <summary>Spreads the cracks and takes over the bent frame, the glass itself is solved apart.
    /// True in the frame when the whole pane has to give way to the cracked one.</summary>
    public bool Load(Shape s,float dt)
    {
        var w=s.Wreck;var face=w.Body.Face;
        float press=0;for(int i=-2;i<=2;i++)press=Max(press,face.Sample(i*.5f,2.4f));
        // A twisted frame starts the cracks, a head-on blow finishes them.
        float want=Sat(press*2.4f+Max(0,w.Body.Left.Sample(truck.Front+.4f,2.3f)+w.Body.Right.Sample(truck.Front+.4f,2.3f))*6+(w.Depth>.2f?(w.Entry-6)*.022f:w.Flank>.05f?(w.Entry-15)*.02f:0));
        growing=Max(growing,want);Growth=Min(growing,Growth+dt*(9+growing*14));
        bool began=false;
        if(Growth<=.015f)return false;
        if(!Live){Live=began=true;room=s.Pose(Host.Cab);Net.Start(room,w.Tractor.Speed,1/240f);Net.Shade();Net.Publish(room);carry=0;for(int i=0;i<rim.Length;i++)rim[i].gone=false;}
        var pose=room=s.Pose(Host.Cab);
        Net.Frame=_=>pose;Net.Obstacles();
        Net.Shift(0,p=>s.Bend(Host.Cab,p,1,out _));
        for(int i=0;i<rim.Length;i++){
            if(rim[i].gone)continue;
            var p=Net.Rest(rim[i].node);
            if(face.Sample(p.X,p.Y)<rim[i].crush)continue;
            rim[i].gone=true;Net.Release(rim[i].node);
        }
        foreach(var wall in w.Walls)if(!wall.Rail)Net.Add(wall.Pose,wall.Half,Vector3.Zero);
        // Dashboard and the row of seat backs.
        var desk=s.Bend(Host.Interior,V(0,1.6f,truck.Front+.75f),0,out _);
        Net.Add(pose*new Transform3D(Basis.Identity,V(0,foot-.44f,Max(desk.Z+.02f,s.SeatNow.Z-.62f))),V(1.05f,.27f,.3f),w.Tractor.V);
        if(Wheel is {} helm)Net.Add(pose*helm,V(.215f,.215f,.04f),w.Tractor.V);
        return began;
    }
}
