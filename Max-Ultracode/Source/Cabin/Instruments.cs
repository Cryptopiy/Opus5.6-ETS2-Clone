using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;

/// <summary>One dashboard framebuffer. Binnacle, upper radio and satnav occupy separate
/// physical glass inserts in each truck. All needles and annunciators use live data.</summary>
public sealed partial class Instruments:Node2D
{
    public const int Width=1280,Height=1024;
    public const float GaugeHeight=496f,MapWidth=700f,ChartHeight=400f;
    public Dynamics Driver;
    public Atmosphere Air;
    public Route Path;
    public Waybill Course;
    public int Destination=>Course?.Target??-1;
    public float Remaining=>Course?.Remaining??0;
    public int LightMode;
    public Font Standard,Type;
    bool luxury,classic;
    Color ink,ticks,accent,warm;
    readonly Color black=C(0x040608),off=C(0x171b1f);
    static Vector2 P(float x,float y)=>new(x,y);
    static Vector2 D(float angle)=>Vector2.FromAngle(angle*Deg);
    // The sheet that takes the ink: the panel itself, or one of the two that keep still.
    CanvasItem pen;
    void Box(float x,float y,float w,float h,Color c)=>pen.DrawRect(new(x,y,w,h),c);
    void Edge(float x,float y,float w,float h,Color c,float weight)=>pen.DrawRect(new(x,y,w,h),c,false,weight,true);
    void Line(Vector2 a,Vector2 b,Color c,float w=3)=>pen.DrawLine(a,b,c,w,true);
    void Arc(Vector2 o,float r,float a,float b,Color color,float w=2)=>pen.DrawArc(o,r,a*Deg,b*Deg,Math.Max(5,(int)((b-a)*r/770)),color,w,true);
    void Circle(Vector2 o,float r,Color color)=>pen.DrawCircle(o,r,color,true,-1,true);
    void BandRing(Vector2 o,float r,Color color,float w=2)=>pen.DrawCircle(o,r,color,false,w,true);
    void Label(string str,Vector2 center,int size,Color color,bool bold=true)
    {
        Font f=bold?Type:Standard;
        float len=f.GetStringSize(str,HorizontalAlignment.Left,-1,size).X;
        pen.DrawString(f,center+P(-.5f*len,.343f*size),str,HorizontalAlignment.Left,-1,size,color);
    }
    void Poly(Color c,params Vector2[] p)=>pen.DrawColoredPolygon(p,c);
    bool LeftOn=>Driver.FlashOn&&(Driver.Left||Driver.Hazard);
    bool RightOn=>Driver.FlashOn&&(Driver.Right||Driver.Hazard);
    bool Lamps=>LightMode>1||LightMode==0&&Air.AutoLights;
    string Temperature=>Air.Snowfall>.5f?"−3.0°C":Air.Rain>.2f?"+8.5°C":Air.Night>.6f?"+9.5°C":"+16.0°C";
    string TimeNow=>Air.ClockText;
    string Selector=>Driver.Reverse?"R":Driver.Handbrake?"P":"D"+Driver.Gear;
    string SpeedText=>((int)MathF.Round(Driver.Speed)).ToString();
    string Trip=>Destination>=0?Distance(Remaining):$"{Driver.Journey/1000:0.0} km";
    void Arrow(Vector2 o,int dir,bool lit,float scale=1)
    {
        Color c=lit?C(0x50ff60):C(0x0d1919);
        Vector2 A(float x,float y)=>o+P(x*dir,y)*scale;
        Poly(c,A(34,0),A(1,-26),A(1,-11),A(-30,-11),A(-30,11),A(1,11),A(1,26));
    }
    void Park(Vector2 o,float r)
    {
        Color c=Driver.Handbrake?C(0xff4029):off;
        BandRing(o,r*.76f,c,r*.108f);
        Arc(o,r,-35,35,c,r*.093f);
        Arc(o,r,145,215,c,r*.093f);
        Label("P",o,(int)(r*1.14f),c);
    }
    void Head(Vector2 o,float r)
    {
        var c=Lamps?C(LightMode==3?0x47a5ffu:0x52f673u):off;
        var a=o+P(.17f*r,0);
        Arc(a,r*.673f,-90,90,c,r*.14f);
        Line(a-P(0,r*.673f),a+P(0,r*.673f),c,r*.14f);
        for(int j=0;j<4;j++)Line(a+P(-1.16f,j*.386f-.575f+(LightMode==3?0:.166f))*r,
            a+P(-.218f,j*.386f-.575f)*r,c,r*.124f);
    }
    void Emergency(Vector2 o,float r)
    {
        Color c=Driver.Hazard&&Driver.FlashOn||Driver.Impacted?C(0xff3411):off;
        Vector2 a=o-P(0,r*.91f),b=o+P(r*.93f,r*.701f),d=o+P(-r*.93f,r*.701f);
        Line(a,b,c,r*.124f);Line(b,d,c,r*.124f);Line(d,a,c,r*.124f);
        Label("!",o+P(0,r*.11f),(int)(r*1.1f),c);
    }
    void Battery(Vector2 o,float r)
    {
        Color c=Driver.BusVolts<25.5f||Driver.Impacted?C(0xff2612):off;
        Edge(o.X-r*.85f,o.Y-r*.46f,r*1.7f,r*1.1f,c,.106f*r);
        for(int j=-1;j<=1;j+=2){
            Box(o.X+(j*.51f-.167f)*r,o.Y-.68f*r,r*.334f,r*.165f,c);
            Label(j==1?"+":"−",o+P(j*.42f,.035f)*r,(int)(r*.91f),c,false);
        }
    }
    // Panels, scales, figures and rules. None of them moves, the clock and the thermometer change
    // once in a minute.
    void Scales()
    {
        Box(0,0,Width,GaugeHeight,black);
        Color line=accent.Darkened(.55f);
        if(luxury)WideScale();
        else if(classic){
            Box(402,82,476,316,C(0x241501));
            Label("km/h",P(779,147),46,accent);
            Line(P(433,198),P(847,198),line,3);
            Line(P(433,293),P(847,293),line,3);
            Label(TimeNow,P(529,339),55,ink);
            Label(Temperature,P(739,339),46,accent);
        }else{
            Box(402,8,476,480,C(0x061117));
            Label(TimeNow,P(533,54),46,ink);
            Label(Temperature,P(747,54),43,accent);
            Line(P(431,91),P(849,91),line,3);
            Label("km/h",P(783,195),34,ink);
            Edge(576,247,128,64,accent,3);
            Line(P(431,341),P(849,341),line,3);
            Line(P(431,417),P(849,417),line,3);
            Label("DIESEL",P(503,449),34,ticks);
        }
        if(!luxury&&!classic&&Driver.Build.Personal)Phone();
        Aux();
        Color text=classic?black:ink;
        Box(710,902,556,120,C(classic?0xe39530u:0x091215u));
        Box(1055,926,3,64,classic?text:accent.Darkened(.45f));
        Label("km/h",P(1212,962),29,classic?black:Moving?C(0xa6e9a1):C(0xc8d4e5));
    }
    // Lamps and arrows, painted again when one of them goes on or off.
    void Lamp()
    {
        if(luxury){
            // Rear elevation of the active combination in the lane display.
            for(int i=0;i<2;i++){
                float x=i==0?596:668;
                Box(x,368,16,75,black);
                Box(x-1,403,18,4,ink);
            }
            Poly(C(0x7d9aab),P(594,339),P(604,305),P(676,305),P(686,339));
            Box(597,333,86,82,C(0xb7cbd4));Box(602,338,76,72,C(0x455b67));
            Box(639,337,2,75,C(0x748895));Box(595,411,90,16,C(0x172125));
            Box(599,414,17,7,C(0xff3027));Box(664,414,17,7,C(0xff3027));
            Box(628,414,24,7,ink);
            Arrow(P(468,88),-1,LeftOn,.82f);
            Arrow(P(812,88),1,RightOn,.82f);
            Park(P(389,364),24);Head(P(326,364),23);
            Emergency(P(891,364),24);Battery(P(954,364),24);
        }else{
            Arrow(P(138,74),-1,LeftOn,1.94f);
            Arrow(P(1142,74),1,RightOn,1.94f);
            Park(P(138,212),53);
            Head(P(138,316),55);
            Emergency(P(1142,212),57);
            Battery(P(1142,316),55);
        }
        // Drum of the recorder: a turning wheel on the road, two bars at rest.
        Color run=classic?black:Moving?C(0xa6e9a1):C(0xc8d4e5);
        var pivot=P(767,957);
        BandRing(pivot,33,run,5);
        if(Moving){
            Line(pivot-P(34,5),pivot+P(34,-5),run,5);
            Line(pivot-P(0,5),pivot+P(0,31),run,6);
            Circle(pivot,10,run);
        }else for(int i=-1;i<=1;i+=2)Box(763+i*9,941,8,32,run);
    }
    bool Moving=>Driver.Speed>1;
    /// <summary>A sheet of the panel that keeps its ink until something printed on it changes.</summary>
    sealed partial class Sheet:Node2D
    {
        readonly Instruments panel;
        readonly Action content;
        int shown;
        public Sheet(Instruments owner,string name,bool behind,Action paint){panel=owner;Name=name;ShowBehindParent=behind;content=paint;}
        public void Show(int state){if(state==shown)return;shown=state;QueueRedraw();}
        public override void _Draw()
        {
            if(shown==0)return;
            panel.Palette();panel.pen=this;content();panel.pen=panel;
        }
    }
    Sheet scales,lamps;
    /// <summary>Paint what has changed since the last call.</summary>
    public void Refresh()
    {
        int build=HashCode.Combine(Driver.Build.Tractor,Driver.Build.Personal);
        scales.Show(HashCode.Combine(build,TimeNow,Temperature,Course?.Active==true,Moving)|1);
        lamps.Show(HashCode.Combine(HashCode.Combine(build,LeftOn,RightOn,Driver.Handbrake),HashCode.Combine(Lamps,LightMode==3,Moving),
            Driver.Hazard&&Driver.FlashOn||Driver.Impacted,Driver.BusVolts<25.5f||Driver.Impacted)|1);
        QueueRedraw();
    }
    void Cluster()
    {
        if(luxury){WideScreen();return;}
        if(classic){
            Label(Driver.Impacted?"STOP":Selector,P(474,147),63,Driver.Impacted?C(0xff321e):ink);
            Label(SpeedText,P(636,137),98,ink);
            Label(Driver.Autodrive?"AUTO":"TRIP",P(499,249),44,accent);
            Label(Trip,P(719,246),57,ink,Destination<0);
        }else{
            Label(SpeedText,P(625,169),137,ink);
            Label(Selector,P(640,277),51,ink);
            if(Driver.Autodrive){
                Color pass=C(0x70e69a);
                Arc(P(496,281),34,150,390,pass,5);
                Line(P(495,281),P(517,262),pass,5);
                Circle(P(495,281),6,pass);
                Label("AUTO",P(787,278),34,pass);
            }
            if(Driver.Impacted)Label("STOP",P(494,278),36,C(0xff321e));
            Label(Destination>=0?"GPS":"TRIP  A",P(503,382),39,ticks);
            Label(Trip,P(732,381),49,ink,Destination<0);
            Label($"{Driver.TripLitres:0.0}  L",P(732,447),44,ink);
        }
    }
    public static string Distance(float m)=>m<1000?$"{Max(0,MathF.Round(m))} м":$"{m/1000:0.0} км";
    public override void _Ready()
    {
        if(MapUnit.Relief==null)AddChild(MapUnit.Relief=new MapRelief());
        AddChild(scales=new(this,"Scales",true,Scales));
        AddChild(lamps=new(this,"Lamps",false,Lamp));
    }
    void Palette()
    {
        luxury=Driver.Build.Tractor==Tractor.Rovant;
        classic=Driver.Build.Tractor==Tractor.Brannar;
        ink=C(classic?0xffbe61u:0xf5f8f6u);ticks=C(classic?0xe58136u:0xa6cbd2u);
        accent=C(classic?0xff9613u:luxury?0x52e6fdu:0x4bd4e4u);warm=C(0xff9d20);
    }
    public override void _Draw()
    {
        long begin=Trace.Clock();
        Palette();pen=this;
        Cluster();
        Map();
        // Volume bars of the radio.
        for(int i=0;i<6;i++)Box(752+24*i,622-8*i,17,17+8*i,i<4+1.25f*Sin(Air.Clock*2.7f)?C(0x351b08):C(0xe38b18));
        Recorder();
        Trace.Span("dash",begin);
    }
    void Recorder()
    {
        Color text=classic?black:ink;
        // Collected wheel time is deliberately independent of the scene clock.
        int sec=(int)Driver.RollTime;
        Label($"{sec/3600:00}:{sec/60%60:00}:{sec%60:00}",P(931,957),62,text);
        Label($"{SpeedText}",P(1134,956),67,text);
    }
    void Aux()
    {
        Box(700,496,580,400,black);
        var blackInk=C(0x351b08);
        Box(712,510,550,150,C(0xf49b1b));
        Label("CH  19",P(1086,582),114,blackInk);
        Label("AM",P(775,551),43,blackInk);
        Label("RX",P(858,551),34,blackInk);
        Box(724,694,510,166,C(0x0d1115));
        Label(TimeNow,P(843,772),82,accent);
        Label("22.0°",P(1118,772),69,ink);
    }
}
