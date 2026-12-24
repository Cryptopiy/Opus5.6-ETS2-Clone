using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
using static System.MathF;
using static Kammweg.VehicleArt;
namespace Kammweg;

/// <summary>Extruded twigs, scree and individual blades of grass require finer culling
/// than 200 m streaming blocks. Packed transform rows are sorted into small cells when a
/// sector arrives. Each camera class then receives its own selection: the driver's eye a
/// widened view wedge, the shadow cascades only what can darken that wedge, mirrors and
/// water a coarser subset. Static sectors remain on the CPU until detached by the streamer.</summary>
public sealed partial class Proximity
{
    // Travel and turn of the lens covered by the margins of one selection.
    const float Step=5.5f,Swing=.19f;
    const float Cell=25;
    // Below this sunlight, under rain clouds, no plant leaves a visible shade.
    const float Faint=.36f;
    // Focal lengths in pixels of a 1440 line picture relative to the driver's eye.
    const float ReturnScale=3.4f,WaterScale=24,ShadeScale=4.6f;
    const int Eye=0,Shade=1,Rings=3,Rear=4,Water=5,Dusk=6,Audiences=7;
    static readonly float[] ring=[21,68];
    readonly Node3D root;
    readonly Dictionary<string,Species> kinds=[];
    readonly Dictionary<int,List<Row>> active=[];
    Vector3 focus,aim,sun;
    float field;
    bool changed=true,inside,lit;
    // One selection is computed by a worker while the picture keeps the previous one. The
    // margins above cover the few frames until its batches are handed over species by species.
    const double Handover=1.6;
    Task work;
    bool started;
    readonly List<Row> scope=[];
    readonly Queue<Species> waiting=[];
    readonly System.Diagnostics.Stopwatch clock=new();
    readonly record struct Request(Vector3 Position,Vector3 Sun,Wedge View,Wedge Tail,bool Lit);
    public Proximity(Node3D parent){
        root=new(){Name="Detail"};parent.AddChild(root);
    }
    // Half space pairs through the lens. Both side planes stay exact when the camera is tilted.
    readonly struct Wedge
    {
        readonly Vector3 left,right;
        readonly float l,r;
        readonly bool open;
        public Wedge(Vector3 eye,Basis b,float half)
        {
            open=half>1.5f;
            if(open){left=right=default;l=r=0;return;}
            Vector3 side=b.X.Normalized(),ahead=-b.Z.Normalized();
            left=side*Cos(half)+ahead*Sin(half);right=side*-Cos(half)+ahead*Sin(half);
            l=left.Dot(eye)-Step;r=right.Dot(eye)-Step;
        }
        static float Reach(in Vector3 n,float side,float tall)=>side*Sqrt(Max(0,1-n.Y*n.Y))+tall*Abs(n.Y);
        public bool Sees(in Vector3 p,float side,float tall)
            =>open||left.Dot(p)-l>=-Reach(left,side,tall)&&right.Dot(p)-r>=-Reach(right,side,tall);
        // A body swept down the sunlight, tested against either plane separately.
        public bool Darkens(in Vector3 p,float side,float tall,in Vector3 fall)
            =>open||left.Dot(p)+Max(0,left.Dot(fall))-l>=-Reach(left,side,tall)&&right.Dot(p)+Max(0,right.Dot(fall))-r>=-Reach(right,side,tall);
        public bool Sees(in Aabb box,float pad)
        {
            if(open)return true;
            Vector3 c=box.Position+box.Size*.5f,h=box.Size*.5f;
            return left.Dot(c)-l>=-h.Dot(left.Abs())-pad&&right.Dot(c)-r>=-h.Dot(right.Abs())-pad;
        }
        public bool Darkens(in Aabb box,float pad,in Vector3 fall)
        {
            if(open)return true;
            Vector3 c=box.Position+box.Size*.5f,h=box.Size*.5f;
            return left.Dot(c)+Max(0,left.Dot(fall))-l>=-h.Dot(left.Abs())-pad&&right.Dot(c)+Max(0,right.Dot(fall))-r>=-h.Dot(right.Abs())-pad;
        }
    }
    struct Spot
    {
        public Vector3 P;
        public float Size2,Side,Tall;
        // Position in the eye's batch. Rows keep their slot, so the temporal
        // resolve never compares two different plants after a new selection.
        // Trees show two levels at a time near a border, each keeps a slot of its own.
        public Bin Home,Second;public int Slot,Next;
    }
    readonly record struct Patch(int From,int To,Aabb Box,float Side,float Tall,float Size);
    sealed class Row
    {
        public Species Target;public float[] Data;public Spot[] Spots;public Patch[] Patches;public int Cells;public Aabb Box;public float Pad;
        // Rows live for a minute or two. Fresh arrays for each of them would age into the collector's
        // old generation and be copied twice on the way.
        public void Release()
        {
            Stock<float>.Return(Data);Stock<Spot>.Return(Spots);Stock<Patch>.Return(Patches);
            Data=null;Spots=null;Patches=null;Cells=0;
        }
    }
    sealed class Bin
    {
        MultiMeshInstance3D Instance;
        MultiMesh multi;
        readonly Action<Bin> build;
        readonly bool steady,second;
        readonly List<(Row row,int id)> chosen=[];
        readonly float margin;
        int count;
        float[] table=[];
        Vector3 low,high;
        float side,tall;
        public Bin(Node3D root,string id,Instances.Entry proto,Mesh mesh,Shadow shadows,uint mask,bool steady,bool second=false,Material over=null)
        {
            this.steady=steady;this.second=second;margin=proto.Padding+.35f;
            // Batches appear on the worker, their nodes with the first handover.
            build=b=>{
                b.multi=new(){TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,Mesh=mesh};
                b.Instance=new(){Name=id,Multimesh=b.multi,CastShadow=shadows,Layers=mask,Visible=false,MaterialOverride=over};
                root.AddChild(b.Instance);
            };
        }
        public void Add(Row row,int id)
        {
            ref var s=ref row.Spots[id];
            if(count==0){low=high=s.P;side=s.Side;tall=s.Tall;}
            else{low=low.Min(s.P);high=high.Max(s.P);side=Max(side,s.Side);tall=Max(tall,s.Tall);}
            count++;
            if(steady){chosen.Add((row,id));return;}
            int off=(count-1)*16;
            if(off==table.Length)Array.Resize(ref table,Room(count)*16);
            Array.Copy(row.Data,id*16,table,off,16);
        }
        static int Room(int n)=>Math.Max(16,(n+(n>>1)+15)&~15);
        internal long Room4=>table.Length*4L;
        bool[] taken=[];
        // The renderer rebuilds what it knows of a batch whenever the batch is touched. Most of a new
        // selection equals the last one, so the worker takes its fingerprint and Commit passes over it.
        ulong mark,shown;
        public void Settle()
        {
            Slots();
            mark=count==0?1:Print(MemoryMarshal.AsBytes(table.AsSpan(0,count*16)));
        }
        static ulong Print(ReadOnlySpan<byte> data)
        {
            var words=MemoryMarshal.Cast<byte,ulong>(data);
            ulong h=14695981039346656037ul^(ulong)data.Length;
            foreach(ulong w in words){h=(h^w)*0x9E3779B97F4A7C15ul;h^=h>>29;}
            return h|1;
        }
        void Slots()
        {
            if(!steady||count==0)return;
            if(table.Length<count*16)Array.Resize(ref table,Room(count)*16);
            if(taken.Length<count)taken=new bool[table.Length/16];
            Array.Clear(taken,0,count);
            foreach(var (row,id) in chosen){
                ref var s=ref row.Spots[id];
                ref var home=ref second?ref s.Second:ref s.Home;
                int slot=second?s.Next:s.Slot;
                if(home==this&&slot<count)taken[slot]=true;
                else home=null;
            }
            int free=0;
            foreach(var (row,id) in chosen){
                ref var s=ref row.Spots[id];
                ref var home=ref second?ref s.Second:ref s.Home;
                ref int slot=ref second?ref s.Next:ref s.Slot;
                if(home==null){
                    while(taken[free])free++;
                    home=this;slot=free++;
                }
                Array.Copy(row.Data,id*16,table,slot*16,16);
            }
            chosen.Clear();
        }
        /// <summary>True when the renderer had something to do.</summary>
        public bool Commit()
        {
            if(mark==shown){count=0;return false;}
            shown=mark;
            Show();return true;
        }
        int Show()
        {
            int n=count;
            if(n==0){
                if(Instance!=null&&Instance.Visible)Instance.Visible=false;
                return 0;
            }
            if(Instance==null)build(this);
            int total=table.Length/16;
            var pad=new Vector3(side+margin,tall+margin,side+margin);
            multi.CustomAabb=new(low-pad,high-low+pad*2);
            if(multi.InstanceCount!=total)multi.InstanceCount=total;
            RenderingServer.MultimeshSetBuffer(multi.GetRid(),table);
            multi.VisibleInstanceCount=n;
            if(!Instance.Visible)Instance.Visible=true;
            count=0;
            return n;
        }
        public int Faces
        {
            get{
                int f=0;
                if(multi?.Mesh is ArrayMesh mesh)for(int i=0;i<mesh.GetSurfaceCount();i++)f+=Math.Max(mesh.SurfaceGetArrayIndexLen(i),mesh.SurfaceGetArrayLen(i))/3;
                return f;
            }
        }
    }
    sealed class Species
    {
        public string Key;
        public Instances.Entry Proto;
        public float Radius2,Side,Tall,Haste=1;
        public bool Continuous,Shared,Woven,Always;
        public float[] Angular;
        public readonly List<(Mesh mesh,Shadow cast)> Forms=[];
        public readonly Bin[] Bins=new Bin[Audiences*10];
        public Node3D Root;
        public int LastCaster=-1;
        public bool Fixture=>(Proto.Mask&~Fine)!=0;
        public void Form(Mesh mesh,Shadow cast)
        {
            Forms.Add((mesh,cast));
            if(cast!=Shadow.Off)LastCaster=Forms.Count-1;
            var box=mesh.GetAabb();
            foreach(var p in new[]{box.Position,box.End}){Side=Max(Side,Max(Abs(p.X),Abs(p.Z))*1.2f);Tall=Max(Tall,Abs(p.Y));}
        }
        public int Level(float d,float size2,float scale)
        {
            if(Angular==null)return 0;
            float distance=d/Max(size2,.04f);
            if(Continuous){
                float safe=Max(0,Sqrt(d)-Step);
                distance=safe*safe/Max(size2,.36f);
            }
            distance*=scale;
            int level=0;
            while(level<Angular.Length&&distance>Angular[level])level++;
            return level;
        }
        // Close to the lens a far crown steps aside for the real twigs. Those have no shade in the
        // mirrors, so the crowns that cast it there stay whole.
        static readonly Dictionary<Material,Material> shades=[];
        static Material Whole(Mesh mesh)
        {
            if(mesh.SurfaceGetMaterial(0) is not ShaderMaterial leaf)return null;
            if(shades.TryGetValue(leaf,out var known))return known;
            var copy=(ShaderMaterial)leaf.Duplicate();
            copy.SetShaderParameter(Word.Of("whole"),true);
            var reach=leaf.GetShaderParameter("reach");
            if(reach.VariantType==Variant.Type.Vector4){var r=reach.AsVector4();copy.SetShaderParameter(Word.Of("reach"),new Vector4(0,0,r.Z,r.W));}
            return shades[leaf]=copy;
        }
        public Bin Batch(int audience,int level)
        {
            int slot=audience*10+level;
            if(Bins[slot]!=null)return Bins[slot];
            uint rock=Fixture?Boulder:0;
            var (mesh,cast)=Forms[level];
            return Bins[slot]=audience switch{
                Eye=>new(Root,Key+(level==0?"":"L"+level),Proto,mesh,Shadow.Off,Fine,true,Woven&&(level&1)==1),
                Rear=>new(Root,"Back"+Key+level,Proto,mesh,Shadow.Off,Aside,false),
                Water=>new(Root,"Wave"+Key+level,Proto,mesh,Shadow.Off,Shore,false),
                Dusk=>new(Root,"Dusk"+Key+level,Proto,mesh,Shadow.ShadowsOnly,Aside|Shore,false,over:Whole(mesh)),
                _=>new(Root,"Umbra"+Key+level+"R"+(audience-Shade),Proto,mesh,Shadow.ShadowsOnly,Caster|rock,false)};
        }
    }
    public void Filter(string key,Instances.Entry proto,float radius)
    {
        Species set=new(){Key=key,Proto=proto,Root=root,Radius2=(radius+Step+2)*(radius+Step+2)};
        set.Form(proto.Geometry,proto.Shadow);
        kinds[key]=set;
    }
    // Read the meshoptimizer index chains baked by Godot's importer. A compact
    // vertex buffer per chain avoids distant batches transforming every scan vertex.
    static Mesh Reduced(Mesh original,int index)
    {
        if(original is not ArrayMesh mesh || mesh.GetSurfaceCount()!=1)return null;
        var fields=mesh.Get("_surfaces").AsGodotArray()[0].AsGodotDictionary();
        if(!fields.ContainsKey("lods")||fields["vertex_count"].AsInt32()>=65536)return null;
        var lod=fields["lods"].AsGodotArray();
        if(index*2+1>=lod.Count)return null;
        var bytes=lod[index*2+1].AsByteArray();
        var source=MemoryMarshal.Cast<byte,ushort>(bytes);
        var remap=new int[fields["vertex_count"].AsInt32()];
        Array.Fill(remap,-1);
        var unique=new List<int>();int[] indices=new int[source.Length];
        for(int i=0;i<source.Length;i++){
            int old=source[i];
            if(old>=remap.Length)return null;
            if(remap[old]<0){remap[old]=unique.Count;unique.Add(old);}
            indices[i]=remap[old];
        }
        using var a=mesh.SurfaceGetArrays(0);
        using var dest=new Godot.Collections.Array();
        dest.Resize((int)Mesh.ArrayType.Max);
        T[] Choose<T>(T[] data,int size){
            var output=new T[unique.Count*size];
            for(int i=0;i<unique.Count;i++)Array.Copy(data,unique[i]*size,output,i*size,size);
            return output;
        }
        dest[(int)Mesh.ArrayType.Vertex]=Choose(a[(int)Mesh.ArrayType.Vertex].AsVector3Array(),1);
        dest[(int)Mesh.ArrayType.Normal]=Choose(a[(int)Mesh.ArrayType.Normal].AsVector3Array(),1);
        dest[(int)Mesh.ArrayType.TexUV]=Choose(a[(int)Mesh.ArrayType.TexUV].AsVector2Array(),1);
        if(a[(int)Mesh.ArrayType.Tangent].VariantType!=Variant.Type.Nil)
            dest[(int)Mesh.ArrayType.Tangent]=Choose(a[(int)Mesh.ArrayType.Tangent].AsFloat32Array(),4);
        dest[(int)Mesh.ArrayType.Index]=indices;
        var result=new ArrayMesh();
        result.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,dest);
        result.SurfaceSetMaterial(0,mesh.SurfaceGetMaterial(0));
        return result;
    }
    // Shape changes retain the same foliage vertices, UVs and sway. The different
    // ranges replace subpixel fruit and small boughs, never the outer silhouette.
    public void Geode(string key,Instances entries,float limit=342)
    {
        var entry=entries[key];
        Filter(key,entry,limit);
        var set=kinds[key];
        set.Continuous=true;
        set.Angular=[14*14,35*35];
        for(int i=1;i<=2;i++)set.Form(entries[key+i].Geometry,entry.Shadow);
    }
    public void Sprigs(string key,Instances entries,bool fern)
    {
        var entry=entries[key];
        Filter(key,entry,fern?123:96);
        var set=kinds[key];
        set.Angular=fern?[18*18,49*49]:[15*15,43*43];
        for(int i=1;i<=2;i++)set.Form(entries[key+i].Geometry,i==1?entry.Shadow:Shadow.Off);
    }
    // The full array stays on the terrain for colour and mirror cameras. The
    // cascades draw just the local subset in one batch per species. In particular
    // distant sectors no longer participate in every split after a turn of the head.
    public void Projector(string key,Instances.Entry entry,float reach)
    {
        var set=new Species{Key=key,Proto=entry,Root=root,Radius2=reach*reach,Shared=true};
        set.Form(entry.Geometry,Shadow.On);
        kinds[key]=set;
    }
    public void Orchard(string key,Instances entries)=>Wood(key,entries,126,29,68);
    public void Wood(string key,Instances entries,float distance,float near,float far,bool continuous=false)
    {
        var entry=entries[key];
        Filter(key,entry,distance);
        var set=kinds[key];
        set.Angular=[near*near,far*far];
        set.Continuous=continuous;
        for(int i=1;i<=2;i++)set.Form(entries[key+i].Geometry,entry.Shadow);
    }
    // Broadleaf crowns change from shoots to branches to boughs leaf by leaf. Both sets are
    // drawn across the border. The ranges are those of crownfade.gdshaderinc.
    static readonly float[] Arrive=[0,12,47],Leave=[20,70,1e6f];
    public void Grove(string key,Instances entries,float limit,float haste=1)
    {
        // These two only choose the level for shadows, mirrors and water.
        Wood(key,entries,limit,16/haste,58/haste,true);
        kinds[key].Woven=true;kinds[key].Haste=haste;
    }
    /// <summary>Casts a shade under a closed sky too, where the undergrowth no longer does.</summary>
    public void Rainshade(string key)=>kinds[key].Always=true;
    public void Stone(string key,Instances.Entry proto,bool cliff,float radius=0)
    {
        Filter(key,proto,radius>0?radius:cliff?871:235);
        var set=kinds[key];
        var angles=new List<float>();
        float[] levels=cliff?[14,27,54,132]:[9,17,28,47,83,133,209];
        for(int i=0;i<levels.Length;i++){
            var model=Reduced(proto.Geometry,i);if(model==null)break;
            angles.Add(levels[i]*levels[i]);
            set.Form(model,(i<4||cliff)?proto.Shadow:Shadow.Off);
        }
        set.Angular=angles.ToArray();
    }
    // Sort the rows of one species into cells of 25 m. Runs on the terrain workers.
    static Row Pack(Species kind,Strip<float> source)
    {
        int n=source.Count/16;
        var data=CollectionsMarshal.AsSpan(source);
        var keys=Stock<long>.Rent(n);var order=Stock<int>.Rent(n);
        for(int i=0;i<n;i++){
            order[i]=i;
            keys[i]=((long)Floor(data[i*16+3]/Cell)<<32)^(uint)(int)Floor(data[i*16+11]/Cell);
        }
        if(n>48)Array.Sort(keys,order,0,n);
        int cells=n>0?1:0;
        if(n>48)for(int i=1;i<n;i++)if(keys[i]!=keys[i-1])cells++;
        var row=new Row{Target=kind,Data=Stock<float>.Rent(n*16),Spots=Stock<Spot>.Rent(n),Patches=Stock<Patch>.Rent(cells)};
        int from=0;
        Vector3 low=default,high=default;
        float side=0,tall=0,size=0,pad=0;
        for(int i=0;i<n;i++){
            var a=data.Slice(order[i]*16,16);
            a.CopyTo(row.Data.AsSpan(i*16,16));
            Vector3 p=new(a[3],a[7],a[11]);
            float x=a[0]*a[0]+a[4]*a[4]+a[8]*a[8],y=a[1]*a[1]+a[5]*a[5]+a[9]*a[9],z=a[2]*a[2]+a[6]*a[6]+a[10]*a[10];
            float wide=Sqrt(Max(x,z)),high1=Sqrt(y);
            Spot s=new(){P=p,Size2=x,Side=kind.Side*wide,Tall=kind.Tall*high1};
            // Anything tilted by more than a few degrees is bounded by a sphere.
            if(a[5]<.985f*high1)s.Side=s.Tall=Sqrt(s.Side*s.Side+s.Tall*s.Tall);
            row.Spots[i]=s;
            if(i==from){low=high=p;side=s.Side;tall=s.Tall;size=x;}
            else{low=low.Min(p);high=high.Max(p);side=Max(side,s.Side);tall=Max(tall,s.Tall);size=Max(size,x);}
            if(i==n-1||n>48&&keys[i+1]!=keys[i]){
                row.Patches[row.Cells++]=new(from,i+1,new(low,high-low),side,tall,size);
                pad=Max(pad,side+tall);from=i+1;
            }
        }
        row.Pad=pad;
        row.Box=row.Patches[0].Box;
        for(int i=1;i<row.Cells;i++)row.Box=row.Box.Merge(row.Patches[i].Box);
        Stock<long>.Return(keys);Stock<int>.Return(order);
        return row;
    }
    /// <summary>Worker half of Include. The dictionary of species is complete before the first sector.</summary>
    public void Prepare(Scatter placement)
    {
        foreach(var (id,group) in placement.Groups)
            if(group.Count>0&&kinds.TryGetValue(id,out var kind))placement.Packed[id]=Pack(kind,group);
    }
    /// <summary>The whole group stays in the sector as one batch.</summary>
    public bool Draws(string key)=>!kinds.TryGetValue(key,out var kind)||kind.Shared;
    public bool Include(int block,string key,Scatter placement)
    {
        if(!kinds.TryGetValue(key,out var kind))return false;
        if(!active.TryGetValue(block,out var list))active.Add(block,list=new());
        list.Add(placement.Packed.TryGetValue(key,out var ready)?(Row)ready:Pack(kind,placement.Groups[key]));
        changed=true;
        return !kind.Shared;
    }
    public void Remove(int block)
    {
        if(!active.Remove(block,out var rows))return;
        changed=true;retired.AddRange(rows);
    }
    // Rows of removed sectors. A worker may still read them, so they are emptied before the next selection.
    readonly List<Row> retired=[];
    /// <summary>The lens is thrown about by a crash.</summary>
    public bool Shaken;
    /// <summary>Select for the lens. With a cockpit the coarse set covers only what its mirrors can show.</summary>
    public void Move(Camera3D lens,Atmosphere air,Cabin cockpit=null)
    {
        var position=lens.GlobalPosition;
        RenderingServer.GlobalShaderParameterSet(Word.Of("km_lens"),position);
        var pose=lens.GlobalBasis;
        float half=Atan(Tan(lens.Fov*.5f*M.Deg)*lens.GetViewport().GetVisibleRect().Size.Aspect());
        bool cab=cockpit!=null,sunny=air.Sun.ShadowEnabled&&(air.Time==Hour.Night||air.Sun.LightEnergy>(lit?Faint*.95f:Faint));
        float gone=focus.DistanceSquaredTo(position),turn=aim.Dot(-pose.Z);
        // A cut or a jerk of the head cannot wait for the worker. A worker that is late on the road can: the
        // sectors are built on the same threads, and waiting for them stops the picture for half a second.
        bool cut=!started||cab!=inside||half>field+.19f||gone>Step*Step*7||turn<Cos(Swing)&&!Shaken;
        if(work!=null||waiting.Count>0){
            if(cut)Finish();
            else{Deliver(Handover);return;}
        }
        if(!cut&&!changed&&sunny==lit&&half<=field+.02f&&half>=field-.21f&&gone<Step*Step*.5f
            &&turn>Cos(Swing*.6f)&&sun.Dot(air.LightDir)>.9998f)return;
        focus=position;aim=-pose.Z;field=half;inside=cab;lit=sunny;sun=air.LightDir;changed=false;
        var view=new Wedge(position,pose,half+Swing);
        // Both rear cameras diverge by six degrees from the axis of the cab.
        var tail=cab?new Wedge(cockpit.Looking(0).GlobalPosition.Lerp(cockpit.Looking(1).GlobalPosition,.5f),
            Turned(cockpit.Seat.Basis),.62f+Swing*.5f):new Wedge(position,pose,2);
        scope.Clear();
        foreach(var row in retired)row.Release();
        retired.Clear();
        foreach(var group in active.Values)scope.AddRange(group);
        var request=new Request(position,sun,view,tail,lit);
        if(cut){started=true;Select(request);Queue();Deliver(1e9);}
        else work=Task.Run(()=>Select(request));
    }
    void Queue(){foreach(var kind in kinds.Values)waiting.Enqueue(kind);}
    void Finish(){work?.Wait();Deliver(1e9);}
    // Every audience and level of one species changes in the same frame.
    void Deliver(double budget)
    {
        if(work!=null){
            if(!work.IsCompleted)return;
            work.GetAwaiter().GetResult();work=null;Queue();
        }
        clock.Restart();
        // A changed batch costs the renderer several times what it costs here.
        int changes=0,most=budget>100?int.MaxValue:36;
        while(waiting.Count>0&&changes<most&&clock.Elapsed.TotalMilliseconds<budget)
            foreach(var batch in waiting.Dequeue().Bins)if(batch?.Commit()==true)changes++;
    }
    void Select(Request request)
    {
        var (position,light,view,tail,lit)=request;
        Vector3 fall=-light;
        float low=Max(.13f,light.Y);
        // Trees high above the road reach much further down the light than their own size.
        float Drop(float tall,float y)=>Min((tall*2.4f+Max(0,y-position.Y))/low,Max(320,tall*2.4f/low));
        foreach(var row in scope){
            var kind=row.Target;
            float limit2=kind.Radius2;
            var near=position.Clamp(row.Box.Position,row.Box.End);
            if(near.DistanceSquaredTo(position)>limit2)continue;
            bool rock=kind.Fixture,crown=kind.Shared;
            var spots=row.Spots;
            foreach(ref readonly var patch in row.Patches.AsSpan(0,row.Cells)){
                float gap=position.Clamp(patch.Box.Position,patch.Box.End).DistanceSquaredTo(position);
                if(gap>limit2)continue;
                float pad=patch.Side+patch.Tall;
                Vector3 drop=fall*Drop(patch.Tall,patch.Box.End.Y);
                bool eye=!crown&&view.Sees(patch.Box,pad);
                bool dark=(lit||kind.Always)&&kind.LastCaster>=0&&view.Darkens(patch.Box,pad,drop);
                bool back=rock&&!crown&&tail.Sees(patch.Box,pad);
                bool pool=eye&&rock;
                // Crowns leave no shade on the road under a closed sky, neither ahead nor in a mirror.
                bool dusk=crown&&lit&&gap<190*190;
                if(!(eye||dark||back||dusk))continue;
                for(int i=patch.From;i<patch.To;i++){
                    ref var s=ref spots[i];
                    float dx=s.P.X-position.X,dy=s.P.Y-position.Y,dz=s.P.Z-position.Z;
                    float d=dx*dx+dy*dy+dz*dz;
                    if(d>limit2)continue;
                    float body=Max(s.Side,s.Tall);
                    int level=crown?0:kind.Level(d,s.Size2,1);
                    if(eye&&view.Sees(s.P,s.Side,s.Tall)){
                        if(kind.Woven){
                            float span=Max(.6f,Sqrt(s.Size2))/kind.Haste,range=Sqrt(d),low1=(range-Step)/span,high1=(range+Step)/span;
                            for(int l=0;l<3;l++)if(high1>Arrive[l]&&low1<Leave[l])kind.Batch(Eye,l).Add(row,i);
                        }else kind.Batch(Eye,level).Add(row,i);
                        if(pool&&body*body>d*2e-5f)kind.Batch(Water,kind.Level(d,s.Size2,WaterScale)).Add(row,i);
                    }
                    if(dark&&kind.Forms[level].cast!=Shadow.Off&&body*body>d*1.2e-6f
                        &&view.Darkens(s.P,s.Side,s.Tall,fall*Drop(s.Tall,s.P.Y))){
                        int coarse=crown?0:Math.Min(kind.LastCaster,kind.Level(d,s.Size2,ShadeScale));
                        kind.Batch(Shade+(d<ring[0]*ring[0]?0:d<ring[1]*ring[1]?1:2),coarse).Add(row,i);
                    }
                    // In the small glass the picture of a broadleaf tree is enough from forty metres on.
                    if(back&&body*body>d*2.4e-6f&&(!kind.Woven||d*kind.Haste*kind.Haste<1600*Max(.36f,s.Size2))
                        &&tail.Sees(s.P,s.Side,s.Tall))kind.Batch(Rear,kind.Level(d,s.Size2,ReturnScale)).Add(row,i);
                    if(dusk&&d<190*190)kind.Batch(Dusk,0).Add(row,i);
                }
            }
        }
        foreach(var kind in kinds.Values)foreach(var batch in kind.Bins)batch?.Settle();
    }
    static Basis Turned(Basis b)=>new(-b.X,b.Y,-b.Z);
}
