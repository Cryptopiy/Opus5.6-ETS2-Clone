using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static System.MathF;
using static Kammweg.M;
using RD=Godot.RenderingDevice;
using RS=Godot.RenderingServer;
namespace Kammweg;

/// <summary>Bends the vertices of the wreck in the video memory. The solver only hands over the
/// print of the concrete, a few thousand numbers per frame, and the vertices never travel through
/// the processor.</summary>
public sealed class Press
{
    /// <summary>One surface with its place in the vertex buffer.</summary>
    public sealed class Sheet
    {
        public ArrayMesh Mesh;public int Surface,Count;public Host Host;public Transform3D Back;
        /// <summary>Nearest and widest point on the whole vehicle, to leave out what cannot move.</summary>
        public float Near=99,Wide;
        public byte[] Rest;
        /// <summary>Has left its shape of the undamaged vehicle at least once.</summary>
        public bool Bent;
        internal Rid Store,Set;internal uint Normals,Step,More,MoreStep;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Job{public Vector4 A,B,C;public uint Count,Normals,Step,Host,More,MoreStep,Flags,Pad;}
    const int Head=48+16*5+6*48+16+32*Chunk.MostDents;
    readonly RD device;
    Rid code,kernel,state,net,loom,shuttle,points;
    byte[] pack;
    public bool Ready {get;private set;}
    public static byte[] Describe(Swatch s)
    {
        var data=new uint[10*s.Count];
        for(int i=0;i<s.Count;i++){
            int k=10*i;var r=s.Rest[i];var a=s.Anchor[i];
            data[k]=F(r.X);data[k+1]=F(r.Y);data[k+2]=F(r.Z);data[k+3]=Oct(s.N[i]);
            data[k+4]=F(a.X);data[k+5]=F(a.Y);data[k+6]=F(a.Z);
            uint flags=(uint)s.Hold[i];
            if(s.T.Length>0){
                if(s.T[4*i+3]>=0)flags|=4;
                data[k+9]=Math.Max(1,Oct(V(s.T[4*i],s.T[4*i+1],s.T[4*i+2])));
            }
            data[k+7]=flags;
            data[k+8]=s.Hold[i]==Grip.Strip?Oct(s.Axis[i]):F(s.Axis[i].X);
        }
        return MemoryMarshal.AsBytes(data.AsSpan()).ToArray();
        static uint F(float x)=>BitConverter.SingleToUInt32Bits(x);
    }
    static uint Oct(Vector3 n)
    {
        float l=Abs(n.X)+Abs(n.Y)+Abs(n.Z);
        if(l<1e-9f)return 0x80008000;
        float x=n.X/l,y=n.Y/l;
        if(n.Z<0){float a=(1-Abs(y))*(x>=0?1:-1),b=(1-Abs(x))*(y>=0?1:-1);x=a;y=b;}
        return (uint)Math.Clamp((x*.5f+.5f)*65535,0,65535)|(uint)Math.Clamp((y*.5f+.5f)*65535,0,65535)<<16;
    }
    public Press()
    {
        device=RS.GetRenderingDevice();
        if(device==null)return;
        using var text=new RDShaderSource{SourceCompute=Godot.FileAccess.GetFileAsString("res://Shaders/fold.kav")};
        using var bytes=device.ShaderCompileSpirVFromSource(text);
        if(!string.IsNullOrEmpty(bytes.CompileErrorCompute)){GD.PrintErr("Fold compute: ",bytes.CompileErrorCompute);return;}
        code=device.ShaderCreateFromSpirV(bytes,"Fold");
        if(!code.IsValid)return;
        kernel=device.ComputePipelineCreate(code);
        using var weave=new RDShaderSource{SourceCompute=Godot.FileAccess.GetFileAsString("res://Shaders/drape.kav")};
        using var more=device.ShaderCompileSpirVFromSource(weave);
        if(!string.IsNullOrEmpty(more.CompileErrorCompute)){GD.PrintErr("Drape compute: ",more.CompileErrorCompute);return;}
        loom=device.ShaderCreateFromSpirV(more,"Drape");
        if(!loom.IsValid)return;
        shuttle=device.ComputePipelineCreate(loom);
        var lattice=MemoryMarshal.AsBytes(Fold.Net.AsSpan()).ToArray();
        net=device.StorageBufferCreate((uint)lattice.Length,lattice);
        Ready=kernel.IsValid&&shuttle.IsValid;
    }
    /// <summary>Called once the mesh is in the video memory.</summary>
    public void Bind(Sheet s,Imprint[] sides)
    {
        if(!Ready||s.Set.IsValid)return;
        if(!state.IsValid){
            int n=Head;foreach(var d in sides)n+=4*d.Field.Length;
            pack=new byte[n];state=device.StorageBufferCreate((uint)n,pack);
        }
        var id=s.Mesh.GetRid();
        var format=(RS.ArrayFormat)(long)s.Mesh.SurfaceGetFormat(s.Surface);
        uint At(Mesh.ArrayType t)=>(uint)RS.MeshSurfaceGetFormatOffset(format,s.Count,(int)t)/4;
        s.Normals=At(Mesh.ArrayType.Normal);s.Step=(uint)RS.MeshSurfaceGetFormatNormalTangentStride(format,s.Count)/4;
        bool more=(format&RS.ArrayFormat.FormatCustom0)!=0;
        if(more){s.More=At(Mesh.ArrayType.Custom0);s.MoreStep=(uint)RS.MeshSurfaceGetFormatAttributeStride(format,s.Count)/4;}
        s.Store=device.StorageBufferCreate((uint)s.Rest.Length,s.Rest);s.Rest=null;
        var skin=RS.MeshSurfaceGetVertexBufferRdRid(id,s.Surface);
        var extra=more?RS.MeshSurfaceGetAttributeBufferRdRid(id,s.Surface):s.Store;
        if(!skin.IsValid||!extra.IsValid){GD.PrintErr("Fold: no vertex buffer ",s.Mesh.ResourceName);return;}
        s.Set=device.UniformSetCreate([Slot(0,skin),Slot(1,s.Store),Slot(2,state),Slot(3,net),Slot(4,extra)],code,0);
    }
    /// <summary>Share of a vertex in four points of a net, its place and normal in their frame.</summary>
    public static void Lace(Span<uint> to,int a,int b,int c,int d,float u,float v,float off,float along,float up,Vector3 normal,float rim=0)
    {
        to[6]=BitConverter.SingleToUInt32Bits(rim);
        to[0]=(uint)a|(uint)b<<16;to[1]=(uint)c|(uint)d<<16;
        to[2]=BitConverter.HalfToUInt16Bits((Half)u)|(uint)BitConverter.HalfToUInt16Bits((Half)v)<<16;
        to[3]=BitConverter.SingleToUInt32Bits(off);
        to[4]=BitConverter.HalfToUInt16Bits((Half)along)|(uint)BitConverter.HalfToUInt16Bits((Half)up)<<16;
        to[5]=Oct(normal);
    }
    /// <summary>A sheet which hangs on a net instead of the fold.</summary>
    public void Hang(Sheet s,int nodes)
    {
        if(!Ready||s.Set.IsValid)return;
        if(!points.IsValid)points=device.StorageBufferCreate((uint)(32*Net));
        if(nodes>Net){GD.PrintErr("Drape: too many points ",nodes);return;}
        var format=(RS.ArrayFormat)(long)s.Mesh.SurfaceGetFormat(s.Surface);
        s.Normals=(uint)RS.MeshSurfaceGetFormatOffset(format,s.Count,(int)Mesh.ArrayType.Normal)/4;
        s.Step=(uint)RS.MeshSurfaceGetFormatNormalTangentStride(format,s.Count)/4;
        s.Store=device.StorageBufferCreate((uint)s.Rest.Length,s.Rest);s.Rest=null;
        var skin=RS.MeshSurfaceGetVertexBufferRdRid(s.Mesh.GetRid(),s.Surface);
        if(!skin.IsValid){GD.PrintErr("Drape: no vertex buffer ",s.Mesh.ResourceName);return;}
        bool more=(format&RS.ArrayFormat.FormatCustom0)!=0;
        if(more){s.More=(uint)RS.MeshSurfaceGetFormatOffset(format,s.Count,(int)Mesh.ArrayType.Custom0)/4;s.MoreStep=(uint)RS.MeshSurfaceGetFormatAttributeStride(format,s.Count)/4;}
        var extra=more?RS.MeshSurfaceGetAttributeBufferRdRid(s.Mesh.GetRid(),s.Surface):s.Store;
        s.Set=device.UniformSetCreate([Slot(0,skin),Slot(1,s.Store),Slot(2,points),Slot(3,extra)],loom,0);
    }
    const int Net=8192;
    readonly byte[] small=new byte[32];
    /// <summary>Places and normals of the points by turns, four numbers each.</summary>
    public void Drape(List<Sheet> sheets,ReadOnlySpan<Vector4> nodes)
    {
        if(!Ready||sheets.Count==0||!points.IsValid||nodes.Length==0)return;
        device.BufferUpdate(points,0,(uint)(16*nodes.Length),MemoryMarshal.AsBytes(nodes));
        long list=device.ComputeListBegin();
        device.ComputeListBindComputePipeline(list,shuttle);
        foreach(var s in sheets){
            if(!s.Set.IsValid)continue;
            var job=MemoryMarshal.Cast<byte,uint>(small.AsSpan());job[0]=(uint)s.Count;job[1]=s.Normals;job[2]=s.Step;job[3]=s.More;job[4]=s.MoreStep;
            device.ComputeListBindUniformSet(list,s.Set,0);
            device.ComputeListSetPushConstant(list,small,32);
            device.ComputeListDispatch(list,(uint)(s.Count+63)/64,1,1);
        }
        device.ComputeListEnd();
    }
    static RDUniform Slot(int binding,Rid buffer)
    {
        var u=new RDUniform{Binding=binding,UniformType=RD.UniformType.StorageBuffer};u.AddId(buffer);return u;
    }
    void Write(Shape shape)
    {
        var f=MemoryMarshal.Cast<byte,float>(pack.AsSpan());int k=0;
        void Four(float a,float b,float c,float d,Span<float> f){f[k]=a;f[k+1]=b;f[k+2]=c;f[k+3]=d;k+=4;}
        var w=shape.Wreck;var l=shape.Lean;var o=shape.Hinge-l*shape.Hinge+shape.Shift;
        Four(l.X.X,l.Y.X,l.Z.X,o.X,f);Four(l.X.Y,l.Y.Y,l.Z.Y,o.Y,f);Four(l.X.Z,l.Y.Z,l.Z.Z,o.Z,f);
        Four(shape.Seat.X,shape.Seat.Y,shape.Seat.Z,-shape.Truck.Base,f);
        Four(shape.SeatNow.X,shape.SeatNow.Y,shape.SeatNow.Z,shape.Shift.Z,f);
        Four(shape.Rear[0],shape.Rear[1],w.Bulge[0],w.Bulge[1],f);
        Four(w.Body.Depth,w.Body.Roof,0,0,f);Four(w.Box.Depth,w.Box.Roof,0,0,f);
        var sides=Sides(w);int at=0;var i=MemoryMarshal.Cast<byte,int>(pack.AsSpan());
        foreach(var s in sides){
            Four(s.U0,s.H0,1/s.Du,1/s.Dh,f);Four(s.Nu,s.Nh,s.Datum,s.Most,f);i[k]=at;k+=4;at+=s.Field.Length;
        }
        var hull=shape.Hull;
        Four(hull.Rack,hull.Plate?-1:hull.Foot,hull.Roof,hull.Count,f);
        for(int d=0;d<Chunk.MostDents;d++){
            var q=hull.Dents[d];Four(q.At.X,q.At.Y,q.At.Z,q.Depth,f);Four(q.In.X,q.In.Y,q.In.Z,Max(.1f,q.Wide),f);
        }
        foreach(var s in sides){s.Field.CopyTo(f[k..]);k+=s.Field.Length;}
    }
    public static Imprint[] Sides(Wreck w)=>[w.Body.Face,w.Body.Left,w.Body.Right,w.Box.Face,w.Box.Left,w.Box.Right];
    readonly byte[] push=new byte[Marshal.SizeOf<Job>()];
    /// <summary>Bends the given surfaces to the present shape.</summary>
    public void Run(List<Sheet> sheets,Shape shape)
    {
        if(!Ready||sheets.Count==0||!state.IsValid)return;
        Write(shape);
        device.BufferUpdate(state,0,(uint)pack.Length,pack);
        long list=device.ComputeListBegin();
        device.ComputeListBindComputePipeline(list,kernel);
        foreach(var s in sheets){
            if(!s.Set.IsValid)continue;
            s.Bent=true;var b=s.Back.Basis;var o=s.Back.Origin;
            var job=new Job{A=new(b.X.X,b.Y.X,b.Z.X,o.X),B=new(b.X.Y,b.Y.Y,b.Z.Y,o.Y),C=new(b.X.Z,b.Y.Z,b.Z.Z,o.Z),
                Count=(uint)s.Count,Normals=s.Normals,Step=s.Step,Host=(uint)s.Host,More=s.More,MoreStep=s.MoreStep};
            MemoryMarshal.Write(push,job);
            device.ComputeListBindUniformSet(list,s.Set,0);
            device.ComputeListSetPushConstant(list,push,(uint)push.Length);
            device.ComputeListDispatch(list,(uint)(s.Count+63)/64,1,1);
        }
        device.ComputeListEnd();
    }
    public void Release(Sheet s)
    {
        // The set goes away together with the vertex buffer of its mesh.
        if(s.Set.IsValid&&device.UniformSetIsValid(s.Set))device.FreeRid(s.Set);
        if(s.Store.IsValid)device.FreeRid(s.Store);
        s.Set=s.Store=default;
    }
    public void Close()
    {
        foreach(var id in new[]{kernel,code,state,net,shuttle,loom,points})if(id.IsValid)device.FreeRid(id);
        kernel=code=state=net=shuttle=loom=points=default;Ready=false;
    }
}
