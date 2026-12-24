using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;
/// <summary>Keep the same render instance per road user for temporal AA, shadow
/// interpolation and velocity continuity in the side mirrors.</summary>
public sealed partial class Motorcade
{
    readonly MotorPool barn;readonly Splinters splinters;
    readonly Node3D root;
    readonly Route route;
    public Flow Flow {get;private set;}
    readonly Dictionary<int,Shell> visible=new(250);
    readonly Stack<Shell> reserve=new(150);
    readonly List<int> discard=new(120);
    public readonly List<Shell> Near=new(32);
    int frame;
    public sealed class Shell
    {
        public MeshInstance3D Lead,Held;
        public Traveller Driver;
        public int Lod=-1,Seen,Marks=-1;
        public Transform3D Pose,Trailer;
        public float Range,Travel,Heading,S;
        public Vector3 Hitch,Last;
        public bool New;
    }
    public Motorcade(Node3D owner,Route way,MotorPool models)
    {
        root=new(){Name="RoadUsers"};owner.AddChild(root);
        barn=models;route=way;splinters=new(root,models.Library);
        Flow=new(way);
        barn.Prepare();LampPool();
    }
    public void Reset(float s,int density,bool incident=true)
    {
        Flow.Reset(s,density,incident);
        Use(Flow);
    }
    public void Use(Flow simulation)
    {
        Flow=simulation;
        foreach(var (_,shell) in visible)Hide(shell);
        visible.Clear();Near.Clear();splinters.Clear();
    }
    void Hide(Shell entry)
    {
        if(entry.Held!=null)entry.Held.Visible=false;
        entry.Lead.Visible=false;
        reserve.Push(entry);
    }
    MeshInstance3D Node()
    {
        var shape=new MeshInstance3D{Layers=64,Name="Traffic",Visible=false};
        root.AddChild(shape);
        return shape;
    }
    Shell Take(Traveller t)
    {
        var a=reserve.Count>0?reserve.Pop():new Shell{Lead=Node()};
        a.Driver=t;a.Lod=a.Marks=-1;a.New=true;a.Lead.Visible=true;
        if(Fleet.Long(t.Kind)){
            a.Held??=Node();a.Held.Visible=true;
        }
        visible.Add(t.Id,a);
        return a;
    }
    // The nearest moving lorry sways the plants at the kerb. The player's own is set by the rig.
    void Stir(Vector3 eye)
    {
        float near=105*105;
        var wind=Vector4.Zero;
        for(int k=0;k<2;k++)foreach(var c in k==0?Flow.Away:Flow.Toward){
            if(!Fleet.Large(c.Kind)||c.Velocity<4)continue;
            var q=route.Sample(c.S);
            var nose=q.P(Flow.Offset(c,q))+q.F*(c.Dir*c.Front);
            float d=nose.DistanceSquaredTo(eye);
            if(d>near)continue;
            near=d;wind=new(nose.X,nose.Z,q.F.X*c.Dir*c.Velocity,q.F.Z*c.Dir*c.Velocity);
        }
        RenderingServer.GlobalShaderParameterSet("km_gale2",wind);
    }
    public void Render(float dt,Camera3D camera,Atmosphere air)
    {
        frame++;Near.Clear();splinters.Tick(dt,Flow.Blows);
        var eye=camera.GlobalPosition;
        float reach=Min(1362,Max(317,3.8f/Max(air.Fog,.0001f)));
        // A narrow lens can bring a truck far down the opposite carriageway
        // close to full height. Keep both pieces at one projected detail level.
        float focal=System.Math.Clamp(.555f/Tan(.5f*camera.Fov*Deg),1,3.8f);
        var aim=-camera.GlobalBasis.Z;
        Draw(Flow.Away,eye,air,reach,focal,aim);
        Draw(Flow.Toward,eye,air,reach,focal,aim);
        Illuminate(air);
        Stir(eye);
        discard.Clear();
        foreach(var (id,unit) in visible)if(unit.Seen!=frame){
            Hide(unit);discard.Add(id);
        }
        foreach(int id in discard)visible.Remove(id);
    }
    void Detail(Shell unit,int lod)
    {
        if(lod==unit.Lod)return;
        var t=unit.Driver;
        unit.Lod=lod;
        void Set(MeshInstance3D mesh,Vehicle model){
            mesh.Mesh=barn.Get(model,lod);
            MotorPool.Paint(mesh,model,t.Id);
            mesh.CastShadow=lod==2?Shadow.Off:Shadow.On;
        }
        Set(unit.Lead,t.Kind);
        if(Fleet.Long(t.Kind))Set(unit.Held,Fleet.Rear(t.Kind));
    }
    void Draw(List<Traveller> queue,Vector3 eye,Atmosphere air,float reach,float focal,Vector3 aim)
    {
        foreach(var driver in queue){
            if(Abs(driver.Along)>reach+271)continue;
            var q=route.Sample(driver.S);
            float offset=Flow.Offset(driver,q);
            Vector3 p=q.P(offset,-.021f);
            float dist=eye.DistanceSquaredTo(p);
            if(dist>reach*reach)continue;
            if(!visible.TryGetValue(driver.Id,out var unit))unit=Take(driver);
            unit.Range=Sqrt(dist);unit.Seen=frame;
            float size=Fleet.Large(driver.Kind)?1.21f:1;
            float quality=air.Quality switch{0=>.67f,1=>.81f,2=>1f,_=>1.29f};
            float zoom=focal>1?S(.721f,.944f,(p-eye).Dot(aim)/Max(1,unit.Range)):0;
            float scale=size*quality*Lerp(1,focal,zoom);
            float near=(unit.Lod==0?81:69)*scale,mid=(unit.Lod==2?224:255)*scale;
            int lod=unit.Range<near?0:unit.Range<mid?1:2;
            Detail(unit,lod);
            float offsetAhead=.106f;
            float sweep=2.1f*driver.Dir;
            var b=route.Sample(driver.S+sweep);var c=route.Sample(driver.S-sweep);
            offsetAhead=Min(.192f,2.1f/Max(2.1f,driver.Velocity));
            Vector3 next=b.P(Flow.Offset(driver,b,offsetAhead));
            Vector3 before=c.P(Flow.Offset(driver,c,-offsetAhead));
            var forward=(next-before).Normalized();
            float sway=-driver.Acceleration*.00156f;
            float tilt=route.Curve(driver.S)*driver.Dir*driver.Velocity*driver.Velocity*(Fleet.Large(driver.Kind)?.0021f:.0037f);
            var axis=Frame(forward,q.U)*RX(-sway)*RZ(-tilt);
            float heave=Sin(driver.Distance*1.41f)*.0031f*S(0,12,driver.Velocity);
            unit.Pose=new(axis,p+Y*heave);
            unit.Lead.Transform=unit.Pose;
            if(unit.Marks!=driver.Marks){
                unit.Marks=driver.Marks;MotorPool.Bump(unit.Lead,driver.Dented);
                if(Fleet.Long(driver.Kind))MotorPool.Bump(unit.Held,driver.Aft);
            }
            MotorPool.Seat(unit.Lead,lod==0?route.Seat(unit.Pose,driver.S,driver.Kind):Vector4.Zero);
            float lamp=maxLamp(air,driver.S);
            float signal=driver.Signal;
            if(signal==0&&Flow.Event&&driver.Dir>0){
                if(driver.S>17566&&driver.S<17693)signal=-1;
                if(driver.S>17858&&driver.S<17987)signal=1;
            }
            if(Wrap(air.Clock+driver.Id*.2861f,.831f)>.446f)signal=0;
            float brake=driver.BrakeAlert>.001f||driver.Velocity<.29f?1:0;
            MotorPool.Motion(unit.Lead,-driver.Distance/driver.Size.Radius,brake,signal,lamp);
            if(Fleet.Long(driver.Kind)){
                var tr=Fleet.Size(Fleet.Rear(driver.Kind));
                var pin=unit.Pose*V(0,1.175f,0);
                float baseLength=(tr.AxleA+tr.AxleB)*.5f;
                Vector3 guide;
                if(unit.New||unit.Last.DistanceSquaredTo(pin)>121){
                    var point=route.Sample(driver.S-baseLength*driver.Dir);
                    guide=Flat(pin-point.P(Flow.Offset(driver,point)));
                    unit.Travel=0;
                }else {
                    guide=Heading(unit.Heading)*baseLength+Flat(pin-unit.Last);
                    unit.Travel=Wrap(unit.Travel+Flat(pin-unit.Last).Dot(guide.Normalized()),Tau*tr.Radius*101);
                }
                unit.Heading=Yaw(guide);unit.Last=pin;
                var dir=Heading(unit.Heading);
                Vector3 bogie=pin-dir*baseLength;
                var a=route.Sample(driver.S-baseLength*driver.Dir);
                var ground=a.P((bogie-a.O).Dot(a.R),-.024f);
                float grade=(pin.Y-1.175f-ground.Y)/baseLength;
                var bank=Frame((dir+Y*grade).Normalized(),a.U);
                unit.Trailer=new(bank,pin-bank.Y*1.175f);
                unit.Held.Transform=unit.Trailer;
                MotorPool.Seat(unit.Held,lod==0?route.Seat(unit.Trailer,driver.S,Fleet.Rear(driver.Kind)):Vector4.Zero);
                MotorPool.Motion(unit.Held,-unit.Travel/tr.Radius,brake,signal,lamp);
            }
            if(unit.New){
                unit.Lead.ResetPhysicsInterpolation();
                if(Fleet.Long(driver.Kind))unit.Held.ResetPhysicsInterpolation();
                unit.New=false;
            }
            if(dist<245*245)Near.Add(unit);
        }
    }
    static float maxLamp(Atmosphere air,float s)
        =>air.AutoLights||Route.Depth(Route.Tunnels,s)>-90?1:0;
}
