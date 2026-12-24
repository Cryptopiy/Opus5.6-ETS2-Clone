using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
namespace Kammweg;

/// <summary>Optional local command line controls for repeatable drive and render tests.</summary>
public sealed class Options
{
    readonly Dictionary<string,string> flags=new(StringComparer.OrdinalIgnoreCase);
    public Options():this(OS.GetCmdlineUserArgs()){}
    public Options(IEnumerable<string> arguments)
    {
        foreach(string arg in arguments){
            string[] item=arg.TrimStart('-').Split('=',2);
            flags[item[0]]=item.Length>1?item[1]:"1";
        }
    }
    public string Arg(string key,string fallback="")=>flags.GetValueOrDefault(key,fallback);
    public bool Has(string key)=>flags.ContainsKey(key);
    public int Int(string key,int fallback=0)=>int.TryParse(Arg(key),out var n)?n:fallback;
    public float Num(string key,float fallback=0)=>float.TryParse(Arg(key),NumberStyles.Float,CultureInfo.InvariantCulture,out float n)?n:fallback;
    public T EnumOpt<T>(string key,T fallback) where T:struct,Enum=>Enum.TryParse<T>(Arg(key),true,out var e)&&Enum.IsDefined(e)?e:fallback;
}
