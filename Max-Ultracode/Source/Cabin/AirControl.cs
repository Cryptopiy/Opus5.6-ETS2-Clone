using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    void Louvre(Model g,Vector3 p,float w,float h,bool tool=false)
    {
        var seat=g["tpe"];var cap=g["keycap"];var bright=g["cabmetal"];
        var frame=tool?g["machined"]:bright;
        float radius=w*(tool?.13f:.19f);
        seat.Round(p-Z*.028f,V(w+.013f,h+.013f,.058f),radius,0x101112,5);
        Border(frame,p,w,h,radius,tool?0x686460u:accent,[(0,-.013f),(.0003f,.003f),(.0015f,.007f),(.0035f,.008f),(.0062f,.0078f),(.0069f,-.004f)]);
        Border(seat,p,w-.013f,h-.013f,radius-.006f,0x1d1e20,[(0,.003f),(.002f,.005f),(.0035f,.0047f),(.0054f,-.012f)]);
        var c=p+Y*.015f;
        float dw=w-.023f,dh=h-.056f;
        cap.Round(c-Z*.004f,V(dw,dh,.014f),.006f,0x08090a,3);
        for(int i=0;i<5;i++){
            var mid=c+X*(dw*.198f*(i-2));
            cap.Box(mid+Z*.003f,V(.0024f,dh,.011f),0x111112,RY(.407f));
        }
        int count=tool?5:7;
        for(int row=0;row<count;row++){
            var mid=c+Y*(dh*(row-(count-1)*.5f)/count);
            var tilt=RX(.264f);
            cap.Round(mid+Z*.005f,V(dw-.001f,.0038f,.018f),.00146f,0x181a1b,2,tilt);
            cap.Box(mid+V(0,-.0012f,.0139f),V(dw-.003f,.0014f,.0009f),0x393c3f,tilt);
        }
        var tab=c+Z*.015f;
        cap.Round(tab,V(.057f,.014f,.02f),.006f,0x17191b,4);
        bright.Round(tab+V(0,.001f,.0095f),V(.049f,.006f,.009f),.0029f,0xaaa79f,4);
        // Serrated thumbwheel for the air volume.
        var adjust=p+V(0,-h*.5f+.0267f,.0035f);
        cap.Round(adjust,V(.061f,.0215f,.009f),.0042f,0x08090b,3);
        cap.Rod(adjust-X*.023f,adjust+X*.023f,.0091f,0x303033,21);
        for(int i=-10;i<=10;i++)cap.Rod(adjust+V(.002f*i,-.0052f,.0084f),adjust+V(.002f*i,.0052f,.0084f),.00065f,0x19191b,4,false);
        bright.Box(adjust+Z*.0094f,V(.00105f,.009f,.0008f),0xcdcbc6);
    }
    void Thermostat(Model g,Vector3 c,int index,bool colored)
    {
        var metal=g["cabmetal"];var bakelite=g["keycap"];
        uint trim=luxury?0xdbc2a0u:0xaeb4bbu;
        const float r=.043f;
        bakelite.Rod(c-Z*.016f,c+Z*.008f,r+.004f,0x0e0e0e,46);
        bakelite.Lathe(c,Z,[(.003f,r+.003f),(.008f,r+.003f),(.011f,r+.001f),(.012f,r-.002f),(.015f,r-.006f),(.027f,r-.006f),(.03f,r-.008f),(.031f,r-.012f),(.031f,0)],0x151619,54);
        metal.Lathe(c,Z,[(.011f,.0408f),(.017f,.04f),(.018f,.0395f),(.0185f,.0374f),(.018f,.036f),(.016f,.0353f)],trim,52);
        for(int j=0;j<52;j++){
            float phase=Tau*j/52;
            var b=RZ(phase);
            bakelite.Box(c+b*V(.0371f,0,.0224f),V(.0026f,.002f,.0078f),0x202124,b);
        }
        metal.Torus(c+Z*.0294f,Z,.0344f,.00112f,0xada99c,53,7);
        bakelite.Torus(c+Z*.0306f,Z,.0275f,.00122f,0x303031,54,9);
        if(colored){
            int n=36;
            for(int j=0;j<n;j++){
                float f=(j+.5f)/n;
                float phi=3.575f-4.01f*f;
                var b=RZ(phi);
                var color=C(0x348bff).Lerp(C(0xdee3e9),S(.13f,.512f,f)).Lerp(C(0xf4321e),S(.527f,.749f,f));
                uint rgb=color.ToRgba32()>>8;
                Diode(g,c+b*V(.0308f,0,.0314f),.0029f,.00351f,1,rgb,b);
            }
            Diode(g,c+V(-.0093f,.0275f,.0317f),.0017f,.0059f,1,0xf2eee8,RZ(.326f));
        }
        Legend(g,index,c+Z*.0318f,.0314f);
    }
}
