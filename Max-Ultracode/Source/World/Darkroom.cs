using Godot;
using System;
using System.Collections.Generic;
using static Kammweg.M;
using RD=Godot.RenderingDevice;
using RS=Godot.RenderingServer;
using Env=Godot.Environment;
namespace Kammweg;

/// <summary>Large maps of things that stand still, taken anew every few hundred metres. A viewport
/// keeps half a dozen pictures of its own size, 240 MB for a map of 2560 pixels, although the ground
/// reads one number per texel. Here one small viewport takes the map in four parts on four frames, and
/// only that number is kept. The old map stays in use until the new one is complete.</summary>
public sealed class Darkroom
{
    const int Cut=2;
    public sealed class Plate
    {
        internal readonly Rid[] Images=new Rid[2];
        internal readonly Texture2Drd[] Sheets=[new(),new()];
        internal readonly bool Deep;
        internal int Size,Front;
        internal bool Used;
        /// <param name="deep">15 bits of distance packed by solar.gdshader, otherwise plain light.</param>
        public Plate(bool deep){Deep=deep;}
    }
    readonly record struct Order(Plate Plate,int Size,uint Mask,Env Room,Basis Axis,Vector3 Eye,float Span,float Near,float Far,Action<Texture2D> Ready);
    readonly SubViewport view;
    readonly Camera3D lens;
    readonly List<Order> orders=[];
    readonly RD device;
    readonly Rid[] code=new Rid[2],kernel=new Rid[2];
    readonly Rid sampler;
    readonly bool able;
    Order now;
    int part=-1,drawn;
    bool closed,urgent;
    public Darkroom(Node3D owner)
    {
        view=new SubViewport{Name="Darkroom",Size=new(256,256),OwnWorld3D=false,PositionalShadowAtlasSize=0,
            RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled,UseHdr2D=true};
        owner.AddChild(view);
        lens=new Camera3D{Name="PlateCamera",CullMask=0};
        view.AddChild(lens);lens.MakeCurrent();
        device=RS.GetRenderingDevice();
        if(device==null)return;
        string source=Godot.FileAccess.GetFileAsString("res://Shaders/plate.kav");
        for(int i=0;i<2;i++){
            using var text=new RDShaderSource{SourceCompute=i==0?source:source.Replace("#version 450","#version 450\n#define DEEP")};
            using var bytes=device.ShaderCompileSpirVFromSource(text);
            if(!string.IsNullOrEmpty(bytes.CompileErrorCompute)){GD.PrintErr("Plate: ",bytes.CompileErrorCompute);return;}
            code[i]=device.ShaderCreateFromSpirV(bytes,"Plate"+i);
            kernel[i]=device.ComputePipelineCreate(code[i]);
        }
        using var nearest=new RDSamplerState{MinFilter=RD.SamplerFilter.Nearest,MagFilter=RD.SamplerFilter.Nearest};
        sampler=device.SamplerCreate(nearest);
        able=true;
    }
    /// <summary>Side of a map for a level of quality. All maps share it, so the viewport keeps its size.</summary>
    public static int Size(int quality)=>quality switch{0=>768,1=>1536,2=>2560,_=>3584};
    public void Take(Plate plate,int quality,uint mask,Env room,Basis axis,Vector3 eye,float span,float near,float far,Action<Texture2D> ready)
    {
        if(!able)return;
        orders.RemoveAll(x=>x.Plate==plate);
        orders.Add(new(plate,Size(quality),mask,room,axis,eye,span,near,far,ready));
    }
    public void Tick()
    {
        if(!able||closed)return;
        if(part>=0){
            // The part is only there once the renderer has drawn a frame. A minimised window draws none.
            if(Engine.GetFramesDrawn()<=drawn)return;
            // The frames of the sea and of the tank have enough to do.
            if(!urgent&&!Rota.Turn(4,2))return;
            Develop();
            if(++part==Cut*Cut){
                now.Plate.Front^=1;now.Plate.Used=true;part=-1;
                now.Ready(now.Plate.Sheets[now.Plate.Front]);
            }
        }
        if(part<0){
            if(orders.Count==0)return;
            now=orders[0];orders.RemoveAt(0);part=0;
            urgent=!now.Plate.Used;
            Prepare(now.Plate,now.Size);
            int side=now.Size/Cut;
            if(view.Size.X!=side)view.Size=new(side,side);
            lens.CullMask=now.Mask;lens.Environment=now.Room;
            lens.SetOrthogonal(now.Span/Cut,now.Near,now.Far);
        }
        int i=part%Cut,j=part/Cut;
        float tile=now.Span/Cut;
        lens.GlobalTransform=new(now.Axis,now.Eye+now.Axis*V((i+.5f)*tile-now.Span*.5f,now.Span*.5f-(j+.5f)*tile,0));
        view.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
        drawn=Engine.GetFramesDrawn();
    }
    void Prepare(Plate plate,int size)
    {
        if(plate.Size==size)return;
        using var format=new RDTextureFormat{Width=(uint)size,Height=(uint)size,
            Format=plate.Deep?RD.DataFormat.R16Unorm:RD.DataFormat.R16Sfloat,
            UsageBits=RD.TextureUsageBits.SamplingBit|RD.TextureUsageBits.StorageBit|RD.TextureUsageBits.CanCopyToBit};
        using var plain=new RDTextureView();
        for(int k=0;k<2;k++){
            var old=plate.Images[k];
            plate.Images[k]=device.TextureCreate(format,plain);
            device.TextureClear(plate.Images[k],Colors.Black,0,1,0,1);
            plate.Sheets[k].TextureRdRid=plate.Images[k];
            if(old.IsValid)device.FreeRid(old);
        }
        plate.Size=size;
    }
    void Develop()
    {
        var picture=RS.TextureGetRdTexture(RS.ViewportGetTexture(view.GetViewportRid()));
        if(!picture.IsValid)return;
        int kind=now.Plate.Deep?1:0,side=now.Size/Cut;
        using var from=new RDUniform{Binding=0,UniformType=RD.UniformType.SamplerWithTexture};
        from.AddId(sampler);from.AddId(picture);
        using var to=new RDUniform{Binding=1,UniformType=RD.UniformType.Image};
        to.AddId(now.Plate.Images[now.Plate.Front^1]);
        var set=UniformSetCacheRD.GetCache(code[kind],0,[from,to]);
        Span<int> place=[part%Cut*side,part/Cut*side,side,0];
        var list=device.ComputeListBegin();
        device.ComputeListBindComputePipeline(list,kernel[kind]);
        device.ComputeListBindUniformSet(list,set,0);
        device.ComputeListSetPushConstant(list,System.Runtime.InteropServices.MemoryMarshal.AsBytes(place),16);
        uint groups=(uint)((side+7)/8);
        device.ComputeListDispatch(list,groups,groups,1);
        device.ComputeListEnd();
    }
    internal byte[] Read(Plate plate)=>device.TextureGetData(plate.Images[plate.Front],0);
    public void Close(params Plate[] plates)
    {
        if(device==null||closed)return;
        closed=true;orders.Clear();part=-1;
        foreach(var p in plates)for(int k=0;k<2;k++){
            p.Sheets[k].TextureRdRid=default;
            if(p.Images[k].IsValid)device.FreeRid(p.Images[k]);
            p.Images[k]=default;
        }
        for(int i=0;i<2;i++){if(kernel[i].IsValid)device.FreeRid(kernel[i]);if(code[i].IsValid)device.FreeRid(code[i]);}
        if(sampler.IsValid)device.FreeRid(sampler);
    }
}
