using System;
using System.Reflection;
using System.Runtime;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
namespace Kammweg;

/// <summary>Loading builds the country from gigabytes of short-lived arrays. The collector keeps the
/// emptied pages for the next burst that never comes, so they go back to Windows once, before the
/// first picture. On the road collections run beside the game and do not stop it.</summary>
public static class Tidy
{
    /// <summary>A browser or an indexer in the background must not take the picture's core for a
    /// whole time slice. One step above normal is where recording programs put themselves as well.</summary>
    public static void Prefer()
    {
        try{using var own=System.Diagnostics.Process.GetCurrentProcess();own.PriorityClass=System.Diagnostics.ProcessPriorityClass.AboveNormal;}
        catch(Exception e){Godot.GD.Print("Priority: ",e.Message);}
    }
    /// <summary>The runtime compiles every method at its first call, a second and a half for the whole
    /// start on one core. The free cores do it ahead. Rare events of the road, a tunnel or a closed
    /// lane, find their code ready as well.</summary>
    public static void Warm()
    {
        const BindingFlags all=BindingFlags.DeclaredOnly|BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        Task.Run(()=>Parallel.ForEach(typeof(Tidy).Assembly.GetTypes(),new ParallelOptions{MaxDegreeOfParallelism=Math.Max(2,Environment.ProcessorCount/2)},type=>{
            if(type.ContainsGenericParameters)return;
            void Prepare(MethodBase m)
            {
                if(m.IsAbstract||m.ContainsGenericParameters||(m.MethodImplementationFlags&(MethodImplAttributes.InternalCall|MethodImplAttributes.Runtime))!=0||(m.Attributes&MethodAttributes.PinvokeImpl)!=0)return;
                try{RuntimeHelpers.PrepareMethod(m.MethodHandle);}catch(Exception){/* compiled at the first call then */}
            }
            foreach(var m in type.GetMethods(all))Prepare(m);
            foreach(var m in type.GetConstructors(all))if(!m.IsStatic)Prepare(m);
        }));
    }
    /// <summary>A whole stretch of road has just been built behind a dark picture. Its litter goes now
    /// and not in the middle of the first bend.</summary>
    public static void AfterJump()
    {
        Stockroom.Drain();
        GCSettings.LargeObjectHeapCompactionMode=GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(2,GCCollectionMode.Aggressive,true,true);
    }
    public static void AfterLoading()
    {
        Stockroom.Drain();
        GCSettings.LargeObjectHeapCompactionMode=GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(2,GCCollectionMode.Aggressive,true,true);
        GCSettings.LatencyMode=GCLatencyMode.SustainedLowLatency;
    }
}
