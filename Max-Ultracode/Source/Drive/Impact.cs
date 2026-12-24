using Godot;
using static Kammweg.M;
using static System.MathF;
namespace Kammweg;
public sealed partial class Dynamics
{
    public bool InTest,Impacted;
    public float ImpactTime,ImpactSpeed,Damage,FrameCrush,WheelLift;
    public int Hits;
    public Strike Hit;
    /// <summary>Speed held on the run-up, m/s. Zero leaves the choice to the driver's foot.</summary>
    public float TestSpeed;
    public Wreck Wreck {get;private set;}
    Slab[] walls;
    Transform3D site=Transform3D.Identity;
    public Transform3D Site=>site;
    public void StartTest(Strike hit,float run,float velocity=0,float goal=0)
    {
        EngineRunning=true;
        Hit=hit;walls=Trial.Walls(route,hit);site=Trial.Site(route,hit);
        run=Mathf.Clamp(run,9,Trial.Reach);
        Reset(Route.Impact-run,velocity,Trial.Lane(route.Sample(Route.Impact-run),hit));
        TakeRamps(false);
        TestSpeed=goal;
        InTest=true;
    }
    /// <summary>A second car on the same run, for the rehearsal beside the picture.</summary>
    public Dynamics Stunt()
    {
        var sim=new Dynamics(route,Build.Clone());
        float v=TestSpeed>0?TestSpeed:Max(16,Velocity);
        sim.StartTest(Hit,Max(14,v*.7f+8),v,v);sim.Pilot(true);
        return sim;
    }
    void ResetImpact()
    {
        InTest=Impacted=false;Wreck=null;
        ImpactTime=ImpactSpeed=Damage=WheelLift=FrameCrush=TestSpeed=0;
    }
    float TestLane(in Section q)=>Trial.Lane(q,Hit);
    // The road model hands both bodies over a moment before the first touch.
    void Approach(float dt)
    {
        var local=site.AffineInverse();
        if(Wreck.Ahead(Truck,local*Pose,walls)>Velocity*dt*1.6f+.02f)return;
        Wreck=new(Truck,Build.Trailer,walls,Hit,wetRoad,snowRoad);
        Wreck.Begin(local*Pose,local*TrailerPose,Velocity);
    }
    float wetRoad,snowRoad;
    // A cable in the lane adds what the engine is missing, so the speed at the block is the chosen one.
    void Tow(float dt)
    {
        if(TestSpeed<=0||!Autodrive)return;
        float room=Route.Diff(Route.Impact,S)-Truck.Base-Truck.Tip-18;
        if(room<0||Abs(TestSpeed-Velocity)<.12f){
            Velocity=Mathf.MoveToward(Velocity,TestSpeed,dt*1.4f);return;
        }
        float need=(TestSpeed*TestSpeed-Velocity*Velocity)/(2*Max(1,room));
        if(need>Acceleration&&Velocity>1.2f)Velocity+=Min(2.3f,need-Max(0,Acceleration))*dt*.8f;
    }
    void AfterImpact(float dt)
    {
        var w=Wreck;
        w.Advance(dt);
        if(!Impacted&&w.Struck){
            Hits++;Impacted=true;Autodrive=false;
            ImpactSpeed=w.Entry;Damage=Sat(ImpactSpeed/25);
            EngineRunning=false;Hazard=true;Gas=0;Left=Right=false;FlashPhase=0;
        }
        Pose=site*w.TractorPose;TrailerPose=site*w.TrailerPose;
        rear=Pose.Origin;previousKing=King;
        S=route.Project(rear,S);
        var q=route.Sample(S);
        Offset=(rear-q.O).Dot(q.R);
        HeadingAngle=Yaw(-Pose.Basis.Z);TrailAngle=Yaw(-TrailerPose.Basis.Z);
        trailer=TrailerPose*V(0,0,Bogie);
        TrailS=route.Project(trailer,TrailS);
        TrailOffset=(trailer-route.Sample(TrailS).O).Dot(route.Sample(TrailS).R);
        var local=w.Tractor.R.Transposed()*w.Tractor.V;
        float speed=-local.Z;
        Acceleration=Damp(Acceleration,Mathf.Clamp((speed-Velocity)/Max(.0001f,dt),-90,40),26,dt);
        Lateral=Damp(Lateral,Mathf.Clamp(w.Tractor.W.Y*speed,-9,9),9,dt);
        Velocity=w.Asleep?0:speed;
        if(!Impacted)return;
        ImpactTime=w.Since;
        Rpm=Damp(Rpm,0,9,dt);Brake=1;
        FrameCrush=w.Severity;
        Pitch=w.CabSwing.X;Roll=w.CabSwing.Z;BodyBounce=w.CabHeave;Vertical=0;RoadFeedback=0;
        WheelLift=Max(0,w.TractorPose.Origin.Y);
        Distance+=Velocity*(1-w.Treads[2].Lock)*dt;
        TrailerDistance+=Velocity*(1-w.Treads[^1].Lock)*dt;
    }
}
