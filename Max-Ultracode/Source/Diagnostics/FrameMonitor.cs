using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.IO;
using Info=Godot.RenderingServer.RenderingInfo;
using RS=Godot.RenderingServer;
using Clock=Godot.Time;
namespace Kammweg;

/// <summary>Local QA only. Presentation intervals include GPU stalls. Capture and I/O take
/// place after the sample, and the next shot starts its own warmup interval.</summary>
public sealed class FrameMonitor
{
    readonly List<(Rid rid,Viewport view,string name)> buffers=[];
    readonly StreamWriter csv;
    readonly StringBuilder row=new(720);
    readonly int detailed;
    readonly Camera3D lens;
    ulong previous;
    // Frames longer than this are explained in the log.
    public static double Slow=24;
    const int warm=40;
    double paused,game,weight,pipelines,worked,jitted;
    long allocated;
    int shotCut=-1;
    readonly int[] older=new int[3];
    readonly long[] lastCollection=new long[4];
    readonly PassBook passes;
    readonly double[] stops=new double[3];
    readonly Action before,after;
    public FrameMonitor(Node owner,string shot,bool renderTimes,bool markers=false)
    {
        if(markers)passes=new(Path.ChangeExtension(shot,"passes.txt"),40);
        csv=new(Path.ChangeExtension(shot,"csv"),false,Encoding.UTF8);
        detailed=renderTimes?1:0;Trace.On=true;
        lens=owner.GetNode<Camera3D>("Lens");
        before=()=>{stops[1]=Trace.Ran();Sampler.Phase=2;};after=()=>{stops[2]=Trace.Ran();Sampler.Phase=3;};
        RS.FramePreDraw+=before;RS.FramePostDraw+=after;
        row.Append("cut,frame,station,elapsed_ms,game_ms,delta,calls,primitives,video_mb,pipelines,gc_ms,alloc_kb,private_mb,ran_ms,dash_ms,jit_ms,queue_ran,draw_ran,rest_ran,setup_cpu,kmh,steer,throttle,brake,gear,rpm,contacts,shift,lat,articulation,wet,snow,tunnel,exposure,movement,near_front,near_rear,shock,eyeX,eyeY,eyeZ,aimX,aimY,aimZ,fov,left,bottom,right,top");
        if(detailed>0){
            void Include(Viewport v,string title){
                var id=v.GetViewportRid();
                buffers.Add((id,v,title));
                RS.ViewportSetMeasureRenderTime(id,true);
                passes?.Name(id,title);
                row.Append($",{title}_cpu,{title}_gpu");
            }
            Include(owner.GetViewport(),"World");
            foreach(var n in owner.GetChildren())if(n is SubViewport v)Include(v,v.Name);
        }
        csv.WriteLine(row.ToString());row.Clear();
    }
    void Number(double val,int digits=3){
        row.Append(',');row.Append(val.ToString(digits==0?"F0":digits==3?"F3":"F5",CultureInfo.InvariantCulture));
    }
    public void Add(ulong begin,double delta,int cut,int frame,float s,Dynamics driver,Atmosphere air,SoundStage sound=null)
    {
        var now=Clock.GetTicksUsec();
        row.Append(cut);Number(frame,0);Number(s);
        double intervals=previous>0?(begin-previous)*.001:0;
        Number(intervals);previous=begin;
        double script=game;game=(now-begin)*.001;
        Number(game);Number(delta,5);
        Number(RS.GetRenderingInfo(Info.TotalDrawCallsInFrame),0);
        Number(RS.GetRenderingInfo(Info.TotalPrimitivesInFrame),0);
        Number(RS.GetRenderingInfo(Info.VideoMemUsed)/1048576d);
        double built=RS.GetRenderingInfo(Info.PipelineCompilationsDraw)+RS.GetRenderingInfo(Info.PipelineCompilationsSurface)+RS.GetRenderingInfo(Info.PipelineCompilationsMesh);
        Number(built,0);
        double pause=GC.GetTotalPauseDuration().TotalMilliseconds;long heap=GC.GetTotalAllocatedBytes();
        double held=pause-paused,fresh=(heap-allocated)/1024d;paused=pause;allocated=heap;
        if((frame&31)==1)weight=Footprint.Process().Private;
        if(held>4){
            foreach(var kind in new[]{GCKind.Ephemeral,GCKind.FullBlocking,GCKind.Background}){
                var g=GC.GetGCMemoryInfo(kind);
                if(g.Index==0||g.Index==lastCollection[(int)kind])continue;
                lastCollection[(int)kind]=g.Index;
                var parts=new StringBuilder();
                for(int i=0;i<g.GenerationInfo.Length;i++)parts.Append(CultureInfo.InvariantCulture,$" {i}: {g.GenerationInfo[i].SizeBeforeBytes/1048576d:0.0}>{g.GenerationInfo[i].SizeAfterBytes/1048576d:0.0}");
                GD.Print(string.Create(CultureInfo.InvariantCulture,$"Collection {kind} gen {g.Generation} at {s:0} m, compacted {g.Compacted}, promoted {g.PromotedBytes/1048576d:0.0} MB, pause {string.Join('+',Array.ConvertAll(g.PauseDurations.ToArray(),x=>x.TotalMilliseconds.ToString("0.0",CultureInfo.InvariantCulture)))} ms, handles {g.PinnedObjectsCount} pinned, finalizers {g.FinalizationPendingCount}, sizes{parts}"));
            }
        }
        double busy=Trace.Ran(),ran=busy-worked;worked=busy;
        Number(held);Number(fresh,0);Number(weight,0);Number(ran);Number(Trace.Of("dash"));
        double compiled=System.Runtime.JitInfo.GetCompilationTime(true).TotalMilliseconds,jit=compiled-jitted;jitted=compiled;
        Number(jit);
        // How long the thread worked between the script and the renderer, inside it, and after it.
        Number(stops[1]-stops[0]);Number(stops[2]-stops[1]);Number(busy-Trace.Script-stops[2]);Number(RS.GetFrameSetupTimeCpu());
        double wait=intervals;
        if(wait>Slow&&frame>warm&&cut==shotCut){
            var world=lens.GetViewport().GetViewportRid();
            GD.Print(string.Create(CultureInfo.InvariantCulture,$"Slow {wait:0.0} ms at {s:0.0} m, take {cut}/{frame} | ran {ran:0.0} | script {script:0.0} | world cpu {RS.ViewportGetMeasuredRenderTimeCpu(world):0.0} gpu {RS.ViewportGetMeasuredRenderTimeGpu(world):0.0} | gc {held:0.0} jit {jit:0.0} gen {GC.CollectionCount(0)-older[0]}/{GC.CollectionCount(1)-older[1]}/{GC.CollectionCount(2)-older[2]} | new {fresh:0} kB | pipelines +{built-pipelines:0} |{Trace.Past()}"));
        }
        for(int i=0;i<3;i++)older[i]=GC.CollectionCount(i);
        pipelines=built;shotCut=cut;
        Number(driver?.Speed??0);Number(driver?.Steer??0,5);Number(driver?.Gas??0);Number(driver?.Brake??0);
        Number(driver?.Gear??0,0);Number(driver?.Rpm??0);Number((driver?.Scrapes??0)+(driver?.Contacts??0),0);
        Number(driver?.Changes??0,0);Number(driver?.Offset??0);Number(driver?.Articulation??0,5);
        Number(air.Wet);Number(air.Snow);Number(air.Tunnel);Number(air.Exposure);
        Number(driver?.RoadFeedback??0,5);
        Number(Math.Min(99,Route.Expansion(s+(driver?.Truck.Base??0))));
        Number(Math.Min(99,Route.Expansion(s)));
        Number(sound?.BridgeNotes??0,0);
        Vector3 position=lens.GlobalPosition,heading=-lens.GlobalBasis.Z;
        Number(position.X);Number(position.Y);Number(position.Z);
        Number(heading.X,5);Number(heading.Y,5);Number(heading.Z,5);Number(lens.Fov);
        Vector4 b=driver==null?Vector4.Zero:Director.Composition(lens,driver);
        Number(b.X);Number(b.Y);Number(b.Z);Number(b.W);
        if(detailed>0)foreach(var (rid,view,_) in buffers){
            Number(RS.ViewportGetMeasuredRenderTimeCpu(rid));
            Number(RS.ViewportGetMeasuredRenderTimeGpu(rid));
        }
        csv.WriteLine(row.ToString());row.Clear();
        if((frame&127)==0)csv.Flush();
        passes?.Add(cut,frame);
        Trace.Turn();stops[0]=Trace.Ran();Sampler.Phase=1;
    }
    public void Close(){RS.FramePreDraw-=before;RS.FramePostDraw-=after;csv.Dispose();passes?.Close();}
}
