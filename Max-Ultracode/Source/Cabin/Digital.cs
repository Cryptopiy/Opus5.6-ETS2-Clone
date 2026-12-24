using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;

public sealed partial class Instruments
{
    void DigitalScale(Vector2 o,bool rpm)
    {
        const float span=220,first=160,r=181;
        int n=rpm?25:35;
        Arc(o,r,first,first+span,ticks,2);
        for(int i=0;i<=n;i++){
            Vector2 d=D(first+span*i/n);
            bool major=i%5==0;
            Line(o+(major?r-23:r-12)*d,o+(r-4)*d,rpm&&i>21?C(0xea4e37):major?ink:ticks,major?4:2);
            if(major)Label((rpm?i:i*4).ToString(),o+(r-43)*d,32,ink);
        }
        Label(rpm?"×100  rpm":"km/h",o+P(0,39),28,ticks);
    }
    void WideScale()
    {
        Box(0,0,Width,GaugeHeight,C(0x040d14));
        pen.DrawTexture(horizon??=Horizon(),P(271,169));
        DigitalScale(P(239,243),false);DigitalScale(P(1041,243),true);
        Label("R O V A N T     I 4 6 0",P(640,36),26,ticks);
        Label("km/h",P(641,194),31,accent);
        Label(Temperature,P(984,435),34,ticks);
        Label(TimeNow,P(1170,435),40,ink);
    }
    void DigitalArc(Vector2 o,bool rpm)
    {
        const float span=220,first=160,r=181;
        float value=rpm?Driver.Rpm/2500:Driver.Speed/140;
        float needle=first+Sat(value)*span;
        Arc(o,r+2,first,Max(first+.01f,needle),C(0x097eae),10);
        Arc(o,r+2,first,Max(first+.01f,needle),C(0x5bddff),4.5f);
        if(rpm)Arc(o,r+1,first+.86f*span,first+span,C(0xde3626),6);
        var a=D(needle);var b=P(-a.Y,a.X);
        var tip=o+a*171;
        Poly(C(0x083b5c),o-b*10,tip+b*6,tip+b*11,o+b*12);
        Poly(C(0x1ac4fe),o-b*5,tip-b*2,tip+b*2,o+b*5);
        Line(o,tip,ink,1.8f);
        if(Driver.Autodrive&&!rpm){
            float j=first+span*Driver.Cruise/140;
            Poly(C(0x6fff8e),o+(r+7)*D(j-3),o+(r+7)*D(j+3),o+(r-6)*D(j));
        }
    }
    // A strip of light along the far horizon, on a dark blue gradient. It never changes, so its four
    // hundred and sixty steps are painted once.
    Texture2D horizon;
    static ImageTexture Horizon()
    {
        using var sheet=Image.CreateEmpty(738,248,false,Image.Format.Rgba8);
        for(int k=-15;k<16;k++){
            float glow=Exp(-Abs(k)*.239f);
            var col=C(0x040d14).Lerp(C(0x125073),glow);
            sheet.FillRect(new Rect2I(175,120+8*k,388,8),col);
            for(int j=0;j<7;j++){
                var fade=col.Lerp(C(0x040d14),(j+.5f)/7);
                sheet.FillRect(new Rect2I(150-25*j,120+8*k,25,8),fade);
                sheet.FillRect(new Rect2I(563+25*j,120+8*k,25,8),fade);
            }
        }
        return ImageTexture.CreateFromImage(sheet);
    }
    readonly Quill lanes=new();
    void WideScreen()
    {
        var section=Path.Sample(Driver.S);
        float lane=section.Lane;
        if(Driver.Branch)lane=Spur.At(section).Center;
        else for(int i=1;i<=2;i++){
            float x=section.LaneAt(i);
            if(Abs(Driver.Offset-x)<Abs(Driver.Offset-lane))lane=x;
        }
        float lateral=Mathf.Clamp((Driver.Offset-lane)/section.Width,-.69f,.69f);
        var bend=Path.Curve(Driver.S+20)*7300;
        Vector2 Lane(float side,float t)=>
            P(640+(side-lateral*1.7f)*(26+196*t)+bend*(1-t)*(1-t),288+216*t);
        for(int j=0;j<12;j++){
            float f=j/12f,g=(j+1)/12f;
            lanes.Face(Lane(-1.72f,f),Lane(1.72f,f),Lane(1.72f,g),Lane(-1.72f,g),C(0x072539).Lerp(C(0x05101a),g));
            for(int i=-1;i<=1;i+=2){
                lanes.Line(Lane(i,f),Lane(i,g),C(0x114862),1+g*6);
                lanes.Line(Lane(i*1.68f,f),Lane(i*1.68f,g),C(0x155678),1+g*1.1f);
            }
        }
        for(int i=-1;i<=1;i+=2)for(int j=0;j<=7;j++){
            float t0=(j+(Driver.Distance/7f%1f+1)%1-1)/6;
            float a=Sat(t0),b=Sat(t0+.114f);
            if(b>a)lanes.Line(Lane(i,a*a),Lane(i,b*b),lateral*i>.32f?warm:C(0x9fe5f6),1.2f+5*b*b);
        }
        lanes.Flush(this);
        DigitalArc(P(239,243),false);DigitalArc(P(1041,243),true);
        Label(SpeedText,P(641,121),118,ink);
        Label(Selector,P(549,238),45,ink);
        if(Driver.Impacted)Label("STOP",P(731,237),38,C(0xff3d21));
        else if(Driver.Autodrive)Label("PILOT",P(731,237),34,C(0x67ebb9));
        Label(Trip,P(147,435),41,ink,Destination<0);
    }
}
