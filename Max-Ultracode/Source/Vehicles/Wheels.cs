using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public enum Axle { Steering, Power, Semi }

/// <summary>One shared mesh per axle and finish. The origin is at the centre
/// of the outer tyre. Local positive X points away from the chassis on either side.</summary>
public sealed partial class RunningGear
{
    readonly Dictionary<(Axle,Hub,int),ArrayMesh> cache=[];
    readonly Dictionary<(Axle,int),ArrayMesh> brakes=[];
    readonly Materials mats;
    public RunningGear(Materials m){mats=m;}
    public ArrayMesh Shape(Axle role,Hub rim,int level=1)
    {
        if(cache.TryGetValue((role,rim,level),out var mesh))return mesh;
        var model=Wheel(role,rim,level);
        mesh=model.Bake(mats,"Tyre"+role+rim+level);
        return cache[(role,rim,level)]=mesh;
    }
    public ArrayMesh Holding(Axle role,int level=1)
    {
        if(brakes.TryGetValue((role,level),out var mesh))return mesh;
        Model model=new(),art=new();
        Caliper(art,role,level);
        Merge(model["spindle"],art,Hub.Graphite,role);
        mesh=model.Bake(mats,"Calliper"+role+level);
        return brakes[(role,level)]=mesh;
    }
    static void Merge(Surface dest,Model pieces,Hub trim,Axle type)
    {
        foreach(var (id,part) in pieces.Parts){
            int k=dest.Count;
            dest.Append(part,Transform3D.Identity,Colors.White);
            float mode=id switch{
                "finish"=>(int)trim,"shine"=>3,"ferrous"=>4,"rotor"=>5,_=>6
            };
            for(int j=k;j<dest.Count;j++)dest.Data[j]=new(mode,(int)type);
        }
    }
    static Model Wheel(Axle type,Hub trim,int level)
    {
        bool drive=type==Axle.Power;
        float half=type==Axle.Semi?.192f:.159f;
        var model=new Model();var art=new Model();
        var rubber=model["tyre"];
        Moulded(rubber,type,0,half,level);
        if(drive)Moulded(rubber,type,-.337f,.157f,level);
        uint color=trim switch{Hub.Graphite=>0x4c4946,Hub.Bright=>0xe3e1da,_=>0xb3b4b1};
        float lip=half-.0197f;
        float face=type switch{Axle.Steering=>.158f,Axle.Semi=>-.036f,_=>-.142f};
        Barrel(art,type,trim,level,face,lip,color);
        Fasteners(art,type,trim,face,level,color);
        Disc(art,type,face,level);
        Merge(model["spindle"],art,trim,type);
        return model;
    }
}

public sealed class WheelSet
{
    public sealed class Tyre
    {
        public MeshInstance3D Mesh,Brake;
        public int Level=1;
        public int Side;
        public Axle Type;
        public Vector3 Position;
        /// <summary>Dark patch of the contact on the road.</summary>
        public Decal Shade;
    }
    // After a blow the patch goes with the wheel, fades when it lifts and is gone with a lost one.
    static void Shade(Tyre wheel,Tread tread)
    {
        if(wheel.Shade==null)return;
        float x=wheel.Position.X-(wheel.Type==Axle.Power?wheel.Side*.164f:0),near=1;
        var p=V(x,0,wheel.Position.Z);
        if(tread!=null){p+=V(tread.Shift.X,0,tread.Shift.Z);near=tread.Lost?0:S(.34f,.03f,tread.At.Y);}
        wheel.Shade.Visible=near>.01f;wheel.Shade.Position=p;wheel.Shade.Modulate=new Color(1,1,1,.967f*near);
    }
    bool bent;
    static readonly StringName PatchName="substrate",TwinName="twin";
    readonly List<Tyre> wheels=[];
    public readonly List<Tyre> All;
    readonly RunningGear dealer;
    readonly Hub trim;
    readonly uint layer;
    readonly Node3D root;
    public WheelSet(Node3D owner,uint mask,RunningGear stock,Hub hub)
    {
        All=wheels;dealer=stock;trim=hub;layer=mask;root=owner;
    }
    public void Add(float z,Axle type,float track)
    {
        for(int side=-1;side<=1;side+=2){
            var obj=new MeshInstance3D{Mesh=dealer.Shape(type,trim),Layers=layer,Name=type.ToString()+wheels.Count};
            var brake=new MeshInstance3D{Mesh=dealer.Holding(type),Layers=layer,Name="Brake"+wheels.Count};
            root.AddChild(obj);root.AddChild(brake);
            wheels.Add(new Tyre{Mesh=obj,Brake=brake,Side=side,Type=type,Position=V(side*track,Radius,z)});
        }
    }
    // Select detail from projected size. Hysteresis prevents an axle oscillating
    // between levels as the following camera reacts to suspension motion.
    public void Detail(Camera3D camera)
    {
        float aperture=Tan(camera.Fov*PI/360);
        var eye=root.GlobalTransform.AffineInverse()*camera.GlobalPosition;
        bool visible=(camera.CullMask&layer)!=0;
        foreach(var w in wheels){
            float distance=w.Position.DistanceTo(eye)*aperture;
            int level=!visible?1:distance<(w.Level==0?6.28f:5.48f)?0:1;
            if(w.Level==level)continue;
            w.Level=level;
            w.Mesh.Mesh=dealer.Shape(w.Type,trim,level);
            w.Brake.Mesh=dealer.Holding(w.Type,level);
        }
    }
    public float AirGap,Compression,Lift,Drop;
    public bool Owns(Node node)
    {
        foreach(var w in wheels)if(w.Mesh==node||w.Brake==node)return true;
        return false;
    }
    public void Tick(float distance,float steer,Dynamics drive,float bounce=0,int first=0)
    {
        var wreck=drive.Wreck is {Struck:true} broken?broken:null;
        int slot=first-1;
        var pose=root.GlobalTransform;
        var road=drive.SurfaceBelow;
        AirGap=Drop=Lift=Compression=0;
        foreach(var wheel in wheels){
            bool front=wheel.Type==Axle.Steering;
            var p=wheel.Position;
            int side=wheel.Side;
            float angle=front?steer/(1+steer*side*.24f):0;
            var tread=wreck?.Treads[++slot];
            if(tread!=null||bent)Shade(wheel,tread);
            if(tread!=null){
                if(tread.Lost&&wreck.Wheels[side<0?0:1] is {} loose){
                    wheel.Mesh.GlobalTransform=drive.Site*loose.Pose*new Transform3D(RY(side<0?PI:0),Vector3.Zero);
                    wheel.Mesh.SetInstanceShaderParameter(PatchName,new Vector4(0,1,0,2));
                    wheel.Brake.Transform=new(RY((side<0?PI:0)+tread.Toe)*RZ(.2f),p+tread.Shift-Y*.12f);
                    continue;
                }
                angle+=tread.Toe;p+=tread.Shift;
            }
            float shake=bounce*Sin(distance*.86f+p.Z*.87f+side*.4f);
            var ground=new Vector4(0,1,0,.51324f);
            var inner=ground;
            if(road!=null){
                float at=wheel.Type==Axle.Semi?drive.TrailS+drive.Bogie-p.Z:drive.S-p.Z;
                var origin=pose*V(p.X,0,p.Z);
                var contact=road.Patch(origin,pose.Basis.Y,at);
                // The carcass extends to 533 mm unloaded. On a plate the tyre
                // absorbs part of the movement before the arms lift the hub.
                var travel=ContactPatch.Deflect(contact,pose.Basis.Y,drive,wheel.Type,side,shake);
                var outside=pose.Basis*(RY(angle)*X*side);
                float rise=travel.Motion;
                if(wheel.Type==Axle.Power){
                    var mate=origin-outside*.337f;
                    var patch=road.Patch(mate,pose.Basis.Y,at);
                    rise=(rise+ContactPatch.Deflect(patch,pose.Basis.Y,drive,wheel.Type,side,shake).Motion)*.5f;
                    var twin=road.Foot(mate,pose.Basis.Y,outside,at,patch,rise,.128f);
                    inner=twin.Plane;
                    Compression=Max(Compression,.533f-twin.Travel.Loaded);
                    AirGap=Max(AirGap,twin.Travel.Air);
                }
                var foot=road.Foot(origin,pose.Basis.Y,outside,at,contact,rise,
                    wheel.Type==Axle.Semi?.151f:.128f);
                p.Y+=rise;
                ground=foot.Plane;
                Lift=Max(Lift,rise);Drop=Min(Drop,rise);
                Compression=Max(Compression,.533f-foot.Travel.Loaded);
                AirGap=Max(AirGap,foot.Travel.Air);
            }else p.Y+=shake;
            if(tread!=null){p.Y-=tread.Sink;ground.W-=tread.Sink;}
            wheel.Mesh.SetInstanceShaderParameter(PatchName,ground);
            if(wheel.Type==Axle.Power)wheel.Mesh.SetInstanceShaderParameter(TwinName,inner);
            var basis=RY((side<0?PI:0)+angle)*RZ(tread!=null?(side<0?-1:1)*side*tread.Lean:0);
            wheel.Mesh.Transform=new(basis*RX(-side*Wrap(distance/Radius,Tau)),p);
            wheel.Brake.Transform=new(side<0?basis*RX(-2*RunningGear.Bracket(wheel.Type)):basis,p);
        }
        bent=wreck!=null;
    }
}
