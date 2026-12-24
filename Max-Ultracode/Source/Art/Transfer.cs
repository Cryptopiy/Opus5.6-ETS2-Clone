using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.IO;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

/// <summary>Short-range ambient visibility on the actual metalwork. Vertices are indexed by
/// local position and surface normal, so a change of paint, climate or optional equipment
/// cannot invalidate unrelated panels. Glass, lamps and moving gear have their own lighting.</summary>
public sealed class Transfer
{
    readonly Dictionary<ulong,byte> values;
    readonly float step;
    public Transfer(int group,float spacing):this(group.ToString(),spacing){}
    Transfer(string group,float spacing)
    {
        step=spacing;
        var path="res://Textures/contact"+group+".dat";
        if(!Godot.FileAccess.FileExists(path))return;
        var data=Godot.FileAccess.GetFileAsBytes(path);
        if(data.Length==0||data.Length%9!=0)throw new System.Exception("Contact stream "+group+" damaged");
        var ids=MemoryMarshal.Cast<byte,ulong>(data.AsSpan(0,data.Length/9*8));
        values=new(ids.Length);
        for(int i=0;i<ids.Length;i++)values[ids[i]]=data[i+ids.Length*8];
    }
    static ulong Key(Vector3 p,Vector3 n)
    {
        static ulong Fixed(float a)=>(ushort)(int)Round(a*1984);
        static ulong Signed(float x)=>(byte)(int)Round(x*126f);
        n/=Max(.0001f,Abs(n.X)+Abs(n.Y)+Abs(n.Z));
        float a=n.X,b=n.Y;
        if(n.Z<0){
            a=CopySign(1-Abs(n.Y),n.X);
            b=CopySign(1-Abs(n.X),n.Y);
        }
        return Fixed(p.X)|Fixed(p.Y)<<16|Fixed(p.Z)<<32|Signed(a)<<48|Signed(b)<<56;
    }
    static bool Occluder(string tag)=>tag is not ("crystal" or "pictogram" or "glyph" or "lcd" or "documents" or "return0" or "return1" or "windscreen" or "silverprint" or "print" or "waymarks" or "manifest" or "bay_cover" or "marker" or "drl" or "sides" or "lightcover" or "glass" or "glare" or "undercar" or "fleetAO" or "panes" or
        "crest" or "strobe" or "filmglass" or "head_glass" or "mirror" or "rainmask" or "jewel" or "contact_foot");
    static bool Packed(string id)=>id is "motor" or "keycap" or "tpe" or "grates" or "purl" or "checked" or "suit" or "wrapped" or "nappa" or "ash" or "antique" or "milled" or "machined" or "cabmetal" or "gauntlet" or "watch" or "coach" or "coachcut" or "haul" or "deck" or "containersteel" or "exposed" or "shipyard" or "sawn" or "oilcloth" or "webbing" or
        "steel" or "galva" or "lacquer" or "chrome" or "alloy" or "inox" or "poly" or "rubber" or "cloth" or "leather" or "enamel" or "dungaree" or "canvas" or
        "grille" or "curtain" or "silo" or "boards" or "tow_iron" or "enclosure" or "ribs" or "lamp_bowl" or "brushed" or "treadplate";
    static bool Receives(string id)=>Packed(id)||id is "plain" or "iron" or "window" or "reflector" or "black" or "polished" or
        "form" or "slab" or "oak" or "planks" or "pine" or "tread" or "stainless";
    static float Cell(string id,float spacing)=>id switch{
        "coach" or "coachcut" or "ribs"=>spacing*.726f,
        "boards"=>spacing*.473f,
        "cloth"=>spacing*1.41f,
        "curtain"=>spacing*1.55f,
        "deck" or "haul"=>spacing*1.199f,
        _=>spacing
    };
    public Model Light(Model geo,Vector3 offset=default)
    {
        if(values==null)return geo;
        // Every material is a surface of its own, and the table is only read.
        System.Threading.Tasks.Parallel.ForEach(geo.Parts,part=>{
            var (id,s)=part;
            if(!Receives(id)||s.Count==0)return;
            s.Weave(Cell(id,step),id!="motor");
            bool alpha=Packed(id);
            for(int i=0;i<s.Count;i++){
                if(!values.TryGetValue(Key(s.Points[i]+offset,s.Normals[i]),out byte visibility))continue;
                Color t=s.Tints[i];
                float a=visibility*(1/255f);
                if(alpha)t.A=a;
                else{
                    float direct=.44f+.56f*a;
                    t.R*=direct;t.G*=direct;t.B*=direct;
                }
                s.Tints[i]=t;
            }
        });
        return geo;
    }
    const float StreetCell=.141f;
    static string TrafficId(Vehicle kind)=>((char)('A'+(int)kind)).ToString();
    public static void Traffic(Model data,Vehicle kind)
    {
        string id=TrafficId(kind);
        if(!Godot.FileAccess.FileExists("res://Textures/contact"+id+".dat"))return;
        new Transfer(id,StreetCell).Light(data);
    }
    public static Transfer Lorry(Tractor t)=>new((int)t,.093f);
    public static Transfer Semi(Body body)=>new((int)body+3,.138f);

    // Each movable part has its own coordinate interval. A glove does not
    // leave a permanent shadow on the rotating rim, or a cup on an empty tray.
    const float Room=.0304f;
    static Vector3 Rack(int n)=>X*(3.836f*(n%7))+Z*(3.836f*(n/7));
    public static void Study(Model[] cabin,Tractor type,Model[] panels)
    {
        var light=new Transfer(7+(int)type,Room);
        for(int j=0;j<cabin.Length;j++)light.Light(cabin[j],Rack(j));
        foreach(var group in panels)light.Light(group,Rack(0));
    }
    // Offline export. No scripts, geometry or third party ray library are loaded by
    // a player. The game reads only the resulting indexed scalar values.
    sealed class Batch:IDisposable
    {
        readonly BinaryWriter solids,sites;
        readonly HashSet<ulong> ids=[];
        readonly float spacing;
        public Batch(string file,float target)
        {
            solids=new(File.Create(file+".faces"));sites=new(File.Create(file+".points"));
            spacing=target;
        }
        public void Take(Model geo,Vector3 offset=default,bool castOnly=false)
        {
            int before=geo.Faces,old=ids.Count;
            foreach(var (id,s) in geo.Parts){
                if(!Occluder(id)||s.Count==0)continue;
                foreach(int i in s.Triangles){
                    // Lettering is alpha clipped. The rectangular carrier has no
                    // physical shadow. Role is constant across a triangle.
                    if(id=="motor"&&(int)s.Data[i].X is 9 or 10)continue;
                    Vector3 p=s.Points[i]+offset;
                    solids.Write(p.X);solids.Write(p.Y);solids.Write(p.Z);
                }
                if(castOnly||!Receives(id))continue;
                s.Weave(Cell(id,spacing),id!="motor");
                for(int i=0;i<s.Count;i++){
                    var p=s.Points[i]+offset;var n=s.Normals[i];
                    if(n.LengthSquared()<.12f)continue;
                    var address=Key(p,n);
                    if(!ids.Add(address))continue;
                    sites.Write(address);
                    sites.Write(p.X);sites.Write(p.Y);sites.Write(p.Z);
                    sites.Write(n.X);sites.Write(n.Y);sites.Write(n.Z);
                }
            }
            if(!castOnly)GD.Print($"  {before:n0} -> {geo.Faces:n0} faces, {ids.Count-old:n0} probes");
        }
        public void Tyres(float z,float width=.375f,float radius=.517f)
        {
            Model model=new();
            foreach(int i in new[]{-1,1}){
                Vector3 p=V(i*(1.205f-width*.5f),radius,z);
                model["tyre"].Rod(p-X*(width*.5f),p+X*(width*.5f),radius,0x151515,32);
            }
            Take(model,default,true);
        }
        public void Dispose(){sites.Dispose();solids.Dispose();}
    }
    public static void Write(string folder,string parts)
    {
        Directory.CreateDirectory(folder);
        foreach(var kind in Enum.GetValues<Vehicle>()){
            string key=TrafficId(kind);
            if(string.IsNullOrEmpty(parts)||!parts.Contains(key))continue;
            GD.Print("Visibility fleet ",kind);
            using var cast=new Batch(Path.Combine(folder,key),StreetCell);
            cast.Take(new MotorWorks(kind,0).Form());
        }
        for(int i=0;i<=9;i++){
            if(!string.IsNullOrEmpty(parts)&&!parts.Contains(i.ToString()))continue;
            GD.Print("Visibility group ",i);
            using var batch=new Batch(Path.Combine(folder,i.ToString()),i>=7?Room:i<3?.093f:.138f);
            if(i>=7){
                var pieces=Cabin.CutBench((Tractor)(i-7));
                batch.Take(pieces[0],Rack(1),true);
                for(int j=3;j<=4;j++){
                    var rim=new Model();
                    float r=i==7?.221f:i==8?.216f:.228f;
                    var grip=V(r*(j==3?-1:1),0,0);
                    rim["nappa"].Torus(-grip,Z,r,.0195f,87,87,16);
                    batch.Take(rim,Rack(j),true);
                }
                for(int j=0;j<pieces.Length;j++)batch.Take(pieces[j],Rack(j));
            }else if(i<3){
                var g=new Garage();g.Select((Tractor)i);
                g.RoofLamps=true;g.Beacon=true;g.Bar=true;
                var t=Catalog.Vehicle(g.Tractor);
                batch.Take(VehicleArt.TractorFrame(t,g.Tractor),Z*t.Base);
                batch.Take(VehicleArt.Shell(t,g));
                batch.Take(VehicleArt.FrontModules(t,g));
                batch.Tyres(0);
                if(t.Tandem){batch.Tyres(t.Base-.67f,.676f);batch.Tyres(t.Base+.67f,.676f);}
                else batch.Tyres(t.Base,.676f);
            }else{
                var kind=(Body)(i-3);
                Rig.TrailerParts(kind,out var under,out var payload);
                batch.Take(under);batch.Take(payload);
                for(int j=-1;j<=1;j++)batch.Tyres(Catalog.PivotRear[(int)kind]+j*1.325f);
            }
        }
    }
}
