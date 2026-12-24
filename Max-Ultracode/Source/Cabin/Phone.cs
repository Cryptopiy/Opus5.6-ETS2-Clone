using Godot;
using static Kammweg.Palette;

namespace Kammweg;

public sealed partial class Instruments
{
    void Phone()
    {
        Box(275,12,124,258,C(0x09131a));
        var snow=C(0xf2f2ef);
        var label=C(0xb2c6cb);
        for(int j=0;j<20;j++)
            Box(276,30+j*11,122,11,C(0x18202b).Lerp(C(0x071215),j*.051f));
        Label(TimeNow,P(337,100),37,snow);
        Label(Temperature,P(337,133),13,label);
        Edge(374,26,12,6,label,1.3f);
        Box(376,28,8,2,label);
        for(int i=0;i<4;i++)Box(285+3*i,30-i,2,2+i,label);
        BandRing(P(336,61),5.4f,label,1.2f);
        Box(328,61,16,10,label);
        Circle(P(336,65),1.6f,black);
        var ink=C(0x7197a0);
        Line(P(289,180),P(384,180),C(0x293d48),1);
        for(int j=-1;j<2;j++){
            float x=337+j*31;var centre=P(x,203);
            BandRing(centre,11,ink,1.2f);
            if(j==0){
                Edge(x-6,199,12,8,label,1.1f);
                Line(P(x-5,199),P(x,203),label,1.2f);
                Line(P(x+5,199),P(x,203),label,1.2f);
                if(Course?.Active==true)Circle(centre+P(8,-7),2.6f,C(0xff9a34));
            }
            if(j==-1)Poly(label,centre+P(0,-7),centre+P(5,5),centre+P(0,3),centre+P(-5,5));
            if(j==1){
                Line(centre-P(4,4),centre+P(4,4),label,3);
                Circle(centre+P(4,3),2.3f,label);Circle(centre-P(4,3),2.3f,label);
            }
        }
        Box(320,250,34,2,ink);
    }
}
