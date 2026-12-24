using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
namespace Kammweg;

/// <summary>Spare arrays of one element type, shelved by powers of two. The shared pool of the runtime
/// keeps a set for every thread that has ever modelled a sector, half a gigabyte after a while. This one
/// has a single shelf for all of them, forgets what does not fit and can be emptied after loading.</summary>
public static class Stock<T>
{
    static readonly ConcurrentStack<T[]>[] shelves=Make();
    static readonly int unit=Unsafe.SizeOf<T>();
    static long held;
    // One sector at a time is modelled on the road, its largest surface takes some ten megabytes.
    const long Limit=24<<20;
    static ConcurrentStack<T[]>[] Make()
    {
        Stockroom.Register(Drain);
        var s=new ConcurrentStack<T[]>[31];
        for(int i=0;i<s.Length;i++)s[i]=new();
        return s;
    }
    static int Shelf(int length)=>length<=16?4:BitOperations.Log2((uint)length-1)+1;
    public static T[] Rent(int length)
    {
        if(length==0)return [];
        int k=Shelf(length);
        if(shelves[k].TryPop(out var a)){System.Threading.Interlocked.Add(ref held,-(long)a.Length*unit);return a;}
        return GC.AllocateUninitializedArray<T>(1<<k);
    }
    public static void Return(T[] a)
    {
        if(a.Length<16||!BitOperations.IsPow2(a.Length))return;
        long size=(long)a.Length*unit;
        if(System.Threading.Interlocked.Read(ref held)+size>Limit)return;
        if(RuntimeHelpers.IsReferenceOrContainsReferences<T>())Array.Clear(a);
        System.Threading.Interlocked.Add(ref held,size);
        shelves[Shelf(a.Length)].Push(a);
    }
    static void Drain(){foreach(var s in shelves)s.Clear();held=0;}
}
public static class Stockroom
{
    static readonly List<Action> doors=[];
    internal static void Register(Action drain){lock(doors)doors.Add(drain);}
    public static void Drain(){lock(doors)foreach(var d in doors)d();}
}
