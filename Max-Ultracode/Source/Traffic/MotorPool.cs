using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;
public readonly record struct Parked(Vehicle Kind,int Seed,Transform3D Pose,uint Paint=0);
public sealed class MotorPool
{
    readonly Dictionary<(Vehicle,int),Task<ArrayMesh>> meshes=new();
    readonly Materials mats;
    public Materials Library=>mats;
    static readonly StringName ColourName="liver",MotionName="motion",SeatName="springs",DentName="dent",BlowName="blow";
    public MotorPool(Materials library)
    {
        mats=library;
        ShaderMaterial m=mats.Custom("motor","fleet");
        m.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        m.SetShaderParameter("sidewall",mats.Tex("sidewall.png"));
        m.SetShaderParameter("prowl",mats.Tex("prowl.png"));
        m.SetShaderParameter("patrons",mats.Tex("folk_faces_a.png"));
        m.SetShaderParameter("ink",mats.Tex("fleet.png"));
        m.SetShaderParameter("freight",mats.Tex("carrier.png"));
        m.SetShaderParameter("bloom_steel",mats.Tex("corten.png"));
        m.SetShaderParameter("spray",mats.Tex("slush.png"));
        m.SetShaderParameter("dirt",mats.Tex("runmark.png"));
        var pane=mats.Custom("panes","fleetpane");
        pane.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        pane.SetShaderParameter("film",mats.Tex("beading.png"));
        mats.Custom("fleetAO","undercar");
        // Every body in its three levels is built beside the rest of the loading.
        for(int i=0;i<3;i++)foreach(var type in Enum.GetValues<Vehicle>()){
            var kind=type;int lod=i;
            meshes[(kind,lod)]=Task.Run(()=>{
                Model data=new MotorWorks(kind,lod).Form();
                if(lod==0)Transfer.Traffic(data,kind);
                return data.Bake(mats,$"{kind}_{lod}");
            });
        }
    }
    // Keep mesh arrays in the render server. The actors supply only transforms and colours.
    public ArrayMesh Get(Vehicle kind,int lod)=>meshes[(kind,lod)].GetAwaiter().GetResult();
    public void Prepare(){foreach(var body in meshes.Values)body.Wait();}
    public static void Bump(MeshInstance3D obj,in Bruise b)
    {
        obj.SetInstanceShaderParameter(DentName,b.Dent);obj.SetInstanceShaderParameter(BlowName,b.Blow);
    }
    public static void Seat(MeshInstance3D obj,Vector4 lift)
        =>obj.SetInstanceShaderParameter(SeatName,lift);
    public static void Motion(MeshInstance3D obj,float angle,float brake,float signal,float beams)
        =>obj.SetInstanceShaderParameter(MotionName,new Vector4(angle,brake,signal,beams));
    public static void Paint(MeshInstance3D obj,Vehicle kind,int seed,uint color=0)
    {
        var c=C(color==0?Fleet.Colour(kind,seed):color);
        int plate=kind==Vehicle.Police?14+(seed&1):System.Math.Abs(seed%14);
        obj.SetInstanceShaderParameter(ColourName,new Vector4(c.R,c.G,c.B,plate));
    }
    public MeshInstance3D Show(Node3D root,Parked item,int lod=1)
    {
        var obj=new MeshInstance3D{Name=item.Kind.ToString(),Mesh=Get(item.Kind,lod),Layers=64,VisibilityRangeEnd=lod==0?700:580,Transform=item.Pose};
        root.AddChild(obj);
        Paint(obj,item.Kind,item.Seed,item.Paint);
        if(Fleet.Long(item.Kind))Show(root,new(Fleet.Rear(item.Kind),item.Seed,item.Pose,item.Paint),lod);
        return obj;
    }
}
