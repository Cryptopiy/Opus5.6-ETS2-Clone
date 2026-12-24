using Godot;
using System;
using System.Runtime.InteropServices;
using RD=Godot.RenderingDevice;
using RS=Godot.RenderingServer;
using Pass=Godot.CompositorEffect.EffectCallbackTypeEnum;
namespace Kammweg;

/// <summary>Motion blur of a real camera. The exposure is a time, 1/110 s by default, so the
/// streaks have the same length at 60 and at 144 frames per second and disappear on a pause.</summary>
public sealed partial class Shutter:CompositorEffect
{
    static readonly StringName Context="kammweg",Film="exposed";
    readonly object gate=new();
    string source;
    RD device;
    Rid code,kernel,point,linear;
    volatile bool built;
    bool released;
    float frames,show;
    bool known;
    Vector3 lastEye,lastX,lastY,lastZ;
    public static float Seconds=1/110f;
    public Shutter()
    {
        EffectCallbackType=Pass.PostTransparent;
        AccessResolvedColor=true;AccessResolvedDepth=true;NeedsMotionVectors=true;
        source=Godot.FileAccess.GetFileAsString("res://Shaders/shutter.kav");
        RS.CallOnRenderThread(Callable.From(Setup));
    }
    public void Open(float delta,float amount,bool diagram=false)
    {
        lock(gate){frames=delta<=0?0:amount*Math.Min(1.6f,Seconds/Math.Max(.0035f,delta));show=diagram?1:0;}
    }
    void Setup()
    {
        if(released||string.IsNullOrEmpty(source))return;
        device=RS.GetRenderingDevice();
        using var text=new RDShaderSource{SourceCompute=source};
        using var bytes=device.ShaderCompileSpirVFromSource(text);
        if(!string.IsNullOrEmpty(bytes.CompileErrorCompute)){GD.PrintErr("Shutter compute: ",bytes.CompileErrorCompute);return;}
        code=device.ShaderCreateFromSpirV(bytes,"Shutter");
        if(!code.IsValid)return;
        kernel=device.ComputePipelineCreate(code);
        using var a=new RDSamplerState{MinFilter=RD.SamplerFilter.Nearest,MagFilter=RD.SamplerFilter.Nearest};
        point=device.SamplerCreate(a);
        using var b=new RDSamplerState{MinFilter=RD.SamplerFilter.Linear,MagFilter=RD.SamplerFilter.Linear};
        linear=device.SamplerCreate(b);
        built=kernel.IsValid&&point.IsValid&&linear.IsValid;
    }
    public void Retire()
    {
        built=false;
        RS.CallOnRenderThread(Callable.From(Discard));
    }
    void Discard()
    {
        if(released)return;
        released=true;
        foreach(var id in new[]{kernel,code,point,linear})if(id.IsValid)device.FreeRid(id);
    }
    static RDUniform Bind(int slot,Rid image,Rid sampler=default)
    {
        var u=new RDUniform{Binding=slot,UniformType=sampler.IsValid?RD.UniformType.SamplerWithTexture:RD.UniformType.Image};
        if(sampler.IsValid)u.AddId(sampler);
        u.AddId(image);
        return u;
    }
    public override void _RenderCallback(int type,RenderData data)
    {
        if(!built||released||type!=(int)Pass.PostTransparent)return;
        float exposure,mode;
        lock(gate){exposure=frames;mode=show;}
        if(data.GetRenderSceneBuffers() is not RenderSceneBuffersRD target)return;
        var scene=data.GetRenderSceneData();
        var pose=scene.GetCamTransform();var proj=scene.GetCamProjection();
        var axes=pose.Basis;
        float fx=Math.Abs(proj.X.X),fy=Math.Abs(proj.Y.Y);
        var eye0=lastEye;var x0=lastX;var y0=lastY;var z0=lastZ;
        bool jump=!known||eye0.DistanceSquaredTo(pose.Origin)>36||z0.Dot(-axes.Z)<.9f;
        known=true;lastEye=pose.Origin;lastX=axes.X*fx;lastY=axes.Y*fy;lastZ=-axes.Z;
        if(exposure<.01f||jump)return;
        Vector2I size=target.GetInternalSize();
        if(size.X==0||size.Y==0||!target.HasTexture("render_buffers","velocity"))return;
        if(!target.HasTexture(Context,Film))
            target.CreateTexture(Context,Film,RD.DataFormat.R16G16B16A16Sfloat,
                (uint)(RD.TextureUsageBits.StorageBit|RD.TextureUsageBits.SamplingBit),RD.TextureSamples.Samples1,size,1,1,true,false);
        var film=target.GetTexture(Context,Film);
        var color=target.GetColorLayer(0);var depth=target.GetDepthLayer(0);var velocity=target.GetVelocityLayer(0);
        if(!film.IsValid||!color.IsValid||!depth.IsValid||!velocity.IsValid)return;
        var right=axes.X/fx;var up=axes.Y/fy;
        Span<Vector4> p=stackalloc Vector4[8];
        p[0]=new(pose.Origin.X,pose.Origin.Y,pose.Origin.Z,.045f);
        p[1]=new(right.X,right.Y,right.Z,13400);
        p[2]=new(up.X,up.Y,up.Z,exposure);
        p[3]=new(-axes.Z.X,-axes.Z.Y,-axes.Z.Z,mode>.5f?2:0);
        p[4]=new(eye0.X,eye0.Y,eye0.Z,.041f);
        p[5]=new(x0.X,x0.Y,x0.Z,0);p[6]=new(y0.X,y0.Y,y0.Z,0);p[7]=new(z0.X,z0.Y,z0.Z,0);
        uint gx=(uint)((size.X+7)/8),gy=(uint)((size.Y+7)/8);
        for(int k=0;k<2;k++){
            if(k==1)p[3].W=1;
            var set=UniformSetCacheRD.GetCache(code,0,[Bind(0,k==0?color:film,linear),Bind(1,depth,point),Bind(2,velocity,point),Bind(3,k==0?film:color)]);
            var constants=MemoryMarshal.AsBytes(p).ToArray();
            long list=device.ComputeListBegin();
            device.ComputeListBindComputePipeline(list,kernel);
            device.ComputeListBindUniformSet(list,set,0);
            device.ComputeListSetPushConstant(list,constants,(uint)constants.Length);
            device.ComputeListDispatch(list,gx,gy,1);
            device.ComputeListEnd();
        }
    }
}
