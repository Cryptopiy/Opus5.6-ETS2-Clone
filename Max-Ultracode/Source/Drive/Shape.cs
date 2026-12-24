using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Which body a mesh belongs to. The cab leans and shifts on the frame, the interior also
/// keeps a survival space in front of the driver.</summary>
public enum Host:byte { Frame, Cab, Trailer, Interior, Freight }

/// <summary>Shape of both vehicles at one moment of the crash: the fold of the metal together with
/// the travel of the cab, the dent of its rear wall and the bulge of the headboard. Shaders/fold.kav
/// repeats the same steps for the drawn vertices.</summary>
public sealed class Shape
{
    public Wreck Wreck;
    public TruckSpec Truck;
    public Vector3 Shift,Tilt;public Basis Lean=Basis.Identity,Swing=Basis.Identity;
    public Vector3 Eye,Seat,SeatNow;
    public readonly Hull Hull=new();
    /// <summary>Dent of the rear wall left and right, as far as the crushed front leaves room for it.</summary>
    public readonly float[] Rear=new float[2];
    public const float Pivot=1.07f;
    public Vector3 Hinge=>V(0,Pivot,-Truck.Base+.4f);
    public void Take(Wreck w,TruckSpec truck,Vector3 eye)
    {
        Wreck=w;Truck=truck;Eye=eye;
        Shift=w.CabShift;Tilt=w.CabTilt;
        Lean=RY(Tilt.Y)*RX(Tilt.X)*RZ(Tilt.Z);
        Swing=RZ(w.CabSwing.Z)*RX(w.CabSwing.X);
        for(int i=0;i<2;i++)Rear[i]=Min(w.Stern[i],w.Berth(i));
        Seat=eye-Z*truck.Base;SeatNow=Clear(Room(Seat));
        Hull.Plate=w.Load==Kammweg.Body.Tanker;
        if(w.Cargo.Count==1)Hull.Take(w.Cargo[0],w.HomePose(0).Origin,w.Rack);
    }
    public Vector3 Tilted(Vector3 p)
    {
        var c=Hinge;return c+Lean*(p-c)+Shift;
    }
    /// <summary>Where the driver's eyes have gone: between the pressed screen and the rear wall.</summary>
    public Vector3 Room(Vector3 p)
    {
        var q=Wreck.Body.Move(Tilted(p),.25f,0,out _);
        float glass=Wreck.Body.Face.Datum+Wreck.Body.Face.Sample(p.X,p.Y);
        q.Z=Max(Max(q.Z,glass+.42f),Min(glass+.78f,-Truck.Base+.78f+Shift.Z-Rear[p.X<0?0:1]));
        q.X=p.X;q.Y=Math.Clamp(q.Y,p.Y-.12f,p.Y+.05f);
        return q;
    }
    // The corner of a block can come in at a slant. The eyes keep a hand's breadth from the concrete.
    Vector3 Clear(Vector3 p)
    {
        var pose=Pose(Host.Cab);
        for(int k=0;k<40;k++){
            var at=pose*p;bool inside=false;
            foreach(var wall in Wreck.Walls){
                if(wall.Rail)continue;
                var over=(wall.Pose.AffineInverse()*at).Abs()-wall.Half;
                if(over.X<.3f&&over.Y<.3f&&over.Z<.3f){inside=true;break;}
            }
            if(!inside)break;
            p.Z+=.05f;
        }
        return p;
    }
    // What stood in front of the driver stays in front of the driver's eyes, pressed together in
    // its old order instead of passing through the lens. The seat carries the driver back.
    Vector3 Spare(Vector3 rest,Vector3 q)
    {
        float ahead=Seat.Z-rest.Z,across=Abs(rest.X-Seat.X);
        if(ahead<.2f&&ahead>-.9f&&across<.47f)return rest+(SeatNow-Seat);
        if(ahead<.2f||across>1.05f)return q;
        float limit=SeatNow.Z-(.3f+.34f*Sat((ahead-.2f)/1.1f));
        if(q.Z<=limit)return q;
        float w=S(1.05f,.7f,across);
        return V(q.X,Lerp(q.Y,Min(q.Y,rest.Y+SeatNow.Y-Seat.Y),w),Lerp(q.Z,limit,w));
    }
    public Vector3 Bend(Host host,Vector3 p,float crease,out float lost)
    {
        lost=0;
        switch(host){
            case Host.Frame:return Wreck.Body.Move(p,.42f,crease,out lost);
            case Host.Cab:case Host.Interior:{
                float back=p.Z-(-Truck.Base+.55f);
                var q=Tilted(p);
                if(back>0){
                    float d=Rear[p.X<0?0:1];
                    if(d>0)q.Z-=d*S(0,.5f,back)*S(1.25f,1.7f,p.Y)*S(3.3f,2.6f,p.Y);
                }
                q=Wreck.Body.Move(q,1,crease,out lost);
                if(host!=Host.Interior)return q;
                q=Spare(p,q);
                // Nothing of the room comes out through the front wall.
                var face=Wreck.Body.Face;
                if(face.Most>.002f){float c=face.Sample(q.X,q.Y);if(c>.002f)q.Z=Max(q.Z,face.Datum+c+.13f*Sat(c*6)+.05f*Sat((p.Z-face.Datum)*.6f));}
                return q;
            }
            case Host.Trailer:{
                var q=p;
                if(p.Z<-1.1f&&p.Y>1.25f){
                    float w=S(-.35f,.35f,p.X),d=Wreck.Bulge[0]*(1-w)+Wreck.Bulge[1]*w;
                    if(d>0)q.Z-=d*S(-1.1f,-1.45f,p.Z)*S(1.22f,1.85f,p.Y)*S(3.98f,3f,p.Y)*S(1.31f,.85f,Abs(p.X));
                }
                return Wreck.Box.Move(q,1,crease,out lost);
            }
            default:return Hull.Move(p,crease,out lost);
        }
    }
    /// <summary>Turn of a stiff part which sits on the metal at this place.</summary>
    public Basis Turn(Host host,Vector3 a,float reach=.05f)
    {
        var o=Bend(host,a,0,out _);
        var x=(Bend(host,a+X*reach,0,out _)-o).Normalized();
        var y=Bend(host,a+Y*reach,0,out _)-o;y=(y-x*y.Dot(x)).Normalized();
        if(x.LengthSquared()<.5f||y.LengthSquared()<.5f)return Basis.Identity;
        return new(x,y,x.Cross(y));
    }
    // Least turn which takes one direction to another.
    static Basis Swivel(Vector3 a,Vector3 b)
    {
        var v=a.Cross(b);float c=a.Dot(b);
        if(c<-.99f)return Basis.Identity;
        float k=1/(1+c);
        return new(V(v.X*v.X*k+c,v.X*v.Y*k+v.Z,v.X*v.Z*k-v.Y),V(v.X*v.Y*k-v.Z,v.Y*v.Y*k+c,v.Y*v.Z*k+v.X),V(v.X*v.Z*k+v.Y,v.Y*v.Z*k-v.X,v.Z*v.Z*k+c));
    }
    /// <summary>New place and normal of a vertex. Sheet follows the fold itself, its fine buckles are
    /// left to the shading. The axis of a rigid part carries its reach to the front and to the side.</summary>
    public void Vertex(Host host,Grip hold,Vector3 rest,Vector3 anchor,Vector3 axis,Vector3 normal,out Vector3 place,out Vector3 turned,out float lost)
    {
        if(hold==Grip.Sheet){
            const float e=.012f;
            place=Bend(host,rest,1,out lost);
            var o=Bend(host,rest,0,out _);
            var jx=Bend(host,rest+X*e,0,out _)-o;var jy=Bend(host,rest+Y*e,0,out _)-o;var jz=Bend(host,rest+Z*e,0,out _)-o;
            turned=jy.Cross(jz)*normal.X+jz.Cross(jx)*normal.Y+jx.Cross(jy)*normal.Z;
            turned=turned.LengthSquared()>1e-18f?turned.Normalized():normal;
            return;
        }
        {
            const float e=.045f;
            var o=Bend(host,anchor,1,out lost);
            var jx=Bend(host,anchor+X*e,1,out _)-o;var jy=Bend(host,anchor+Y*e,1,out _)-o;var jz=Bend(host,anchor+Z*e,1,out _)-o;
            Basis r;
            if(hold==Grip.Strip){
                var t=jx*axis.X+jy*axis.Y+jz*axis.Z;
                r=t.LengthSquared()>1e-10f?Swivel(axis,t.Normalized()):Basis.Identity;
            }else{
                var x=jx.Normalized();var y=(jy-x*jy.Dot(x)).Normalized();
                r=y.LengthSquared()>.5f?new(x,y,x.Cross(y)):Basis.Identity;
                // A solid part stops with its own front at the wall, not with its middle.
                var face=Front(host);
                if(face?.Most>.002f){
                    float c=face.Sample(o.X,o.Y);
                    if(c>.002f)o.Z=Max(o.Z,face.Datum+c+axis.X*Sat(c*8)+.004f);
                }
            }
            place=o+r*(rest-anchor);turned=r*normal;lost=0;
            var front=Front(host);
            if(front?.Most>.002f){
                float c=front.Sample(place.X,place.Y);
                if(c>.002f)place.Z=Max(place.Z,front.Datum+c+.008f*Sat(c*22));
            }
        }
    }
    Imprint Front(Host host)=>host==Host.Freight?null:host==Host.Trailer?Wreck.Box.Face:Wreck.Body.Face;
    /// <summary>Pose of a node with the coordinates of the undamaged vehicle, in the lane frame.</summary>
    public Transform3D Pose(Host host)
    {
        if(host is Host.Trailer or Host.Freight)return Wreck.TrailerPose;
        if(host==Host.Frame)return Wreck.TractorPose;
        var c=V(0,Pivot,-Truck.Base);
        return Wreck.TractorPose*new Transform3D(Swing,c-Swing*c+Y*Wreck.CabHeave);
    }
    public Mass Body(Host host)=>host is Host.Trailer or Host.Freight?Wreck.Trailer:Wreck.Tractor;
}
