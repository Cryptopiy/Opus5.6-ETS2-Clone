using System;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using System.Linq;
namespace Kammweg;

/// <summary>Local QA only. Which types the running game leaves to the collector, sampled by the runtime
/// once in a hundred kilobytes.</summary>
public sealed class Litter:EventListener
{
    static Litter own;
    readonly Dictionary<string,(int n,long bytes)> kinds=[];
    long main;
    [System.Runtime.InteropServices.DllImport("kernel32")]static extern uint GetCurrentThreadId();
    public static void Begin(){own=new(){main=GetCurrentThreadId()};}
    protected override void OnEventSourceCreated(EventSource source)
    {
        if(source.Name=="Microsoft-Windows-DotNETRuntime")EnableEvents(source,EventLevel.Verbose,(EventKeywords)1);
    }
    protected override void OnEventWritten(EventWrittenEventArgs e)
    {
        if(e.EventName==null||!e.EventName.StartsWith("GCAllocationTick",StringComparison.Ordinal)||e.Payload==null)return;
        int i=e.PayloadNames.IndexOf("TypeName");if(i<0)return;
        string key=(e.OSThreadId==main?"main ":"work ")+e.Payload[i];
        lock(kinds){var o=kinds.GetValueOrDefault(key);kinds[key]=(o.n+1,o.bytes+Convert.ToInt64(e.Payload[e.PayloadNames.IndexOf("AllocationAmount64")]));}
    }
    public static void Report(string stage)
    {
        if(own==null)return;
        lock(own.kinds){
            Godot.GD.Print("Litter ",stage,": ",string.Join(", ",own.kinds.OrderByDescending(x=>x.Value.bytes).Take(26).Select(x=>$"{x.Key} {x.Value.bytes/1048576.0:0.0}")));
            own.kinds.Clear();
        }
    }
}
