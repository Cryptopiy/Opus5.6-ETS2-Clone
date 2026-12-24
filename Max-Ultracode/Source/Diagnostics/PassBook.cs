using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using RS=Godot.RenderingServer;
namespace Kammweg;

/// <summary>Local QA only. Averages the engine's own GPU markers per camera and per pass.
/// The markers exist when debug/settings/stdout/print_gpu_profile is on in override.cfg.</summary>
public sealed class PassBook
{
    readonly Dictionary<string,string> names=[];
    readonly List<(Rid id,string title,double[] sum)> loads=[];
    readonly Dictionary<string,(double gpu,double cpu)> sums=[];
    readonly List<string> order=[];
    readonly StreamWriter file;
    int cut=-1,frames,skip;
    double totalGpu,totalCpu;
    ulong last;
    public PassBook(string path,int warmup){file=new(path,false,Encoding.UTF8);skip=warmup;}
    public void Name(Rid id,string title)
    {
        names["vp_begin_"+id.Id]=title;names["vp_end_"+id.Id]="";
        loads.Add((id,title,new double[4]));
    }
    public void Add(int step,int frame)
    {
        if(step!=cut){Flush();cut=step;}
        if(frame<skip)return;
        var device=RS.GetRenderingDevice();
        uint n=device.GetCapturedTimestampsCount();
        ulong stamp=device.GetCapturedTimestampsFrame();
        if(n<2||stamp==last)return;
        last=stamp;
        string camera="-";
        ulong gpu0=device.GetCapturedTimestampGpuTime(0),cpu0=device.GetCapturedTimestampCpuTime(0),firstG=gpu0,firstC=cpu0;
        string name=device.GetCapturedTimestampName(0);
        for(uint i=1;i<=n;i++){
            if(names.TryGetValue(name,out var title))camera=title==""?"-":title;
            if(i==n)break;
            ulong gpu=device.GetCapturedTimestampGpuTime(i),cpu=device.GetCapturedTimestampCpuTime(i);
            string clean=name.StartsWith("vp_")?"(setup)":name;
            string key=camera+" | "+clean;
            if(!sums.TryGetValue(key,out var old))order.Add(key);
            sums[key]=(old.gpu+(gpu>gpu0?(gpu-gpu0)*1e-6:0),old.cpu+(cpu>cpu0?(cpu-cpu0)*1e-3:0));
            gpu0=gpu;cpu0=cpu;
            name=device.GetCapturedTimestampName(i);
        }
        foreach(var (id,_,sum) in loads)for(int k=0;k<4;k++)
            sum[k]+=RS.ViewportGetRenderInfo(id,(RS.ViewportRenderInfoType)(k/2),(k&1)==0?RS.ViewportRenderInfo.PrimitivesInFrame:RS.ViewportRenderInfo.DrawCallsInFrame);
        totalGpu+=(gpu0-firstG)*1e-6;totalCpu+=(cpu0-firstC)*1e-3;
        frames++;
    }
    void Flush()
    {
        if(frames>0){
            string F(double v)=>(v/frames).ToString("F3",CultureInfo.InvariantCulture).PadLeft(8);
            file.WriteLine($"== {cut}  frames {frames}  GPU {F(totalGpu)}  CPU {F(totalCpu)}");
            foreach(var key in order){
                var (gpu,cpu)=sums[key];
                if(gpu/frames<.012&&cpu/frames<.03)continue;
                file.WriteLine($"{F(gpu)} {F(cpu)}  {key}");
            }
            foreach(var (_,title,sum) in loads)if(sum[0]+sum[2]>0)
                file.WriteLine(string.Create(CultureInfo.InvariantCulture,$"# {title} {sum[0]/frames/1e6:F2}M/{sum[1]/frames:F0} + shadow {sum[2]/frames/1e6:F2}M/{sum[3]/frames:F0};"));
            file.Flush();
        }
        foreach(var item in loads)Array.Clear(item.sum);
        sums.Clear();order.Clear();frames=0;totalGpu=totalCpu=0;
    }
    public void Close(){Flush();file.Dispose();}
}
