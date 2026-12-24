using Godot;
using System;
using System.Collections.Concurrent;
namespace Kammweg;

/// <summary>Names of shader values and nodes. A bare string becomes a new engine object at every call,
/// with an entry in the engine's register and a finalizer. A hundred of them in each frame cost
/// little on the spot, but the next collection stops the picture to clear them all away.</summary>
public static class Word
{
    static readonly ConcurrentDictionary<string,StringName> known=new(StringComparer.Ordinal);
    public static StringName Of(string text)=>known.TryGetValue(text,out var name)?name:known.GetOrAdd(text,static t=>new StringName(t));
}
