using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
using static Kammweg.Palette;

namespace Kammweg;

/// <summary>Reusable physical prototypes. Each sector submits a packed matrix and colour array
/// in a single native call per prototype, shared by forward, shadow and mirror passes.</summary>
public sealed class Instances
{
    readonly Dictionary<string,Entry> shapes=[];
    readonly Materials mats;
    public Instances(Materials source){mats=source;}
    /// <summary>A mesh that a worker may still be pressing. The first reader waits for it.</summary>
    public sealed class Form
    {
        readonly Mesh mesh;readonly Task<Mesh> work;
        public Form(Mesh ready){mesh=ready;}
        public Form(Task<Mesh> later){work=later;}
        public Mesh Mesh=>mesh??work.GetAwaiter().GetResult();
    }
    public readonly record struct Entry(Form Shape,float Range,float Start,Shadow Shadow,uint Mask,float Padding,Form Shade=null){public Mesh Geometry=>Shape.Mesh;}
    /// <summary>The model belongs to the workshop from here on and must not change any more.</summary>
    public void Add(string id,Model model,float limit=0,float start=0,Shadow shadow=Shadow.On,uint layer=1,float extra=0)
    {
        int size=model.Weight;
        shapes[id]=new(new(Task.Run(()=>{
            Mesh mesh=model.Bake(mats,id);
            if(model.Weight!=size)GD.PushError("Prototype ",id," was changed after it had been registered");
            return mesh;
        })),limit,start,shadow,layer,extra,shadow==Shadow.On&&model.Parts.Count>2?new(Task.Run(()=>(Mesh)model.Silhouette(mats,id,.018f,true))):null);
    }
    public void Add(string id,Mesh geometry,float limit=0,float start=0,Shadow shadow=Shadow.On,uint layer=1,float extra=0)
        =>shapes[id]=new(new Form(geometry),limit,start,shadow,layer,extra);
    public Entry this[string key]=>shapes[key];
    public void Put(Node3D node,Scatter placement,Proximity filter=null,int block=-1)
    {
        foreach(var id in placement.Groups.Keys)Place(node,placement,id,filter,block);
    }
    /// <summary>One batch. The buffer may have been filled by Press on a worker before.</summary>
    public void Place(Node3D node,Scatter placement,string id,Proximity filter,int block)
    {
        var proto=shapes[id];
        if(!placement.Packed.ContainsKey(id)&&!placement.Pressed.ContainsKey(id)&&placement.Groups[id].Count==0
            ||filter!=null&&filter.Include(block,id,placement))return;
        var multi=placement.Pressed.TryGetValue(id,out var ready)?ready:Fill(proto.Geometry,placement.Groups[id]);
        MultiMesh dark=null;
        if(proto.Shade?.Mesh is {} shade&&!placement.Shades.TryGetValue(id,out dark))dark=Fill(shade,placement.Groups[id]);
        node.AddChild(new MultiMeshInstance3D{Name=id,Multimesh=multi,CastShadow=dark!=null?Shadow.Off:proto.Shadow,
            VisibilityRangeEnd=proto.Range,VisibilityRangeBegin=proto.Start,Layers=proto.Mask,ExtraCullMargin=proto.Padding});
        multi.Dispose();
        if(dark==null)return;
        node.AddChild(new MultiMeshInstance3D{Name=Dark+id,Multimesh=dark,CastShadow=Shadow.ShadowsOnly,
            VisibilityRangeEnd=proto.Range,VisibilityRangeBegin=proto.Start,Layers=proto.Mask,ExtraCullMargin=proto.Padding});
        dark.Dispose();
    }
    public const string Dark="Dark_";
    static MultiMesh Fill(Mesh shape,Strip<float> rows)
    {
        var multi=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,
            Mesh=shape,InstanceCount=rows.Count/16};
        RenderingServer.MultimeshSetBuffer(multi.GetRid(),CollectionsMarshal.AsSpan(rows));
        return multi;
    }
    /// <summary>Worker half of Put.</summary>
    public void Press(Scatter placement,Proximity filter)
    {
        foreach(var (id,group) in placement.Groups)
            if(group.Count>0&&filter.Draws(id)){
                var proto=shapes[id];
                placement.Pressed[id]=Fill(proto.Geometry,group);
                if(proto.Shade?.Mesh is {} shade)placement.Shades[id]=Fill(shade,group);
            }
    }
}

public sealed class Scatter
{
    public readonly Dictionary<string,Strip<float>> Groups=[];
    internal readonly Dictionary<string,object> Packed=[];
    internal readonly Dictionary<string,MultiMesh> Pressed=[],Shades=[];
    public void Place(string key,Vector3 position,Basis frame=default,uint color=White)
    {
        if(frame==default)frame=Basis.Identity;
        Place(key,new Transform3D(frame,position),C(color));
    }
    public void Place(string key,in Transform3D tx,Color tint)
    {
        if(!Groups.TryGetValue(key,out var data))Groups[key]=data=[];
        var b=tx.Basis;var p=tx.Origin;
        data.AddRange([b.X.X,b.Y.X,b.Z.X,p.X,b.X.Y,b.Y.Y,b.Z.Y,p.Y,b.X.Z,b.Y.Z,b.Z.Z,p.Z,tint.R,tint.G,tint.B,tint.A]);
    }
}
