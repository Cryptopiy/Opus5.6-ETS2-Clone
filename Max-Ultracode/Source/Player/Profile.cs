using Godot;
using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kammweg;
public sealed class Profile
{
    // One small, atomic user save. No network or platform account is involved.
    public const int Revision=1;
    public int Version=Revision;
    public Garage Unit=new();
    public int Quality=2,Sound=82,Motor=92,Rain=84;
    public int Traffic=2,Help=1,Mouse=100,Field=62,Limit=84,TimeRate=1;
    public bool Fullscreen,Motion=true,Dashboard=true,Event=true;
    // Native size. The presets with FSR 2 stay a choice for slower cards.
    public int Render=3;
    public int Delivered;
    public float TotalMetres;
    public Resume Last;
    public SceneSetup Scene=new();
    public sealed class Resume
    {
        public float Station,Remaining,Metres;
        public double Elapsed;
        public int Job=-1,Target=-1;
        public SkyMode Weather;
        public Hour Time;
        public bool Branch,TakeExit,Incident;
        public float Wet,Snow;
        public int Traffic=2;
        public bool Valid()=>Station>=0&&Station<Route.Len&&Job>=-1&&Job<Waybill.Offers.Length&&Target>=-1&&Target<Route.Stops.Length&&
            Remaining>=0&&Remaining<Route.Len*2&&Elapsed>=0&&Elapsed<1e10&&Enum.IsDefined(Weather)&&Enum.IsDefined(Time);
    }
    static readonly JsonSerializerOptions format=new(){IncludeFields=true,IgnoreReadOnlyProperties=true,WriteIndented=true};
    [JsonIgnore] public string FileName;
    public static Profile Read(bool testing,bool recover=false)
    {
        string path=ProjectSettings.GlobalizePath(testing?"user://CameraCheck.json":"user://Kammweg.json");
        Profile p=null;
        if((!testing||recover)&&File.Exists(path)){
            try{
                p=JsonSerializer.Deserialize<Profile>(File.ReadAllText(path),format);
                if(p?.Version!=Revision)p=null;
            }catch(Exception e){GD.Print("Profile could not be read: ",e.Message);}
        }
        if(p==null){
            // A first start on a 1440-line screen takes the mode that keeps 60 in rain over the fjord.
            int lines=testing?DisplayServer.WindowGetSize().Y:DisplayServer.ScreenGetSize().Y;
            p=new(){Render=lines>1200?1:3};
        }
        p.FileName=path;
        p.Validate();
        return p;
    }
    void Validate()
    {
        Quality=Math.Clamp(Quality,0,3);Render=Math.Clamp(Render,0,4);
        Traffic=Math.Clamp(Traffic,0,4);Mouse=Math.Clamp(Mouse,25,200);
        Field=Math.Clamp(Field,48,79);Limit=Math.Clamp(Limit,32,104);
        TimeRate=Math.Clamp(TimeRate,0,3);Help=Math.Clamp(Help,0,2);
        Sound=Math.Clamp(Sound,0,100);Motor=Math.Clamp(Motor,0,100);Rain=Math.Clamp(Rain,0,100);
        Unit??=new();Verify(Unit);
        if(Last!=null&&!Last.Valid())Last=null;
        if(Last!=null)Last.Traffic=Math.Clamp(Last.Traffic,0,4);
        Scene??=new();
        Scene.Validate();
    }
    public static void Verify(Garage g)
    {
        if(!Enum.IsDefined(g.Tractor))g.Select(Tractor.Veldra);
        if(!Enum.IsDefined(g.Trailer))g.Trailer=Body.Curtain;
        if(!Enum.IsDefined(g.Hub))g.Hub=Hub.Alloy;
        if(Array.IndexOf(Catalog.Tones,g.Paint)<0)g.Paint=Catalog.Tones[(int)g.Tractor];
    }
    public void Save()
    {
        if(FileName==null)return;
        try{
            string next=FileName+".next";
            File.WriteAllText(next,JsonSerializer.Serialize(this,format));
            File.Move(next,FileName,true);
        }catch(Exception e){GD.Print("Save: ",e.Message);}
    }
}

public readonly record struct Take(string Name,string English,int S,SkyMode Weather,Hour Time,
                                  bool Exit=false,bool Incident=false,bool Wall=false);
public sealed class SceneSetup
{
    public static readonly string[] Rates=["Остановлен","40 км/ч","65 км/ч","82 км/ч"];
    public static readonly float[] Velocity=[0,40/3.6f,65/3.6f,82/3.6f];
    public static readonly Take[] Sites=[
        new("Альпы","Steinjoch",1060,SkyMode.Variable,Hour.Afternoon),
        new("Фьорд","Solvik",7710,SkyMode.Drizzle,Hour.Morning),
        new("Грузовой порт","Nordhafen",13680,SkyMode.Sunrise,Hour.Early),
        new("Автобан","Westkreuz",16650,SkyMode.Sun,Hour.Morning),
        new("Деревня","Lindenau",25180,SkyMode.Sun,Hour.Sunset),
        new("У места ДТП","A 82   /   17,8",17518,SkyMode.Drizzle,Hour.Blue,false,true),
        new("Краш-тест","A 82   /   Test",Route.Impact-110,SkyMode.Variable,Hour.Afternoon,false,false,true),
        new("Вантовый мост","Solvikbrua",8626,SkyMode.Cloud,Hour.Noon),
        new("Перед тоннелем","Steinjoch",1875,SkyMode.Sun,Hour.Noon),
        new("Эстакада","Wiesen",18148,SkyMode.Sun,Hour.Afternoon,true),
        new("Мотель у трассы","Windeck",21269,SkyMode.Variable,Hour.Blue,true),
        new("Перевал","Alm",4438,SkyMode.Snow,Hour.Morning),
        new("Набережная","Kai 7",14515,SkyMode.Thunder,Hour.Night)];
    public int Site=0,Traffic=2,StartSpeed=2;
    // Proving lane: arrangement of the block, chosen speed and a running or a standing start.
    public Strike Hit=Strike.Full;
    public int Force=6,Launch=0;
    public SkyMode Weather=SkyMode.Variable;
    public Hour Time=Hour.Afternoon;
    public Viewpoint View=Viewpoint.Follow;
    public bool Auto=true,Ramps,Motion=true,Clear,Pan;
    public Garage Unit=new();
    public Take Spot=>Sites[Site];
    public float Goal=>Trial.Speeds[Force]/3.6f;
    public float Run=>Trial.Run(Force,Launch);
    public float Start=>Spot.Wall?Route.Impact-Run:Spot.S;
    public float Initial=>Spot.Wall?Launch==0?Goal:0:Velocity[StartSpeed];
    public SceneSetup Copy(){var copy=(SceneSetup)MemberwiseClone();copy.Unit=Unit.Clone();return copy;}
    public void Select(int slot)
    {
        Site=slot;
        Weather=Spot.Weather;Time=Spot.Time;Ramps=Spot.Exit;
        if(Spot.Wall){
            Auto=true;View=Viewpoint.Follow;
        }else if(View==Viewpoint.Impact)View=Viewpoint.Follow;
    }
    public void Validate()
    {
        Unit??=new();
        Profile.Verify(Unit);
        Site=Math.Clamp(Site,0,Sites.Length-1);
        Traffic=Math.Clamp(Traffic,0,4);
        if(!Enum.IsDefined(Hit))Hit=Strike.Full;
        Force=Math.Clamp(Force,0,Trial.Speeds.Length-1);Launch=Math.Clamp(Launch,0,1);
        StartSpeed=Math.Clamp(StartSpeed,0,Rates.Length-1);
        if(!Enum.IsDefined(Weather))Weather=SkyMode.Variable;
        if(!Enum.IsDefined(Time))Time=Hour.Afternoon;
        if(!Enum.IsDefined(View))View=Viewpoint.Seat;
        if(Weather==SkyMode.Sunrise)Time=Hour.Early;
    }
}
