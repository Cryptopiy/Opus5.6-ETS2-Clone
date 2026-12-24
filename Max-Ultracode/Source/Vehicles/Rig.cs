using Godot;
using System.Threading.Tasks;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.VehicleArt;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>Separate tractor, cab suspension, and trailer roots. Camera layers isolate
/// interior-only meshes, allowing mirrors to see the moving trailer and outer body.</summary>
public sealed partial class Rig
{
    readonly Materials mats;
    readonly RunningGear dealer;
    Transfer cabLighting,loadLighting;
    int bakedCab=-1,bakedLoad=-1;
    Task<((ArrayMesh Full,ArrayMesh Dark) Under,(ArrayMesh Full,ArrayMesh Dark) Load)> freight;
    readonly Node3D root;
    public Garage Trim {get;private set;}
    public Node3D TractorNode,Frame,Bulkhead,LoadNode,Cargo;
    public MeshInstance3D ShellPiece,Nose;
    public WheelSet Axles,Bogie;
    readonly SpotLight3D[] headlights=new SpotLight3D[2];
    float clock;
    public bool Beacons=true;
    readonly ReflectionProbe reflection;
    Vector3 lastProbe=Vector3.One*36000;
    int lastSky=-1;
    public Rig(Node3D owner,Materials surfaces,Garage garage)
    {
        mats=surfaces;dealer=new(mats);
        root=new(){Name="Unit"};owner.AddChild(root);
        reflection=new ReflectionProbe{Name="RoadReflections",UpdateMode=ReflectionProbe.UpdateModeEnum.Once,
            MaxDistance=141, Size=V(134,22,134),CullMask=WorldMask|Return,ReflectionMask=Outside|Load|64,
            BlendDistance=2,BoxProjection=true,EnableShadows=false,MeshLodThreshold=5.1f,Intensity=.68f,
            AmbientMode=ReflectionProbe.AmbientModeEnum.Disabled};
        owner.AddChild(reflection);
        VehicleArt.Register(mats);
        Build(garage);
    }
    static Node3D Child(Node3D parent,string name)
    {
        var node=new Node3D{Name=name};parent.AddChild(node);return node;
    }
    public void Repaint(uint rgb)
    {
        Trim.Paint=rgb;
        var paint=C(rgb).SrgbToLinear();
        reflectance=1-.537f*S(.146f,.711f,.299f*paint.R+.587f*paint.G+.114f*paint.B);
        mats.ShaderMat("coach").SetShaderParameter(Word.Of("paint"),C(rgb));
        mats.ShaderMat("coachcut").SetShaderParameter(Word.Of("paint"),C(rgb));
    }
    public void Build(Garage garage)
    {
        Remains?.Dismantle();lastMarks=-1;
        foreach(Node n in root.GetChildren()){root.RemoveChild(n);n.QueueFree();}
        umbra.Clear();eclipsed=false;
        Trim=garage;var t=Catalog.Vehicle(garage.Tractor);
        reflection.ReflectionMask=Outside|64|(garage.Trailer==Body.Tanker?0u:Load);
        Repaint(garage.Paint);
        TractorNode=Child(root,"Tractor");
        Frame=Child(TractorNode,"RunningGear");
        Bulkhead=Child(TractorNode,"SuspendedCab");
        LoadNode=Child(root,"Semitrailer");
        Cargo=Child(LoadNode,"Freight");
        Axles=new(TractorNode,Outside,dealer,garage.Hub);
        Axles.Add(-t.Base,Axle.Steering,1.016f);
        if(t.Tandem){Axles.Add(-.67f,Axle.Power,1.034f);Axles.Add(.67f,Axle.Power,1.034f);}
        else Axles.Add(0,Axle.Power,1.034f);
        // The large bodies are modelled and pressed side by side, the scene waits for each in turn.
        TarpMaterial(mats,"curtain");
        var cabLight=Task.Run(()=>(int)garage.Tractor==bakedCab?cabLighting:Transfer.Lorry(garage.Tractor));
        var loadLight=Task.Run(()=>(int)garage.Trailer==bakedLoad?loadLighting:Transfer.Semi(garage.Trailer));
        var ladder=Task.Run(()=>Press(cabLight.Result.Light(TractorFrame(t,garage.Tractor),Z*t.Base),"Ladder"));
        var sleeper=Task.Run(()=>Press(cabLight.Result.Light(Shell(t,garage)),"Sleeper"));
        var front=Task.Run(()=>Press(cabLight.Result.Light(FrontModules(t,garage)),"Nose"));
        freight=Task.Run(()=>{
            TrailerParts(garage.Trailer,out var under,out var load);
            return (Press(loadLight.Result.Light(under),"Bogie"),Press(loadLight.Result.Light(load),"Payload"));
        });
        MeshInstance3D Hang(Node3D parent,(ArrayMesh Full,ArrayMesh Dark) body,string name)
        {
            var node=new MeshInstance3D{Name=name,Mesh=body.Full,Layers=Outside};parent.AddChild(node);
            Eclipse(node,body.Dark);
            return node;
        }
        Hang(Frame,ladder.Result,"Ladder");
        ShellPiece=Hang(Bulkhead,sleeper.Result,"Sleeper");
        Nose=Hang(Bulkhead,front.Result,"Nose");
        cabLighting=cabLight.Result;bakedCab=(int)garage.Tractor;
        loadLighting=loadLight.Result;bakedLoad=(int)garage.Trailer;
        Footprint(TractorNode,Axles,(t.Front+t.Rear)*.5f,t.Rear-t.Front+1.23f,.746f);
        Beams(t);
        Diffusers(t);
        Crew(t,garage);
        WingPair(t,garage.Tractor);
        Washers(t,garage.Tractor);
        BuildTrailer(t,garage);
        Umbilical(garage.Trailer);
    }
    public void Tick(float dt,Dynamics car,Atmosphere air,int lightMode=0)
    {
        Eclipse(!car.InTest&&!car.Impacted&&car.FrameCrush<=0&&Remains?.Active!=true);

        clock+=dt;
        Damage(car,dt,V(.34f,0,-.2f)*(air.Wind*(5+3*Sin(clock*1.7f)+2*Sin(clock*4.3f))));
        Sit(dt,car);
        TractorNode.Transform=car.Pose;
        int sky=(int)air.Mode*8+(int)air.Time;
        reflection.Visible=air.Quality>=2;
        if(reflection.Visible&&(sky!=lastSky||lastProbe.DistanceSquaredTo(TractorNode.Position)>45f*45f)){
            bool changed=sky!=lastSky;
            if(changed)reflection.Visible=false;
            lastSky=sky;lastProbe=TractorNode.Position;
            reflection.Position=lastProbe+Y*(2.15f+.0013f*sky);
            if(changed)reflection.Visible=true;
        }
        var t=car.Truck;
        var rotation=RZ(car.Roll)*RX(car.Pitch);
        Bulkhead.Transform=Remains.Active?Remains.Cab:new(rotation,V(0,1.07f+car.BodyBounce,-t.Base)-rotation.Y*1.07f);
        Frame.Position=Y*(car.Vertical*.23f);
        Axles.Tick(car.Distance,car.Steer,car,car.RoadFeedback*.27f,0);
        LoadNode.Transform=car.TrailerPose;
        GroundFrame(car,t);
        Slipstream(car,t);
        FollowTractor();
        Bogie.Tick(car.TrailerDistance,0,car,car.RoadFeedback*.17f,Axles.All.Count);
        CargoMotion(car);
        FollowUmbra();
        bool beam=lightMode switch{0=>air.AutoLights,1=>false,_=>true};
        // The battery outlives the engine.
        bool power=car.EngineRunning||car.Impacted;
        SwitchBeams(beam&&power,lightMode==3,air.Quality);
        bool lit=beam&&power&&(Remains?.Lamp(0)??1)+(Remains?.Lamp(1)??1)>.05f;
        bool full=lightMode==3;
        var origin=Bulkhead.GlobalTransform*V(0,.776f,-t.Tip-.16f);
        var dir=-Bulkhead.GlobalBasis.Z;
        RenderingServer.GlobalShaderParameterSet(Word.Of("km_lamps"),new Vector4(origin.X,origin.Y,origin.Z,lit?(full?1.48f:1):0));
        RenderingServer.GlobalShaderParameterSet(Word.Of("km_front"),new Vector4(dir.X,dir.Y,dir.Z,car.Brake));
        IlluminateFront(car,air,lit,full);
        IlluminateRear(car,lit);
        mats.Lights("lamps",lit?1:0);
        mats.Lights("drl",power?.68f:0);
        mats.Lights("left",(car.Hazard||car.Left)&&car.FlashOn?1:0);
        mats.Lights("right",(car.Hazard||car.Right)&&car.FlashOn?1:0);
        mats.Lights("rear",car.Brake>.1f?1.67f:beam?.43f:.072f);
        mats.Lights("sides",beam?.53f:.093f);
        mats.Lights("reverse",car.Reverse?1:0);
        mats.ShaderMat("prism").SetShaderParameter(Word.Of("lamps"),new Vector4(car.Brake>.1f?2.16f:beam?.367f:0,
            (car.Hazard||car.Left)&&car.FlashOn?2.13f:0,(car.Hazard||car.Right)&&car.FlashOn?2.13f:0,car.Reverse?1.54f:0));
        float run=(Trim.Beacon||Trim.Trailer==Body.Lowbed)&&Beacons&&power?1:0;
        mats.ShaderMat("glare").SetShaderParameter(Word.Of("beacon"),run);
        mats.ShaderMat("strobe").SetShaderParameter(Word.Of("run"),run);
        mats.Lights("flash",run);
    }
}
