using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
namespace Kammweg;

/// <summary>Local QA only. Splits the script part of every frame into named laps, so that a slow
/// frame in the log names its cause. Every lap also knows how long the thread really ran. The rest
/// was spent waiting for a lock or for a core that another program had. Costs one comparison when
/// the monitor is off.</summary>
public static class Trace
{
    public static bool On;
    static Dictionary<string,(double ms,double ran,int n)> now=[],before=[];
    static long mark;
    static ulong cycles;
    static double rate;
    [DllImport("kernel32.dll")]static extern IntPtr GetCurrentThread();
    [DllImport("kernel32.dll")]static extern bool QueryThreadCycleTime(IntPtr thread,out ulong cycles);
    /// <summary>Milliseconds this thread has spent on a core.</summary>
    public static double Ran()=>Cycles()/Rate();
    static ulong Cycles(){QueryThreadCycleTime(GetCurrentThread(),out ulong c);return c;}
    static double Rate()
    {
        if(rate>0)return rate;
        // The counter runs at the fixed clock of the processor. Compare it with the wall clock while
        // the thread certainly works, and take the least disturbed of several tries.
        for(int k=0;k<12;k++){
            long a=Stopwatch.GetTimestamp();ulong c=Cycles();
            while(Stopwatch.GetElapsedTime(a).TotalMilliseconds<1.5){}
            ulong d=Cycles();rate=Math.Max(rate,(d-c)/Stopwatch.GetElapsedTime(a).TotalMilliseconds);
        }
        return rate;
    }
    public static void Start(){if(On){Rate();mark=Stopwatch.GetTimestamp();cycles=Cycles();opened=cycles;}}
    static ulong opened;
    /// <summary>Work of the thread since the script of this frame has begun.</summary>
    public static double Script=>(Cycles()-opened)/Rate();
    public static void Lap(string label)
    {
        if(!On)return;
        long t=Stopwatch.GetTimestamp();ulong c=Cycles();
        Add(label,Stopwatch.GetElapsedTime(mark,t).TotalMilliseconds,(c-cycles)/Rate());mark=t;cycles=c;
    }
    public static long Clock()=>On?Stopwatch.GetTimestamp():0;
    public static void Span(string label,long from){if(On)Add(label,Stopwatch.GetElapsedTime(from).TotalMilliseconds,-1);}
    static void Add(string label,double ms,double ran){var o=now.GetValueOrDefault(label);now[label]=(o.ms+ms,o.ran+ran,o.n+1);}
    /// <summary>A lap of the frame that has just been closed.</summary>
    public static double Of(string label)=>before.GetValueOrDefault(label).ms;
    /// <summary>Close a frame. Its laps can be read until the next one closes.</summary>
    public static void Turn(){(now,before)=(before,now);now.Clear();}
    public static string Past(double above=.25)
    {
        var line=new StringBuilder();
        foreach(var (label,x) in before)if(x.ms>=above){
            line.Append(CultureInfo.InvariantCulture,$" {label} {x.ms:0.0}{(x.n>1?"/"+x.n:"")}");
            if(x.ran>=0&&x.ran<x.ms*.7)line.Append(CultureInfo.InvariantCulture,$"(ran {x.ran:0.0})");
        }
        return line.ToString();
    }
}
