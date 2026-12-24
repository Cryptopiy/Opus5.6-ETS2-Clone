using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    void PassengerSide(Model m)
    {
        float end=center+1.127f;
        const float side=.901f;
        float w=end-side;
        var at=V(side+.5f*w,-.598f,-.849f);
        uint dark=luxury?0x2d1f15u:0x151619u;
        uint board=luxury?0x906a4cu:classic?0x5e5952u:0x454b50u;
        var skin=m["nappa"];var shell=m["tpe"];
        var metal=m["cabmetal"];var ribbon=luxury?m["ash"]:classic?m["machined"]:metal;
        // Narrow the inboard edge to leave room for the air outlet by the display.
        shell.Round(at+V(-.031f,-.067f,-.02f),V(w+.088f,.477f,.296f),.048f,baseColor,7);
        skin.Round(at+V(.004f,.123f,.003f),V(w+.028f,.139f,.314f),.05f,vinyl,8);
        var panel=at+V(-.085f,.001f,.151f);
        var cap=at+V(.009f,.123f,.167f);
        for(int j=0;j<2;j++)
            Thread(m,cap+V(-w*.5f+.056f,-.025f+j*.007f,-.0103f),cap+V(w*.5f-.048f,-.025f+j*.007f,-.0103f),seam,.0052f,.00054f);
        var box=panel+V(0,-.116f,-.011f);
        float breadth=w-.159f;
        shell.Round(box,V(breadth+.017f,.271f,.121f),.028f,0x141312,6);
        skin.Round(box+V(0,-.003f,.026f),V(breadth+.006f,.255f,.079f),.031f,baseColor,7);
        var pull=box+V(-.017f,.072f,.067f);
        Border(shell,pull,.189f,.054f,.012f,leather,[(0,-.011f),(.001f,-.001f),(.004f,.0036f),(.008f,.0028f),(.011f,-.003f)]);
        shell.Round(pull-Z*.003f,V(.173f,.036f,.009f),.004f,dark,5);
        shell.Round(pull+V(0,-.005f,.005f),V(.158f,.026f,.011f),.005f,leather,4);
        metal.Round(pull+V(0,.006f,.01f),V(.149f,.0043f,.006f),.002f,accent,3);
        Vector3 strip=panel+V(0,.039f,.035f);
        shell.Round(strip-Z*.003f,V(breadth+.035f,.101f,.054f),.019f,0x141417,4);
        ribbon.Round(strip+Z*.009f,V(breadth+.028f,.093f,.043f),.018f,board,5);
        for(int j=-1;j<2;j+=2){
            metal.Round(strip+V(0,j*.042f,.025f),V(breadth+.004f,.005f,.011f),.002f,accent,3);
            if(classic)Grub(m,strip+V((.5f*breadth-.015f)*j,0,.03f),.0062f,j*.962f);
        }
        // Three separate faces on the edge pod instead of an outlet through the veneer strip.
        var vent=at+V(w*.5f-.075f,.003f,.178f);
        var angle=RY(-.188f)*RX(-.153f);
        shell.Round(vent-Z*.019f,V(.159f,.274f,.102f),.044f,leather,6,angle);
        skin.Round(vent+angle*V(.0f,-.056f,.008f),V(.16f,.307f,.061f),.026f,vinyl,5,angle);
        Vent(m,vent+angle*V(0,.03f,.065f),angle,.119f,.156f,luxury);
        for(int j=-1;j<=1;j++){
            BankKey(m,vent+angle*V(j*.035f,-.087f,.038f),.032f,.037f,15+j,-1,false,false,angle);
        }
    }
}
