using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
namespace Kammweg;

/// <summary>Local QA only. Looks a thousand times a second where the main thread is: which program
/// file, which phase of the frame, which functions are open above it. The engine has no symbols,
/// so its functions appear as offsets that can be compared between two runs.</summary>
public static unsafe class Sampler
{
    [DllImport("kernel32")]static extern uint GetCurrentThreadId();
    [DllImport("kernel32")]static extern nint OpenThread(uint access,bool inherit,uint id);
    [DllImport("kernel32")]static extern uint SuspendThread(nint thread);
    [DllImport("kernel32")]static extern uint ResumeThread(nint thread);
    [DllImport("kernel32")]static extern bool GetThreadContext(nint thread,byte* context);
    [DllImport("kernel32")]static extern bool QueryThreadCycleTime(nint thread,out ulong cycles);
    [DllImport("kernel32")]static extern void GetCurrentThreadStackLimits(out nuint low,out nuint high);
    [DllImport("ntdll")]static extern nint RtlLookupFunctionEntry(ulong address,out ulong image,nint history);
    const int Depth=900,Most=60000;
    static Thread worker;
    static volatile bool run;
    public static volatile int Phase;
    static readonly string[] phases=["script","queue","draw","rest"];
    readonly record struct Module(ulong From,ulong To,string Name);
    static Module[] modules=[];
    static readonly Dictionary<string,int> leaves=[],inclusive=[];
    static readonly Dictionary<ulong,int> spots=[];
    static readonly int[] totals=new int[4];
    static int idle;
    public static void Begin()
    {
        uint id=GetCurrentThreadId();
        GetCurrentThreadStackLimits(out _,out nuint high);
        var list=new List<Module>();
        using(var own=System.Diagnostics.Process.GetCurrentProcess())
            foreach(System.Diagnostics.ProcessModule m in own.Modules)list.Add(new((ulong)m.BaseAddress,(ulong)m.BaseAddress+(ulong)m.ModuleMemorySize,m.ModuleName));
        modules=list.OrderBy(x=>x.From).ToArray();
        run=true;
        worker=new(()=>Loop(id,high)){IsBackground=true,Priority=ThreadPriority.Highest,Name="Sampler"};
        worker.Start();
    }
    static int Find(ulong at)
    {
        int a=0,b=modules.Length-1;
        while(a<=b){int m=(a+b)/2;if(at<modules[m].From)b=m-1;else if(at>=modules[m].To)a=m+1;else return m;}
        return -1;
    }
    static void Loop(uint id,nuint high)
    {
        nint thread=OpenThread(0x0002|0x0008|0x0040,false,id);
        byte* raw=(byte*)NativeMemory.AlignedAlloc(1232,16);
        ulong* stack=(ulong*)NativeMemory.AlignedAlloc(Depth*8,16);
        ulong former=0;
        var seen=new HashSet<string>();
        while(run){
            Thread.Sleep(1);
            QueryThreadCycleTime(thread,out ulong cycles);
            bool ran=cycles-former>60000;former=cycles;
            if(!ran){idle++;continue;}
            if(SuspendThread(thread)==uint.MaxValue)continue;
            // Nothing here may allocate or take a lock while the other thread stands still.
            *(uint*)(raw+0x30)=0x100001;
            bool ok=GetThreadContext(thread,raw);
            ulong rip=*(ulong*)(raw+0xF8),rsp=*(ulong*)(raw+0x98);
            int depth=0,phase=Phase;
            if(ok){depth=(int)Math.Min(Depth,((ulong)high-rsp)/8);for(int i=0;i<depth;i++)stack[i]=((ulong*)rsp)[i];}
            ResumeThread(thread);
            if(!ok)continue;
            totals[phase]++;
            int module=Find(rip);
            string name=module<0?"compiled":modules[module].Name;
            string leaf=phases[phase]+" "+name;
            leaves[leaf]=leaves.GetValueOrDefault(leaf)+1;
            if(module>=0&&name.StartsWith("Godot",StringComparison.OrdinalIgnoreCase)){
                nint entry=RtlLookupFunctionEntry(rip,out ulong image,0);
                if(entry!=0){ulong start=*(uint*)entry;spots[start]=spots.GetValueOrDefault(start)+1;}
            }
            seen.Clear();
            for(int i=0;i<depth&&seen.Count<60;i++){
                int m=Find(stack[i]);
                if(m<0||!modules[m].Name.StartsWith("Godot",StringComparison.OrdinalIgnoreCase))continue;
                nint entry=RtlLookupFunctionEntry(stack[i],out ulong image,0);
                if(entry==0)continue;
                seen.Add((*(uint*)entry).ToString("X"));
            }
            foreach(var f in seen){string key=phases[phase]+" "+f;inclusive[key]=inclusive.GetValueOrDefault(key)+1;}
        }
        NativeMemory.AlignedFree(raw);NativeMemory.AlignedFree(stack);
    }
    public static void Report(string title)
    {
        if(worker==null)return;
        run=false;worker.Join();worker=null;
        int all=Math.Max(1,totals.Sum());
        GD.Print($"Sampler {title}: {all} samples at work, {idle} idle | {string.Join(", ",phases.Select((p,i)=>$"{p} {totals[i]*100f/all:0.0}%"))}");
        foreach(var (k,n) in leaves.OrderByDescending(x=>x.Value).Take(22))GD.Print($"  leaf {k,-44} {n*100f/all,5:0.0}%");
        foreach(var (k,n) in spots.OrderByDescending(x=>x.Value).Take(30))GD.Print($"  self {k:X} {n*100f/all,5:0.0}%");
        foreach(var (k,n) in inclusive.OrderByDescending(x=>x.Value).Take(90))GD.Print($"  open {k} {n*100f/all,5:0.0}%");
        leaves.Clear();spots.Clear();inclusive.Clear();Array.Clear(totals);idle=0;
    }
}
