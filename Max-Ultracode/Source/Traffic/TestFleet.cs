using Godot;
using System;
using static Kammweg.M;
namespace Kammweg;

public partial class Main
{
    Node3D show;
    void CarStudy()
    {
        if(show!=null)show.QueueFree();
        show=new(){Name="VehicleStudy"};
        AddChild(show);
        var q=road.Sample(station);
        var words=options.Arg("fleet").Split(',');
        var kind=Enum.Parse<Vehicle>(words[step%words.Length],true);
        var lod=(int)ViewArg("lod");
        var type=Fleet.Size(kind);
        uint[] paints=[0x434a54,0xe6e5df,0x334946,0x572a33,0xeaebe5,0x2d537a,0x5c6e4d,0x983436,0xb7bdc1,0x92999e,0x631c2a,0xddd4c6,0x314368,0xf2eee6,0xe9e9e9];
        Transform3D tx=q.T(q.Lane,-.015f);
        uint paint=options.Has("fleetcolor")?(uint)ViewArg("fleetcolor"):paints[(int)kind];
        int seed=(int)ViewArg("fleetseed",step);
        var seen=scenery.Barn.Show(show,new(kind,seed,tx,paint),lod);
        int faces=0;
        int sub=0;
        foreach(MeshInstance3D mesh in show.GetChildren()){
            for(int j=0;j<mesh.Mesh.GetSurfaceCount();j++)faces+=((ArrayMesh)mesh.Mesh).SurfaceGetArrayIndexLen(j)/3;
            if(lod==0)MotorPool.Seat(mesh,road.Seat(tx,station,
                sub++==0?kind:Fleet.Rear(kind)));
            MotorPool.Motion(mesh,ViewArg("spin"),ViewArg("brake"),ViewArg("turn"),ViewArg("beam",air.AutoLights?1:0));
            // Marks of a collision: blow=side 1..4, batter=force.
            if(ViewArg("blow")>0){
                var mark=Flow.Sample(kind,seed+3,(int)ViewArg("blow"),ViewArg("batter",9));
                MotorPool.Bump(mesh,Fleet.Long(kind)&&(mark.Face==1)==(sub==1)?default:mark);
            }
        }
        GD.Print($"Test fleet {kind} level {lod}, {faces} faces");
        if(options.Has("unitview")){
            lens.Near=.07f;
            lens.Position=tx*V(ViewArg("x"),ViewArg("h"),ViewArg("z"));
            lens.LookAt(tx*V(ViewArg("aimx"),ViewArg("aimy"),ViewArg("aimz")),tx.Basis.Y);
            lens.Fov=ViewArg("fov",40);return;
        }

        Vector3 center=V(0,type.Height*.461f,(type.Front+Fleet.Tail(kind))*.5f);
        float angle=ViewArg("az",-36)*Deg;
        float range=ViewArg("range",type.Length*1.357f);
        if(Fleet.Long(kind))range=ViewArg("range",20.561f);
        lens.Position=tx*(center+RY(angle)*V(0,ViewArg("height",type.Height*.4f),-range));
        lens.LookAt(tx*center,Y);lens.Fov=ViewArg("fov",27);
    }
}

// One controlled vehicle for relative visibility and mirror checks in development.
public sealed partial class Flow
{
    /// <summary>One road user at a chosen distance ahead, or beside the cab in the next lane.</summary>
    internal void GapStudy(float s,Vehicle kind,float gap,float velocity,float? beside=null)
    {
        float metres=gap<0?gap-13.1f+Fleet.Size(kind).Front:gap+5.0f+Fleet.Tail(kind);
        if(beside!=null)metres=beside.Value;
        int lane=beside!=null?1:0;
        float at=Route.Mod(s+metres);
        Away.RemoveAll(u=>u.Lane<=lane&&MathF.Abs(Route.Diff(u.S,at))<55);
        Add(Away,at,metres,1,lane);
        var car=Away[^1];
        var size=Fleet.Size(kind);
        car.Kind=kind;
        car.Front=-size.Front;car.Tail=Fleet.Tail(kind);car.Width=size.Width;car.Size=size;
        car.Velocity=velocity;car.Hold=30;car.Drift=0;
    }
}
