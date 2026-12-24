using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Diagnostics;
using static Kammweg.M;
using static Kammweg.Landscape;
using static System.MathF;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;

namespace Kammweg;

/// <summary>The fine terrain and road mesh roll in 200 m sectors. All geometry is
/// generated as arrays on workers. Only the main thread touches the scene tree.</summary>
public sealed partial class Streaming
{
    readonly Route route;
    readonly Railway[] trains;
    readonly Shipping cargo;
    internal Shipping Dock=>cargo;
    readonly Pilotage stationLights;
    readonly Residents locals;
    internal Residents People_=>locals;
    readonly Utilities wind;
    readonly Penumbra distantLight;
    public void Animate(float dt,float station,Atmosphere air,int density=0)
    {
        DriveLocal(dt,station,air,density);
        distantLight.Tick(station,air);
        foreach(var service in trains)service.Tick(dt,station);
        var spot=route.Sample(station);People.Watch(root.GetViewport().GetCamera3D(),spot.P(spot.Lane,2.3f),0);
        cargo.Tick(dt,station);
        Swell(air);
        Loading(air.Clock,station);
        Bind(station,air);
        stationLights.Tick(station,air);
        locals.Tick(air.Clock,station);
        wind.Tick(dt,air);
        Lights.Tick(station,air);
    }
    readonly Materials mats;
    public readonly Instances Models;
    public readonly Proximity Detail;
    public readonly MotorPool Barn;
    readonly Node3D[] background=new Node3D[Blocks];
    readonly Surface[] foothills=new Surface[Blocks], outer=new Surface[Blocks];
    readonly Node3D root;
    public readonly Landscape Land;
    public readonly HighCoast Coastline;
    public readonly Lighting Lights;
    readonly Dictionary<int,Node3D> active=[];
    readonly Dictionary<int,Task<Piece>> pending=[];
    int here=-1;
    const int Radius=7;
    readonly ParallelOptions workers=new(){ MaxDegreeOfParallelism=3 };
    public Streaming(Node3D scene,Route way,Materials materials)
    {
        root=new(){Name="Corridor"};scene.AddChild(root);
        route=way;mats=materials;
        Models=new(mats);
        Barn=new(mats);
        Land=new Landscape(way);
        Lights=new Lighting(root,way);
        Landscape.Register(mats);
        var sylvan=mats.Custom("sylvan","sylvan");
        sylvan.SetShaderParameter("cover",mats.Tex("fl2_arboretum.res"));
        sylvan.SetShaderParameter("needles",mats.Tex("fl2_arboretum_d.res"));
        // The far country and the ranges need nothing but the survey. They are pressed beside the
        // registration of the prototypes and enter the scene at the end of it.
        var uplands=Task.Run(()=>PressCountry(OpenCountry()));
        var ranges=Task.Run(PressRanges);
        var shoreLights=mats.Custom("sea_glint","navigation");
        shoreLights.RenderPriority=-5;
        shoreLights.SetShaderParameter("wave_tex",mats.Tex("swell.png"));
        mats.SurfaceMap("sundpier","form").SetShaderParameter("wash",1);
        SurveyFarms();
        mats.SurfaceMap("sideway","bitumen",1.17f,.49f,1.07f);
        RegisterEquipment(mats);
        RegisterStone(mats);
        RegisterRubble(mats);
        RegisterBridge(mats);
        RegisterGate(mats);
        Cascades();
        Steinbach();
        Botany.Register(mats,Models);
        Botany.Cultivars(mats,Models);
        Botany.Sward(mats,Models);
        Botany.PlantGrazing(mats,Models);
        Botany.RegisterTurf(mats,Models);
        distantLight=new(scene,route,mats);
        Outcrops(mats,Models);
        Supports(mats,Models);
        Detail=new(root);
        Clods(mats,Models,Detail);
        Balustrade(mats,Models,Detail);
        Dress(mats,Models,Detail);
        Botany.LowHerbs(mats,Models,Detail);
        Detail.Filter("anchor_nuts",Models["anchor_nuts"],74);
        foreach(var id in Botany.CutFields)Detail.Filter(id,Models[id],65);
        foreach(var id in Botany.Rake)Detail.Filter(id,Models[id],96);
        foreach(var id in Botany.Blades)Detail.Filter(id,Models[id],37);
        foreach(var id in Botany.Leys)Detail.Filter(id,Models[id],114);
        foreach(var id in Botany.CutGrass)Detail.Filter(id,Models[id],117);
        foreach(var id in Botany.Wayside)Detail.Filter(id,Models[id],105);
        foreach(var set in new[]{Botany.Lappa,Botany.Rumex,Botany.Urtica})foreach(var id in set)Detail.Filter(id,Models[id],97);
        foreach(var id in Botany.Plots)Detail.Filter(id,Models[id],322);
        foreach(var id in Botany.Plant)Detail.Filter(id,Models[id],74);
        for(int i=0;i<2;i++)Detail.Grove(Botany.Lombard[i],Models,160);
        foreach(var id in Botany.Pommiers)Detail.Orchard(id,Models);
        Botany.LiveTrees(Detail,Models);
        foreach(var id in Botany.Salt){Detail.Wood(id,Models,1660,64,190,true);Detail.Rainshade(id);}
        foreach(var id in Botany.Soft)Detail.Projector(id,Models[id],466);
        foreach(var id in Botany.Pyramids)Detail.Projector(id,Models[id],459);
        foreach(var id in Botany.Cider)Detail.Projector(id,Models[id],413);
        foreach(var id in new[]{"rye","tuft","tuftG","rush","chips","autumn","filament","fescue","oat"})Detail.Filter(id,Models[id],id=="rush"?97:87);
        foreach(var id in Botany.Flowers)Detail.Filter(id,Models[id],107);
        foreach(var id in Botany.Sod)Detail.Filter(id,Models[id],37);
        foreach(var id in Botany.Flur)Detail.Filter(id,Models[id],112);
        foreach(var id in Botany.Tufts)Detail.Filter(id,Models[id],111);
        Botany.LiveScrub(Detail,Models);
        foreach(var id in Rocks)Detail.Stone(id,Models[id],false);
        foreach(var id in Rocks){
            var item=Models[id];
            Models.Add(id+"bar",item.Geometry,762);
            Detail.Stone(id+"bar",Models[id+"bar"],false,731);
        }
        Detail.Stone("cliff",Models["cliff"],true);
        Mica(Models,Detail);
        RockPlants(mats,Models,Detail);
        Calluna(mats,Models,Detail);
        MountainBirches(mats,Models,Detail);
        Port.Register(mats,Models);
        Port.PackedStock(mats,Models);
        Town.Register(mats,Models);
        Town.MountainKit(mats,Models);
        Town.HarvestKit(mats,Models);
        Detail.Filter("chaff",Models["chaff"],87);
        foreach(var id in new[]{"geranium","rose","daisy","lavender","ivy","boxwood","rambler0","rambler1","rambler2",
            "rambler3","roadster","planter","pot","post","bank","spring","bistro","bentwood","timber","almPost","drying0","drying1","drying2"})
            Detail.Filter(id,Models[id],Min(Models[id].Range,185));
        for(int i=0;i<Town.Plans.Length;i++)Detail.Filter("woodwork"+i,Models["woodwork"+i],172);
        Cattle.Register(mats,Models);
        Detail.Wood("fleck",Models,472,18,53,true);
        locals=new Residents(root,route,mats);
        Streetlamps();
        MotorLighting();
        Rasthof.Register(mats,Models);
        RestLights();
        wind=new Utilities(root,route,Land,mats);
        var foam=mats.Custom("coastbreak","foam");
        foam.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        foam.SetShaderParameter("wave_tex",mats.Tex("swell.png"));
        foam.SetShaderParameter("limit",2900f);
        mats.Emit("inlet_window",1.197f,0f,.97f).SetShaderParameter("domestic",true);
        Port.ShipPaint(mats);
        Port.Windswept(mats,Models);
        Port.Industrial(mats,Models);
        LittleShips();
        var pinewood=mats.Custom("boathouse","wainscot");
        pinewood.SetShaderParameter("paint",mats.Tex("skrog.png"));
        pinewood.SetShaderParameter("raw",mats.Tex("siding.jpg"));
        pinewood.SetShaderParameter("bump",mats.Tex("siding_nr.png"));
        pinewood.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        mats.SurfaceMap("quarry","stones",2.58f).SetShaderParameter("wash",3);
        mats.SurfaceMap("sea_roof","slate",2.066f).SetShaderParameter("wash",3);
        var lace=mats.Custom("lace","foam");
        lace.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        lace.SetShaderParameter("wave_tex",mats.Tex("swell.png"));
        trains=[new(root,route,mats,true),new(root,route,mats,false)];
        LocalTraffic();
        Harvest();
        Footprint.Mark("prototypes");
        var clock=Stopwatch.StartNew();
        foreach(var (name,mesh) in ranges.GetAwaiter().GetResult())
            root.AddChild(new MeshInstance3D{Name=name,Mesh=mesh,Layers=16,CastShadow=Shadow.Off,LodBias=2});
        Coastline=new HighCoast();
        Coastline.Build(root,mats);
        cargo=new Shipping(root,route,mats,Models);
        LayOutPort();
        LoadCrews();
        foreach(var (s,pos) in cargo.SceneLights)Lights.Add(s,pos,0xffc88c,5.38f,27);
        stationLights=new Pilotage(root,mats,Models);
        PrepareStays();
        Footprint.Mark("country data");
        PopulateCountry(uplands.GetAwaiter().GetResult());
        GD.Print("Relief in ",clock.ElapsedMilliseconds," ms");
    }
    List<(string,ArrayMesh)> PressRanges()
    {
        var survey=new Dictionary<string,byte[]>();
        foreach(string name in new[]{"oberland","glarus","alpstein","mischabel"})survey[name]=Godot.FileAccess.GetFileAsBytes("res://Textures/"+name+".dat");
        var peaks=new List<(string,ArrayMesh)>[Ranges];
        Parallel.For(0,peaks.Length,workers,i=>{
            string key=Survey(i);
            var areas=Alps(i,survey[key=="mountain"?"oberland":key]);
            var list=peaks[i]=[];
            // The five by five tiles of a range go out as three by three pieces.
            var pieces=new Model[9];
            for(int j=0;j<areas.Length;j++)if(areas[j]!=null){
                var piece=pieces[j%5/2+j/5/2*3]??=new();
                piece.Add(areas[j],Transform3D.Identity);
                areas[j]=null;
            }
            for(int j=0;j<pieces.Length;j++)if(pieces[j]!=null){string name="Massif"+(i*100+j);list.Add((name,pieces[j].Bake(mats,name,levels:true)));}
        });
        var all=new List<(string,ArrayMesh)>();foreach(var list in peaks)all.AddRange(list);
        return all;
    }
    sealed partial class Piece
    {
        public Model Soil,Road,Shade;
        public readonly Model Apron=new();
        // Finished on the worker, with the vertex buffers already on the graphics card.
        internal readonly List<Part> Parts=[];
        public string[] Kinds;
    }
    internal readonly record struct Part(string Name,ArrayMesh Mesh,uint Layer,Shadow Cast,float End);
    // A sector whose ground is in the scene and whose furniture still arrives in portions.
    sealed class Arrival{public int Block;public Piece Piece;public Node3D Zone;public int Step;}
    readonly Queue<Arrival> arrivals=[];
    const double Portion=1.2;
    static int Id(int i)=>(i+Blocks)%Blocks;
    static int Offset(int a,int b)=>Id(a-b+Blocks/2)-Blocks/2;
    static readonly string[] Slight=["markerpost","pile","galva","ironwork","worn_paint","reflector","contact_foot","nummer","rubber","portmark"];
    Piece Build(int i)
    {
        long fresh=GC.GetAllocatedBytesForCurrentThread(),mark=Footprint.Clock();
        Piece p=new(){Soil=Land.Soil(i,0),Road=Land.Tarmac(i),First=i*Block};
        Rails(p);
        Sideways(p);
        Motorway(p);
        Signage(p);
        Tunnels(p);
        Bridges(p);
        RiverRocks(p);
        Riverbank(p);
        Packhorse(p);
        Woodland(p);
        Roadside(p);
        Turf(p);
        Flowers(p);
        ShoulderPlants(p);
        Verges(p);
        Stands(p);
        Harvested(p);
        AfterHarvest(p);
        Mouldboard(p);
        Meadowland(p);
        Drove(p);
        Orchard(p);
        Cider(p);
        Granaries(p);
        Scree(p);
        Uplift(p);
        Skerries(p);
        Drain(p);
        Colonise(p);
        RockDitch(p);
        Coast(p);
        Gorse(p);
        Quays(p);
        Stores(p);
        Packed(p);
        Backlots(p);
        DockCourt(p);
        VillageStreets(p);
        Homesteads(p);
        Pasture(p);
        p.Shade=ShadeFootprints(p.Group);
        Land.Sightline(i,p.Group);
        Detail.Prepare(p.Group);
        void Cast(Model model,string name,uint layer=1,Shadow cast=Shadow.On,float end=0){
            if(model==null)return;
            model.Levels=name is "Structures" or "Fixtures" or "Mounts" or "Trimmings";
            if(model.Levels&&cast==Shadow.On&&model.Parts.Count>2){
                // Hedges and nets are cut out of their pictures and cast for themselves, the solid rest
                // of a sector darkens the ground as one body.
                var soft=new Model();
                foreach(string key in new List<string>(model.Parts.Keys))
                    if(mats.Shade(key) is 'c' or 'm'&&model.Parts.Remove(key,out var part))soft.Parts[key]=part;
                if(model.Silhouette(mats,name,.016f,true) is {} dark){
                    p.Parts.Add(new(name+"Umbra",dark,layer,Shadow.ShadowsOnly,end));cast=Shadow.Off;
                }
                if(soft.Faces>0)p.Parts.Add(new(name+"Soft",soft.Bake(mats,name),layer,Shadow.On,end));
                soft.Release();
            }
            if(model.Faces>0)p.Parts.Add(new(name,model.Bake(mats,name),layer,cast,end));
            model.Release();
        }
        Cast(p.Soil,"Land",1024,Shadow.DoubleSided);
        Cast(p.Road,"Asphalt",128,Shadow.Off);
        Cast(p.Apron,"Docks",128,Shadow.Off);
        // Posts, brackets and road studs are thinner than a pixel half a mile away, but each of their
        // materials is a draw call of its own in every view.
        var slight=new Model();
        if(p.Built!=null)foreach(string key in Slight)if(p.Built.Parts.Remove(key,out var part))slight.Parts[key]=part;
        Cast(p.Built,"Structures");
        Cast(slight,"Trimmings",1,Shadow.On,820);
        Cast(p.Near,"Fixtures",1,Shadow.On,365);
        Cast(p.Close,"Mounts",VehicleArt.Fine,Shadow.On,167);
        Cast(p.Occluder,"BlockLight",1,Shadow.ShadowsOnly);
        Cast(p.Shade,"FloorShade",Penumbra.CoverLayer,Shadow.Off);
        Models.Press(p.Group,Detail);
        var kinds=new List<string>();
        foreach(var (id,rows) in p.Group.Groups){if(rows.Count>0)kinds.Add(id);rows.Release();}
        p.Kinds=kinds.ToArray();
        p.Soil=p.Road=p.Shade=null;
        p.Built=p.Near=p.Close=p.Occluder=null;
        if(Footprint.On)GD.Print($"Sector {i} in {Stopwatch.GetElapsedTime(mark).TotalMilliseconds:0} ms, {(GC.GetAllocatedBytesForCurrentThread()-fresh)/1048576} MB of arrays");
        return p;
    }
    void Install(int i,Piece p,bool whole)
    {
        var zone=new Node3D{Name="Sector"+i};
        foreach(var part in p.Parts){
            var node=new MeshInstance3D{Name=part.Name,Mesh=part.Mesh,Layers=part.Layer,CastShadow=part.Cast};
            if(part.End>0)node.VisibilityRangeEnd=part.End;
            zone.AddChild(node);
            // The node keeps the buffers now. A forgotten handle would hold them until a collection.
            part.Mesh.Dispose();
        }
        p.Parts.Clear();
        active[i]=zone;root.AddChild(zone);Beyond(i,false);
        var arrival=new Arrival{Block=i,Piece=p,Zone=zone};
        if(whole)while(Furnish(arrival)){}
        else arrivals.Enqueue(arrival);
    }
    // One batch, boat or parked car at a time. False when the sector is complete.
    bool Furnish(Arrival a)
    {
        var p=a.Piece;var zone=a.Zone;
        int k=a.Step++;
        if(k<p.Kinds.Length){Models.Place(zone,p.Group,p.Kinds[k],Detail,a.Block);return true;}
        k-=p.Kinds.Length;
        if(k<p.Stands.Count){Barn.Show(zone,p.Stands[k]);return true;}
        k-=p.Stands.Count;
        if(k==0){Afloat(a.Block,p,zone);return true;}
        if(p.Porches.Count!=0)Lights.Porches[a.Block]=p.Porches;
        distantLight.Include(zone);
        return false;
    }
    internal void CloseMaps()=>distantLight.Close();
    // Sectors behind the truck vanish at once and are taken apart over the next frames.
    readonly Queue<Node3D> departures=[];
    void Retire(Node3D zone,bool whole)
    {
        if(whole){zone.QueueFree();return;}
        zone.Visible=false;departures.Enqueue(zone);
    }
    void Clear(double budget)
    {
        long begin=Stopwatch.GetTimestamp();
        while(departures.Count>0&&Stopwatch.GetElapsedTime(begin).TotalMilliseconds<budget){
            var zone=departures.Peek();
            int n=zone.GetChildCount();
            if(n==0){departures.Dequeue().QueueFree();continue;}
            zone.GetChild(n-1).Free();
        }
    }
    void Furnish(double budget)
    {
        long begin=Stopwatch.GetTimestamp();
        while(arrivals.Count>0&&Stopwatch.GetElapsedTime(begin).TotalMilliseconds<budget){
            var next=arrivals.Peek();
            if(!active.TryGetValue(next.Block,out var zone)||zone!=next.Zone||!Furnish(next))arrivals.Dequeue();
        }
    }
    public void Move(float station,bool immediate=false)
    {
        int b=(int)(Route.Mod(station)/Block);
        if(arrivals.Count>0)Furnish(immediate?1e9:Portion);
        else if(departures.Count>0)Clear(immediate?1e9:Portion*.5);
        if(here!=b||immediate){
            here=b;
            var discard=new List<int>();
            foreach(var (i,node) in active)if(Abs(Offset(i,b))>Radius+1)discard.Add(i);
            foreach(int i in discard){Retire(active[i],immediate);active.Remove(i);Detail.Remove(i);fleet.Remove(i);Lights.Porches.Remove(i);Beyond(i,true);}
            var needed=new List<int>();
            for(int j=0;j<=Radius*2;j++){
                int i=Id(b+(j%2==0?1:-1)*((j+1)/2));
                if(!active.ContainsKey(i)&&!pending.ContainsKey(i))needed.Add(i);
            }
            if(immediate){
                var data=new Piece[needed.Count];
                // Behind a loading picture or a cut every core may help.
                Parallel.For(0,needed.Count,new ParallelOptions{MaxDegreeOfParallelism=Math.Max(3,System.Environment.ProcessorCount-3)},k=>data[k]=Build(needed[k]));
                for(int k=0;k<data.Length;k++){Install(needed[k],data[k],true);data[k]=null;}
                if(needed.Count>3)Tidy.AfterJump();
            }else foreach(int i in needed)pending.Add(i,Task.Run(()=>Build(i)));
        }
        if(pending.Count==0)return;
        do {
            int done=-1;
            foreach(var (i,task) in pending){
                if(!immediate&&!task.IsCompleted)continue;
                if(Abs(Offset(i,b))<=Radius+1){
                    long mark=Trace.Clock();
                    Install(i,task.GetAwaiter().GetResult(),immediate);
                    Trace.Span("install",mark);
                }
                done=i;break;
            }
            if(done<0)break;
            pending.Remove(done);
        }while(immediate&&pending.Count>0);
    }
}
