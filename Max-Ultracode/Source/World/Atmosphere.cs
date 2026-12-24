using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Env=Godot.Environment;
namespace Kammweg;

public enum SkyMode { Sun, Variable, Cloud, Fog, Drizzle, Thunder, Snow, Sunrise }
public enum Hour { Early, Morning, Noon, Afternoon, Sunset, Blue, Night }

/// <summary>Single source for light, specular environment, weathering and cabin response.
/// Moisture is integrated over time so a shower leaves a wet road behind.</summary>
public sealed class Atmosphere
{
    public static readonly string[] Modes={"Ясно","Переменная облачность","Пасмурно","Густой туман","Мелкий дождь","Гроза и ливень","Снегопад","Рассвет после дождя"};
    public static readonly string[] Times={"05:50  Рассвет","08:20  Утро","12:45  Полдень","16:10  День","19:40  Закат","20:35  Сумерки","23:10  Ночь"};
    public static readonly float[] Hours={5.83f,8.33f,12.75f,16.17f,19.67f,20.58f,23.17f};
    public static readonly float[] Heights={8.22f,23,48,31,8.2f,4.7f,20.57f};
    public static readonly float[] Azimuths={.6626f,-1.08f,-2.36f,1.24f,-1.16f,.52f,1.083f};
    public SkyMode Mode{get;private set;}
    public Hour Time{get;private set;}
    public float Night, Wet, Snow, Rain, Snowfall, Wind, Fog, Flash, Tunnel, VehicleTunnel, Exposure, Inside, Clock;
    public bool AutoLights=>Night>.216f||Rain>.1f||Mode is SkyMode.Fog or SkyMode.Snow||VehicleTunnel>.03f;
    public readonly Env World,Mirror,Optic;
    public readonly DirectionalLight3D Sun;
    public readonly ShaderMaterial SkyMat;
    public Vector3 LightDir;
    readonly Materials mats;
    float wetGoal,snowGoal,clearEnergy,ambient,baseExposure;
    float steadyFog,glint,air,adapt;
    public int Quality {get;private set;}=2;
    public float StrikeTime=4.2f;
    public int StrikeCount;
    public float AzimuthOffset,Tilt;
    public float Sunshine{get;private set;}=1;
    /// <summary>A closed rain or fog cover. The direct light is a tenth of the sky's and casts a faint shade.</summary>
    public bool Overcast{get;private set;}
    Vector3 sunlightAt,previousSun;
    float incident=1;
    public Atmosphere(Node3D scene,Materials library)
    {
        mats=library;
        SkyMat=mats.Custom("skydome","sky");
        SkyMat.SetShaderParameter(Word.Of("patchy"),mats.Tex("cloud.hdr"));
        SkyMat.SetShaderParameter(Word.Of("cirrus"),mats.Tex("noise.png"));
        var sky=new Sky{SkyMaterial=SkyMat,ProcessMode=Sky.ProcessModeEnum.Realtime,RadianceSize=Sky.RadianceSizeEnum.Size256};
        World=new Env{
            BackgroundMode=Env.BGMode.Sky,Sky=sky,
            AmbientLightSource=Env.AmbientSource.Sky, AmbientLightColor=C(0xb7c9da), AmbientLightSkyContribution=.74f,
            ReflectedLightSource=Env.ReflectionSource.Sky,
            // AgX keeps detail in the shade of a rock face and in a white tarpaulin on the same frame.
            TonemapMode=Env.ToneMapper.Agx,TonemapExposure=1,TonemapAgxContrast=1.42f,TonemapAgxWhite=10,
            GlowEnabled=true,GlowBlendMode=Env.GlowBlendModeEnum.Additive,GlowIntensity=.18f, GlowStrength=1,
            GlowBloom=.015f,GlowHdrScale=1.2f,GlowHdrThreshold=1.18f,
            SsaoEnabled=true,SsaoRadius=.84f,SsaoIntensity=1.84f,SsaoPower=1.58f,SsaoDetail=.68f,SsaoSharpness=.87f,SsaoLightAffect=.21f,
            SsilEnabled=true,SsilRadius=2.3f,SsilIntensity=.74f,SsilSharpness=.82f,
            SsrEnabled=true,SsrMaxSteps=96,SsrDepthTolerance=.36f,
            FogEnabled=true,FogDensity=.00028f,FogSkyAffect=.04f,FogLightEnergy=.87f,FogLightColor=C(0xbdd1e0),FogSunScatter=.115f,
            FogAerialPerspective=.20f,AdjustmentEnabled=true,AdjustmentSaturation=1.05f,AdjustmentContrast=1f
        };
        Mirror=(Env)World.Duplicate();Mirror.Sky=sky;
        Mirror.SsaoEnabled=false;Mirror.SsilEnabled=false;Mirror.SsrEnabled=false;Mirror.GlowEnabled=false;Mirror.VolumetricFogEnabled=false;
        // Water, chrome and mirrors keep their pictures in the light of the scene. The lens develops
        // them once, together with everything else. Developed twice, a grey sky turned to snow on a wet road.
        Optic=(Env)Mirror.Duplicate();Optic.Sky=sky;
        Optic.TonemapMode=Env.ToneMapper.Linear;Optic.TonemapExposure=1;Optic.AdjustmentEnabled=false;
        scene.AddChild(new WorldEnvironment{Name="Atmosphere",Environment=World});
        Sun=new DirectionalLight3D{Name="Key",ShadowEnabled=true,LightAngularDistance=.36f,
            DirectionalShadowMode=DirectionalLight3D.ShadowMode.Parallel4Splits,
            DirectionalShadowBlendSplits=true,DirectionalShadowMaxDistance=300,DirectionalShadowFadeStart=.72f,
            DirectionalShadowSplit1=.055f,DirectionalShadowSplit2=.18f,DirectionalShadowSplit3=.43f,
            ShadowBias=.036f,ShadowNormalBias=.85f,LightSpecular=.89f,ShadowOpacity=.96f};
        scene.AddChild(Sun);
        Set(SkyMode.Variable,Hour.Afternoon,true);
    }
    // Development only: compares prints of the same negative on fixed frames.
    float printGain=1.42f,fillGain=1.07f,bounceGain=1.3f;
    public void Look(Options o)
    {
        if(!o.Has("look"))return;
        var v=o.Arg("look").Split(':');
        float N(int i,float d)=>i<v.Length&&float.TryParse(v[i],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var x)?x:d;
        foreach(var env in new[]{World,Mirror}){
            env.TonemapMode=v[0]=="agx"?Env.ToneMapper.Agx:v[0]=="filmic"?Env.ToneMapper.Filmic:Env.ToneMapper.Aces;
            env.TonemapAgxContrast=N(2,env.TonemapAgxContrast);env.TonemapAgxWhite=N(3,env.TonemapAgxWhite);
            env.AdjustmentSaturation=N(4,env.AdjustmentSaturation);env.AdjustmentContrast=N(5,env.AdjustmentContrast);
        }
        printGain=N(1,printGain);fillGain=N(6,fillGain);bounceGain=N(7,bounceGain);
        Refresh();
    }
    // The operator locks the light for the take. The instruments and the
    // belfry continue from the chosen hour at simulation speed.
    float clockOrigin;
    public float WatchSeconds=>Wrap(Round(Hours[(int)Time]*60)*60+Clock-clockOrigin,86400);
    public string ClockText=>$"{(int)(WatchSeconds/3600):D2}:{(int)(WatchSeconds/60)%60:D2}";
    public readonly record struct State(SkyMode Mode,Hour Time,float Wet,float Snow,float Clock,float Strike,float Flash,
        float Inside,float Adapt,int Count,float Origin);
    public State Save()=>new(Mode,Time,Wet,Snow,Clock,StrikeTime,Flash,Inside,adapt,StrikeCount,clockOrigin);
    public void Restore(State state)
    {
        Set(state.Mode,state.Time,true);
        Wet=state.Wet;Snow=state.Snow;Clock=state.Clock;StrikeTime=state.Strike;clockOrigin=state.Origin;
        Inside=state.Inside;adapt=state.Adapt;Flash=state.Flash;StrikeCount=state.Count;
    }
    public void Adjust(float station,bool inside)
    {
        Inside=inside?1:0;adapt=S(-5,19,Route.Depth(Route.Tunnels,station));
        Tick(0,station,inside);
    }
    SideSun side;
    internal static bool Far;
    public void Detail(int quality)
    {
        Quality=quality;
        side??=SideSun.Attach(Sun,this);side.Detail(quality);
        World.SsaoEnabled=quality>=1;World.SsilEnabled=quality>=2;World.SsrEnabled=quality>=1;
        World.SsrMaxSteps=quality==3?128:72;
        Shade();
        Sun.LightAngularDistance=quality>=2?.35f:0;
        Sun.DirectionalShadowBlendSplits=quality>=1;
        Refresh();
    }
    // The faint shade of an overcast day ends well before the haze does, two cascades hold it.
    void Shade()
    {
        Overcast=Time!=Hour.Night&&clearEnergy<.36f&&!Far;
        Sun.DirectionalShadowMaxDistance=(Overcast?.34f:1)*(Quality switch{0=>110,1=>190,2=>285,_=>378});
        Sun.DirectionalShadowMode=Overcast?DirectionalLight3D.ShadowMode.Parallel2Splits:DirectionalLight3D.ShadowMode.Parallel4Splits;
        Sun.DirectionalShadowSplit1=Overcast?.24f:.055f;
    }
    public void Set(SkyMode mode,Hour hour,bool snap=false)
    {
        var aim=mode==SkyMode.Sunrise?Hour.Early:hour;
        if(aim!=Time||snap)clockOrigin=Clock;
        Mode=mode;Time=aim;
        RenderingServer.GlobalShaderParameterSet(Word.Of("km_time"),WatchSeconds/3600);
        Night=Time switch {Hour.Night=>1,Hour.Blue=>.71f,Hour.Early=>.25f,Hour.Sunset=>.13f,_=>0};
        Rain=mode switch {SkyMode.Drizzle=>.43f,SkyMode.Thunder=>1,_=>0};
        Snowfall=mode==SkyMode.Snow?1:0;
        wetGoal=mode switch {SkyMode.Drizzle=>.78f,SkyMode.Thunder=>1,SkyMode.Snow=>.36f,SkyMode.Sunrise=>.93f,_=>0};
        snowGoal=Snowfall;
        if(snap||mode==SkyMode.Sunrise){Wet=wetGoal;Snow=snowGoal;}
        Flash=0;StrikeTime=3.95f;Wind=.36f+Rain*.78f+Snowfall*.51f;
        Refresh();
        Tick(0,0,false);
    }
    public void Refresh()
    {
        int hr=(int)Time;
        Sunshine=incident=1;previousSun=Vector3.Zero;
        bool low=Time is Hour.Early or Hour.Sunset or Hour.Blue, night=Time==Hour.Night;
        float el=Deg*Heights[hr]+Tilt,az=Azimuths[hr]+AzimuthOffset;
        LightDir=Heading(az)*Cos(el)+Y*Sin(el);
        Sun.Basis=Frame(-LightDir,Y);
        float coverage=Mode switch{SkyMode.Sun=>0f,SkyMode.Variable=>.08f,SkyMode.Cloud=>.95f,SkyMode.Fog=>1f,SkyMode.Drizzle=>1f,SkyMode.Thunder=>1f,SkyMode.Snow=>.94f,_=>.13f};
        float heavy=Mode switch{SkyMode.Thunder=>1,SkyMode.Drizzle=>.58f,SkyMode.Snow=>.42f,_=>0};
        float mist=Mode switch{SkyMode.Fog=>.97f,SkyMode.Drizzle=>.1f,SkyMode.Snow=>.24f,SkyMode.Thunder=>.06f,_=>0};
        steadyFog=Mode switch{SkyMode.Sun=>.000115f,SkyMode.Variable=>.000155f,SkyMode.Cloud=>.00031f,SkyMode.Fog=>.0185f,SkyMode.Drizzle=>.00019f,SkyMode.Thunder=>.00036f,SkyMode.Snow=>.00108f,_=>.00077f};
        if(night)steadyFog=Max(.000539f,steadyFog);
        float damp=1-.91f*coverage;
        glint=night?.061f:Time==Hour.Blue?.238f:1;
        clearEnergy=glint*damp*(low?2.45f:3.26f);
        if(night)clearEnergy=.312f-.196f*coverage;
        bool rising=Time==Hour.Early;
        bool sunrise=Mode==SkyMode.Sunrise;
        if(rising)clearEnergy*=sunrise?.93f:.646f;
        Shade();
        // Behind a closed cloud there is no disc to mirror, a wet road must not shine as if there were.
        Sun.LightSpecular=(night?.291f:sunrise?.23f:rising?.405f:Time==Hour.Sunset?.582f:.89f)*(night?1:1-.94f*coverage);
        float skyEnergy=Time switch{Hour.Night=>.209f,Hour.Blue=>.598f,Hour.Early=>.787f,Hour.Sunset=>.93f,_=>1.35f};
        // Under rain the cloud itself is the lamp: it stays the brightest part of the picture
        // above dark slopes and a black road. The ground keeps its light, the sky gets its own back.
        float shine=night?1:Mode switch{SkyMode.Drizzle=>1.62f,SkyMode.Thunder=>1.22f,_=>1};
        air=skyEnergy*(1-.23f*coverage)*(1-.43f*heavy)*shine;
        ambient=(night?.591f:Time==Hour.Blue?.614f:low?.68f:.78f)*(1-(night?.116f:.38f)*heavy)*Pow(shine,-.87f);
        baseExposure=Time switch{Hour.Night=>1.288f,Hour.Blue=>1.09f,Hour.Early=>1.21f,Hour.Sunset=>1.025f,Hour.Noon=>.79f,_=>.886f};
        // The rain has just gone. The operator opens up for the wet valley and lets the horizon glow.
        if(sunrise){baseExposure*=1.34f;air*=1.12f;}
        // A camera metered for a sunlit road underexposes dark foliage in
        // diffuse daylight. A grey sky fills shadows from the whole dome.
        if(Time==Hour.Noon)ambient*=1.14f;
        float diffuse=Mode switch{SkyMode.Drizzle=>1, SkyMode.Thunder=>.864f,
            SkyMode.Cloud=>.307f,SkyMode.Snow=>.134f,SkyMode.Fog=>.121f,_=>0};
        diffuse*=night?0:Time==Hour.Blue?.22f:low?.67f:1;
        ambient*=1+diffuse*1.272f;
        baseExposure*=1+diffuse*(Time==Hour.Noon?.676f:.504f);
        string tex=night?"night":Time switch{Hour.Early or Hour.Sunset=>"sunset",Hour.Blue=>"dawn",_=>Mode==SkyMode.Sun?"clear":"cloud"};
        string layer=heavy>.20f?"storm":"over";
        float pivot=tex switch{"clear"=>.261f,"cloud"=>.29f,"sunset"=>.466f,_=>.46f};
        Color sunlight=night?C(0xa6c8ff):Time switch{Hour.Early=>C(0xffa552),Hour.Sunset=>C(0xffc97f),Hour.Blue=>C(0xf69566),Hour.Morning=>C(0xffe6c6),Hour.Afternoon=>C(0xffe4bd),_=>C(0xfff5e6)};
        Sun.LightColor=sunlight.Lerp(C(0xd2dff4),coverage*.67f);
        Color tint=night?C(0x93acd5):Time switch{Hour.Early=>C(0xe4eaff),Hour.Sunset=>C(0xffdac7),Hour.Blue=>C(0xc8d1e5),_=>C(0xe4efff)};
        // At sunset only the side of the sun is warm, the shader gives it its own gradient.
        if(Time==Hour.Sunset)tint=C(0xf6eef0);
        Color haze=night?C(0x364d69):Time==Hour.Blue?C(0xa6b2cf):rising?(sunrise?C(0xe3c6ab):C(0xa6b7cd)):low?C(0xffe6ce):C(0xb1c9df);
        haze=haze.Lerp(C(0xa8bbce),coverage*(night?.12f:.7f));
        SkyMat.SetShaderParameter(Word.Of("panorama"),mats.Tex(tex+".hdr"));
        SkyMat.SetShaderParameter(Word.Of("layer_tex"),mats.Tex(layer+".hdr"));
        SkyMat.SetShaderParameter(Word.Of("sun_dir"),LightDir);
        SkyMat.SetShaderParameter(Word.Of("sun_tint"),Sun.LightColor);
        SkyMat.SetShaderParameter(Word.Of("sky_tint"),tint);
        SkyMat.SetShaderParameter(Word.Of("haze"),haze);
        SkyMat.SetShaderParameter(Word.Of("grade"),V(air,glint*(1-coverage),coverage));
        SkyMat.SetShaderParameter(Word.Of("horizon"),V(pivot,heavy,Night));
        SkyMat.SetShaderParameter(Word.Of("veil"),mist);
        // Light returned by the sunlit ground. Walls and trunks in the shade see half of it.
        float open=clearEnergy*Sin(Max(.05f,el));
        var warm=Sun.LightColor.SrgbToLinear();
        var ground=new Color(.205f,.197f,.152f)*(open*bounceGain);
        SkyMat.SetShaderParameter(Word.Of("bounce"),V(ground.R*warm.R,ground.G*warm.G,ground.B*warm.B));
        SkyMat.SetShaderParameter(Word.Of("first_light"),rising?(sunrise?.46f:.651f):0f);
        World.FogLightColor=Mirror.FogLightColor=haze;
        World.FogSunScatter=Mirror.FogSunScatter=(1-coverage)*(low?.143f:.095f);
        World.FogAerialPerspective=Mirror.FogAerialPerspective=night?.14f:.22f;
        World.AmbientLightColor=Mirror.AmbientLightColor=night?C(0x93a7c3):rising?(sunrise?C(0xb9aca3):C(0x9dabbe)):low?C(0xb0a5a9):C(0xb1bfd0);
        World.VolumetricFogEnabled=Quality>=2 && (low||night||Mode is SkyMode.Fog or SkyMode.Thunder or SkyMode.Snow);
        World.VolumetricFogDensity=night?.00183f:Mode==SkyMode.Fog?.0044f:.00082f;
        World.VolumetricFogLength=night?95:178;
        World.VolumetricFogAlbedo=haze;
        World.VolumetricFogAmbientInject=.46f;
        World.VolumetricFogAnisotropy=rising?.185f:low?.44f:.61f;
        World.VolumetricFogAmbientInject=rising?.314f:.46f;
        World.VolumetricFogTemporalReprojectionAmount=.74f;
        World.GlowIntensity=night?.33f:low?.178f:.163f;
        mats.Lights("street_lamp",Sat(Night*1.84f+heavy*.62f));
        mats.Lights("room",S(.20f,.75f,Night));
        if(mats.Has("inlet_window"))mats.Lights("inlet_window",S(.188f,.724f,Night));
    }
    // The operator may stay on the bridge or fly over the ridge while the rig
    // enters a tunnel. Only the eye within the bore should adapt to its light.
    public void Observe(float dt,float real,float station,bool cockpit,Vector3 position,Route route)
    {
        float focus=station;
        if(!cockpit){
            float along=route.Project(position,station);
            var q=route.Sample(along);
            var local=q.Basis.Transposed()*(position-q.O);
            focus=Abs(local.X)<q.Half+1.6f&&local.Y<9.86f&&local.Y> -1?along:0;
        }
        // Keep the entire truck in the same daylight when the view changes
        // from the driver's eyes to the trailer. A distant drone has its own area.
        var q0=route.Sample(station);
        var origin=q0.P(q0.Lane,2.52f);
        if(origin.DistanceSquaredTo(position)>180*180)origin=position;
        if(previousSun.Dot(LightDir)<.999999f||sunlightAt.DistanceSquaredTo(origin)>2.25f){
            bool jump=previousSun.Dot(LightDir)<.999999f||sunlightAt.DistanceSquaredTo(origin)>215*215;
            incident=Time==Hour.Night?1:Horizon.Incident(origin,LightDir);
            previousSun=LightDir;sunlightAt=origin;
            if(jump)Sunshine=incident;
        }
        Sunshine=Damp(Sunshine,incident,6.83f,Max(dt,real));
        Tick(dt,focus,cockpit,real);
        VehicleTunnel=S(-5,19,Route.Depth(Route.Tunnels,station));
    }
    public void Tick(float dt,float station,bool cockpit,float real=0)
    {
        Clock+=dt;
        RenderingServer.GlobalShaderParameterSet(Word.Of("km_time"),WatchSeconds/3600);
        float goal=wetGoal;
        if(Mode==SkyMode.Sunrise)goal=0;
        Wet=Mathf.MoveToward(Wet,goal,dt*(goal>Wet?.13f:Mode==SkyMode.Sunrise?.0045f:.022f));
        Snow=Mathf.MoveToward(Snow,snowGoal,dt*.068f);
        StrikeTime-=dt;
        if(Mode==SkyMode.Thunder && StrikeTime<=0){ Flash=1;StrikeCount++; StrikeTime=6.9f+Hash(StrikeCount+229)*6.8f;}
        else Flash=Max(0,Flash-dt*2.7f);
        float lightning=Flash<.01f?0:Flash*(.3f+.7f*Pow(Sin(Flash*10.4f),2));
        float border=Route.Depth(Route.Tunnels,station);
        VehicleTunnel=Tunnel=S(-5,19,border);
        float exit=0;
        foreach(var tube in Route.Tunnels){
            if(tube.In(station,72))exit=Max(exit,S(119,8,tube.B-station));
        }
        // Open up daylight beyond a portal before the eye has adjusted to it.
        float shelter=Tunnel*(1-.56f*exit);
        float lightLoss=S(1,28,border)*(1-exit);
        adapt=Damp(adapt,Tunnel, Tunnel>adapt?1.39f:2.165f,Max(dt,real));
        Inside=Damp(Inside,cockpit?1:0,5,Max(dt,real));
        Exposure=baseExposure*(1+.074f*Inside+.79f*adapt*(1-Night*.91f));
        // In the shade of a ridge the operator opens up for the valley, the lit peaks can take it.
        if(Time is Hour.Early or Hour.Sunset&&Mode is SkyMode.Sun or SkyMode.Variable or SkyMode.Sunrise)Exposure*=1+.36f*(1-Sunshine);
        Fog=steadyFog*(1-Tunnel*.82f);
        World.TonemapExposure=Exposure*printGain;Mirror.TonemapExposure=baseExposure*1.1f*printGain;
        World.FogDensity=Mirror.FogDensity=Fog;
        mats.ShaderMat("glare").SetShaderParameter(Word.Of("extinction"),Fog);
        World.FogLightEnergy=Mirror.FogLightEnergy=air*.77f*(1-.85f*Tunnel)+lightning*.27f;
        var tint=World.FogLightColor.SrgbToLinear()*World.FogLightEnergy;
        RenderingServer.GlobalShaderParameterSet(Word.Of("km_haze"),new Vector4(tint.R,tint.G,tint.B,Fog));
        World.AmbientLightSkyContribution=Mirror.AmbientLightSkyContribution=.74f*(1-.943f*shelter);
        World.AmbientLightEnergy=Mirror.AmbientLightEnergy=(ambient*fillGain*(1-.92f*shelter)+.49f*lightning);
        Optic.FogDensity=Mirror.FogDensity;Optic.FogLightEnergy=Mirror.FogLightEnergy;Optic.FogLightColor=Mirror.FogLightColor;
        Optic.FogSunScatter=Mirror.FogSunScatter;Optic.FogAerialPerspective=Mirror.FogAerialPerspective;
        Optic.AmbientLightColor=Mirror.AmbientLightColor;Optic.AmbientLightEnergy=Mirror.AmbientLightEnergy;
        Optic.AmbientLightSkyContribution=Mirror.AmbientLightSkyContribution;
        float visibility=Mode is SkyMode.Sun or SkyMode.Variable or SkyMode.Sunrise?.068f+Sunshine*.932f:1;
        Sun.LightEnergy=(clearEnergy*visibility+lightning*3.1f)*(1-lightLoss*.996f);
        if(Sun.ShadowEnabled!=(Sun.LightEnergy>.045f))Sun.ShadowEnabled=Sun.LightEnergy>.045f;
        SkyMat.SetShaderParameter(Word.Of("clock_secs"),Clock*Wind);
        SkyMat.SetShaderParameter(Word.Of("lightning"),lightning);
        RenderingServer.GlobalShaderParameterSet(Word.Of("km_weather"),new Vector4(Wet,Snow,Night,Rain));
        RenderingServer.GlobalShaderParameterSet(Word.Of("km_motion"),new Vector4(Clock,Wind,Tunnel,lightning));
        RenderingServer.GlobalShaderParameterSet(Word.Of("km_sun"),new Vector4(LightDir.X,LightDir.Y,LightDir.Z,Sun.LightEnergy));
    }
}
