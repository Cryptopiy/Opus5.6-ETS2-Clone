using Godot;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static System.MathF;
namespace Kammweg;

/// <summary>Vertex buffers in the engine's own layout, written straight from the lists of a surface.
/// The finished mesh is handed over in one call that the renderer accepts from any thread, so a
/// road sector reaches the graphics card from the worker that has modelled it.</summary>
public sealed partial class Surface
{
    const long Format=(long)(Mesh.ArrayFormat.FormatVertex|Mesh.ArrayFormat.FormatNormal|Mesh.ArrayFormat.FormatTangent|Mesh.ArrayFormat.FormatColor
        |Mesh.ArrayFormat.FormatTexUV|Mesh.ArrayFormat.FormatTexUV2|Mesh.ArrayFormat.FormatIndex),Edition=1L<<35;
    const int Paint=20;
    static ushort Unit(float v)=>(ushort)Math.Clamp(v*65535f,0f,65535f);
    static void Fold(float x,float y,float z,out float a,out float b)
    {
        float s=Abs(x)+Abs(y)+Abs(z);
        x/=s;y/=s;z/=s;
        if(z>=0){a=x;b=y;}
        else{a=(1-Abs(y))*(x>=0?1:-1);b=(1-Abs(x))*(y>=0?1:-1);}
        a=a*.5f+.5f;b=b*.5f+.5f;
    }
    static byte Tone(float v)=>(byte)Math.Clamp(v*255.0,0.0,255.0);
    // Coarser triangle lists over the same vertices. The renderer takes the coarsest one whose error
    // stays below a pixel of the picture it draws, so a mirror asks for less than the windscreen.
    internal Godot.Collections.Array Levels(string label)
    {
        if(Triangles.Count<1200)return null;
        bool brief=Count<=65536;
        long mark=Footprint.Clock();
        using var tool=new ImporterMesh();
        using var a=new Godot.Collections.Array();a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex]=Variant.CreateFrom(Points.Span);a[(int)Mesh.ArrayType.Normal]=Variant.CreateFrom(Normals.Span);
        a[(int)Mesh.ArrayType.TexUV]=Variant.CreateFrom(Tex.Span);a[(int)Mesh.ArrayType.TexUV2]=Variant.CreateFrom(Data.Span);
        a[(int)Mesh.ArrayType.Index]=Variant.CreateFrom(Triangles.Span);
        tool.AddSurface(Mesh.PrimitiveType.Triangles,a);
        tool.GenerateLods(60,25,[]);
        int n=tool.GetSurfaceLodCount(0);
        if(n==0)return null;
        var lods=new Godot.Collections.Array();
        for(int j=0;j<n;j++){
            var ids=tool.GetSurfaceLodIndices(0,j);
            lods.Add(tool.GetSurfaceLodSize(0,j));
            if(brief){
                var small=Stock<ushort>.Rent(ids.Length);
                for(int i=0;i<ids.Length;i++)small[i]=(ushort)ids[i];
                lods.Add(Variant.CreateFrom(MemoryMarshal.AsBytes(small.AsSpan(0,ids.Length))));
                Stock<ushort>.Return(small);
            }else lods.Add(Variant.CreateFrom(MemoryMarshal.AsBytes(ids.AsSpan())));
        }
        Footprint.Tally("levels",mark);
        if(Footprint.On)Footprint.Gain(label.TrimStart().Replace("0","").Replace("1","").Replace("2","").Replace("3","").Replace("4","").Replace("5","").Replace("6","").Replace("7","").Replace("8","").Replace("9",""),
            Triangles.Count/3,tool.GetSurfaceLodIndices(0,n-1).Length/3,System.Diagnostics.Stopwatch.GetElapsedTime(mark).TotalMilliseconds);
        return lods;
    }
    internal Godot.Collections.Dictionary Pack(Material mat,string name,bool tangent,Godot.Collections.Array levels=null)
    {
        const int side=8;
        int n=Count,f=Triangles.Count;
        bool brief=n<=65536;
        // The four optional bytes follow the two coordinate pairs.
        bool extra=Extra.Count==n*4;
        int stride=extra?Paint+4:Paint;
        int bodyLength=n*(12+side),paintLength=n*stride,orderLength=f*(brief?2:4);
        byte[] body=Stock<byte>.Rent(bodyLength),paint=Stock<byte>.Rent(paintLength),order=Stock<byte>.Rent(orderLength);
        float[] axes=null;
        try{
            var points=CollectionsMarshal.AsSpan(Points);var normals=CollectionsMarshal.AsSpan(Normals);
            MemoryMarshal.AsBytes(points).CopyTo(body);
            var lane=MemoryMarshal.Cast<byte,ushort>(body.AsSpan(n*12,n*side));
            int step=side/2;
            for(int i=0,k=0;i<n;i++,k+=step){
                ref readonly var v=ref normals[i];
                Fold(v.X,v.Y,v.Z,out float a,out float b);
                lane[k]=Unit(a);lane[k+1]=Unit(b);
            }
            if(tangent){axes=Stock<float>.Rent(n*4);Tangents(axes);}
            for(int i=0,k=2;i<n;i++,k+=step){
                Vector3 t;bool mirrored=false;
                if(tangent){t=new(axes[i*4],axes[i*4+1],axes[i*4+2]);mirrored=axes[i*4+3]<0;}
                else{
                    // Shaders without a normal map get the same placeholder that the engine would add.
                    ref readonly var v=ref normals[i];
                    t=new Vector3(v.Z,-v.X,v.Y).Cross(v.Normalized()).Normalized();
                }
                Fold(t.X,t.Y,t.Z,out float a,out float b);
                b=Max(b,1/32767f)*.5f+.5f;
                if(mirrored)b=1-b;
                ushort x=Unit(a),y=Unit(b);
                if(x==0&&y==65535)x=65535;
                lane[k]=x;lane[k+1]=y;
            }
            var tints=CollectionsMarshal.AsSpan(Tints);var tex=CollectionsMarshal.AsSpan(Tex);var data=CollectionsMarshal.AsSpan(Data);
            for(int i=0,k=0;i<n;i++,k+=stride){
                ref readonly var c=ref tints[i];
                paint[k]=Tone(c.R);paint[k+1]=Tone(c.G);paint[k+2]=Tone(c.B);paint[k+3]=Tone(c.A);
                var uv=MemoryMarshal.Cast<byte,Vector2>(paint.AsSpan(k+4,16));
                uv[0]=tex[i];uv[1]=data[i];
            }
            if(extra){var bytes=Extra.Span;for(int i=0,k=Paint;i<n;i++,k+=stride)bytes.Slice(i*4,4).CopyTo(paint.AsSpan(k));}
            var ids=CollectionsMarshal.AsSpan(Triangles);
            if(brief){
                var small=MemoryMarshal.Cast<byte,ushort>(order.AsSpan(0,orderLength));
                for(int i=0;i<f;i++)small[i]=(ushort)ids[i];
            }else MemoryMarshal.AsBytes(ids).CopyTo(order);
            Vector3 low=points[0],high=low;
            foreach(ref readonly var p in points){low=low.Min(p);high=high.Max(p);}
            var sheet=new Godot.Collections.Dictionary{
                ["format"]=Format|Edition|(extra?(long)Mesh.ArrayFormat.FormatCustom0:0),
                ["primitive"]=(int)Mesh.PrimitiveType.Triangles,
                ["vertex_data"]=Variant.CreateFrom(body.AsSpan(0,bodyLength)),
                ["vertex_count"]=n,
                ["attribute_data"]=Variant.CreateFrom(paint.AsSpan(0,paintLength)),
                ["index_data"]=Variant.CreateFrom(order.AsSpan(0,orderLength)),
                ["index_count"]=f,
                ["aabb"]=new Aabb(low,high-low),
                ["material"]=mat,["name"]=name};
            if(levels!=null)sheet["lods"]=levels;
            return sheet;
        }finally{
            Stock<byte>.Return(body);Stock<byte>.Return(paint);Stock<byte>.Return(order);
            if(axes!=null)Stock<float>.Return(axes);
        }
    }
}

public sealed partial class Model
{
    static readonly StringName Surfaces="_surfaces";
    /// <summary>Also keep coarser triangle lists, for things seen across a valley or in a mirror.</summary>
    public bool Levels;
    // Broken stone, forged rails and sheet edges have no vertex to spare, the simplifier returns them as they are.
    static bool Whole(string label,string key)=>key is "trickle" or "coach" or "coachcut" or "ribs" or "deck" or "plain" or "glass"||key=="earth"&&label=="Structures"||key=="zinc"&&label=="Fixtures";
    /// <summary>The whole mesh in one call. Safe on a worker as long as nothing else holds the model.</summary>
    ArrayMesh Press(Materials mats,string label)
    {
        long mark=Footprint.Clock();
        var mesh=new ArrayMesh{ResourceName=label};
        using var list=new Godot.Collections.Array();
        var coarse=new System.Collections.Concurrent.ConcurrentDictionary<string,Godot.Collections.Array>();
        if(Levels)System.Threading.Tasks.Parallel.ForEach(Parts,part=>{
            if(!Whole(label,part.Key)&&part.Value.Levels(label+"/"+part.Key) is {} lods)coarse[part.Key]=lods;
        });
        foreach(var (key,s) in Parts)
            if(s.Triangles.Count>0)list.Add(s.Pack(mats[key],key,mats.Bumpy(key),coarse.GetValueOrDefault(key)));
        if(list.Count>0)Larder.Carry(()=>mesh.Set(Surfaces,list));
        Footprint.Tally("meshes",mark);
        return mesh;
    }
    // Local QA only: the packed buffers must equal those of the engine's own conversion.
    internal static int Compared,Differing;
    internal static bool Verify;
    void Compare(ArrayMesh mine,Materials mats,string label)
    {
        if(Compared>600)return;
        var theirs=new ArrayMesh();
        foreach(var (key,s) in Parts)if(s.Triangles.Count>0)s.Upload(theirs,mats[key],mats.Tangents.Contains(key));
        using var a=mine.Get(Surfaces).AsGodotArray();using var b=theirs.Get(Surfaces).AsGodotArray();
        for(int i=0;i<b.Count;i++){
            using var x=a[i].AsGodotDictionary();using var y=b[i].AsGodotDictionary();
            Compared++;
            foreach(var key in y.Keys){
                string field=key.AsString();
                if(field is "material" or "name")continue;
                bool same;string note="";
                if(!x.ContainsKey(key))same=false;
                else if(y[key].VariantType==Variant.Type.PackedByteArray){
                    byte[] p=x[key].AsByteArray(),q=y[key].AsByteArray();
                    int first=p.AsSpan().CommonPrefixLength(q),wrong=0,most=0;
                    for(int k=0;k<Math.Min(p.Length,q.Length);k++)if(p[k]!=q[k]){wrong++;most=Math.Max(most,Math.Abs(p[k]-q[k]));}
                    same=p.Length==q.Length&&wrong==0;note=$" {p.Length}/{q.Length} first {first} bytes {wrong} most {most}";
                }else same=x[key].ToString()==y[key].ToString();
                if(!same&&Differing++<24)GD.Print($"Pack {label}/{i} {field}{note} | {(note==""?x.ContainsKey(key)?x[key]+" against "+y[key]:"absent, "+y[key]:"")}");
            }
        }
    }
}
