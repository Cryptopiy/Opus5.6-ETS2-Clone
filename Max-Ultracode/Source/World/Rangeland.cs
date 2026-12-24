using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using static Kammweg.Landscape;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
using Codec=Godot.FileAccess.CompressionMode;

namespace Kammweg;

public sealed partial class Streaming
{
    // One lossless packet per road sector. Retain the source triangle ordering used
    // both to seat roadside plants on the soil and to survey the navigation map.
    const string LandBook="res://Textures/country.dat";
    const int LandMark=0x324d574b;
    readonly record struct Country(Model Foothill,Model Back,Model Distant,Model West,Model East);
    Streaming(Route way){route=way;Land=new Landscape(way);}
    Country SurfacePlan(int i)
    {
        var near=Land.Soil(i,1);
        var backdrop=Land.Soil(i,-1);
        var far=Land.Soil(i,2);
        foothills[i]=near["earth"];outer[i]=far["earth"];
        return new(near,backdrop,far,Backwoods(i,-1),Backwoods(i,1));
    }

    static void SavePacket(BinaryWriter w,Country region)
    {
        void Put<T>(Strip<T> list) where T:unmanaged{
            w.Write(list.Count);
            w.Write(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(list)));
        }
        void Store(Model m){
            w.Write(m?.Parts.Count??0);
            if(m==null)return;
            foreach(var pair in m.Parts){
                w.Write(pair.Key);
                var s=pair.Value;
                Put(s.Points);Put(s.Normals);Put(s.Tex);Put(s.Data);Put(s.Tints);Put(s.Triangles);
            }
        }
        Store(region.Foothill);Store(region.Back);Store(region.Distant);Store(region.West);Store(region.East);
    }
    static Country RestorePacket(byte[] bytes,int start,int size,int raw)
    {
        var unpacked=GD.Decompress(bytes.AsSpan(start,size).ToArray(),raw,Codec.Zstd);
        if(unpacked.Length!=raw)throw new InvalidDataException("Sector length");
        using var buffer=new MemoryStream(unpacked,false);
        using var reader=new BinaryReader(buffer);
        void Get<T>(Strip<T> list) where T:unmanaged{
            int n=reader.ReadInt32();
            if(n<0||n>4_000_000)throw new InvalidDataException("Sector channel");
            list.Capacity=n;
            CollectionsMarshal.SetCount(list,n);
            buffer.ReadExactly(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(list)));
        }
        Model ModelData(){
            int count=reader.ReadInt32();
            if(count==0)return null;
            Model m=new();
            for(int i=0;i<count;i++){
                var s=m[reader.ReadString()];
                Get(s.Points);Get(s.Normals);Get(s.Tex);Get(s.Data);Get(s.Tints);Get(s.Triangles);
            }
            return m;
        }
        var result=new Country(ModelData(),ModelData(),ModelData(),ModelData(),ModelData());
        if(buffer.Position!=buffer.Length)throw new InvalidDataException("Trailing sector records");
        return result;
    }

    internal static void RecordLand(Route way,string file)
    {
        var timer=System.Diagnostics.Stopwatch.StartNew();
        var printer=new Streaming(way);
        int[] lengths=new int[Blocks];
        byte[][] data=new byte[Blocks][];
        Parallel.For(0,Blocks,printer.workers,i=>{
            using var stream=new MemoryStream();
            using var record=new BinaryWriter(stream);
            SavePacket(record,printer.SurfacePlan(i));
            lengths[i]=(int)stream.Length;
            data[i]=GD.Compress(stream.ToArray(),Codec.Zstd);
        });
        using var output=new BinaryWriter(File.Create(file));
        output.Write(LandMark);output.Write(Blocks);
        long total=0;
        for(int i=0;i<Blocks;i++){
            int length=data[i].Length;
            if(length<1)throw new InvalidDataException("Sector compression");
            output.Write(lengths[i]);output.Write(length);output.Write(data[i]);total+=lengths[i];
        }
        GD.Print("Distant map ",Blocks," sectors ",total/1048576," -> ",output.BaseStream.Length/1048576," MiB in ",timer.ElapsedMilliseconds," ms");
    }
    Country[] OpenCountry()
    {
        Country[] prepared=new Country[Blocks];
        if(!Godot.FileAccess.FileExists(LandBook)){
            Parallel.For(0,Blocks,workers,i=>prepared[i]=SurfacePlan(i));
            return prepared;
        }
        byte[] source=Godot.FileAccess.GetFileAsBytes(LandBook);
        using var stream=new MemoryStream(source,false);
        using var header=new BinaryReader(stream);
        if(header.ReadInt32()!=LandMark||header.ReadInt32()!=Blocks)throw new InvalidDataException("Country version");
        (int start,int size,int raw)[] entries=new (int,int,int)[Blocks];
        for(int i=0;i<Blocks;i++){
            int raw=header.ReadInt32(),size=header.ReadInt32();
            if(raw is <=0 or >128_000_000 || size<1 || size>stream.Length-stream.Position)
                throw new InvalidDataException("Country table");
            entries[i]=((int)stream.Position,size,raw);
            stream.Position+=size;
        }
        Parallel.For(0,Blocks,workers,i=>{
            var (offset,size,raw)=entries[i];
            var unit=RestorePacket(source,offset,size,raw);
            foothills[i]=unit.Foothill["earth"];outer[i]=unit.Distant["earth"];
            prepared[i]=unit;
        });
        return prepared;
    }

    internal string TerrainWeight()
    {
        long n=0;foreach(var set in new[]{foothills,outer})foreach(var s in set)if(s!=null)n+=s.Points.Capacity*12L+s.Tints.Capacity*16L+s.Normals.Capacity*12L+(s.Tex.Capacity+s.Data.Capacity)*8L+s.Triangles.Capacity*4L;
        return $"{n/1048576} MB";
    }
    // Opposite sides of the route occupy separate volumes. From a normal driving
    // viewpoint one may be completely behind the lens, particularly in mirrors.
    static void Bank(Model dest,Surface src,int sign)
    {
        var s=dest["earth"];
        int n=src.Count/2,f=src.Triangles.Count/2;
        int offset=sign*n,bias=s.Count-offset;
        s.Points.AddRange(CollectionsMarshal.AsSpan(src.Points).Slice(offset,n));
        s.Tex.AddRange(CollectionsMarshal.AsSpan(src.Tex).Slice(offset,n));
        s.Normals.AddRange(CollectionsMarshal.AsSpan(src.Normals).Slice(offset,n));
        s.Data.AddRange(CollectionsMarshal.AsSpan(src.Data).Slice(offset,n));
        s.Tints.AddRange(CollectionsMarshal.AsSpan(src.Tints).Slice(offset,n));
        s.Triangles.EnsureCapacity(s.Triangles.Count+f);
        foreach(var index in CollectionsMarshal.AsSpan(src.Triangles).Slice(sign*f,f))
            s.Triangles.Add(index+bias);
    }

    readonly record struct Upland(string Name,ArrayMesh Mesh,int Valley=-1,float End=0,int Vale=-1);
    // The valley floor of a block makes way for the detailed sector. Where three neighbours in a row
    // are far away, one piece stands in for all of them.
    const int Trio=3;
    readonly MeshInstance3D[] plots=new MeshInstance3D[Blocks],vales=new MeshInstance3D[(Blocks+Trio-1)/Trio];
    void Beyond(int block,bool shown)
    {
        background[block].Visible=shown;
        int g=block/Trio,from=g*Trio,to=Math.Min(from+Trio,Blocks);
        bool all=true;
        for(int i=from;i<to;i++)all&=background[i]!=null&&background[i].Visible;
        if(vales[g]==null)return;
        vales[g].Visible=all;
        for(int i=from;i<to;i++)if(plots[i]!=null)plots[i].Visible=!all;
    }
    // Six sectors at a time on the workers. The scene tree gets finished meshes in the old order.
    (List<Upland>[] Groups,int Trees) PressCountry(Country[] scenery)
    {
        int count=0;
        const int group=6;
        var groups=new List<Upland>[(Blocks+group-1)/group];
        Parallel.For(0,groups.Length,workers,g=>{
            int b=g*group;
            var list=groups[g]=[];
            Model[] mountain=[new(),new()],hills=[new(),new()],woods=[new(),new()];
            var vale=new Model();
            int end=Math.Min(b+group,Blocks);
            for(int i=b;i<end;i++){
                var land=scenery[i];
                // Slopes and forests are never seen closer than a field away. Six hundred metres in one
                // piece cost a third of the draw calls, in the mirrors and in the water as well.
                for(int s=0;s<2;s++){
                    if((s==0?land.West:land.East) is {} grove)foreach(var (key,part) in grove.Parts){
                        System.Threading.Interlocked.Add(ref count,part.Count/8);
                        woods[s][key].Append(part,Transform3D.Identity,Colors.White);
                    }
                    Bank(hills[s],foothills[i],s);
                    Bank(mountain[s],outer[i],s);
                    if((i-b)%Trio!=Trio-1&&i!=end-1)continue;
                    string id=(2*i+s).ToString();
                    list.Add(new("Hills"+id,hills[s].Bake(mats,"Hills"+id,levels:true)));
                    if(woods[s].Faces>0)list.Add(new("Timberline"+id,woods[s].Bake(mats,"Timberline"+id),-1,4630+Block*Trio/2));
                    hills[s]=new();woods[s]=new();
                }
                list.Add(new("Valley"+i,land.Back.Bake(mats,"Valley"+i),i));
                vale.Add(land.Back,Transform3D.Identity);
                if(i%Trio==Trio-1||i==end-1){
                    list.Add(new("Vale"+i/Trio,vale.Bake(mats,"Vale"+i/Trio,levels:true),Vale:i/Trio));
                    vale=new();
                }
                scenery[i]=default;
                // Plot reads positions and tints only. Release all auxiliary arrays
                // now that the immutable GPU copies are complete.
                foreach(var field in new[]{foothills[i],outer[i]}){
                    field.Normals.Clear();field.Normals.TrimExcess();
                    field.Tex.Clear();field.Tex.TrimExcess();
                    field.Data.Clear();field.Data.TrimExcess();
                    field.Triangles.Clear();field.Triangles.TrimExcess();
                }
            }
            for(int s=0;s<2;s++)list.Add(new("Ridges"+(2*b+s),mountain[s].Bake(mats,"Ridges"+(2*b+s))));
        });
        return (groups,count);
    }
    void PopulateCountry((List<Upland>[] Groups,int Trees) country)
    {
        foreach(var list in country.Groups)foreach(var item in list){
            var node=new MeshInstance3D{Name=item.Name,Mesh=item.Mesh,Layers=16,CastShadow=Shadow.Off,LodBias=2};
            if(item.End>0)node.VisibilityRangeEnd=item.End;
            if(item.Vale>=0){node.Visible=false;vales[item.Vale]=node;}
            if(item.Valley<0){root.AddChild(node);continue;}
            var place=new Node3D{Name="Beyond"+item.Valley};
            root.AddChild(place);place.AddChild(node);
            background[item.Valley]=place;plots[item.Valley]=node;
            BeyondBridge(place,item.Valley);
        }
        for(int i=0;i<Blocks;i+=Trio)Beyond(i,true);
        GD.Print("Distant uplands ",country.Trees," trees");
    }
}
