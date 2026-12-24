using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Metal, glass and freight of the two vehicles after the first touch. The meshes are cut
/// into sheets, small parts and pieces on worker threads while the loading page of the proving
/// lane is shown, and every shader is drawn once behind that page. During the crash the vertices
/// are bent in the video memory by <see cref="Press"/>, pieces with broken mounts leave as rigid
/// bodies.</summary>
public sealed class Wreckage
{
    sealed class Source
    {
        public string Name;public Node3D Parent;public MeshInstance3D Node;public Host Host;public Transform3D Place,Local;
        public uint Layers;public GeometryInstance3D.ShadowCastingSetting Shadow;
        public List<Blank> Blanks=[];public List<Material> Mats=[];public Func<Model> Make;
        public List<Panel> Result=[];public bool Cabin;
    }
    sealed class Panel
    {
        public MeshInstance3D Node;public ArrayMesh Mesh;public Source From;public int Piece;public Host Host;
        public readonly List<Press.Sheet> Sheets=[];public Vector3 Low=V(99,99,99),High=V(-99,-99,-99);
        public bool Frozen,Halo,Bulb;public float On=1;
    }
    /// <summary>All of the work for one unit. The worker threads only see this object, so a unit
    /// which is exchanged in the middle of it is simply forgotten.</summary>
    sealed class Order
    {
        public TruckSpec truck;public Garage trim;public Body load;public Vector3 eye;
        public Breakage broken;public Seams seams;public Tarpaulin tarp;public Rigging lash;public Laminate pane;
        public readonly CancellationTokenSource stop=new();public int finished;
        /// <summary>A second car which has just touched the block, for the walk-through behind the page.</summary>
        public Dynamics dress;
        byte[] canvasNet;
        public void Rehearse(Dynamics sim)
        {
            // The code of the first frames is compiled now and not at the block.
            foreach(var type in new[]{typeof(Wreckage),typeof(Press),typeof(ImpactSite),typeof(SoundStage),typeof(Cabin),typeof(Rig),typeof(Fabric),typeof(Rigging),typeof(Lashings),
                typeof(Stakes),typeof(Tarpaulin),typeof(Laminate),typeof(Loot),typeof(Breakage),typeof(Shape),typeof(Hull),typeof(Wreck),typeof(Chunk),typeof(Dynamics)})Compile(type);
            var s=new Shape();var b=new Breakage(truck,trim.Tractor);
            foreach(var p in b.Parts.Values){p.Low=V(-.4f,.6f,truck.Front);p.High=V(.3f,1.1f,truck.Front+.2f);}
            for(int i=0;i<900&&!sim.Impacted;i++)sim.Tick(1/60f,default,0,0,new(0,100));
            for(int i=0;i<900&&!dress.Impacted;i++)dress.Tick(1/60f,default,0,0,new(0,100));
            var glass=new Laminate(truck,trim.Tractor);var cloth=load==Body.Curtain?new Tarpaulin(Catalog.Tail[0]):null;
            Rigging ropes=load==Body.Lowbed?new Lashings():load==Body.Curtain?new Stakes(Catalog.Tail[0]):null;
            for(int i=0;i<150&&sim.Impacted;i++){
                sim.Tick(1/60f,default,0,0,new(0,100));
                s.Take(sim.Wreck,truck,eye);b.Step(s);glass.Step(s,1/60f,Vector3.Zero);
                if(ropes!=null){if(!ropes.Loose)ropes.Start(sim.Wreck);ropes.Step(sim.Wreck,1/60f,Vector3.Zero);}
                if(cloth==null)continue;
                if(!cloth.Loose)cloth.Start(sim.Wreck);
                cloth.Step(sim.Wreck,1/60f,Vector3.Zero,p=>s.Bend(Host.Trailer,p,0,out _),ropes as Stakes,i=>b.Parts[Piece.Slat+i].Body!=null);
            }
        }
        void Compile(Type type)
        {
            const System.Reflection.BindingFlags all=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.DeclaredOnly;
            foreach(var m in type.GetMethods(all)){
                if(stop.IsCancellationRequested)return;
                if(!m.IsAbstract&&!m.ContainsGenericParameters)System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle);
            }
            // Local functions and lambdas live in classes of their own.
            foreach(var inner in type.GetNestedTypes(System.Reflection.BindingFlags.NonPublic))if(!inner.ContainsGenericParameters&&inner.Name.StartsWith('<'))Compile(inner);
        }
        float Spacing(Vector3 p,Source s)
        {
            if(s.Host==Host.Interior)return p.Z<truck.Front+.85f?.17f:p.Z<truck.Front+1.6f?.32f:9;
            // The boards stay straight, only the splintered break is fine.
            if(s.Name=="Stakes")return Stakes.Break(p,Catalog.Tail[0]-.123f)<.13f?.014f:Abs(p.X)>Stakes.X0+.0125f||Abs(p.X)<Stakes.X0-.0125f?.24f:9;
            if(s.Host==Host.Trailer)return p.Z<.1f?.14f:Abs(p.X)<1.05f?9:p.Z<1.5f?.4f:1.2f;
            if(s.Host==Host.Freight)return 9;
            if(s.Name=="Nose")return Max(.017f,Min(.062f,broken.Rim(p)*.45f));
            float z=p.Z-(truck.Front-.11f);
            return z<1.3f?.064f:z<2.6f?.13f:Abs(p.X)>.95f?.34f:9;
        }
        // Runs on a worker thread. Meshes may be filled there, only the scene tree is off limits.
        public void Cut(Source s)
        {
            if(s.Make!=null){
                var m=s.Make();
                foreach(var (key,part) in m.Parts){
                    if(part.Triangles.Count==0)continue;
                    if(s.Name!="Stakes")part.Weave(.09f);
                    s.Blanks.Add(Blank.From(key,part));
                }
            }
            var sets=new List<Swatch>[s.Blanks.Count];
            for(int i=0;i<sets.Length;i++){
                if(stop.IsCancellationRequested)return;
                sets[i]=Cutting.Run(s.Blanks[i],i,s.Place,p=>Spacing(p,s),(in Cutting.Item t,string m)=>seams.Sort(s.Name,t,m),
                    (m,id,list)=>seams.Tear(s.Name,m,id,list),c=>seams.Mount(s.Name,c));
            }
            var pieces=new SortedDictionary<(int piece,bool halo),Panel>();
            var canvas=new List<Swatch>();
            foreach(var set in sets)canvas.AddRange(set.FindAll(c=>c.Piece>=Piece.Canvas));
            if(canvas.Count>0)sets=[..sets,[Join(canvas,out canvasNet)]];
            foreach(var set in sets)foreach(var cut in set){
                if(cut.Piece==Piece.Gone||cut.Piece>Piece.Canvas||cut.I.Length==0||cut.Piece==Piece.Canvas&&cut.Source>=0)continue;
                var key=(cut.Piece,cut.Material=="glare");
                if(!pieces.TryGetValue(key,out var panel)){
                    pieces[key]=panel=new(){From=s,Piece=cut.Piece,Halo=key.Item2,Host=cut.Piece==Piece.Stay||cut.Piece==Piece.Webbing?Host.Trailer:s.Host,Mesh=new ArrayMesh{ResourceName=s.Name+cut.Piece}};
                    s.Result.Add(panel);
                }
                panel.Bulb|=cut.Material is "lamps" or "drl" or "left" or "right" or "lamp_bowl" or "sides" or "rear" or "flash";
                Fill(panel,cut);
            }
            s.Blanks.Clear();
        }
        // The sheets of both curtains in one mesh. Every vertex hangs on four points of its own sheet.
        Swatch Join(List<Swatch> parts,out byte[] laces)
        {
            int n=0,m=0;foreach(var p in parts){n+=p.Count;m+=p.I.Length;}
            var o=new Swatch{Material=parts[0].Material,Piece=Piece.Canvas,Source=-1,P=new Vector3[n],N=new Vector3[n],A=new Vector2[n],B=new Vector2[n],C=new Color[n],T=[],I=new int[m],
                Rest=new Vector3[n],Anchor=new Vector3[n],Axis=new Vector3[n],Hold=new Grip[n]};
            var net=new uint[8*n];int at=0,k=0;
            foreach(var p in parts){
                p.P.CopyTo(o.P,at);p.N.CopyTo(o.N,at);p.A.CopyTo(o.A,at);p.B.CopyTo(o.B,at);p.C.CopyTo(o.C,at);p.Rest.CopyTo(o.Rest,at);
                int side=(p.Piece-Piece.Canvas)/64,sheet=(p.Piece-Piece.Canvas)%64;
                for(int i=0;i<p.Count;i++)Lace(net.AsSpan(8*(at+i),8),side,sheet,p.Rest[i],p.Rest[i],p.N[i],1-tarp.Rim(side,sheet,p.Rest[i])/.034f);
                foreach(int i in p.I)o.I[k++]=at+i;
                at+=p.Count;
            }
            laces=System.Runtime.InteropServices.MemoryMarshal.AsBytes(net.AsSpan()).ToArray();
            return o;
        }
        void Lace(Span<uint> to,int side,int sheet,Vector3 place,Vector3 hub,Vector3 normal,float rim)
        {
            var (a,b,c,d,u,v,off)=tarp.Bind(side,sheet,hub);int first=side==0?0:tarp.Sides[0].Points;float s=side==0?-1:1;
            var l=place-hub;
            Press.Lace(to,a+first,b+first,c+first,d+first,u,v,off+l.X*s,l.Z,l.Y,V(normal.Z,normal.Y,normal.X*s),Max(0,rim));
        }
        byte[] Webs(Swatch s)
        {
            var net=new uint[8*s.Count];int first=tarp==null?0:tarp.Sides[0].Points+tarp.Sides[1].Points;
            for(int i=0;i<s.Count;i++){
                bool band=s.Material=="webbing";var hub=band||lash.Bars?s.Rest[i]:s.Anchor[i];
                var (a,b,c,d,u,v,mid)=lash.Bind(hub);
                var (along,across)=lash.Axes(a);var normal=along.Cross(across).Normalized();across=normal.Cross(along);
                var l=s.Rest[i]-mid;if(band)l-=across*l.Dot(across);else u=.5f;
                Press.Lace(net.AsSpan(8*i,8),a+first,b+first,c+first,d+first,u,v,l.Dot(normal),l.Dot(across),band?0:l.Dot(along),V(s.N[i].Dot(across),s.N[i].Dot(along),s.N[i].Dot(normal)));
            }
            return System.Runtime.InteropServices.MemoryMarshal.AsBytes(net.AsSpan()).ToArray();
        }
        byte[] Straps(Swatch s)
        {
            var net=new uint[8*s.Count];
            for(int i=0;i<s.Count;i++){
                var hub=s.Anchor[i];int side=hub.X<0?0:1;
                Lace(net.AsSpan(8*i,8),side,tarp.Find(side,hub),s.Rest[i],hub,s.N[i],0);
            }
            return System.Runtime.InteropServices.MemoryMarshal.AsBytes(net.AsSpan()).ToArray();
        }
        void Fill(Panel panel,Swatch s)
        {
            using var a=new Godot.Collections.Array();a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex]=s.P;a[(int)Mesh.ArrayType.Normal]=s.N;
            if(s.T.Length>0)a[(int)Mesh.ArrayType.Tangent]=s.T;
            if(s.A.Length>0)a[(int)Mesh.ArrayType.TexUV]=s.A;
            if(s.B.Length>0)a[(int)Mesh.ArrayType.TexUV2]=s.B;
            if(s.C.Length>0)a[(int)Mesh.ArrayType.Color]=s.C;
            a[(int)Mesh.ArrayType.Index]=s.I;
            var flags=Mesh.ArrayFormat.FlagUseStorageBuffer;
            bool sheet=Pressed(s.Material);
            // The mask is moulded plastic, only its outer skin is painted.
            if(s.Piece is >=Piece.Mask and <Piece.Mask+Piece.Masks&&s.Material is "coach" or "coachcut"&&s.C.Length>0){
                var c=s.C;for(int i=0;i<c.Length;i++)if(s.N[i].Z>.3f)c[i]=new Color(0,0,0,Max(.5f,c[i].A));
                a[(int)Mesh.ArrayType.Color]=c;
            }
            if(sheet){
                // Place on the undamaged part for the pattern of the paint, and the lost length.
                var more=new float[4*s.Count];
                for(int i=0;i<s.Count;i++){more[4*i]=s.P[i].X;more[4*i+1]=s.P[i].Y;more[4*i+2]=s.P[i].Z;}
                a[(int)Mesh.ArrayType.Custom0]=more;
                flags|=(Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat<<(int)Mesh.ArrayFormat.FormatCustom0Shift);
            }
            panel.Mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a,null,null,flags);
            int k=panel.Mesh.GetSurfaceCount()-1;
            panel.Mesh.SurfaceSetName(k,s.Material);
            float near=99,wide=0;
            foreach(var r in s.Rest){near=Min(near,r.Z);wide=Max(wide,Abs(r.X));panel.Low=panel.Low.Min(r);panel.High=panel.High.Max(r);}
            panel.Sheets.Add(new(){Mesh=panel.Mesh,Surface=k,Count=s.Count,Host=panel.Host,
                Rest=s.Piece==Piece.Canvas?canvasNet:s.Piece==Piece.Belts?Straps(s):s.Piece==Piece.Webbing?Webs(s):Press.Describe(s),
                Back=panel.From.Place.AffineInverse(),Near=near,Wide=wide});
        }
        static bool Pressed(string material)=>material is "coach" or "coachcut" or "haul" or "deck" or "tow_iron" or "enclosure" or "ribs" or "brushed" or "curtain" or "silo" or "containersteel";
    }
    Order order;
    readonly Rig rig;readonly Materials mats;
    readonly List<Panel> panels=[];List<Source> sources=[];
    readonly Dictionary<string,Material> twins=[];
    readonly Shape shape=new();
    Press press;Wreck wreck;Node3D cabin;
    TruckSpec truck=>order.truck;Body load=>order.load;Vector3 eye=>order.eye;
    Breakage broken=>order.broken;Tarpaulin tarp=>order.tarp;Rigging lash=>order.lash;Laminate pane=>order.pane;
    readonly Transform3D[] stowed=new Transform3D[12];
    MeshInstance3D[] reels=[];
    public bool Ready {get;private set;}
    public bool Active {get;private set;}
    /// <summary>Share of the preparation which is done, for the loading page.</summary>
    public float Progress {get;private set;}
    public string Doing {get;private set;}="";
    public bool Busy=>stage!=Stage.Idle&&!Ready;
    enum Stage{Idle,Read,Cut,Mount,Show}
    Stage stage;int next,shown;
    Task[] work=[];
    /// <summary>What burst since the last frame: 0 screen, 1 and 2 side windows, and plates of the mask.</summary>
    public readonly List<(int Piece,Vector3 At,Vector3 Half,Vector3 Speed)> Bursts=[];
    public Wreckage(Rig owner,Materials library){rig=owner;mats=library;}

    static Transform3D Chain(Node3D node,Node3D stop)
    {
        var t=Transform3D.Identity;
        for(Node n=node;n!=stop&&n is Node3D s;n=n.GetParent())t=s.Transform*t;
        return t;
    }
    Transform3D CabRest=>new(Basis.Identity,-Z*truck.Base);

    // ---- preparation ----------------------------------------------------------------------
    // Parts of the interior which move by themselves are carried along by the cabin.
    static readonly HashSet<string> Room=["CabLining","RightDoor","LeftDoor","Bunk","Seats","RoofStowage","Footwell","Passenger","CabAccessories"];
    /// <summary>One slice of the preparation. Reading a mesh and mounting a panel belong to the main
    /// thread and are spread over frames, the long work runs beside it.</summary>
    public void Prepare(Dynamics car,Garage unit,Node3D interior,Vector3 driver,bool wait)
    {
        if(Ready)return;
        var slice=Stopwatch.StartNew();
        if(stage==Stage.Idle)Collect(car,unit,interior,driver);
        while(stage==Stage.Read&&(wait||slice.ElapsedMilliseconds<9)){
            if(next>=sources.Count){stage=Stage.Cut;break;}
            var s=sources[next++];Read(s);
            var o=order;
            work[next-1]=Task.Run(()=>{o.Cut(s);Interlocked.Increment(ref o.finished);});
        }
        if(wait&&stage is Stage.Read or Stage.Cut)try{if(wait)Task.WaitAll(work);}catch(AggregateException e){Fail(e);return;}
        if(stage==Stage.Cut&&Array.TrueForAll(work,t=>t==null||t.IsCompleted)){
            foreach(var t in work)if(t?.IsFaulted==true){Fail(t.Exception);return;}
            stage=Stage.Mount;next=0;
        }
        while(stage==Stage.Mount&&(wait||slice.ElapsedMilliseconds<9)){
            if(next>=sources.Count){Finish();break;}
            Mount(sources[next++]);
        }
        Doing=stage switch{Stage.Read=>"Чтение моделей",Stage.Cut=>"Раскрой металла",Stage.Mount=>"Сборка деталей",_=>"Прогрев эффектов"};
        Progress=stage switch{Stage.Read=>.12f*next/Math.Max(1,sources.Count),
            Stage.Cut=>.12f+.55f*order.finished/Math.Max(1,work.Length),Stage.Mount=>.67f+.15f*next/Math.Max(1,sources.Count),
            _=>.82f+.18f*Sat(shown/(float)Rehearsal)};
    }
    static void Fail(Exception e){GD.PrintErr("Wreckage: ",e);}
    ulong begun;
    void Collect(Dynamics car,Garage unit,Node3D interior,Vector3 driver)
    {
        begun=Time.GetTicksMsec();
        var o=order=new Order{truck=car.Truck,trim=unit.Clone(),load=unit.Trailer,eye=driver,broken=new(car.Truck,unit.Tractor),pane=new(car.Truck,unit.Tractor)};
        o.tarp=o.load==Body.Curtain?new(Catalog.Tail[0]):null;o.lash=o.load==Body.Lowbed?new Lashings():o.load==Body.Curtain?new Stakes(Catalog.Tail[0]):null;
        if(o.tarp!=null){o.broken.Torn=o.tarp.Torn;((Stakes)o.lash).Torn=o.tarp.Torn;}
        o.seams=new(o.broken,o.truck,unit.Tractor,o.load,o.tarp);cabin=interior;
        press??=new();
        sources=[];next=shown=0;
        void Take(Node root,Host host,Node3D top,Transform3D head,bool room=false)
        {
            foreach(Node child in root.GetChildren()){
                if(child.Name=="Driver"||child is Viewport||child.IsQueuedForDeletion())continue;
                if(rig.Axles.Owns(child)||rig.Bogie.Owns(child))continue;
                string name=child.Name;
                if(child==rig.Cargo){Take(child,load==Body.Curtain?Host.Trailer:Host.Freight,top,head);continue;}
                if(room&&!Room.Contains(name)||name=="AirLines")continue;
                if(child is MeshInstance3D m&&m.Mesh is ArrayMesh)
                    sources.Add(new(){Name=name,Parent=room?rig.Bulkhead:m.GetParent<Node3D>(),Node=m,Host=host,Place=head*Chain(m,top),
                        Local=room?new Transform3D(Basis.Identity,eye)*Chain(m,top):m.Transform,Layers=m.Layers,Shadow=m.CastShadow,Cabin=room});
                Take(child,host,top,head,room);
            }
        }
        void Add(string name,Node3D parent,Host host,Transform3D place,Func<Model> make,bool shadow=true,uint layer=VehicleArt.Outside)=>sources.Add(new(){Name=name,Parent=parent,Host=host,
            Place=place,Local=Transform3D.Identity,Layers=layer,Make=make,Shadow=shadow?GeometryInstance3D.ShadowCastingSetting.On:GeometryInstance3D.ShadowCastingSetting.Off});
        Take(rig.Frame,Host.Frame,rig.TractorNode,Transform3D.Identity);
        Take(rig.Bulkhead,Host.Cab,rig.Bulkhead,CabRest);
        var t=truck;var type=unit.Tractor;
        if(load==Body.Container)Add("Hold",rig.LoadNode,Host.Freight,Transform3D.Identity,()=>VehicleArt.Hold(Catalog.Tail[2]),false,VehicleArt.Load);
        if(load==Body.Curtain)Add("Stakes",rig.LoadNode,Host.Trailer,Transform3D.Identity,()=>VehicleArt.Racks(Catalog.Tail[0]),false,VehicleArt.Load);
        if(load==Body.Curtain)Add("Backing",rig.LoadNode,Host.Trailer,Transform3D.Identity,()=>VehicleArt.Backing(),false,VehicleArt.Load);
        Add("Coolers",rig.Frame,Host.Frame,Transform3D.Identity,()=>VehicleArt.Coolers(t,type),false);
        Add("Firewall",rig.Bulkhead,Host.Cab,CabRest,()=>VehicleArt.Firewall(t,type));
        Add("Lining",rig.Bulkhead,Host.Cab,CabRest,()=>VehicleArt.Lining(t,type),false);
        if(cabin!=null)Take(cabin,Host.Interior,cabin,CabRest*new Transform3D(Basis.Identity,eye),true);
        Take(rig.LoadNode,Host.Trailer,rig.LoadNode,Transform3D.Identity);
        work=new Task[sources.Count+1];
        // The solver runs once in secret. Its code is compiled before the moment when it matters.
        var stunt=car.Stunt();o.dress=car.Stunt();
        work[^1]=Task.Run(()=>{o.Rehearse(stunt);Interlocked.Increment(ref o.finished);});
        stage=Stage.Read;
    }
    void Read(Source s)
    {
        if(s.Node==null)return;
        var mesh=(ArrayMesh)s.Node.Mesh;
        for(int k=0;k<mesh.GetSurfaceCount();k++){
            using var a=mesh.SurfaceGetArrays(k);
            var mat=s.Node.GetSurfaceOverrideMaterial(k)??mesh.SurfaceGetMaterial(k);
            string name=mesh.SurfaceGetName(k);
            if(name==""&&mat!=null)name=mat.ResourceName;
            s.Blanks.Add(new(){Material=name,P=a[(int)Mesh.ArrayType.Vertex].AsVector3Array(),N=a[(int)Mesh.ArrayType.Normal].AsVector3Array(),
                A=a[(int)Mesh.ArrayType.TexUV].AsVector2Array(),B=a[(int)Mesh.ArrayType.TexUV2].AsVector2Array(),C=a[(int)Mesh.ArrayType.Color].AsColorArray(),
                T=a[(int)Mesh.ArrayType.Tangent].AsFloat32Array(),I=a[(int)Mesh.ArrayType.Index].AsInt32Array()});
            s.Mats.Add(Twin(name,mat));
        }
    }
    // The pressed sheet draws its cracks and scratches in a shader of its own, the undamaged
    // vehicles on the road do not pay for it.
    static readonly Dictionary<string,string> Creased=new(){["coach"]="coachwreck",["curtain"]="curtainwreck",["emit"]="emitwreck",["lamp_bowl"]="lampwreck",["silo"]="silowreck",["corten"]="cortenwreck",["undercar"]="undercarwreck"};
    Material Twin(string name,Material mat)
    {
        if(mat is not ShaderMaterial m||m.Shader==null)return mat;
        string file=System.IO.Path.GetFileNameWithoutExtension(m.Shader.ResourcePath);
        if(!Creased.TryGetValue(file,out var other))return mat;
        if(twins.TryGetValue(name,out var t))return t;
        var twin=new ShaderMaterial{Shader=GD.Load<Shader>("res://Shaders/"+other+".gdshader"),ResourceName=name};
        twins[name]=twin;originals[twin]=m;Match(twin,m);
        if(other is "coachwreck" or "silowreck" or "cortenwreck")twin.SetShaderParameter("lattice",lattice??=Nodes());
        if(other=="emitwreck")bulbs.Add((twin,m));
        if(other=="silowreck")steel=(twin,m);
        if(other=="undercarwreck")shade=twin;
        return twin;
    }
    ImageTexture3D lattice;
    static ImageTexture3D Nodes()
    {
        var slices=new Godot.Collections.Array<Image>();
        for(int k=0;k<Fold.Nk;k++){
            var raw=new byte[Fold.Ni*Fold.Ni*4];Buffer.BlockCopy(Fold.Net,k*raw.Length,raw,0,raw.Length);
            slices.Add(Image.CreateFromData(Fold.Ni,Fold.Ni,false,Image.Format.Rf,raw));
        }
        var t=new ImageTexture3D();t.Create(Image.Format.Rf,Fold.Ni,Fold.Ni,Fold.Nk,false,slices);return t;
    }
    readonly Dictionary<ShaderMaterial,ShaderMaterial> originals=[];
    readonly List<(ShaderMaterial twin,ShaderMaterial from)> bulbs=[];
    static readonly StringName Glowing="alive",Lit="lit";
    // The tank keeps mirroring its surroundings, the views are renewed every frame.
    (ShaderMaterial twin,ShaderMaterial from) steel;ShaderMaterial shade;
    static readonly StringName[] Mirrored=["filmed","to_back","to_right","to_front","to_left"];
    readonly float[] lamps=[1,1],dying=new float[2];
    /// <summary>Light left in the lamps of one side, 0 left and 1 right. A crushed lamp flickers out.</summary>
    public float Lamp(int side)=>Active?lamps[side]:1;
    void Bulbs(float dt)
    {
        foreach(var (twin,m) in bulbs)twin.SetShaderParameter(Lit,m.GetShaderParameter(Lit));
        if(load==Body.Tanker&&steel.twin!=null)foreach(var name in Mirrored)steel.twin.SetShaderParameter(name,steel.from.GetShaderParameter(name));
        for(int i=0;i<2;i++){
            var s=broken.Parts[Piece.Mask+i];var c=broken.Cells[i];
            float press=wreck.Body.Face.Sample(c.X,c.Y),rub=(i==0?wreck.Body.Left:wreck.Body.Right).Sample(truck.Front+.25f,c.Y);
            if(dying[i]==0&&(s.Body!=null||press>.12f||rub>.05f))dying[i]=.0001f;
            if(dying[i]==0)continue;
            dying[i]+=dt;
            lamps[i]=dying[i]>.34f?0:Hash((int)(dying[i]*70)*13+i*7)>.45f?.75f:.08f;
        }
        foreach(var p in panels){
            int side=p.Piece==Piece.Mask?0:p.Piece==Piece.Mask+1?1:-1;
            float on=side>=0?lamps[side]:p.Frozen?0:1;
            if(p.Halo)p.Node.Visible=on>.5f;
            else if(p.Bulb&&p.On!=on){p.On=on;p.Node.SetInstanceShaderParameter(Glowing,on);}
        }
    }
    static void Match(ShaderMaterial to,ShaderMaterial from)
    {
        foreach(var u in from.Shader.GetShaderUniformList()){
            string name=u.AsGodotDictionary()["name"].AsString();
            to.SetShaderParameter(name,from.GetShaderParameter(name));
        }
    }
    static readonly StringName Home="berth",Plane="brow";
    void Mount(Source s)
    {
        foreach(var p in s.Result){
            for(int k=0;k<p.Mesh.GetSurfaceCount();k++){
                string name=p.Mesh.SurfaceGetName(k);
                var mat=Twin(name,mats.Has(name)?mats[name]:null);
                if(mat!=null)p.Mesh.SurfaceSetMaterial(k,mat);
            }
            bool outer=p.Piece==Piece.Outer;
            // Room for the bent shape. Loose cloth and straps fly ahead, everything else stays near its place.
            var room=Woven(p.Piece)?V(5,3,7):p.Host==Host.Freight?V(1,1,1):p.Host==Host.Trailer?V(.9f,.9f,1.3f):V(1.3f,1.1f,2.7f);
            p.Mesh.CustomAabb=new(p.From.Place.AffineInverse()*(p.Low-room),p.High-p.Low+room*2);
            uint layers=s.Cabin?VehicleArt.Inside|(outer?0:VehicleArt.Outside):s.Layers;
            p.Node=new(){Name=$"{s.Name}_{p.Piece}",Mesh=p.Mesh,Layers=layers,CastShadow=s.Shadow,Visible=false,Transform=s.Local};
            s.Parent.AddChild(p.Node);
            if(p.Mesh.GetSurfaceCount()>0){
                p.Node.SetInstanceShaderParameter(Home,s.Place.Origin);
                p.Node.SetInstanceShaderParameter(Plane,s.Host==Host.Trailer?new Vector2(-1.6f,3.98f):s.Host==Host.Freight?new Vector2(-9,3.96f):new Vector2(truck.Front-.11f,truck.Height));
            }
            if(Woven(p.Piece))foreach(var sheet in p.Sheets){press.Hang(sheet,Loom+pane.Net.Points);cloth.Add(sheet);}
            else if(p.Host!=Host.Freight||load is Body.Tanker or Body.Container)foreach(var sheet in p.Sheets){sides??=Fresh();press.Bind(sheet,sides);}
            if(p.Piece!=0&&broken.Parts.TryGetValue(p.Piece,out var shard)){shard.Low=shard.Low.Min(p.Low);shard.High=shard.High.Max(p.High);}
            panels.Add(p);
        }
    }
    // Hangs on a net of points instead of the fold.
    static bool Hidden(int piece)=>piece is >=Piece.Behind and <Piece.Behind+Piece.Masks;
    static bool Woven(int piece)=>piece is Piece.Belts or Piece.Webbing or Piece.Canvas;
    Imprint[] sides;
    Imprint[] Fresh()=>Press.Sides(new Wreck(truck,load,[],Strike.Full,0,0));
    public readonly Loot Loot=new();
    MeshInstance3D bag,helm;ShaderMaterial skin;Transform3D helmPlace;float[] poses=[0,1];
    // The bag sits in the hub of the wheel. A copy of the wheel is seen from outside, the driver has
    // the one of the interior.
    void Cushion()
    {
        helmPlace=rig.Helm.Place;
        if(rig.Helm.Mesh!=null)rig.Bulkhead.AddChild(helm=new(){Name="WheelOutside",Mesh=rig.Helm.Mesh,Layers=VehicleArt.Outside,Visible=false});
        // Shapes of the cloth from Tools/claude/airbagcloth.py: points, moments, triangles.
        var raw=Godot.FileAccess.GetFileAsBytes("res://Textures/wreck_bag.dat").AsSpan();
        var head=System.Runtime.InteropServices.MemoryMarshal.Cast<byte,int>(raw[..12]);int n=head[0],k=head[1],m=head[2],at=12;
        poses=System.Runtime.InteropServices.MemoryMarshal.Cast<byte,float>(raw.Slice(at,4*k)).ToArray();at+=4*k;
        var index=new int[m];for(int i=0;i<m;i++)index[i]=raw[at+2*i]|raw[at+2*i+1]<<8;at+=2*m;
        var rest=System.Runtime.InteropServices.MemoryMarshal.Cast<byte,float>(raw.Slice(at,12*n));at+=12*n;
        var place=new Vector3[n];var normal=new Vector3[n];var uv=new Vector2[n];var data=new Vector2[n];
        for(int i=0;i<n;i++){place[i]=V(rest[3*i]*.3f,rest[3*i+1]*.3f,.1f);normal[i]=Z;uv[i]=new(rest[3*i],rest[3*i+1]);data[i]=new(i,rest[3*i+2]);}
        if(skin==null){
            var points=new byte[8*n*k];var turned=new byte[4*n*k];
            for(int j=0;j<k;j++){
                raw.Slice(at,8*n).CopyTo(points.AsSpan(8*n*j));at+=8*n;
                for(int i=0;i<4*n;i++)turned[4*n*j+i]=(byte)((sbyte)raw[at+i]+128);at+=4*n;
            }
            skin=mats.Custom("airbag","airbag");skin.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
            skin.SetShaderParameter("shape",ImageTexture.CreateFromImage(Image.CreateFromData(n,k,false,Image.Format.Rgbah,points)));
            skin.SetShaderParameter("facing",ImageTexture.CreateFromImage(Image.CreateFromData(n,k,false,Image.Format.Rgba8,turned)));
        }
        using var a=new Godot.Collections.Array();a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex]=place;a[(int)Mesh.ArrayType.Normal]=normal;a[(int)Mesh.ArrayType.TexUV]=uv;a[(int)Mesh.ArrayType.TexUV2]=data;a[(int)Mesh.ArrayType.Index]=index;
        var mesh=new ArrayMesh{ResourceName="Airbag"};mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a);mesh.SurfaceSetMaterial(0,skin);
        bag=new(){Name="Airbag",Mesh=mesh,Layers=VehicleArt.Inside|VehicleArt.Outside,Visible=false,CustomAabb=new(V(-1,-1,-1),V(2,2,2))};
        rig.Bulkhead.AddChild(bag);
    }
    void Restrain(Wreck w,float dt)
    {
        Loot.Step(shape,dt);
        var seat=CabRest.AffineInverse()*CabRest*new Transform3D(Basis.Identity,eye);
        var at=Carry(helmPlace);
        if(helm!=null){helm.Visible=true;helm.Transform=seat*at;}
        bag.Visible=Loot.Age>.006f;bag.Transform=seat*at;pane.Wheel=CabRest*seat*at;
        int row=0;while(row<poses.Length-2&&poses[row+1]<Loot.Age)row++;
        skin.SetShaderParameter("pose",row+Sat((Loot.Age-poses[row])/(poses[row+1]-poses[row])));skin.SetShaderParameter("age",Loot.Age);skin.SetShaderParameter("limp",S(.1f,.45f,Loot.Age));
        foreach(var p in panels){
            int i=p.Piece-Piece.Thing;
            if(i<0||i>=Loot.Things)continue;
            var t=Loot.Items[i];
            if(!t.Loose)continue;
            p.Frozen=true;
            p.Node.Transform=CabRest.AffineInverse()*Loot.Cab*t.Pose*t.Home.AffineInverse()*CabRest*p.From.Local;
        }
    }
    readonly List<Press.Sheet> cloth=[],glazing=[];
    MeshInstance3D glass;ShaderMaterial web;
    // The cracked windscreen. The whole one is a stiff surface of the cab and goes when this comes.
    void Glaze()
    {
        const int f=Laminate.Fine;int nu=Laminate.Nu*f,nv=Laminate.Nv*f,n=(nu+1)*(nv+1),first=Loom;
        var p=new Vector3[n];var m=new Vector3[n];var uv=new Vector2[n];var index=new List<int>(nu*nv*6);var laces=new uint[8*n];
        for(int j=0;j<=nv;j++)for(int i=0;i<=nu;i++){
            int k=j*(nu+1)+i,a=Math.Min(i/f,Laminate.Nu-1),b=Math.Min(j/f,Laminate.Nv-1),at=first+b*(Laminate.Nu+1)+a,up=at+Laminate.Nu+1;
            float u=(float)i/f-a,v=(float)j/f-b;
            p[k]=pane.Place((float)i/nu,(float)j/nv);m[k]=-Z;uv[k]=new((float)i/nu,1-(float)j/nv);
            Press.Lace(laces.AsSpan(8*k,8),at,at+1,up,up+1,u,v,0,0,0,Z);
            if(i<nu&&j<nv)index.AddRange([k,k+1,k+nu+1,k+1,k+nu+2,k+nu+1]);
        }
        using var data=new Godot.Collections.Array();data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex]=p;data[(int)Mesh.ArrayType.Normal]=m;data[(int)Mesh.ArrayType.TexUV]=uv;data[(int)Mesh.ArrayType.Index]=index.ToArray();
        var mesh=new ArrayMesh{ResourceName="Laminate"};
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data,null,null,Mesh.ArrayFormat.FlagUseStorageBuffer);
        if(web==null){
            web=mats.Custom("webglass","webglass");web.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
            var image=new Image();image.LoadPngFromBuffer(Godot.FileAccess.GetFileAsBytes("res://Textures/wreck_web.bin"));image.GenerateMipmaps();
            web.SetShaderParameter("web",ImageTexture.CreateFromImage(image));
        }
        mesh.SurfaceSetMaterial(0,web);mesh.CustomAabb=new(V(-3,-3,truck.Front-3),V(6,8,9));
        glass=new(){Name="CrackedScreen",Mesh=mesh,Layers=VehicleArt.Inside|VehicleArt.Outside,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,Visible=false,Transform=CabRest.AffineInverse()};
        rig.Bulkhead.AddChild(glass);
        var sheet=new Press.Sheet{Mesh=mesh,Surface=0,Count=n,Rest=System.Runtime.InteropServices.MemoryMarshal.AsBytes(laces.AsSpan()).ToArray()};
        press.Hang(sheet,first+pane.Net.Points);glazing.Add(sheet);
    }
    int Loom=>(tarp!=null?tarp.Sides[0].Points+tarp.Sides[1].Points:0)+(lash?.Net.Points??0);
    void Finish()
    {
        Reels();Glaze();Cushion();
        for(int i=0;i<Loot.Things;i++){
            Vector3 low=V(99,99,99),high=-low;
            foreach(var p in panels)if(p.Piece==Piece.Thing+i){low=low.Min(p.Low);high=high.Max(p.High);}
            Loot.Items[i].Known=low.X<high.X;if(low.X<high.X)Loot.Place(i,low,high);
        }
        stage=Stage.Show;shown=0;
        int n=0;foreach(var p in panels)foreach(var s in p.Sheets)n+=s.Count;
        if(OS.IsDebugBuild()||OS.GetCmdlineUserArgs().Length>0)GD.Print($"Wreckage {panels.Count} panels, {n} vertices, {Time.GetTicksMsec()-begun} ms");
        foreach(var s in sources){s.Blanks.Clear();s.Result.Clear();}
        GC.Collect(1,GCCollectionMode.Optimized,false);
    }
    /// <summary>Frames of the dress rehearsal behind the loading page.</summary>
    public const int Rehearsal=8;
    public bool Rehearsing=>stage==Stage.Show&&!Ready;
    public bool Seen=>shown>=Rehearsal;
    /// <summary>Everything stands in view once, so that no shader is compiled at the block.</summary>
    public void Curtain(bool up)
    {
        foreach(var p in panels)p.Node.Visible=up;
        // The reels stand in the box meanwhile, one of them torn, so that their shader is drawn as well.
        for(int i=0;i<reels.Length;i++){
            reels[i].Visible=up;if(!up)continue;
            reels[i].GlobalTransform=rig.LoadNode.GlobalTransform*new Transform3D(RZ(PI*.5f),V(.612f*(i%2*2-1),Wreck.ReelBase+Wreck.ReelHigh*.5f,Wreck.ReelFront+1.19f*(i/2)));
            reels[i].SetInstanceShaderParameter(Worn,i==0?1f:0f);
        }
        if(glass!=null)glass.Visible=up;
        if(bag!=null)bag.Visible=up;
        if(up)shown++;
        else{
            foreach(var (twin,m) in originals)Match(twin,m);
            WalkThrough();
            // Half a gigabyte of cut meshes has just gone. It is swept away behind the page.
            GC.Collect(2,GCCollectionMode.Forced,true);
            Ready=true;Progress=1;
        }
    }
    // The first tenth of a second of a crash for real, behind the page. Whatever is set up on its
    // first use is there when the lorry reaches the block.
    void WalkThrough()
    {
        var car=order.dress;order.dress=null;
        if(car?.Wreck?.Struck!=true)return;
        Ready=true;
        for(int i=0;i<8;i++){car.Tick(1/60f,default,0,0,new(0,100));Tick(car,1/60f,V(.1f,0,0));Settle();}
        Restore();Folds=0;Slowest=Spent=0;Ready=false;
    }
    // Paper reels stand behind the curtain. They only become visible once the sheet is torn.
    void Reels()
    {
        if(load!=Body.Curtain)return;
        if(!mats.Has("reelwrap"))mats.Custom("reelwrap","reel").SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        var m=new Model();var s=m["reelwrap"];
        const float r=Wreck.ReelRadius,h=Wreck.ReelHigh*.5f;const int n=64;
        // Turn and place along the axis in UV, the kind of the surface and its radius in the second set.
        void Skin(float kind,ReadOnlySpan<(float x,float r,float nx,float nr)> rows)
        {
            for(int j=0;j<rows.Length;j++)for(int i=0;i<=n;i++){
                float a=Tau*i/n;var way=V(0,Cos(a),Sin(a));var (x,q,nx,nr)=rows[j];
                int k=s.Vert(X*x+way*q,(X*nx+way*nr).Normalized(),new((float)i/n,x),Palette.White,new(kind,q));
                if(i>0&&j>0)s.SmartGrid(k-n-2,k-n-1,k,k-1);
            }
        }
        Skin(0,[(-h,r-.006f,-.7f,.7f),(-h+.006f,r,0,1),(-h+.04f,r,0,1),(-h+.1f,r,0,1),(-h+.18f,r,0,1),(-h+.3f,r,0,1),(-.45f,r,0,1),(0,r,0,1),(.45f,r,0,1),
            (h-.3f,r,0,1),(h-.18f,r,0,1),(h-.1f,r,0,1),(h-.04f,r,0,1),(h-.006f,r,0,1),(h,r-.006f,.7f,.7f)]);
        for(int e=-1;e<=1;e+=2){
            var end=new (float,float,float,float)[9];float[] ring=[r-.006f,.55f,.51f,.45f,.36f,.24f,.085f,.075f,.001f];
            for(int j=0;j<9;j++){int at=e<0?8-j:j;end[j]=(e*h,ring[at],e,0);}
            Skin(1,end);
        }
        foreach(float x in new[]{-.62f,.05f,.66f})Skin(2,[(x-.017f,r-.002f,0,1),(x-.016f,r+.0025f,0,1),(x+.016f,r+.0025f,0,1),(x+.017f,r-.002f,0,1)]);
        // Two lengths of the wrap which come loose. The shader rolls them away from the reel.
        foreach(var (x0,x1,turn) in new[]{(-.2f,h*.97f,.9f),(-h*.95f,-.36f,3.7f)})for(int j=0;j<=8;j++)for(int i=0;i<=14;i++){
            float a=turn+1.25f*i/14;
            int k=s.Vert(V(Lerp(x0,x1,j/8f),Cos(a)*r,Sin(a)*r),V(0,Cos(a),Sin(a)),new(i/14f,Lerp(x0,x1,j/8f)),new Color(j/8f,1,1),new(3,turn));
            if(i>0&&j>0)s.SmartGrid(k-16,k-15,k,k-1);
        }
        var mesh=m.Bake(mats,"Reel");
        reels=new MeshInstance3D[8];
        for(int i=0;i<8;i++){
            reels[i]=new(){Name="Reel"+i,Mesh=mesh,Layers=VehicleArt.Load,Visible=false,TopLevel=true,CustomAabb=new(V(-1.2f,-1.2f,-1.2f),V(2.4f,2.4f,2.4f))};
            rig.LoadNode.AddChild(reels[i]);reels[i].SetInstanceShaderParameter(Mark,.37f*i+.11f);
        }
    }
    static readonly StringName Worn="worn",Mark="seed";
    int shreds;readonly float[] wear=new float[8],told=new float[8];readonly Vector3[] pace=new Vector3[8];
    // A reel which has come free loses its wrap: a little with every knock and with every metre of asphalt.
    void Wear(int i,float dt)
    {
        var c=wreck.Cargo[i];float blow=(c.V-pace[i]).Length();pace[i]=c.V;
        if(!wreck.Parted(i))return;
        if(blow>1.6f&&shreds<24){shreds++;Bursts.Add((Piece.Load,c.X,V(S(1.6f,8,blow),0,0),c.V));}
        wear[i]=Min(1,wear[i]+.42f*S(1.1f,8,blow)+(c.X.Y<.8f?c.V.Length()*dt*.07f:0));
        if(Abs(wear[i]-told[i])<.012f)return;
        told[i]=wear[i];reels[i].SetInstanceShaderParameter(Worn,wear[i]);
    }

    // ---- motion ---------------------------------------------------------------------------
    void Originals(bool visible)
    {
        foreach(var s in sources)if(Alive(s.Node))s.Node.Visible=visible;
    }
    public void Restore()
    {
        if(!Active&&wreck==null)return;
        Settle();
        if(!Whole()){Dismantle();return;}
        Active=false;wreck=null;seen=-1;Bursts.Clear();
        System.Runtime.GCSettings.LatencyMode=System.Runtime.GCLatencyMode.Interactive;
        broken.Clear();Pane(true);Originals(true);
        foreach(var p in panels){
            p.Frozen=false;p.Node.Visible=false;p.Node.TopLevel=false;p.Node.Transform=p.From.Local;
        }
        foreach(var r in reels)r.Visible=false;
        glass.Visible=bag.Visible=false;if(helm!=null)helm.Visible=false;Loot.Reset();
        pane.Stop();tarp?.Stop();lash?.Stop();
    }
    static bool Alive(GodotObject n)=>n!=null&&GodotObject.IsInstanceValid(n)&&n is Node{} k&&!k.IsQueuedForDeletion();
    bool Whole()
    {
        foreach(var p in panels)if(!Alive(p.Node))return false;
        foreach(var r in reels)if(!Alive(r))return false;
        return Alive(glass)&&Alive(bag);
    }
    /// <summary>The interior or the unit is about to be replaced. Take our own nodes out and show the
    /// original meshes again, so that the next run starts from clean metal.</summary>
    public void Dismantle()
    {
        Settle();order?.stop.Cancel();
        work=[];
        if(cabin!=null&&GodotObject.IsInstanceValid(cabin))Pane(true);
        Originals(true);
        foreach(var p in panels){foreach(var s in p.Sheets)press?.Release(s);Drop(p.Node);}
        foreach(var r in reels)Drop(r);
        foreach(var s in glazing)press?.Release(s);
        Drop(glass);Drop(bag);Drop(helm);glass=bag=helm=null;glazing.Clear();cloth.Clear();
        panels.Clear();sources=[];reels=[];sides=null;cabin=null;Ready=Active=false;wreck=null;Bursts.Clear();seen=-1;
        stage=Stage.Idle;Progress=0;
    }
    public void Close(){Dismantle();press?.Close();press=null;}
    static void Drop(Node n)
    {
        if(!Alive(n))return;
        n.GetParent()?.RemoveChild(n);n.QueueFree();
    }
    void Begin(Wreck w)
    {
        wreck=w;Active=true;seen=-1;
        System.Runtime.GCSettings.LatencyMode=System.Runtime.GCLatencyMode.SustainedLowLatency;
        Originals(false);
        lamps[0]=lamps[1]=1;dying[0]=dying[1]=0;
        // The mask lies close to the wall of the cab. The wiper drive and the fuses behind a plate would
        // come through it, they are shown once the plate is off.
        foreach(var p in panels){p.Node.Visible=!Hidden(p.Piece);p.Frozen=false;p.On=1;if(p.Bulb)p.Node.SetInstanceShaderParameter(Glowing,1f);}
        for(int i=0;i<w.Cargo.Count;i++)stowed[i]=w.HomePose(i).AffineInverse();
        shreds=0;for(int i=0;i<reels.Length;i++){reels[i].Visible=true;wear[i]=told[i]=0;pace[i]=w.Cargo[i].V;reels[i].SetInstanceShaderParameter(Worn,0f);}
    }
    public Vector3 CabPoint(Vector3 p)=>wreck==null?p:shape.Room(p);
    /// <summary>Pose of the cab node, with the slow swing on its springs.</summary>
    public Transform3D Cab
    {
        get{var c=V(0,Shape.Pivot,-truck.Base);return new Transform3D(shape.Swing,c-shape.Swing*c+Y*wreck.CabHeave)*CabRest;}
    }
    /// <summary>New place of a moving part of the interior: the wheel, a needle, a hand. Both poses
    /// are in the axes of the driver's eyes.</summary>
    public Transform3D Carry(Transform3D rest)
    {
        if(!Active)return rest;
        var place=CabRest*new Transform3D(Basis.Identity,eye);
        var p=place*rest.Origin;
        return new(shape.Turn(Host.Interior,p,.08f)*rest.Basis,place.AffineInverse()*shape.Bend(Host.Interior,p,0,out _));
    }
    int seen=-1;float sum,dents;
    readonly List<Press.Sheet> due=[];
    public int Folds;public float Slowest,Spent;
    /// <summary>Called after every stage of the tick, for the search of long frames in the tests.</summary>
    public static Action<string> Watch;
    Vector4[] nodes=[];
    readonly List<Task> weaving=[];float owed;
    void Settle(){if(weaving.Count==0)return;Task.WaitAll(weaving.ToArray());weaving.Clear();}
    // Cloth, straps and the cracked pane are solved beside the picture. Their points go to the video
    // memory in the axes of the vehicle they hang on, so a state which is one frame old does not
    // trail. A busy processor delays the next state, it never holds up the frame.
    void Weave(Wreck w,float dt,Vector3 wind)
    {
        owed+=dt;
        foreach(var t in weaving)if(!t.IsCompleted)return;
        foreach(var t in weaving)if(t.IsFaulted){Fail(t.Exception);break;}
        weaving.Clear();
        if(lash?.Loose==false)lash.Start(w);
        if(tarp?.Loose==false)tarp.Start(w);
        if(pane.Load(shape,owed)){
            glass.Visible=true;Pane(false);
            foreach(var p in panels)if(p.Piece==Piece.Screen)p.Node.Visible=false;
            Bursts.Add((Piece.Screen,shape.Pose(Host.Cab)*pane.Place(.5f,.5f),V(1,.4f,.05f),w.Tractor.V));
        }
        if(nodes.Length!=2*(Loom+pane.Net.Points))nodes=new Vector4[2*(Loom+pane.Net.Points)];
        int k=0;
        void Lay(Fabric net){net.Shown.CopyTo(nodes,k);k+=net.Shown.Length;}
        if(tarp!=null)foreach(var net in tarp.Sides)Lay(net);
        if(lash!=null)Lay(lash.Net);
        due.Clear();due.AddRange(cloth);
        if(pane.Live){Lay(pane.Net);due.AddRange(glazing);web.SetShaderParameter("growth",pane.Growth);}
        press.Drape(due,nodes.AsSpan(0,k));
        if(owed<=0)return;
        float step=owed;owed=0;
        if(lash!=null){lash.Load(w);weaving.Add(Task.Run(()=>lash.Solve(step,wind)));}
        if(tarp!=null){
            tarp.Load(w,p=>shape.Bend(Host.Trailer,p,0,out _),lash as Stakes,i=>broken.Parts[Piece.Slat+i].Body!=null);
            weaving.Add(Task.Run(()=>tarp.Solve(0,step,wind)));weaving.Add(Task.Run(()=>tarp.Solve(1,step,wind)));
        }
        if(pane.Live)weaving.Add(Task.Run(()=>pane.Solve(step,wind)));
    }
    public void Tick(Dynamics car,float dt,Vector3 wind)
    {
        var w=car.Wreck;
        if(w==null||!w.Struck){Restore();return;}
        if(!Ready)return;
        ulong t0=Time.GetTicksUsec();
        if(w!=wreck){
            // Rig.Damage cuts the new meshes on the next frame.
            if(!Whole()){Dismantle();return;}
            Restore();Begin(w);shade?.SetShaderParameter("ground",car.Site.Origin.Y);
        }
        shape.Take(w,truck,eye);
        var off=broken.Step(shape);Watch?.Invoke("shape");
        int version=w.Body.Version*31+w.Box.Version;
        float all=w.Bulge[0]+w.Bulge[1]+shape.Rear[0]+shape.Rear[1]+shape.Shift.Length()*3+shape.Tilt.Length()*5;
        float marks=w.Cargo[0].Marks+w.Rack*200;
        if(version!=seen||marks!=dents||off.Count>0||Abs(all-sum)>.003f){
            bool first=seen==-1,dented=marks!=dents;seen=version;dents=marks;sum=all;due.Clear();
            foreach(var p in panels){
                if(p.Frozen||Woven(p.Piece)||p.Piece==Piece.Screen&&pane.Live)continue;
                if(p.Host==Host.Freight){if(load is Body.Tanker or Body.Container&&(first||dented))due.AddRange(p.Sheets);continue;}
                var fold=p.Host==Host.Trailer?w.Box:w.Body;
                float reach=fold.Face.Datum+Max(fold.Face.Most*1.22f+.6f,fold.Face.Most*1.2f);
                bool flank=fold.Left.Most>.0015f||fold.Right.Most>.0015f,lean=p.Host is Host.Cab or Host.Interior;
                if(p.Host==Host.Trailer&&w.Bulge[0]+w.Bulge[1]>0)reach=Max(reach,-1.05f);
                foreach(var s in p.Sheets)if(first&&s.Bent||lean||s.Near<reach||flank&&s.Wide>.45f)due.Add(s);
            }
            press.Run(due,shape);Folds++;Watch?.Invoke("press");
        }
        foreach(int id in off)Release(id);
        Watch?.Invoke("release");Restrain(w,dt);Watch?.Invoke("restrain");
        Weave(w,dt,car.Site.Basis.Transposed()*wind);Watch?.Invoke("weave");
        Bulbs(dt);Watch?.Invoke("bulbs");
        foreach(var p in panels){
            if(p.Frozen){
                if((p.Piece<Piece.Thing||p.Piece>=Piece.Slat)&&broken.Parts.TryGetValue(p.Piece,out var s)&&s.Body!=null)p.Node.GlobalTransform=car.Site*s.Body.Pose*s.Grip*p.From.Place;
                continue;
            }
            if(p.Host!=Host.Freight)continue;
            bool leaf=p.Piece is Piece.LeafLeft or Piece.LeafRight;int i=leaf?0:p.Piece-Piece.Load;
            if(i<0||i>=w.Cargo.Count)continue;
            var at=car.Site*w.Cargo[i].Pose*stowed[i];if(leaf)at*=w.Open(p.Piece-Piece.LeafLeft);
            p.Node.TopLevel=true;p.Node.GlobalTransform=at*p.From.Place;
        }
        for(int i=0;i<reels.Length&&i<w.Cargo.Count;i++){reels[i].GlobalTransform=car.Site*w.Cargo[i].Pose;Wear(i,dt);}
        float ms=(Time.GetTicksUsec()-t0)*.001f;Slowest=Max(Slowest,ms);Spent+=ms;
    }
    void Release(int id)
    {
        var shard=broken.Parts[id];
        bool window=id is Piece.PaneLeft or Piece.PaneRight;
        Bursts.Add((id,shard.Body.X,shard.Body.Half,shard.Body.V));
        foreach(var p in panels){
            if(Hidden(p.Piece)&&p.Piece-Piece.Behind==id-Piece.Mask)p.Node.Visible=true;
            if(p.Piece!=id)continue;
            p.Frozen=true;p.Node.TopLevel=true;
            if(window)p.Node.Visible=false;
        }
        if(window)wreck.Scrap.Remove(shard.Body);
    }
    void Pane(bool whole)
    {
        if(cabin==null||!GodotObject.IsInstanceValid(cabin))return;
        foreach(var name in new[]{"Laminated","Wiper0","Wiper1"})
            if(cabin.GetNodeOrNull<Node3D>(name) is {} n)n.Visible=whole;
    }
    public bool Gone(int piece)=>broken!=null&&broken.Parts.TryGetValue(piece,out var s)&&s.Body!=null;
    public bool ScreenOut=>Active&&pane?.Live==true;
    /// <summary>How hard the torn curtains beat, 0 to 1.</summary>
    public float Flutter=>!Active||tarp==null?0:Sat((wreck.Ripped[0]?.5f:0)+(wreck.Ripped[1]?.5f:0))*Sat(.12f+wreck.Trailer.V.Length()*.09f)*Sat(1.3f-wreck.Since*.05f);
}
