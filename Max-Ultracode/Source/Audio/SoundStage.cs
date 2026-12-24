using Godot;
using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using static System.MathF;
using static Kammweg.M;
using Bus=Godot.AudioServer;
using Wave=Godot.AudioStreamWav;
namespace Kammweg;

/// <summary>Continuous audio-thread stream playback. The simulation changes gains,
/// pitch and effect sends without ever supplying individual PCM frames.</summary>
public sealed partial class SoundStage
{
    const string Master="Master", Mix="RoadMix", Outside="Glazing", Truck="Driveline",Local="Switches";
    const string Lane="Oncoming",Passing="Overtake",Rain="Climate",Interface="Interface";
    readonly Dictionary<string,Wave> samples=[];
    readonly Dictionary<string,Voice> voices=[];
    readonly Node root;
    readonly AudioEffectLowPassFilter shut=new(){CutoffHz=18000,Resonance=.30f};
    readonly AudioEffectReverb stone=new(){RoomSize=.82f,Spread=.91f,PredelayMsec=29.3f,
        Damping=.47f,Wet=.0f,Dry=1,PredelayFeedback=.12f};
    readonly AudioEffectDelay tube=new(){
        Dry=1,Tap1Active=true,Tap1DelayMs=73.12f,Tap1LevelDb=-70,Tap1Pan=-.47f,
        Tap2Active=true,Tap2DelayMs=129.4f,Tap2LevelDb=-70,Tap2Pan=.52f,
        FeedbackActive=true,FeedbackDelayMs=157,FeedbackLowpass=3800,FeedbackLevelDb=-13.5f};
    readonly AudioEffectPanner vehicle=new(),left=new(),right=new();
    readonly int first,exterior,unit,local,rain,scene,ui;
    AudioEffectRecord tape;
    string take;
    public float Level=.83f,Motor=1,Weather=1;
    public bool Horn,Paused,FrontEnd;
    public float Scale=1;
    public float Booth,Reflection,Bearing,Closeness;
    public float OutsideCutoff=>shut.CutoffHz;
    public float PipeLevel=>tube.Tap1LevelDb;
    public bool Muted;
    public float Turbo=>boost;
    sealed class Voice
    {
        public AudioStreamPlayer Player;
        public float Level,Rate=1;
        public bool Loop,Hot;
    }
    int Channel(string name,string through,params AudioEffect[] effects){
        int n=Bus.BusCount;
        Bus.AddBus();
        Bus.SetBusName(n,name);
        Bus.SetBusSend(n,through);
        foreach(var fx in effects)Bus.AddBusEffect(n,fx);
        return n;
    }
    public SoundStage(Node owner)
    {
        root=new Node{Name="Foley"};owner.AddChild(root);
        using var pack=new BinaryReader(new MemoryStream(Godot.FileAccess.GetFileAsBytes("res://Audio/kit.dat")));
        if(pack.ReadInt32()!=0x444d574b)throw new InvalidDataException("Sound cache");
        int count=pack.ReadInt32(),rate=pack.ReadInt32();
        for(int i=0;i<count;i++){
            string label=Encoding.ASCII.GetString(pack.ReadBytes(20)).TrimEnd('\0');
            int size=pack.ReadInt32();bool loop=pack.ReadInt32()>0;
            var wave=new Wave{ResourceName=label,Format=Wave.FormatEnum.Format16Bits,MixRate=rate,Stereo=false,
                LoopMode=loop?Wave.LoopModeEnum.Forward:Wave.LoopModeEnum.Disabled,LoopBegin=0,LoopEnd=size,
                Data=pack.ReadBytes(size*2)};
            samples.Add(label,wave);
        }
        first=Bus.BusCount;
        var guard=new AudioEffectHardLimiter{PreGainDb=1.22f,CeilingDb=-1.24f};
        scene=Channel(Mix,Master,guard);
        exterior=Channel(Outside,Mix,shut,stone,tube);
        unit=Channel(Truck,Outside,vehicle);
        local=Channel(Local,Mix);
        rain=Channel(Rain,Outside);
        ui=Channel(Interface,Mix);
        Channel(Lane,Outside,left);Channel(Passing,Outside,right);
        foreach(var (id,wave) in samples){
            string route=id switch{
                "select" or "finish"=>Interface,
                "trees" or "wind" or "wet" or "storm"=>Rain,
                "relay" or "latch" or "sweep0" or "sweep1" or "roof" or "change"=>Local,
                "nearby"=>Lane,
                _=>Truck
            };
            VoiceFor(id,wave,route);
        }
        Wreckers();
        VoiceFor("opposite",samples["nearby"],Passing);
        VoiceFor("nearL",samples["pull"],Lane);
        VoiceFor("nearR",samples["pull"],Passing);
        VoiceFor("trackL",samples["rubber"],Lane);
        VoiceFor("trackR",samples["rubber"],Passing);
        VoiceFor("resonance",samples["asphalt"],Local);
        VoiceFor("rattle",samples["bump"],Local);
        VoiceFor("servo",samples["fan"],Local);
        VoiceFor("door",samples["latch"],Interface);
        GD.Print($"Mix {Bus.GetMixRate():F0} Hz, {samples.Count} clips, {voices.Count} tracks");
    }
    void VoiceFor(string name,Wave data,string send)
    {
        bool loop=data.LoopMode==Wave.LoopModeEnum.Forward;
        var player=new AudioStreamPlayer{Name=name,Stream=data,Bus=send,MaxPolyphony=loop?1:3,VolumeDb=-78f};
        root.AddChild(player);
        voices.Add(name,new Voice{Player=player,Loop=loop});
    }
    static float Db(float x)=>x<=.00011f?-79.2f:20*Log10(x);
    void Run(string id,float level,float pitch=1,float rate=15)
    {
        var v=voices[id];
        float want=level*envelope;
        if(!v.Hot){
            if(want<.00087f)return;
            v.Level=0;v.Hot=true;
            v.Rate=Max(.14f,pitch*timePitch);
            v.Player.PitchScale=v.Rate;
            v.Player.VolumeDb=-78;
            v.Player.Play(id=="opposite"?.898f:id=="nearR"?.527f:id=="trackR"?.483f:0);
        }
        v.Level=Damp(v.Level,want,rate,audioDelta);
        if(v.Level<.00016f&&want<.00016f){
            v.Hot=false;v.Player.Stop();v.Level=0;return;
        }
        v.Rate=Damp(v.Rate,Math.Clamp(pitch*timePitch,.12f,3.8f),36,audioDelta);
        v.Player.VolumeDb=Db(v.Level);
        v.Player.PitchScale=v.Rate;
    }
    void One(string id,float level,float rate=1)
    {
        if(level<.0005f)return;
        var p=voices[id].Player;
        p.VolumeDb=Db(level);p.PitchScale=Math.Clamp(rate*timePitch,.134f,3.79f);
        p.Play();
    }
    public void Button(bool accept=false)
    {
        var p=voices[accept?"select":"door"].Player;p.PitchScale=accept?1:.99f;
        p.VolumeDb=accept?-19f:-24f;p.Play();
    }
    public void Delivered(){One("finish",.318f);}
    public void Capture(string path)
    {
        if(string.IsNullOrEmpty(path)||tape!=null)return;
        take=path;tape=new(){Format=Wave.FormatEnum.Format16Bits};
        Bus.AddBusEffect(scene,tape);
        tape.SetRecordingActive(true);
    }
    public void EndTake()
    {
        if(tape==null)return;
        tape.SetRecordingActive(false);
        using var sound=tape.GetRecording();
        if(sound!=null)GD.Print($"Recorded {sound.GetLength():F2} s to {take} / {sound.SaveToWav(take)}");
        Bus.RemoveBusEffect(scene,1);
        tape=null;take=null;
    }
    public void Stop()
    {
        EndTake();
        foreach(var v in voices.Values){v.Player.Stop();v.Player.Bus=Master;v.Player.Stream=null;}
        for(int i=Bus.BusCount-1;i>=first;i--)Bus.RemoveBus(i);
    }
}
