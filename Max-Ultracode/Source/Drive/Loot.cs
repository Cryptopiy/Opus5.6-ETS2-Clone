using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>What the blow does inside the cab: the head of the driver in the belt, the airbag and the
/// things which lay on the shelf. Everything is counted in the axes of the undamaged tractor, the
/// push comes from the measured deceleration.</summary>
public sealed class Loot
{
    public sealed class Item
    {
        public Vector3 X,V,W,Half,Rest;public Basis R=Basis.Identity;public Transform3D Home;public bool Loose,Known;public float Weight=.4f;
        public Transform3D Pose=>new(R,X);
    }
    public const int Things=4;
    public readonly Item[] Items=[new(),new(),new(),new()];
    /// <summary>Head of the driver off its place: metres and turns in the axes of the seat.</summary>
    public Vector3 Head,Nod;Vector3 headRate,nodRate;
    /// <summary>Tremble of the body after the blow, 0 to 1.</summary>
    public float Shiver {get;private set;}
    /// <summary>Seconds since the airbag was fired, below zero before.</summary>
    public float Age=>Fired?bag:-1;
    public bool Fired {get;private set;}
    float bag;Vector3 last;bool begun;
    public void Reset()
    {
        foreach(var t in Items){t.Loose=false;t.V=t.W=Vector3.Zero;t.R=Basis.Identity;t.Home=new(Basis.Identity,t.Rest);}
        Head=Nod=headRate=nodRate=Vector3.Zero;Shiver=bag=0;Fired=begun=false;
    }
    /// <summary>A thing with its bounds on the undamaged vehicle.</summary>
    public void Place(int i,Vector3 low,Vector3 high)
    {
        var t=Items[i];t.Half=((high-low)*.5f).Max(V(.004f,.004f,.004f));t.Rest=(low+high)*.5f;t.Home=new(Basis.Identity,t.Rest);t.Known=true;
    }
    public void Step(Shape s,float dt)
    {
        if(dt<=0)return;
        var w=s.Wreck;var axes=s.Pose(Host.Cab).Basis;var back=axes.Transposed();
        if(!begun){begun=true;last=w.Tractor.R*V(0,0,-w.Entry);}
        var a=back*((w.Tractor.V-last)/dt);last=w.Tractor.V;
        a=a.Clamp(V(-420,-420,-420),V(420,420,420));
        float jolt=a.Length()/9.81f;
        Shiver=Max(Shiver*Exp(-dt*2.6f),Sat((jolt-2)*.045f));
        if(!Fired&&jolt>7&&w.Entry>5.5f&&-a.Z<0){Fired=true;bag=0;}
        if(Fired){
            bag+=dt;
        }
        // Room in front of the eyes ends at the wheel or at what the wall has pushed there.
        float room=Math.Clamp(s.SeatNow.Z-(w.Body.Face.Datum+w.Body.Face.Sample(s.Seat.X,2.3f))-.5f,.05f,Fired?.12f:.24f);
        var gravity=back*V(0,-9.81f,0);
        Cab=new(s.Lean,s.Hinge-s.Lean*s.Hinge+s.Shift);
        const int parts=6;float h=dt/parts;
        for(int k=0;k<parts;k++){
            // The belt gives a little and then holds hard, the seat back catches the return.
            var pull=V(-a.X*.55f,-a.Y*.35f,-a.Z);
            var hold=V(Head.X*(520+9000*Head.X*Head.X),Head.Y*900,Head.Z*(Head.Z<0?330+5200*Head.Z*Head.Z:1500));
            headRate+=(pull-hold-headRate*V(17,24,Head.Z<0?13:30))*h;Head+=headRate*h;
            if(Head.Z<-room){Head.Z=-room;headRate.Z*=-.12f;}
            if(Head.Z>.075f){Head.Z=.075f;headRate.Z*=-.2f;}
            Head=Head.Clamp(V(-.2f,-.13f,-1),V(.2f,.05f,1));
            var turn=V(-a.Z*-.034f*18+headRate.Z*0,a.X*.02f*9,a.X*.028f*16);
            nodRate+=(V(a.Z*-.62f,-a.X*.16f,a.X*.42f)-Nod*V(210,190,230)-nodRate*V(17,17,18))*h;Nod+=nodRate*h;
            Nod=Nod.Clamp(V(Fired?-.19f:-.34f,-.22f,-.26f),V(.16f,.22f,.26f));
            foreach(var t in Items)if(t.Known)Fly(t,s,a,gravity,h,jolt);
        }
    }
    /// <summary>Way of the leaning cab on its frame. The things live in the axes of the cab before it.</summary>
    public Transform3D Cab {get;private set;}=Transform3D.Identity;
    void Fly(Item t,Shape s,Vector3 a,Vector3 gravity,float h,float jolt)
    {
        var w=s.Wreck;
        if(!t.Loose){
            if(jolt<3.2f)return;
            t.Loose=true;t.X=Cab.AffineInverse()*s.Bend(Host.Interior,t.Rest,0,out _);t.R=Basis.Identity;t.V=Vector3.Zero;
            t.Home=Cab*new Transform3D(Basis.Identity,t.X);
            t.W=V(Hash((int)(t.Home.Origin.X*900))-.5f,Hash((int)(t.Home.Origin.X*700)+3)-.5f,Hash((int)(t.Home.Origin.X*500)+9)-.5f)*14;
        }
        t.V+=(gravity-a)*h;t.V*=1-h*.35f;t.X+=t.V*h;
        float spin=t.W.Length()*h;if(spin>1e-6f)t.R=(new Basis(t.W.Normalized(),spin)*t.R).Orthonormalized();
        // Reach of the turned box along each axis.
        var e=V(Abs(t.R.X.X)*t.Half.X+Abs(t.R.Y.X)*t.Half.Y+Abs(t.R.Z.X)*t.Half.Z,Abs(t.R.X.Y)*t.Half.X+Abs(t.R.Y.Y)*t.Half.Y+Abs(t.R.Z.Y)*t.Half.Z,
            Abs(t.R.X.Z)*t.Half.X+Abs(t.R.Y.Z)*t.Half.Y+Abs(t.R.Z.Z)*t.Half.Z);
        void Wall(int axis,float edge,float side)
        {
            float over=(t.X[axis]-edge)*side-e[axis];
            if(over>=0)return;
            t.X[axis]-=over*side;float v=t.V[axis]*side;
            if(v<0){t.V[axis]=-v*.24f*side;for(int k=0;k<3;k++)if(k!=axis)t.V[k]*=1-Min(.5f,h*40);t.W*=v<-1?.8f:1-Min(.9f,h*22);}
        }
        var face=w.Body.Face;var outer=Cab*t.X;float x=Math.Clamp(outer.X,-1.2f,1.2f),dz=outer.Z-t.X.Z;
        float front=face.Datum+face.Sample(x,outer.Y)+.17f-dz,shelf=t.Rest.Y-t.Half.Y;
        Wall(2,front,1);
        float desk=s.Bend(Host.Interior,V(t.Rest.X,shelf,t.Rest.Z+.2f),0,out _).Z-dz;
        if(t.X.Z<desk&&t.X.Y>shelf-.12f)Wall(1,shelf,1);
        else if(t.X.Y<shelf&&t.X.Z<desk+e.Z&&t.X.Y>1.35f)Wall(2,desk,1);
        Wall(1,1.21f,1);Wall(1,s.Truck.Height-.4f,-1);Wall(0,-1.06f,1);Wall(0,1.06f,-1);
        Wall(2,-s.Truck.Base+.82f-s.Rear[x<0?0:1]+s.Shift.Z-dz,-1);
        // Nothing goes through the eyes.
        var eye=Cab.AffineInverse()*(s.SeatNow+Head);var d=t.X-eye;float far=d.Length(),near=.4f+t.Half.Length();
        if(far<near&&far>.001f){d/=far;t.X=eye+d*near;float v=t.V.Dot(d);if(v<0)t.V-=d*(v*1.3f);}
    }
}
