using Godot;
using System;
using System.Runtime.InteropServices;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using RD=Godot.RenderingDevice;
using RS=Godot.RenderingServer;
using Pass=Godot.CompositorEffect.EffectCallbackTypeEnum;
namespace Kammweg;

/// <summary>Height-integrated air and water vapour. Run after the sky but before the
/// back buffer for glass, wet surfaces and refraction is copied. The other cameras
/// have an inexpensive exponential approximation in the same colour space.</summary>
public sealed partial class Aerial:CompositorEffect
{
    readonly object gate=new();
    string source;
    RD device;
    Rid code,kernel,low,lowKernel,depthSampler,mistSampler,field,cells;
    static readonly StringName Context="kammweg",Billows="billows",Shreds="shreds";
    volatile bool built;
    bool released;
    readonly record struct AirMass(Vector4 Eye,Vector4 Sun,Vector4 Scattering,Vector4 Supply,
        Vector4 Extent,Vector4 Noise);
    AirMass current;
    Shutter film;
    // Shutter strength: 0 off, 1 the exposure of a film camera. The second value draws the vectors.
    public static float Blur=1;
    public static bool Diagram;
    public void Start(Camera3D camera,Rid vapour,Rid cumulus)
    {
        field=vapour;cells=cumulus;
        EffectCallbackType=Pass.PostSky;
        AccessResolvedColor=true;
        AccessResolvedDepth=true;
        source=Godot.FileAccess.GetFileAsString("res://Shaders/aerial.kav");
        if(string.IsNullOrEmpty(source))throw new Exception("No optical integration kernel");
        RS.CallOnRenderThread(Callable.From(Setup));
        film=new Shutter();
        camera.Compositor=new Compositor{CompositorEffects=[this,film]};
    }
    void Setup()
    {
        if(released)return;
        device=RS.GetRenderingDevice();
        bool Compile(string text,string name,out Rid shader,out Rid pipeline)
        {
            shader=pipeline=default;
            using var buffer=new RDShaderSource{SourceCompute=text};
            using var bytes=device.ShaderCompileSpirVFromSource(buffer);
            if(!string.IsNullOrEmpty(bytes.CompileErrorCompute)){GD.PrintErr("Aerial compute: ",bytes.CompileErrorCompute);return false;}
            shader=device.ShaderCreateFromSpirV(bytes,name);
            if(shader.IsValid)pipeline=device.ComputePipelineCreate(shader);
            return pipeline.IsValid;
        }
        if(!Compile(source,"LayeredAtmosphere",out code,out kernel))return;
        if(!Compile(source.Replace("#version 450","#version 450\n#define LOW"),"CloudLayers",out low,out lowKernel))return;
        using var nearest=new RDSamplerState{MinFilter=RD.SamplerFilter.Nearest,MagFilter=RD.SamplerFilter.Nearest};
        depthSampler=device.SamplerCreate(nearest);
        using var trilinear=new RDSamplerState{
            MinFilter=RD.SamplerFilter.Linear,MagFilter=RD.SamplerFilter.Linear,
            RepeatU=RD.SamplerRepeatMode.Repeat,RepeatV=RD.SamplerRepeatMode.Repeat,RepeatW=RD.SamplerRepeatMode.Repeat
        };
        mistSampler=device.SamplerCreate(trilinear);
        built=kernel.IsValid&&lowKernel.IsValid&&depthSampler.IsValid&&mistSampler.IsValid;
        GD.Print("Atmospheric volume ",built?"ready":"fallback");
    }
    public void Retire(Camera3D lens)
    {
        if(lens!=null)lens.Compositor=null;
        film?.Retire();film=null;
        built=false;
        RS.CallOnRenderThread(Callable.From(FreeResources));
    }
    void FreeResources()
    {
        if(released)return;
        released=true;
        if(kernel.IsValid)device.FreeRid(kernel);
        if(code.IsValid)device.FreeRid(code);
        if(lowKernel.IsValid)device.FreeRid(lowKernel);
        if(low.IsValid)device.FreeRid(low);
        if(depthSampler.IsValid)device.FreeRid(depthSampler);
        if(mistSampler.IsValid)device.FreeRid(mistSampler);
    }
    public void SetAir(Atmosphere a,Camera3D lens,bool outsideWorkshop)
    {
        bool run=built&&a.Quality>0&&outsideWorkshop;
        // Outside the camera flies close past the crowns: half the exposure keeps the leaves apart.
        float shutter=(lens.CullMask&VehicleArt.Inside)!=0?1:.5f;
        film?.Open((float)lens.GetProcessDeltaTime(),run?Blur*shutter:0,Diagram);
        float rho=a.Fog;
        float night=a.Night;
        float thick=a.Mode==SkyMode.Fog?1:0;
        float rainy=a.Rain;
        float veil=a.Mode switch{
            SkyMode.Thunder=>1,SkyMode.Drizzle=>.84f,SkyMode.Cloud=>.50f,SkyMode.Fog=>0,
            SkyMode.Sunrise=>.903f,SkyMode.Snow=>.70f,SkyMode.Variable=>.247f,_=>.087f};
        float gold=a.Time switch { Hour.Early=>1,Hour.Sunset=>.737f,_=>0 };
        gold*=1-.91f*rainy;
        float key=a.Mode switch {SkyMode.Cloud=>.124f,SkyMode.Snow=>.161f,_=>1};
        key*=1-S(.12f,.64f,rainy);
        float beam=key*(1-S(.28f,.91f,night))*(1-thick)*(.29f+.71f*a.Sunshine);
        float remainder=.065f+.764f*thick;
        // The clipped render inside a shed always keeps the normal Godot environment.
        a.World.FogDensity=run?rho*remainder:rho;
        a.Mirror.FogDensity=a.Optic.FogDensity=rho*Lerp(.903f,.569f,veil);
        Color tint=a.World.FogLightColor.SrgbToLinear()*a.World.FogLightEnergy;
        float flash=Mathf.Sqrt(Max(0,a.Flash));
        // Only blittable values cross between the game and render threads.
        AirMass state=new(
            new(lens.GlobalPosition.X,lens.GlobalPosition.Y,lens.GlobalPosition.Z,lens.Near),
            new(a.LightDir.X,a.LightDir.Y,a.LightDir.Z,beam),
            new(tint.R,tint.G,tint.B,rho),
            new(veil,gold,rainy,night),
            new(lens.Far,run?a.Quality:0,a.Snowfall,a.Tunnel),
            new(a.Clock*a.Wind,flash,a.Snowfall,remainder));
        lock(gate)current=state;
    }
    static RDUniform Surface(int binding,Rid image,Rid sampler=default)
    {
        var item=new RDUniform{Binding=binding,UniformType=sampler.IsValid?RD.UniformType.SamplerWithTexture:RD.UniformType.Image};
        if(sampler.IsValid)item.AddId(sampler);
        item.AddId(image);
        return item;
    }
    public override void _RenderCallback(int effectCallbackType,RenderData data)
    {
        if(!built||released||effectCallbackType!=(int)Pass.PostSky)return;
        AirMass state;
        lock(gate)state=current;
        if(state.Extent.Y<.5f)return;
        if(data.GetRenderSceneBuffers() is not RenderSceneBuffersRD target)return;
        Vector2I size=target.GetInternalSize();
        if(size.X==0||size.Y==0)return;
        var scene=data.GetRenderSceneData();
        var axes=scene.GetCamTransform().Basis;
        var proj=scene.GetCamProjection();
        var right=axes.X/Abs(proj.X.X);
        var up=axes.Y/Abs(proj.Y.Y);
        var ahead=-axes.Z;
        var input=state.Supply;
        Span<Vector4> parameters=stackalloc Vector4[8];
        parameters[0]=state.Eye;
        parameters[1]=new(right.X,right.Y,right.Z,state.Extent.X);
        parameters[2]=new(up.X,up.Y,up.Z,state.Extent.Y);
        parameters[3]=new(ahead.X,ahead.Y,ahead.Z,state.Extent.W);
        parameters[4]=state.Sun;
        parameters[5]=state.Scattering;
        parameters[6]=input;
        parameters[7]=state.Noise;
        var fog=RS.TextureGetRdTexture(field);
        var cloud=RS.TextureGetRdTexture(cells);
        if(!fog.IsValid||!cloud.IsValid)return;
        var half=(size+Vector2I.One)/2;
        foreach(var name in new[]{Billows,Shreds})if(!target.HasTexture(Context,name))
            target.CreateTexture(Context,name,RD.DataFormat.R16G16B16A16Sfloat,(uint)(RD.TextureUsageBits.StorageBit|RD.TextureUsageBits.SamplingBit),
                RD.TextureSamples.Samples1,half,1,1,true,false);
        var billows=target.GetTexture(Context,Billows);var shreds=target.GetTexture(Context,Shreds);
        if(!billows.IsValid||!shreds.IsValid)return;
        using var colour=Surface(0,target.GetColorLayer(0,false));
        using var depth=Surface(1,target.GetDepthLayer(0,false),depthSampler);
        using var density=Surface(2,fog,mistSampler);
        using var convection=Surface(3,cloud,mistSampler);
        void Run(Rid shader,Rid pipeline,Godot.Collections.Array<RDUniform> bindings,Vector2I area,ReadOnlySpan<Vector4> values)
        {
            var inputs=UniformSetCacheRD.GetCache(shader,0,bindings);
            long list=device.ComputeListBegin();
            device.ComputeListBindComputePipeline(list,pipeline);
            device.ComputeListBindUniformSet(list,inputs,0);
            device.ComputeListSetPushConstant(list,MemoryMarshal.AsBytes(values),128);
            device.ComputeListDispatch(list,(uint)(area.X+7)/8,(uint)(area.Y+7)/8,1);
            device.ComputeListEnd();
        }
        using var a0=Surface(0,billows);using var b0=Surface(4,shreds);
        Run(low,lowKernel,[a0,depth,density,convection,b0],half,parameters);
        using var a1=Surface(4,billows,depthSampler);using var b1=Surface(5,shreds,depthSampler);
        Run(code,kernel,[colour,depth,density,convection,a1,b1],size,parameters);
    }
}
