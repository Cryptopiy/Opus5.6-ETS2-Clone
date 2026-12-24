using System;
using System.Buffers;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
namespace Kammweg;

/// <summary>A list whose storage is borrowed. A sector of the road is modelled from about fifty
/// megabytes of vertices that live for a fifth of a second. Ordinary lists leave all of that, and
/// every smaller array they have outgrown, to the collector, which then stops the picture. A strip
/// gives an outgrown array back at once and the last one with Release.</summary>
[CollectionBuilder(typeof(Strips),nameof(Strips.Of))]
public sealed class Strip<T>:IReadOnlyList<T>
{
    T[] store=[];
    int count;
    public int Count=>count;
    public int Capacity
    {
        get=>store.Length;
        set{if(value>store.Length)Grow(value);}
    }
    public T this[int i]
    {
        get{if((uint)i>=(uint)count)Outside();return store[i];}
        set{if((uint)i>=(uint)count)Outside();store[i]=value;}
    }
    static void Outside()=>throw new ArgumentOutOfRangeException("i");
    void Grow(int least)
    {
        var next=Stock<T>.Rent(Math.Max(Math.Max(16,least),store.Length*2));
        Array.Copy(store,next,count);
        Return();store=next;
    }
    void Return()
    {
        if(store.Length>0)Stock<T>.Return(store);
        store=[];
    }
    public void Add(T item)
    {
        if(count==store.Length)Grow(count+1);
        store[count++]=item;
    }
    public void AddRange(ReadOnlySpan<T> items)
    {
        if(count+items.Length>store.Length)Grow(count+items.Length);
        items.CopyTo(store.AsSpan(count));count+=items.Length;
    }
    public void AddRange(IEnumerable<T> items){foreach(var item in items)Add(item);}
    public void EnsureCapacity(int n){if(n>store.Length)Grow(n);}
    public void Clear()=>count=0;
    /// <summary>Empty the list and hand its storage to the next one.</summary>
    public void Release(){count=0;Return();}
    public void TrimExcess(){if(count==0)Return();}
    public T[] ToArray()=>store.AsSpan(0,count).ToArray();
    public void CopyTo(T[] target,int at)=>Array.Copy(store,0,target,at,count);
    public Span<T> Span=>store.AsSpan(0,count);
    internal void SetCount(int n){if(n>store.Length)Grow(n);count=n;}
    public void Reverse()=>store.AsSpan(0,count).Reverse();
    public void RemoveRange(int at,int n){Array.Copy(store,at+n,store,at,count-at-n);count-=n;}
    public void RemoveAt(int at)=>RemoveRange(at,1);
    public Span<T>.Enumerator GetEnumerator()=>Span.GetEnumerator();
    IEnumerator<T> IEnumerable<T>.GetEnumerator(){for(int i=0;i<count;i++)yield return store[i];}
    IEnumerator IEnumerable.GetEnumerator()=>((IEnumerable<T>)this).GetEnumerator();
}
public static class Strips
{
    public static Strip<T> Of<T>(ReadOnlySpan<T> items){var s=new Strip<T>();if(items.Length>0)s.AddRange(items);return s;}
}
/// <summary>The same calls for both kinds of list.</summary>
public static class CollectionsMarshal
{
    public static Span<T> AsSpan<T>(Strip<T> list)=>list.Span;
    public static Span<T> AsSpan<T>(List<T> list)=>System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list);
    public static void SetCount<T>(Strip<T> list,int count)=>list.SetCount(count);
    public static void SetCount<T>(List<T> list,int count)=>System.Runtime.InteropServices.CollectionsMarshal.SetCount(list,count);
}
