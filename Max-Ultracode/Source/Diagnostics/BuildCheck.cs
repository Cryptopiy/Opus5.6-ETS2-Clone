using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using static System.MathF;
using static Kammweg.M;
using RS=Godot.RenderingServer;
using Clock=System.Diagnostics.Stopwatch;
namespace Kammweg;

/// <summary>Every error of the engine, the shader compiler and stderr, from any thread.
/// Warnings are counted only.</summary>
public sealed partial class FaultLog:Logger
{
    readonly Lock gate=new();
    readonly HashSet<string> seen=[];
    readonly List<string> fresh=[];
    public int Warnings;
    void Keep(string line)
    {
        line=line.Trim().ReplaceLineEndings(" / ");
        if(line.Length==0)return;
        if(line.Length>420)line=line[..420]+"…";
        lock(gate)if(seen.Count<200&&seen.Add(line))fresh.Add(line);
    }
    public override void _LogError(string function,string file,int line,string code,string rationale,bool editorNotify,
        int errorType,Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
    {
        if(errorType==(int)ErrorType.Warning){Interlocked.Increment(ref Warnings);return;}
        string source=errorType==(int)ErrorType.Shader?"ошибка шейдера":"ошибка движка";
        Keep($"{source}: {(string.IsNullOrEmpty(rationale)?code:rationale)} ({file}:{line})");
    }
    public override void _LogMessage(string message,bool error){if(error)Keep("stderr: "+message);}
    public string[] Take(){lock(gate){var list=fresh.ToArray();fresh.Clear();return list;}}
}

/// <summary>Result file of the acceptance run. The watchdog thread can still write it
/// after the main thread has stopped.</summary>
public sealed class BuildCheck
{
    public sealed record Clip(string Name,string Region,string Camera,string Weather,string Time,string Truck,string Trailer,
        double Seconds,int Frames,double AvgFps,double P95Ms,double P99Ms,double MaxMs,string Shot,
        double FromM,double ToM,double AvgKmh,int ExcludedFrames,double ExcludedSeconds,double ExcludedMaxMs);
    public sealed record Proof(string Name,bool Ok,string Detail,string[] Shots);
    public const string Excluded="Из замера исключены: загрузка, перенос машины или смена камеры и не менее 2 с (после смены камеры 1,2 с) "+
        "и 48 кадров прогрева после них, а также съёмка кадра. Время кадра — реальный интервал между началами соседних кадров.";
    const int Patience=100,Limit=8*60+20;
    static readonly JsonSerializerOptions format=new(){WriteIndented=true,PropertyNamingPolicy=JsonNamingPolicy.SnakeCaseLower,
        Encoder=JavaScriptEncoder.UnsafeRelaxedJsonEscaping};
    public readonly string Folder;
    public readonly FaultLog Log=new();
    public readonly List<string> Errors=[];
    public readonly List<Clip> Scenes=[];
    public readonly List<Proof> Checks=[];
    public string Version,Resolution="0x0",Quality,Traffic,Gpu,Cpu,Cache,Only;
    public double Scale=1,Ready;
    public bool Vsync=true;
    public int FpsLimit;
    public bool Closed{get;private set;}
    readonly Lock gate=new();
    readonly DateTime started=DateTime.Now;
    readonly System.Threading.Timer guard;
    long beat=Clock.GetTimestamp();
    readonly long birth=Clock.GetTimestamp();
    public double Age=>Clock.GetElapsedTime(birth).TotalSeconds;
    public BuildCheck(string folder)
    {
        Folder=Path.GetFullPath(folder);
        Directory.CreateDirectory(Folder);
        File.Delete(Path.Combine(Folder,"result.json"));
        OS.AddLogger(Log);
        guard=new(_=>Watch(),null,5000,5000);
    }
    public void Beat()=>Volatile.Write(ref beat,Clock.GetTimestamp());
    // A frozen window must not leave the command file waiting for the operator.
    void Watch()
    {
        double silence=Clock.GetElapsedTime(Volatile.Read(ref beat)).TotalSeconds;
        if(silence<Patience&&Age<Limit)return;
        guard.Dispose();
        Fault(Closed?$"Проверка закончена, но игра не закрылась сама за {silence:0} с":
            silence<Patience?$"Проверка не уложилась в {Limit} с":$"Нет новых кадров {silence:0} с, игра закрыта принудительно");
        Write();
        System.Diagnostics.Process.GetCurrentProcess().Kill();
    }
    public void Fault(string text)
    {
        lock(gate)if(!Errors.Contains(text))Errors.Add(text);
        GD.Print("  ОШИБКА  ",text);
    }
    public void Prove(string name,bool ok,string detail,params string[] shots)
    {
        lock(gate)Checks.Add(new(name,ok,detail,shots));
        GD.Print(ok?"  верно   ":"  НЕВЕРНО ",name,"  ·  ",detail);
        if(!ok)Fault(name+": "+detail);
    }
    public void Drain(string where)
    {
        foreach(string line in Log.Take())Fault(where+": "+line);
    }
    public void Add(Clip clip)
    {
        lock(gate)Scenes.Add(clip);
        GD.Print($"  {clip.Name}: {clip.AvgFps:0.0} к/с, p95 {clip.P95Ms:0.0} мс, p99 {clip.P99Ms:0.0} мс, максимум {clip.MaxMs:0.0} мс, {clip.Seconds:0.0} с");
    }
    public void Close(){Closed=true;Write();}
    public void Write()
    {
        lock(gate){
            string path=Path.Combine(Folder,"result.json"),part=path+".partial";
            File.WriteAllText(part,JsonSerializer.Serialize(new{
                Game="Kammweg",Version,Resolution,Vsync,FpsLimit,Errors,Scenes,Checks,Excluded,
                ShotsRelativeTo="папка этого файла",Quality,RenderScale=Scale,Traffic,Gpu,Cpu,ShaderCache=Cache,Partial=Only,Log.Warnings,
                Started=started.ToString("yyyy-MM-dd HH:mm:ss"),ReadySeconds=Math.Round(Ready,1),TotalSeconds=Math.Round(Age,1)},format));
            File.Move(part,path,true);
        }
    }
}

public sealed partial class Materials
{
    internal string[] Loaded(){string[] names=[..textures.Keys];Array.Sort(names,StringComparer.Ordinal);return names;}
}
public sealed partial class Streaming
{
    internal static int Index(float s)=>Id((int)(Route.Mod(s)/Landscape.Block));
    internal Node3D Sector(int i)=>active.GetValueOrDefault(i);
}

/// <summary>The acceptance run drives the takes of the film menu through the player's own frame
/// loop, "check=folder size=1920x1080". Nothing here runs in a normal session.</summary>
public partial class Main
{
    BuildCheck check;
    IEnumerator<int> round;
    int verdict;
    readonly record struct Print(Vector3 Foot,float S);
    readonly List<Print> prints=new(6000);
    float printed,looseWheel,looseAt,hubDrift;
    Task<(int Air,float Peak,float Where)> lap;

    void BeginCheck()
    {
        verdict=1;step=int.MaxValue/2;
        check=new(options.Arg("check")){
            Version=ProjectSettings.GetSetting("application/config/version").AsString(),
            Gpu=RS.GetVideoAdapterName(),Cpu=OS.GetProcessorName(),
            Cache=Cached("user://vulkan")||Cached("user://shader_cache")?
                "сохранён прошлым запуском":"пустой, первый запуск профиля"};
        if(options.Has("quality"))profile.Quality=Math.Clamp(options.Int("quality"),0,3);
        var window=GetWindow();
        var extent=Extent().Split('x');
        window.Mode=Window.ModeEnum.Windowed;window.Borderless=true;
        if(extent.Length==2&&int.TryParse(extent[0],out int w)&&int.TryParse(extent[1],out int h))window.Size=new(w,h);
        window.Position=DisplayServer.ScreenGetPosition(window.CurrentScreen);
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps=0;
        round=Inspection().GetEnumerator();
        GetTree().ProcessFrame+=NextCheck;
        TreeExiting+=SealCheck;
    }
    string Extent()=>options.Arg("size").ToLowerInvariant().Replace('х','x').Replace('×','x');
    // The engine creates its empty folders before this code, only older files count.
    static bool Cached(string folder)
    {
        folder=ProjectSettings.GlobalizePath(folder);
        if(!Directory.Exists(folder))return false;
        DateTime launch=System.Diagnostics.Process.GetCurrentProcess().StartTime;
        foreach(string file in Directory.EnumerateFiles(folder,"*",SearchOption.AllDirectories))
            if(File.GetLastWriteTime(file)<launch)return true;
        return false;
    }
    void NextCheck()
    {
        check.Beat();
        if(check.Closed)return;
        try{
            if(quit>0)check.Fault("Окно закрыто до конца проверки");
            else if(round.MoveNext())return;
        }catch(Exception e){
            GD.Print(e);check.Fault("Проверка прервана: "+e.Message);
        }
        check.Drain("Завершение");
        check.Close();
        verdict=check.Errors.Count==0?0:1;
        GD.Print($"Проверка закончена за {check.Age:0} с, ошибок {check.Errors.Count}");
        ShutDown();
    }
    // Errors reported while the scene is being released still count.
    void SealCheck()
    {
        int known=check.Errors.Count;
        check.Drain("Выход");
        if(!check.Closed)check.Fault("Игра остановилась до конца проверки");
        if(check.Errors.Count==known)return;
        check.Close();
        GetTree().Quit(verdict=1);
    }

    static readonly (string File,int Site,Tractor Unit,Body Load,float Speed)[] Legs=[
        ("alps",0,Tractor.Veldra,Body.Curtain,18),
        ("fjord",1,Tractor.Rovant,Body.Tanker,18),
        ("port",2,Tractor.Brannar,Body.Container,12),
        ("autobahn",3,Tractor.Veldra,Body.Lowbed,22.8f),
        ("village",4,Tractor.Rovant,Body.Curtain,11.4f)];
    static Garage Unit(Tractor truck,Body load)
    {
        var unit=new Garage{Trailer=load};unit.Select(truck);return unit;
    }
    static IEnumerable<int> Frames(int n){for(int i=0;i<n;i++)yield return 0;}
    void Cue(Garage unit,float s,float v,SkyMode sky,Hour hour,Viewpoint view,int density=2,bool incident=false,SceneSetup crash=null)
    {
        ExitShowcase();
        Spawn(unit,s,v,sky,hour,density,incident,false,false,crash);
        car.Pilot(true);
        ReadyToDrive(true);
        Angle(view);
    }
    void Angle(Viewpoint view)
    {
        camera.Select(view);
        air.Adjust(station,camera.Inside);
        camera.Frame(0,0);
    }
    IEnumerable<int> Inspection()
    {
        while(!running&&loading<5)yield return 0;
        string intro=Shot("00-loading.jpg",false);
        while(!running)yield return 0;
        check.Ready=check.Age;
        check.Vsync=DisplayServer.WindowGetVsyncMode()!=DisplayServer.VSyncMode.Disabled;
        check.FpsLimit=Engine.MaxFps;
        check.Quality=QualityName[air.Quality];check.Scale=GetViewport().Scaling3DScale;check.Traffic=Flow.Names[2];
        foreach(int i in Frames(24))yield return i;
        string menu=Shot("00-menu.jpg",false);
        Open(Page.Settings);Open(Page.Credits);
        foreach(int i in Frames(5))yield return i;
        bool credits=page==Page.Credits;
        string about=Shot("00-credits.jpg",false);
        Back();Back();
        if(options.Has("size")&&check.Resolution!=Extent())
            check.Fault($"Кадр {check.Resolution} вместо {options.Arg("size")}");
        check.Prove("Меню и сведения об источниках",credits&&page==Page.Home,"загрузка, главное меню и страница «Об игре» открываются",intro,menu,about);
        if(OS.HasFeature("template")){
            // The page above sends the reader to this folder, and the survey data requires the notice.
            string papers=Path.Combine(OS.GetExecutablePath().GetBaseDir(),"Licenses");
            int count=Directory.Exists(papers)?Directory.GetFiles(papers).Length:0;
            check.Prove("Папка Licenses",count>0,count>0?$"рядом с игрой, файлов {count}":"рядом с игрой нет папки, на которую ссылается страница «Об игре»");
        }
        check.Drain("Загрузка");

        // "only=village,seats" repeats some of the stages after a repair.
        string[] parts=options.Arg("only").Split(',',StringSplitOptions.RemoveEmptyEntries);
        if(parts.Length>0)check.Only=options.Arg("only");
        foreach(string part in parts)
            if(part is not ("seats" or "trailers" or "saving" or "crash")&&!Array.Exists(Legs,leg=>leg.File==part))check.Fault("Нет такого этапа: "+part);
        bool Wanted(string id)=>parts.Length==0||Array.IndexOf(parts,id)>=0;
        int number=0;
        string Name(string part)=>$"{++number:00}-{part}.jpg";
        foreach(var leg in Legs){
            if(!Wanted(leg.File))continue;
            var site=SceneSetup.Sites[leg.Site];
            prints.Clear();printed=-99;looseWheel=0;
            Cue(Unit(leg.Unit,leg.Load),site.S,leg.Speed,site.Weather,site.Time,Viewpoint.Seat);
            string region=Route.Landscapes[(int)Route.Area(station)];
            foreach(int i in Film(Name(leg.File+"-cab"),region+", кабина","кабина",2,7))yield return i;
            Angle(Viewpoint.Follow);
            foreach(int i in Film(Name(leg.File+"-chase"),region+", погоня","погоня",1.2f,7))yield return i;
            if(leg.File=="fjord"){
                air.Set(SkyMode.Thunder,Hour.Afternoon,true);Angle(Viewpoint.Seat);
                foreach(int i in Film(Name("storm-cab"),"Гроза, кабина","кабина",2,7))yield return i;
                check.Prove("Гроза",air.StrikeCount>0&&air.Rain>.9f&&cab.Sweep>0,$"молний {air.StrikeCount}, дворники работают, дорога мокрая на {air.Wet*100:0} %");
            }
            if(leg.File=="village"){
                air.Set(SkyMode.Variable,Hour.Night,true);Angle(Viewpoint.Seat);
                foreach(int i in Film(Name("night-cab"),"Ночь, кабина","кабина",2,7))yield return i;
                check.Prove("Ночь",air.Night>.9f&&air.AutoLights,"фары и уличные фонари включены автоматически");
            }
            Underfoot(region);
            if(leg.File=="autobahn"){
                foreach(int i in PassIncident(Name("incident-cab")))yield return i;
                foreach(int i in CrashTest(Name("crash")))yield return i;
            }
        }
        if(parts.Length>0&&Wanted("crash")&&!Wanted("autobahn"))foreach(int i in CrashTest("11-crash.jpg"))yield return i;
        lap=Task.Run(()=>RideCheck.Test(road,1));
        if(Wanted("seats"))foreach(int i in Seats())yield return i;
        if(Wanted("trailers"))foreach(int i in Trailers())yield return i;
        if(Wanted("saving"))foreach(int i in Saving())yield return i;
        while(!lap.IsCompleted)yield return 0;
        var (loose,peak,where)=lap.Result;
        check.Prove("Полный круг 30 км",loose==0,loose==0?"расчётный проезд по всему кольцу, все колёса на полотне":
            $"колесо без опоры {loose} раз, худший зазор {peak*1000:0} мм у отметки {where:0} м");
        // The list of artwork for the credits.
        if(options.Has("inventory"))File.WriteAllLines(Path.Combine(check.Folder,"textures.txt"),mats.Loaded());
        check.Drain("Проверки");
    }

    // Presentation intervals between the starts of consecutive frames, GPU stalls included.
    IEnumerable<int> Film(string file,string title,string view,float settle,float span,Func<bool> wrap=null)
    {
        static double Ms(long ticks)=>ticks*1000.0/Clock.Frequency;
        long mark=Clock.GetTimestamp(),last=mark;
        int skipped=0;double spike=0;
        do{
            yield return 0;
            long now=Clock.GetTimestamp();
            spike=Math.Max(spike,Ms(now-last));last=now;skipped++;
        }while(Ms(last-mark)<settle*1000||skipped<48);
        double idle=Ms(last-mark)/1000;
        var times=new List<double>(4096);
        float from=car.S,first=car.Distance;
        long begin=last;hubDrift=0;
        do{
            yield return 0;
            long now=Clock.GetTimestamp();
            times.Add(Ms(now-last));last=now;
            Tread();
        }while(Ms(last-begin)<span*1000&&wrap?.Invoke()!=true);
        double total=0;foreach(double t in times)total+=t;
        float to=car.S,moved=car.Distance-first;
        clean=true;
        yield return 0;yield return 0;
        string still=Shot(file);
        clean=false;
        times.Sort();
        double Rank(double share)=>Math.Round(times[Math.Clamp((int)Math.Ceiling(times.Count*share)-1,0,times.Count-1)],2);
        var unit=car.Build;
        check.Add(new(title,Route.Landscapes[(int)Route.Area(from)],view,Atmosphere.Modes[(int)air.Mode],Atmosphere.Times[(int)air.Time],
            NameOf(unit),BodyLabels[(int)unit.Trailer],Math.Round(total/1000,2),times.Count,Math.Round(1000*times.Count/total,1),
            Rank(.95),Rank(.99),Math.Round(times[^1],2),still,Math.Round(from,1),Math.Round(to,1),Math.Round(moved/total*3600,1),
            skipped,Math.Round(idle,2),Math.Round(spike,1)));
        if(!car.Pose.IsFinite()||moved<total*.003)check.Fault($"{title}: за {total/1000:0.0} с пройдено {moved:0.0} м");
        if(camera.Inside&&hubDrift>1.5f)check.Fault($"{title}: ступица руля уходила от центра кадра на {hubDrift:0.00} % ширины");
        if(!car.InTest&&(car.Contacts+car.Scrapes>0||traffic.Flow.Collisions>0))
            check.Fault($"{title}: автопилот задел {(traffic.Flow.Collisions>0?"машину":"ограждение")}");
        check.Drain(title);
    }
    // Where every tyre stands, once in one and a half metres.
    void Tread()
    {
        float loose=Max(rig.Axles.AirGap,rig.Bogie.AirGap);
        if(loose>looseWheel){looseWheel=loose;looseAt=car.S;}
        if(camera.Inside)hubDrift=Max(hubDrift,Abs(HubOffset()));
        if(car.InTest||Abs(car.Distance-printed)<1.5f)return;
        printed=car.Distance;
        foreach(var w in rig.Axles.All)prints.Add(new(w.Mesh.GlobalPosition-car.Pose.Basis.Y*VehicleArt.Radius,car.S-w.Position.Z));
        foreach(var w in rig.Bogie.All)prints.Add(new(w.Mesh.GlobalPosition-car.TrailerPose.Basis.Y*VehicleArt.Radius,car.TrailS+car.Bogie-w.Position.Z));
    }
    float HubOffset()
    {
        float width=GetViewport().GetVisibleRect().Size.X;
        return 100*(lens.UnprojectPosition(cab.HubPosition).X/width-.5f);
    }
    // Intersect the triangles that are on the graphics card below every recorded tyre. The
    // analytic road would hide a missing sector, an open seam or soil above the asphalt.
    void Underfoot(string region)
    {
        static int K(float v)=>(int)Floor(v*.4f);
        var wanted=new HashSet<(int,int)>();var sectors=new HashSet<int>();
        foreach(var p in prints){
            wanted.Add((K(p.Foot.X),K(p.Foot.Z)));
            for(int d=-1;d<=1;d++)sectors.Add(Streaming.Index(p.S+4*d));
        }
        Dictionary<(int,int),List<(Vector3 A,Vector3 B,Vector3 C)>> deck=[],soil=[];
        int absent=0;
        foreach(int i in sectors){
            if(scenery.Sector(i) is not {} zone){absent++;continue;}
            foreach(var node in zone.GetChildren()){
                string id=node.Name;
                if(id is not ("Asphalt" or "Land")||node is not MeshInstance3D{Mesh:ArrayMesh mesh} part||!part.IsVisibleInTree())continue;
                var bins=id=="Land"?soil:deck;
                for(int s=0;s<mesh.GetSurfaceCount();s++){
                    using var data=mesh.SurfaceGetArrays(s);
                    var pts=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var idx=data[(int)Mesh.ArrayType.Index].AsInt32Array();
                    for(int j=0;j+2<idx.Length;j+=3){
                        Vector3 a=pts[idx[j]],b=pts[idx[j+1]],c=pts[idx[j+2]];
                        int x1=K(Max(a.X,Max(b.X,c.X))),z1=K(Max(a.Z,Max(b.Z,c.Z)));
                        for(int x=K(Min(a.X,Min(b.X,c.X)));x<=x1;x++)for(int z=K(Min(a.Z,Min(b.Z,c.Z)));z<=z1;z++){
                            if(!wanted.Contains((x,z)))continue;
                            if(!bins.TryGetValue((x,z),out var list))bins[(x,z)]=list=[];
                            list.Add((a,b,c));
                        }
                    }
                }
            }
        }
        static float Level(Dictionary<(int,int),List<(Vector3 A,Vector3 B,Vector3 C)>> bins,Vector3 p,bool top)
        {
            float best=float.NaN;
            if(!bins.TryGetValue((K(p.X),K(p.Z)),out var list))return best;
            foreach(var (a,b,c) in list){
                float x1=b.X-a.X,z1=b.Z-a.Z,x2=c.X-a.X,z2=c.Z-a.Z,x=p.X-a.X,z=p.Z-a.Z,det=x1*z2-x2*z1;
                if(Abs(det)<1e-7f)continue;
                float u=(x*z2-x2*z)/det,v=(x1*z-x*z1)/det;
                if(u< -.001f||v< -.001f||u+v>1.001f)continue;
                float y=a.Y+u*(b.Y-a.Y)+v*(c.Y-a.Y);
                if(float.IsNaN(best)||(top?y>best:Abs(y-p.Y)<Abs(best-p.Y)))best=y;
            }
            return best;
        }
        int holes=0,buried=0;float worst=0,at=0,hole=0,mud=0;
        foreach(var p in prints){
            float y=Level(deck,p.Foot,false);
            if(float.IsNaN(y)||Abs(y-p.Foot.Y)>.4f){holes++;hole=p.S;continue;}
            if(Abs(y-p.Foot.Y)>Abs(worst)){worst=y-p.Foot.Y;at=p.S;}
            float ground=Level(soil,p.Foot,true);
            if(ground>y+.015f){buried++;mud=p.S;}
        }
        float from=prints.Count>0?prints[0].S:0,to=prints.Count>0?prints[^1].S:0;
        bool ok=prints.Count>200&&holes==0&&absent==0&&buried==0&&Abs(worst)<.06f&&looseWheel<.01f;
        string text=$"{Route.Mod(from):0}–{Route.Mod(to):0} м, {prints.Count} опор колёс по видимой сетке, наибольшее расхождение {Abs(worst)*1000:0} мм у {Route.Mod(at):0} м, зазор под шиной {looseWheel*1000:0.0} мм";
        if(holes>0)text+=$", нет полотна под {holes} опорами, последняя у {Route.Mod(hole):0} м";
        if(absent>0)text+=$", не загружено участков {absent}";
        if(buried>0)text+=$", грунт выше асфальта под {buried} опорами у {Route.Mod(mud):0} м";
        if(looseWheel>=.01f)text+=$" у {looseAt:0} м";
        check.Prove("Непрерывность дороги, "+region,ok,text);
        check.Drain("Непрерывность дороги");
    }
    IEnumerable<int> PassIncident(string file)
    {
        var site=SceneSetup.Sites[5];
        Cue(Unit(Tractor.Brannar,Body.Curtain),Route.Incident-255,18,site.Weather,site.Time,Viewpoint.Seat,2,true);
        float shift=0;
        bool Passed()
        {
            if(Abs(car.S-Route.Incident)<30){
                var q=road.Sample(car.S);shift=Max(shift,(q.Lane-car.Offset)/q.Width);
            }
            return car.S>Route.Incident+72;
        }
        foreach(int i in Film(file,"ДТП, объезд перекрытой полосы","кабина",2,32,Passed))yield return i;
        bool ok=Passed()&&shift>.8f&&traffic.Flow.Collisions==0&&car.Contacts+car.Scrapes==0;
        check.Prove("ДТП",ok,$"сдвиг влево на {shift:0.00} полосы, ближайший боковой зазор {traffic.Flow.NearSide:0.00} м, касаний {traffic.Flow.Collisions+car.Contacts+car.Scrapes}, позиция {car.S:0} м",check.Scenes[^1].Shot);
    }
    float arranged;
    // The page with the bar stays until the metal of both vehicles is cut.
    IEnumerable<int> Arranged(string still="")
    {
        foreach(int i in Frames(3))yield return i;
        var wait=Clock.StartNew();
        while(Arming&&wait.Elapsed.TotalSeconds<90){
            if(still!=""&&rig.Remains?.Progress>.3f){Shot(still,false);still="";}
            yield return 0;
        }
        arranged=(float)wait.Elapsed.TotalSeconds;
    }
    IEnumerable<int> CrashTest(string file)
    {
        var site=SceneSetup.Sites[6];
        var plan=profile.Scene;
        plan.Hit=Strike.Full;plan.Force=Array.IndexOf(Trial.Speeds,60);plan.Launch=0;plan.Auto=true;
        Cue(Unit(Tractor.Veldra,Body.Container),Route.Impact-plan.Run,plan.Initial,site.Weather,site.Time,Viewpoint.Impact,0,false,plan);
        foreach(int i in Arranged("crash-prepare.jpg"))yield return i;
        check.Prove("Подготовка краш-теста",!rig.Preparing(car),$"страница с полосой, {arranged:0.0} с","crash-prepare.jpg");
        foreach(int i in Film(file,"Краш-тест","у барьера",2,22,()=>car.Impacted&&car.ImpactTime>2.4f))yield return i;
        float speed=car.ImpactSpeed*3.6f,crush=car.FrameCrush;
        bool hit=car.Impacted&&speed>40&&crush>.3f&&car.Pose.IsFinite()&&car.TrailerPose.IsFinite();
        RestartSection();
        foreach(int i in Frames(50))yield return i;
        bool again=!car.Impacted&&car.InTest&&car.FrameCrush==0&&car.Speed>0;
        check.Prove("Краш-тест",hit&&again,hit?$"удар на {speed:0.0} км/ч, рама смята на {crush:0.00}, повторный разгон {(again?"начат, повреждения сброшены":"не начался")}":
            $"удара нет или он не разрушает машину: {speed:0.0} км/ч, смятие {crush:0.00}",check.Scenes[^1].Shot);
        check.Drain("Краш-тест");
        // The unit is exchanged between the runs and goes back on the road, as from the menu.
        foreach(var (tractor,body,strike,pace) in new (Tractor,Body,Strike,int)[]{
            (Tractor.Brannar,Body.Curtain,Strike.Oblique,90),(Tractor.Rovant,Body.Tanker,Strike.Offset,60),(Tractor.Veldra,Body.Lowbed,Strike.Glance,90)}){
            plan.Hit=strike;plan.Force=Array.IndexOf(Trial.Speeds,pace);
            Cue(Unit(tractor,body),Route.Impact-plan.Run,plan.Initial,site.Weather,site.Time,strike==Strike.Offset?Viewpoint.Seat:Viewpoint.Impact,0,false,plan);
            string title=$"{NameOf(car.Build)}, {Trial.Names[(int)strike].ToLowerInvariant()}, {pace} км/ч";
            foreach(int i in Arranged())yield return i;
            var limit=Clock.StartNew();double before=0,longest=0;
            while(!(car.Impacted&&car.ImpactTime>1.5f)&&limit.Elapsed.TotalSeconds<32){
                yield return 0;
                double now=limit.Elapsed.TotalMilliseconds;
                if(car.Impacted&&car.ImpactTime<.8f)longest=Math.Max(longest,now-before);
                before=now;
            }
            bool struck=car.Impacted&&rig.Remains?.Active==true&&car.Pose.IsFinite()&&car.TrailerPose.IsFinite();
            string still=Shot($"crash-{strike.ToString().ToLowerInvariant()}.jpg");
            Cue(Unit(tractor,body),17000,19,SkyMode.Sun,Hour.Afternoon,Viewpoint.Follow,0);
            foreach(int i in Frames(45))yield return i;
            bool sound=!car.InTest&&!car.Impacted&&rig.Remains?.Active!=true&&car.FrameCrush==0&&car.Speed>20;
            check.Prove("Краш-тест, "+title,struck&&sound,struck?(sound?$"удар виден, самый длинный кадр удара {longest:0} мс, после возврата в рейс машина цела":"после возврата в рейс остались следы удара"):"удара не было или повреждения не показаны",still);
            check.Drain("Краш-тест, "+title);
        }
    }
    // The world is frozen while pairs of pictures are compared, so only the switched layer differs.
    IEnumerable<int> Seats()
    {
        for(int k=0;k<3;k++){
            Cue(Unit((Tractor)k,(Body)k),Route.Start,0,SkyMode.Variable,Hour.Afternoon,Viewpoint.Seat,0);
            car.Pilot(false);clean=true;
            foreach(int i in Frames(32))yield return i;
            frozen=true;
            string tag=((Tractor)k).ToString().ToLowerInvariant(),title=NameOf(car.Build);
            float hub=HubOffset(),side=(cab.Seat.AffineInverse()*lens.GlobalPosition).X;
            float turn=Rad(Yaw(-lens.GlobalBasis.Z)-Yaw(-cab.Seat.Basis.Z))/Deg;
            check.Prove("Посадка, "+title,Abs(hub)<=1.5f&&Abs(side)<.02f&&Abs(turn)<1&&Abs(car.Steer)<.001f,
                $"ступица руля в {hub:+0.00;-0.00;0.00} % ширины от центра кадра при допуске 1,5 %, глаза в {side*1000:0} мм от оси руля, взгляд повёрнут на {turn:0.0}°",
                Shot("seat-"+tag+".jpg"));
            for(int j=0;j<2;j++){
                string name=j==0?"левое":"правое";
                camera.PoseForTest(j==0?39:-47,-3,1,false);
                foreach(int i in Frames(8))yield return i;
                var view=cab.Looking(j);
                bool seen=(cab.VisibleReturns&(1<<j))!=0;
                var full=Reflection(view);
                uint mask=view.CullMask;view.CullMask=mask&~VehicleArt.Load;
                foreach(int i in Frames(4))yield return i;
                var bare=Reflection(view);
                view.CullMask=mask;
                foreach(int i in Frames(3))yield return i;
                string still="mirror-"+tag+(j==0?"-left.jpg":"-right.jpg");
                full.SaveJpg(Path.Combine(check.Folder,still),.93f);
                var (mean,spread)=Tone(full);float part=Differ(full,bare);
                check.Prove($"Зеркало {name}, {title}",seen&&mean>.05f&&spread>.03f&&part>.02f,
                    $"средняя яркость {mean:0.00}, разброс {spread:0.00}, прицеп занимает {part*100:0.0} % отражения"+(seen?"":", стекло не отрисовано"),still);
                full.Dispose();bare.Dispose();
            }
            frozen=false;
            check.Drain("Кабина "+title);
        }
    }
    static Image Reflection(Camera3D view)
    {
        var img=view.GetViewport().GetTexture().GetImage();
        // The mirrors keep the light of the scene, a print needs the curve of the screen.
        img.Convert(Image.Format.Rgb8);img.LinearToSrgb();return img;
    }
    Image Picture()
    {
        var img=GetViewport().GetTexture().GetImage();
        img.Convert(Image.Format.Rgb8);
        img.Resize(480,Math.Max(1,480*img.GetHeight()/img.GetWidth()),Image.Interpolation.Bilinear);
        return img;
    }
    static (float Mean,float Spread) Tone(Image img)
    {
        var px=img.GetData();
        double sum=0,square=0;int n=px.Length/3;
        for(int i=0;i+2<px.Length;i+=3){
            double y=(px[i]*.2126+px[i+1]*.7152+px[i+2]*.0722)/255;sum+=y;square+=y*y;
        }
        double mean=sum/n;
        return ((float)mean,(float)Math.Sqrt(Math.Max(0,square/n-mean*mean)));
    }
    static float Differ(Image a,Image b)
    {
        byte[] p=a.GetData(),q=b.GetData();
        int count=0,n=Math.Min(p.Length,q.Length)/3;
        for(int i=0;i<n*3;i+=3)
            if(Math.Abs(p[i]-q[i])+Math.Abs(p[i+1]-q[i+1])+Math.Abs(p[i+2]-q[i+2])>42)count++;
        return n==0?0:(float)count/n;
    }
    IEnumerable<int> Trailers()
    {
        for(int k=0;k<4;k++){
            Cue(Unit((Tractor)(k%3),(Body)k),Route.Start,0,SkyMode.Variable,Hour.Afternoon,Viewpoint.Follow,0);
            car.Pilot(false);clean=true;
            foreach(int i in Frames(30))yield return i;
            frozen=true;
            foreach(int i in Frames(4))yield return i;
            string still=Shot($"trailer-{((Body)k).ToString().ToLowerInvariant()}.jpg");
            using var with=Picture();
            rig.LoadNode.Visible=false;
            foreach(int i in Frames(10))yield return i;
            using var without=Picture();
            rig.LoadNode.Visible=true;
            frozen=false;
            float part=Differ(with,without),hitch=(car.TrailerPose*V(0,car.Truck.Hitch,0)).DistanceTo(car.King);
            check.Prove("Прицеп, "+BodyLabels[k],part>.03f&&hitch<.01f&&rig.Trim.Trailer==(Body)k&&rig.Bogie.All.Count>=4,
                $"с тягачом {NameOf(car.Build)}, занимает {part*100:0.0} % кадра, сцепка сходится до {hitch*1000:0.0} мм",still);
            check.Drain("Прицеп "+BodyLabels[k]);
        }
    }
    // The run has its own file, CameraCheck.json. The player's save is never opened.
    IEnumerable<int> Saving()
    {
        ReturnHome();
        foreach(int i in Frames(3))yield return i;
        profile.Unit.Select(Tractor.Rovant);profile.Unit.Paint=Catalog.Tones[3];profile.Unit.Hub=Hub.Bright;
        profile.Sound=37;profile.Mouse=135;profile.Dashboard=false;profile.Delivered=4;
        Launch(0);car.Pilot(true);
        foreach(int i in Frames(90))yield return i;
        Remember();profile.Save();
        string before=JsonSerializer.Serialize(profile,whole);
        var copy=Profile.Read(true,true);
        bool same=before==JsonSerializer.Serialize(copy,whole)&&copy.Last!=null;
        var spot=profile.Last;
        ReturnHome();
        foreach(int i in Frames(3))yield return i;
        profile=Profile.Read(true,true);
        Launch(-1,true);
        float gap=Abs(Route.Diff(car.S,spot.Station)),rest=Abs(way.Remaining-spot.Remaining);
        var lost=new List<string>();
        void Kept(bool ok,string what){if(!ok)lost.Add(what);}
        Kept(same,"файл");Kept(gap<.5f&&rest<1&&way.Index==0,"место в рейсе");Kept(air.Mode==spot.Weather&&air.Time==spot.Time,"погода");
        Kept(car.Build.Tractor==Tractor.Rovant&&car.Build.Paint==Catalog.Tones[3]&&car.Build.Hub==Hub.Bright,"тягач");
        Kept(car.Build.Trailer==Waybill.Offers[0].Freight,"прицеп");Kept(profile.Sound==37&&profile.Mouse==135&&!profile.Dashboard,"настройки");
        foreach(int i in Frames(6))yield return i;
        check.Prove("Сохранение и чтение профиля",lost.Count==0,lost.Count==0?
            $"файл прочитан без потерь, рейс продолжен в {gap:0.00} м от места сохранения, остаток пути сошёлся до {rest:0.00} м":
            "не восстановлено: "+string.Join(", ",lost));
        check.Drain("Профиль");
    }
    static readonly JsonSerializerOptions whole=new(){IncludeFields=true,IgnoreReadOnlyProperties=true};
    string Shot(string name,bool scene=true)
    {
        using var img=GetViewport().GetTexture().GetImage();
        img.Convert(Image.Format.Rgb8);
        string extent=$"{img.GetWidth()}x{img.GetHeight()}";
        if(scene&&extent!=check.Resolution)check.Fault($"Размер кадра {name} изменился: {extent}");
        check.Resolution=extent;
        if(img.SaveJpg(Path.Combine(check.Folder,name),.94f)!=Error.Ok)check.Fault("Не записан кадр "+name);
        if(scene){
            img.Resize(480,Math.Max(1,480*img.GetHeight()/img.GetWidth()),Image.Interpolation.Bilinear);
            var (mean,spread)=Tone(img);
            if(mean<.012f||spread<.008f)check.Fault($"Пустой кадр {name}: яркость {mean:0.000}, разброс {spread:0.000}");
        }
        return name;
    }
}
