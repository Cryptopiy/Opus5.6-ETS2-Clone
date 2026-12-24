using Godot;
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using Bus=Godot.AudioServer;
using Wave=Godot.AudioStreamWav;
namespace Kammweg;

/// <summary>Crash of the lorry. The first blow is a few single clips, everything after it follows the
/// solver: the crush zone, steel along the concrete, blocked wheels and every part that lands.</summary>
public sealed partial class SoundStage
{
    /// <summary>What the picture knows and the solver does not.</summary>
    public struct Crash
    {
        public bool Cab,ScreenOut,Bag;
        public float Fire,Pour,Steam,Flap;
        /// <summary>Side windows that burst up to now.</summary>
        public int Windows;
    }
    const string Collision="Collision";
    int wrecked;
    readonly AudioEffectLowPassFilter shell=new(){CutoffHz=19000,Resonance=.3f};
    readonly AudioEffectReverb yard=new(){RoomSize=.46f,Damping=.62f,Spread=.8f,PredelayMsec=46,PredelayFeedback=.08f,Wet=.07f,Dry=1};
    readonly AudioEffectPanner aside=new();
    void Wreckers()
    {
        using var pack=new BinaryReader(new MemoryStream(Godot.FileAccess.GetFileAsBytes("res://Textures/wreck_kit.dat")));
        if(pack.ReadInt32()!=0x444d574b)throw new InvalidDataException("Crash sounds");
        int count=pack.ReadInt32(),rate=pack.ReadInt32();
        wrecked=Channel(Collision,Mix,aside,shell,yard);
        for(int i=0;i<count;i++){
            string label=Encoding.ASCII.GetString(pack.ReadBytes(20)).TrimEnd('\0');
            int size=pack.ReadInt32();bool loop=pack.ReadInt32()>0;
            VoiceFor(label,new Wave{ResourceName=label,Format=Wave.FormatEnum.Format16Bits,MixRate=rate,Stereo=false,
                LoopMode=loop?Wave.LoopModeEnum.Forward:Wave.LoopModeEnum.Disabled,LoopBegin=0,LoopEnd=size,Data=pack.ReadBytes(size*2)},Collision);
        }
    }
    static readonly string[] Loops=["crush","screech","grind","skid","steam","flap","fire","pour"];
    int struck,burst;bool webbed,bagged,torn0,torn1,freed0,freed1,snapped,blown,vented;
    float since,openness=1;
    readonly Dictionary<Chunk,float> quiet=[];
    Wreck last;
    void Forget(int hits)
    {
        struck=hits;burst=0;webbed=bagged=torn0=torn1=freed0=freed1=snapped=blown=vented=false;since=0;quiet.Clear();last=null;
    }
    /// <summary>Silence of the lane between two runs.</summary>
    void Hush()
    {
        foreach(string id in Loops)if(voices[id].Hot)Run(id,0,1,30);
    }
    /// <summary>For the recordings without a picture.</summary>
    internal void Bench(float dt,Dynamics c,in Crash s)
    {
        audioDelta=Math.Clamp(dt,.0005f,.097f);envelope=timePitch=1;Booth=s.Cab?1:0;Closeness=s.Cab?1:.72f;Bearing=0;
        Bus.SetBusVolumeDb(scene,Db(Level));
        Collide(dt,c,s);Knocked(c);
    }
    public void Collide(float dt,Dynamics c,in Crash s)
    {
        var w=c.Wreck;
        // Sheet steel round the ears takes the edge off, a hole in place of the screen gives it back.
        openness=Damp(openness,s.Cab?(s.ScreenOut?.72f:.42f):1,9,audioDelta);
        shell.CutoffHz=19000*Pow(openness,2.2f);yard.Wet=s.Cab?.025f:.085f;
        aside.Pan=Bearing*.6f*(s.Cab?0:1);
        Bus.SetBusVolumeDb(wrecked,Db(Lerp(1,.86f,Booth)*Lerp(.22f,1,Sat(Closeness*1.35f))));
        if(w==null||!w.Struck){if(last!=null||since>0)Forget(c.Hits);struck=c.Hits;Hush();return;}
        float k=Sat(c.ImpactSpeed/25);
        if(struck!=c.Hits||last!=w){
            Forget(c.Hits);last=w;
            // Head-on the frame stops at once. A glancing blow has little boom and a long scrape.
            var (boom,snap,fold)=w.Hit switch{Strike.Full=>(1f,1f,1f),Strike.Offset=>(.86f,.92f,1f),Strike.Oblique=>(.72f,.86f,.86f),_=>(.24f,.62f,.42f)};
            One("boom",.80f*boom*Pow(k,1.75f),1.24f-.3f*k);
            One("crack",.56f*snap*Pow(k,1.45f),1.1f-.16f*k);
            One(k<.47f?"crunch0":k<.84f?"crunch1":"crunch2",.66f*fold*Pow(k,1.4f),1.09f-.13f*k);
            One("slam",.40f*boom*Pow(k,1.9f),.86f);
        }
        since+=dt;
        var din=w.Din;
        // Watts of the crush zone, about forty million at full speed.
        Run("crush",.46f*Pow(Sat(din.Crush/4.2e7f),.55f),.86f+.3f*Sat(din.Crush/3e7f),40);
        float rub=Sat((din.Rub+din.Rail*1.8f)/1.5e6f);
        Run("screech",.74f*Pow(rub,.5f)*(w.Hit==Strike.Glance?1.15f:.62f),.7f+.42f*Sat(w.Tractor.V.Length()/24),30);
        Run("grind",.52f*Pow(Sat(din.Drag/4.5e5f),.5f),.76f+.4f*Sat(w.Tractor.V.Length()/20),24);
        Run("skid",.30f*Pow(Sat(din.Skid/55),.7f)*(1-.75f*w.Wetness),.8f+.3f*Sat(din.Skid/70),20);
        Run("steam",s.Steam*.17f,.92f+.12f*Sin(since*.7f),4);
        Run("fire",s.Fire*.36f,.95f,3);Run("pour",s.Pour*.2f,1,5);
        Run("flap",s.Flap*.3f,.92f+.2f*s.Flap,6);
        if(!blown&&since>.07f&&k>.2f&&(w.Depth>.12f||w.Flank>.2f)){blown=true;One("hose",.10f+.16f*k,1.05f-.1f*k);}
        if(!webbed&&s.ScreenOut){webbed=true;One("screen",.12f+.34f*k,.95f+.1f*k);}
        if(burst<s.Windows){burst++;One("crumbs",.10f+.30f*k,.93f+.13f*Hash(burst+struck));}
        if(!bagged&&s.Bag){bagged=true;One("bag",s.Cab?.52f:.13f,1);}
        if(!torn0&&w.Ripped[0]){torn0=true;One("rip",.5f,.96f);}
        if(!torn1&&w.Ripped[1]){torn1=true;One("rip",.5f,1.05f);}
        if(!vented&&w.Breached){vented=true;One("sheet1",.42f,.7f);}
        if(w.Load==Body.Container){
            if(!freed0&&w.Leaves[0].Free){freed0=true;One("sheet0",.4f,.72f);}
            if(!freed1&&w.Leaves[1].Free){freed1=true;One("sheet2",.36f,.66f);}
        }
        if(!snapped&&w.Parted(0)){snapped=true;One(w.Load==Body.Lowbed?"rip":"steel1",.34f,1.2f);}
        foreach(var x in w.Scrap)Land(x,w,dt);
        foreach(var x in w.Cargo)Land(x,w,dt);
    }
    // A part which touches the ground or the wall. The solver leaves the closing speed on it.
    void Land(Chunk x,Wreck w,float dt)
    {
        float v=x.Knock;x.Knock=0;
        quiet.TryGetValue(x,out float wait);
        if(wait>0){quiet[x]=wait-dt;return;}
        if(v<.55f)return;
        bool cargo=x.Id<w.Cargo.Count&&w.Cargo.Contains(x);
        float size=Pow(x.Weight,.34f),level=Pow(Sat(v/9),.8f);
        string id;float gain,rate=1.12f-.2f*Hash(x.Id*7)+.08f*level;
        int n=(int)(Hash(x.Id*13+(int)(v*9))*2.99f);
        if(cargo){
            id=w.Load switch{Body.Tanker=>"tank",Body.Container=>"box",_=>"load"};
            gain=w.Load is Body.Tanker or Body.Container?.72f:.62f;rate=.92f+.14f*Hash(x.Id*5);
            level=Pow(Sat(v/7),.9f);quiet[x]=.34f;
        }else{
            if(x.Drum&&x.Weight>40){id="tyre";gain=.4f;}
            else if(x.Id is >=200+Piece.Mask and <200+Piece.Mask+Piece.Masks or 200+Piece.MirrorLeft or 200+Piece.MirrorRight or 200+Piece.VisorLeft or 200+Piece.VisorRight or 200+Piece.Intake){id="panel"+n;gain=.115f*size;}
            else if(x.Id>=200+Piece.Slat){id="panel"+n;gain=.17f;rate*=.62f;}
            else if(x.Weight>90){id="steel"+(n&1);gain=.42f;}
            else{id="sheet"+n;gain=.095f*size;}
            quiet[x]=.21f+.1f*Hash(x.Id);
        }
        One(id,Min(.8f,gain*level),rate);
    }
}
