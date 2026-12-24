using Godot;
using System;
using System.Collections.Generic;
using System.Threading;
namespace Kammweg;

/// <summary>Pictures and programs of the last start, requested ahead from the engine's own loader
/// threads while the game registers its materials. The first start only writes the list.
/// Every thread that carries something to the graphics card gets a buffer of the engine as large as
/// its largest load and keeps it until the end. Heavy pictures therefore travel one after another,
/// a dozen side by side would leave most of a gigabyte behind.</summary>
public static class Larder
{
    const string Book="user://larder.txt";
    // Texels of a picture that travels alone.
    const long Heavy=5_000_000;
    static readonly SortedDictionary<string,long> used=new(StringComparer.Ordinal);
    static readonly HashSet<string> asked=[];
    static readonly Queue<string> queue=[],light=[];
    static readonly List<string> lanes=[];
    static int lane=1;
    static string before="",moving="";
    static readonly Lock carrier=new();
    static SemaphoreSlim porters=new(1);
    /// <summary>Local QA only: other numbers of transfers side by side.</summary>
    internal static void Rule(int lanes,int carriers){lane=lanes;porters=new(carriers);}
    public static void Begin()
    {
        if(!Godot.FileAccess.FileExists(Book))return;
        before=Godot.FileAccess.GetFileAsString(Book);
        var large=new List<(long,string)>();
        foreach(string line in before.Split('\n',StringSplitOptions.RemoveEmptyEntries)){
            int cut=line.IndexOf(' ');
            if(cut<1||!long.TryParse(line[..cut],out long size))continue;
            string path=line[(cut+1)..];
            if(!path.StartsWith("res://",StringComparison.Ordinal)||!ResourceLoader.Exists(path))continue;
            if(size>=Heavy)large.Add((size,path));
            else light.Enqueue(path);
        }
        large.Sort((a,b)=>b.Item1.CompareTo(a.Item1));
        foreach(var (_,path) in large)queue.Enqueue(path);
        Pump();
    }
    static bool Travels(string path)=>path!=""&&asked.Contains(path)&&ResourceLoader.LoadThreadedGetStatus(path)==ResourceLoader.ThreadLoadStatus.InProgress;
    // The next heavy picture leaves when the last one has arrived, the light ones travel beside it.
    static void Pump()
    {
        lanes.RemoveAll(x=>!Travels(x));
        while(lanes.Count<lane&&light.TryDequeue(out string next))
            if(!used.ContainsKey(next)&&ResourceLoader.LoadThreadedRequest(next)==Error.Ok){asked.Add(next);lanes.Add(next);}
        if(Travels(moving))return;
        moving="";
        while(queue.TryDequeue(out string path)){
            if(used.ContainsKey(path)||ResourceLoader.LoadThreadedRequest(path)!=Error.Ok)continue;
            asked.Add(path);moving=path;return;
        }
    }
    public static T Take<T>(string path) where T:Resource
    {
        used[path]=0;
        Pump();
        var item=asked.Remove(path)?ResourceLoader.LoadThreadedGet(path) as T:GD.Load<T>(path);
        if(item is Texture2D t)used[path]=(long)t.GetWidth()*t.GetHeight();
        return item;
    }
    /// <summary>Make a large picture out of raw data while no other heavy one is on its way.</summary>
    public static T Alone<T>(Func<T> make)
    {
        // Only the main thread sends the next picture, a worker just waits for its turn.
        if(OS.GetThreadCallerId()==OS.GetMainThreadId())while(Travels(moving))OS.DelayMsec(1);
        lock(carrier)return make();
    }
    /// <summary>Hand a finished mesh over, one at a time.</summary>
    public static void Carry(Action load)
    {
        porters.Wait();
        try{load();}finally{porters.Release();}
    }
    public static void Close()
    {
        queue.Clear();light.Clear();
        foreach(string path in asked)ResourceLoader.LoadThreadedGet(path);
        asked.Clear();
        var text=new System.Text.StringBuilder();
        foreach(var (path,size) in used)text.Append(size).Append(' ').Append(path).Append('\n');
        string now=text.ToString();
        if(now==before)return;
        using var file=Godot.FileAccess.Open(Book,Godot.FileAccess.ModeFlags.Write);
        file?.StoreString(now);
        before=now;
    }
}
