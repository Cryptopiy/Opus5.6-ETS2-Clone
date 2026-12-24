using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Info=Godot.RenderingServer.RenderingInfo;
using RS=Godot.RenderingServer;
namespace Kammweg;

/// <summary>Local QA only. Where the memory of the process goes: the managed heap, the engine,
/// the graphics driver, and the rest. "memory" prints a line after every stage of loading.</summary>
public static class Footprint
{
    [StructLayout(LayoutKind.Sequential)]
    struct Region{public nint Base,Allocation;public uint Protect;public ushort Partition,Pad;public nint Size;public uint State,Access,Type;}
    [StructLayout(LayoutKind.Sequential)]
    struct Counters{public uint Size,Faults;public nuint PeakSet,Set,PeakPaged,Paged,PeakPool,Pool,Pagefile,PeakPagefile,Private;}
    [DllImport("kernel32")]static extern nint VirtualQuery(nint address,out Region info,nint size);
    [DllImport("kernel32")]static extern nint GetCurrentProcess();
    [DllImport("psapi")]static extern bool GetProcessMemoryInfo(nint process,ref Counters info,uint size);
    public static bool On;
    const double Mb=1/1048576d;
    public static (double Private,double Set,double Peak) Process()
    {
        Counters c=new(){Size=(uint)Marshal.SizeOf<Counters>()};
        return GetProcessMemoryInfo(GetCurrentProcess(),ref c,c.Size)?(c.Private*Mb,c.Set*Mb,c.PeakPagefile*Mb):default;
    }
    public static void Mark(string stage,bool map=false)
    {
        if(!On)return;
        var (own,set,peak)=Process();
        var gc=GC.GetGCMemoryInfo(GCKind.Any);
        GD.Print($"Footprint {stage,-14} {Time.GetTicksMsec()*.001,6:0.00} s | private {own,6:0} MB, set {set,6:0}, peak {peak,6:0} | managed live {GC.GetTotalMemory(false)*Mb,5:0}, committed {gc.TotalCommittedBytes*Mb,5:0}, gaps {gc.FragmentedBytes*Mb,5:0}, "+
            $"collections {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}, paused {GC.GetTotalPauseDuration().TotalMilliseconds:0} ms | engine {OS.GetStaticMemoryUsage()*Mb,5:0} | "+
            $"video {RS.GetRenderingInfo(Info.VideoMemUsed)*Mb,5:0}, images {RS.GetRenderingInfo(Info.TextureMemUsed)*Mb,5:0}, buffers {RS.GetRenderingInfo(Info.BufferMemUsed)*Mb,5:0}");
        if(tally.Count>0)GD.Print("Work",Tallies());
        GD.Print($"Pipelines canvas {RS.GetRenderingInfo(Info.PipelineCompilationsCanvas)}, mesh {RS.GetRenderingInfo(Info.PipelineCompilationsMesh)}, surface {RS.GetRenderingInfo(Info.PipelineCompilationsSurface)}, draw {RS.GetRenderingInfo(Info.PipelineCompilationsDraw)}, specialised {RS.GetRenderingInfo(Info.PipelineCompilationsSpecialization)}");
        if(map)Map();
        if(!Array.Exists(System.Environment.GetCommandLineArgs(),x=>x=="--extra-gpu-memory-tracking"))return;
        var device=RS.GetRenderingDevice();
        var rows=new List<(string name,double driver,double device)>();
        for(uint i=0;i<64;i++){
            string name=device.GetTrackedObjectName(i);
            if(string.IsNullOrEmpty(name))continue;
            double a=device.GetDriverMemoryByObjectType(i)*Mb,b=device.GetDeviceMemoryByObjectType(i)*Mb;
            if(a+b>1)rows.Add(($"{name} x{device.GetDriverAllocsByObjectType(i)}/{device.GetDeviceAllocsByObjectType(i)}",a,b));
        }
        rows.Sort((x,y)=>(y.driver+y.device).CompareTo(x.driver+x.device));
        GD.Print($"Driver holds {device.GetDriverTotalMemory()*Mb:0} MB, device {device.GetDeviceTotalMemory()*Mb:0} MB");
        foreach(var (name,a,b) in rows)GD.Print($"   {name,-44} driver {a,7:0} device {b,7:0}");
    }
    public static bool Peek;
    // Time spent in one kind of work, summed over all threads.
    static readonly Dictionary<string,(double ms,int n)> tally=[];
    public static long Clock()=>On?System.Diagnostics.Stopwatch.GetTimestamp():0;
    public static void Tally(string kind,long from)
    {
        if(!On)return;
        double ms=System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds;
        lock(tally){var o=tally.GetValueOrDefault(kind);tally[kind]=(o.ms+ms,o.n+1);}
    }
    // How far the simplifier could go with one kind of surface.
    static readonly Dictionary<string,(int full,int left,double ms)> gains=[];
    public static void Gain(string kind,int full,int left,double ms){lock(gains){var o=gains.GetValueOrDefault(kind);gains[kind]=(o.full+full,o.left+left,o.ms+ms);}}
    public static void Gains()
    {
        lock(gains){
            var list=new List<KeyValuePair<string,(int full,int left,double ms)>>(gains);
            list.Sort((a,b)=>b.Value.ms.CompareTo(a.Value.ms));
            foreach(var (k,x) in list)if(x.ms>20)GD.Print($"Levels {k,-30} {x.full/1000,6}k -> {x.left*100/Math.Max(1,x.full),3}% {x.ms:0} ms");
        }
    }
    static string Tallies(){lock(tally){string s="";foreach(var (k,x) in tally)s+=$" {k} {x.ms:0} ms in {x.n},";tally.Clear();return s;}}
    // Takes one consumer of video memory away every few frames and prints what came back.
    static readonly List<(string name,Action act)> steps=[];
    static double held;static int turn=-1;static string last="";
    public static void Peel(Node root,Atmosphere air,Camera3D lens,int frame)
    {
        if(frame<30||frame%5!=0)return;
        if(turn<0){
            // The buffers of the picture are only rebuilt with the picture itself, a hair of texture bias does it.
            var view=lens.GetViewport();
            void Again(string name,Action act)=>steps.Add((name,()=>{act();view.TextureMipmapBias=view.TextureMipmapBias==0?.0001f:0;}));
            Again("nothing",()=>{});
            Again("shutter",()=>{foreach(var effect in lens.Compositor.CompositorEffects)if(effect is Shutter)effect.Enabled=false;});
            Again("aerial",()=>{foreach(var effect in lens.Compositor.CompositorEffects)effect.Enabled=false;});
            Again("compositor",()=>lens.Compositor=null);
            Again("ssr",()=>air.World.SsrEnabled=false);Again("ssil",()=>air.World.SsilEnabled=false);Again("ssao",()=>air.World.SsaoEnabled=false);
            Again("glow",()=>air.World.GlowEnabled=false);Again("fog volume",()=>air.World.VolumetricFogEnabled=false);
            Again("taa",()=>view.UseTaa=false);
            steps.Add(("sun atlas",()=>RS.DirectionalShadowAtlasSetSize(256,true)));
            steps.Add(("lamp atlas",()=>view.PositionalShadowAtlasSize=0));
            foreach(var n in root.GetChildren())if(n is SubViewport v)steps.Add(($"{v.Name} {v.Size.X}x{v.Size.Y}{(v.UseHdr2D?" hdr":"")}",()=>{v.RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled;v.Size=new(8,8);}));
            steps.Add(("window quarter",()=>lens.GetViewport().Scaling3DScale=.25f));
        }
        double now=RS.GetRenderingInfo(Info.TextureMemUsed)*Mb;
        if(turn>=0)GD.Print($"Peel {last,-34} {held-now,7:0.0} MB, left {now:0}");
        held=now;turn++;
        if(turn<steps.Count){last=steps[turn].name;steps[turn].act();}
    }
    // Bytes per point of a fresh auxiliary view in several arrangements.
    static SubViewport trial;static int trialStep=-1;static double before;
    static readonly string[] trials=["empty","own","own box","own trim","own trim ortho env","shared none","shared dark","shared dark ortho env","shared all"];
    public static void Views(Node root,Materials mats,int frame)
    {
        if(frame<30||frame%8!=0)return;
        double now=RS.GetRenderingInfo(Info.TextureMemUsed);
        if(trial!=null){GD.Print($"View {trials[trialStep],-24} {(now-before)/1048576:0.0} bytes per point");root.RemoveChild(trial);trial.QueueFree();trial=null;return;}
        if(++trialStep>=trials.Length)return;
        before=now;string name=trials[trialStep];
        trial=new SubViewport{Name="Trial",Size=new(1024,1024),UseHdr2D=true,PositionalShadowAtlasSize=0,OwnWorld3D=name.StartsWith("own"),RenderTargetUpdateMode=SubViewport.UpdateMode.Always};
        if(name!="empty"){
            var eye=new Camera3D{Position=new(0,0,3)};
            if(name.Contains("none"))eye.CullMask=0;
            if(name.Contains("dark"))eye.CullMask=131072;
            if(name.Contains("ortho"))eye.SetOrthogonal(4,.1f,50);
            if(name.Contains("env"))eye.Environment=new Godot.Environment{BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=Colors.Black,
                AmbientLightSource=Godot.Environment.AmbientSource.Disabled,TonemapMode=Godot.Environment.ToneMapper.Linear,ReflectedLightSource=Godot.Environment.ReflectionSource.Disabled};
            trial.AddChild(eye);
            if(name.Contains("box")||name.Contains("trim"))trial.AddChild(new MeshInstance3D{Mesh=new BoxMesh(),MaterialOverride=name.Contains("trim")?mats["shade_trim"]:new StandardMaterial3D()});
        }
        root.AddChild(trial);
    }
    // What the anonymous blocks of the driver contain: share of empty pages, first words, readable text.
    static unsafe void Sample(Dictionary<nint,(double commit,double reserve,uint access)> blocks)
    {
        // Large blocks that the graphics card shares with the program: how much of them was ever written, by what.
        foreach(var (at,b) in blocks){
            if((b.access&0x400)==0||b.reserve<60)continue;
            int empty=0,n=0;string map="";var heads=new List<string>();
            int pages=(int)(b.reserve*256),stride=pages/512;
            for(int k=0;k<pages;k+=stride){
                nint p=at+k*4096;
                if(VirtualQuery(p,out var r,Marshal.SizeOf<Region>())==0||r.State!=0x1000)continue;
                var words=new ReadOnlySpan<ulong>((void*)p,64).ToArray();n++;
                bool zero=Array.TrueForAll(words,x=>x==0);
                if(zero)empty++;
                if(n%8==0)map+=zero?".":"#";
                if(!zero&&heads.Count<10&&n%23==0)heads.Add(Convert.ToHexString(MemoryMarshal.AsBytes<ulong>(words.AsSpan(0,3))));
            }
            GD.Print($"   shared {b.reserve:0} MB, untouched {empty*100/Math.Max(1,n)}% {map} | {string.Join(' ',heads)}");
        }
        int shown=0,index=0;
        foreach(var (at,b) in blocks){
            bool vast=b.reserve is >200 and <2000;
            if(!vast&&b.reserve is <8.1 or >16.1&&!vast||(b.access&0x400)!=0)continue;
            if(!vast&&(index++%17!=0||shown++>=14))continue;
            int pages=(int)(b.reserve*256),empty=0,used=0;
            var text=new System.Text.StringBuilder();string head="";
            for(int k=0;k<pages;k++){
                nint p=at+k*4096;
                if(VirtualQuery(p,out var r,Marshal.SizeOf<Region>())==0||r.State!=0x1000||(r.Access&0x101)!=0)continue;
                used++;
                var words=new ReadOnlySpan<ulong>((void*)p,512);
                if(words.IndexOfAnyExcept(0ul)<0){empty++;continue;}
                if(head=="")head=Convert.ToHexString(new ReadOnlySpan<byte>((void*)p,48));
                if(text.Length<150&&k%(vast?997:5)==0){
                    var bytes=new ReadOnlySpan<byte>((void*)p,4096);int run=0;
                    for(int i=0;i<4096&&text.Length<150;i++){
                        bool ok=bytes[i] is >=32 and <127;
                        if(ok)run++;
                        else{if(run>=9){text.Append(System.Text.Encoding.ASCII.GetString(bytes.Slice(i-run,Math.Min(run,40)))).Append('~');}run=0;}
                    }
                }
            }
            GD.Print($"   peek {b.reserve:0.0} MB access {b.access:X} pages {used} empty {empty} | {head} | {text}");
        }
    }
    // Committed private pages of the address space by the size of their reservation.
    static void Map()
    {
        Dictionary<nint,(double commit,double reserve,uint access)> blocks=[];
        double image=0,mapped=0,own=0;
        nint at=0;
        while(VirtualQuery(at,out var r,Marshal.SizeOf<Region>())!=0){
            if(r.State==0x1000){
                if(r.Type==0x1000000)image+=r.Size*Mb;
                else if(r.Type==0x40000)mapped+=r.Size*Mb;
                else own+=r.Size*Mb;
            }
            if(r.State!=0x10000&&r.Type==0x20000){
                var b=blocks.GetValueOrDefault(r.Allocation);
                blocks[r.Allocation]=(b.commit+(r.State==0x1000?r.Size*Mb:0),b.reserve+r.Size*Mb,r.Protect);
            }
            nint next=r.Base+r.Size;
            if(next<=at)break;
            at=next;
        }
        // Write-combined pages belong to the graphics driver, the rest to the heaps.
        SortedDictionary<(bool,int),(int n,double commit,double reserve)> bins=[];
        foreach(var b in blocks.Values){
            int k=(int)Math.Ceiling(Math.Log2(Math.Max(.004,b.reserve)));
            var key=((b.access&0x400)!=0,k);
            var o=bins.GetValueOrDefault(key);bins[key]=(o.n+1,o.commit+b.commit,o.reserve+b.reserve);
        }
        GD.Print($"Pages private {own:0} MB, mapped {mapped:0}, image {image:0}, blocks {blocks.Count}");
        if(Peek)Sample(blocks);
        foreach(var (k,b) in bins)if(b.commit>8)GD.Print($"   {(k.Item1?"driver":"heap  ")} up to {Math.Pow(2,k.Item2),8:0.##} MB: {b.n,6}, committed {b.commit,6:0} of {b.reserve,8:0}");
    }
}
