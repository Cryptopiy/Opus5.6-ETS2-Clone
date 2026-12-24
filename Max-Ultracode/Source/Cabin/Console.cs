using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    void Stack(Model m)
    {
        Model g=new();
        var casing=g["nappa"];var shell=g["tpe"];
        var at=V(luxury?.636f:.631f,classic?-.421f:luxury?-.39f:-.406f,-.932f);
        var b=RY(luxury?-.285f:-.314f)*RX(-.177f);
        casing.Round(V(.016f,-.185f,-.048f),V(.701f,.67f,.318f),.058f,vinyl,8);
        shell.Round(V(.0f,-.165f,.056f),V(.675f,.602f,.166f),.043f,baseColor,7);
        var cap=V(.009f,.124f,.033f);
        casing.Round(cap,V(.696f,.062f,.274f),.03f,vinyl,8);
        for(int i=0;i<2;i++)
            Thread(g,cap+V(-.304f,.002f+i*.0065f,.1374f),cap+V(.301f,.002f+i*.0065f,.1374f),seam,.0047f,.00053f);
        if(classic)WerkPanel(g);
        else if(luxury)TourPanel(g);
        else FleetPanel(g);
        // Lower section joins the floor console.
        casing.Round(V(.002f,-.436f,.118f),V(.545f,.159f,.166f),.057f,baseColor,7);
        if(luxury){
            var door=V(0,-.418f,.202f);
            g["tpe"].Round(door-Z*.014f,V(.466f,.132f,.041f),.02f,0x211c16,5);
            casing.Round(door-Z*.002f,V(.459f,.125f,.029f),.014f,0xc0a480,6);
            shell.Round(door+V(0,.045f,.017f),V(.131f,.03f,.024f),.012f,0x382519,4);
            g["cabmetal"].Round(door+V(0,.037f,.029f),V(.112f,.0095f,.01f),.004f,accent,4);
        }else{
            uint edge=classic?0x474440u:0x1e2224u;
            var slot=V(0,-.401f,.215f);
            Border(classic?g["machined"]:shell,slot,.494f,.107f,.037f,edge,[(0,-.039f),(.003f,.006f),(.008f,.009f),(.018f,.008f),(.021f,.005f),(.026f,-.018f)]);
            g["keycap"].Round(slot-Z*.012f,V(.46f,.084f,.007f),.003f,0x09090a,2);
            for(int j=-32;j<=32;j++)g["keycap"].Box(slot+V(j*.0067f,-.025f,-.003f),V(.0034f,.004f,.017f),0x212324);
        }
        m.Add(g,at,b);
    }

    void InDash(Model g,Vector3 c,float w)
    {
        float h=w*Kammweg.Instruments.ChartHeight/Kammweg.Instruments.MapWidth;
        g["keycap"].Round(c-Z*.0087f,V(w+.015f,h+.015f,.0161f),.007f,0x090b0d,4);
        Border(g["keycap"],c,w+.016f,h+.016f,.0074f,0x1a1b1b,[(0,-.014f),(.0006f,.001f),(.0018f,.003f),(.0038f,.003f),(.0078f,-.0012f)],default,7);
        Display(g,1,c,X*w,-Y*h);
    }

    void FleetPanel(Model g)
    {
        var polymer=g["tpe"];var caps=g["keycap"];
        var nav=V(0,0,.175f);
        polymer.Round(V(0,-.103f,.116f),V(.646f,.427f,.079f),.033f,0x2a2e33,6);
        Border(caps,nav,.371f,.19f,.018f,0x191c1f,[(0,-.037f),(.001f,-.006f),(.004f,.0006f),(.009f,.002f),(.013f,-.012f)]);
        caps.Round(nav-Z*.0165f,V(.366f,.185f,.028f),.013f,0x101215,5);
        InDash(g,nav,.243f);
        for(int i=-1;i<=1;i+=2){
            for(int j=0;j<3;j++)
                BankKey(g,nav+V(i*.152f,(1-j)*.055f,-.0052f),.046f,.054f,(i<0?0:3)+j);
            Louvre(g,V(i*.253f,.001f,.161f),.109f,.205f);
        }
        var climate=V(0,-.156f,.163f);
        caps.Round(climate-Z*.01f,V(.463f,.111f,.039f),.018f,0x0d0f11,5);
        Border(polymer,climate,.487f,.124f,.062f,0x202225,[(0,-.016f),(.002f,.003f),(.006f,.009f),(.009f,.01f),(.012f,.002f)]);
        for(int i=-1;i<=1;i+=2)Thermostat(g,climate+V(i*.184f,0,.009f),i<0?12:13,true);
        int[] symbols=[16,17,18,19],power=[1,1,6,6];
        for(int i=0;i<4;i++)BankKey(g,climate+V((i-1.5f)*.058f,0,.009f),.0572f,.068f,symbols[i],power[i]);
        var strip=V(0,-.275f,.171f);
        polymer.Round(strip-Z*.022f,V(.565f,.105f,.066f),.021f,0x262a2e,6);
        caps.Round(strip+Z*.01f,V(.524f,.074f,.014f),.006f,0x111215,4);
        int[] keys=[10,30,14,20,26,27,24,23],bus=[2,2,6,7,4,1,5,3];
        for(int i=0;i<8;i++)BankKey(g,strip+V((i-3.5f)*.0638f,0,.016f),.0631f,.065f,keys[i],bus[i]);
    }

    void TourPanel(Model g)
    {
        var veneer=g["ash"];var metal=g["cabmetal"];var dark=g["keycap"];
        var c=new Die(default,X,Y,Z);
        Vector2[] outline=[new(-.208f,-.317f),new(.208f,-.317f),new(.337f,-.217f),new(.337f,.11f),new(-.337f,.11f),new(-.337f,-.217f)];
        Press(veneer,c,outline,.04f,0xa07b59,[(0,.066f),(.0004f,.154f),(.002f,.161f),(.0046f,.165f),(.012f,.167f)],true);
        Press(metal,c,outline,.04f,accent,[(-.0038f,.146f),(-.0034f,.161f),(-.0014f,.1644f),(.0007f,.1656f),(.0036f,.162f)]);
        var monitor=V(0,-.007f,.19f);
        dark.Round(monitor-Z*.0162f,V(.382f,.204f,.031f),.015f,0x09090a,6);
        Border(metal,monitor,.384f,.206f,.016f,accent,[(0,-.026f),(.0005f,-.002f),(.002f,.0013f),(.004f,.001f),(.005f,-.005f)]);
        InDash(g,monitor+Z*.00025f,.295f);
        for(int j=0;j<5;j++)Legend(g,j switch{0=>0,1=>7,2=>1,3=>3,_=>2},monitor+V(-.17f,.067f-.034f*j,.0009f),.021f);
        for(int j=0;j<3;j++)Legend(g,j switch{0=>35,1=>10,_=>26},monitor+V(.17f,.057f-.056f*j,.0012f),.023f,default,
            j==2?0xef5539u:0xf2f1e0u,j==0?8:j==1?2:4);
        for(int i=-1;i<=1;i+=2)Turbine(g,V(i*.26f,-.001f,.185f),.119f);
        var strip=V(0,-.143f,.17f);
        dark.Round(strip,V(.399f,.052f,.02f),.01f,0x201c17,5);
        int[] buttons=[6,27,10,37,2,9];
        for(int j=0;j<6;j++)BankKey(g,strip+V((j-2.5f)*.0635f,0,.008f),.063f,.043f,buttons[j],j==2?2:-1,false,true);
        Vector3[] belt=new Vector3[65];
        for(int j=0;j<belt.Length;j++){
            float x=(j-32)*.0102f;
            float y=-.188f+.062f*S(.2f,.337f,Abs(x));
            belt[j]=V(x,y,.168f);
        }
        metal.Tube(belt,.0029f,0xf3cb90,8);
        var climate=V(0,-.249f,.173f);
        dark.Round(climate-Z*.01f,V(.443f,.099f,.043f),.021f,0x14100e,7);
        Border(metal,climate,.444f,.102f,.046f,0x75543b,[(0,-.009f),(.0008f,.009f),(.0034f,.014f),(.005f,.013f),(.006f,.009f)]);
        for(int i=-1;i<=1;i+=2)Thermostat(g,climate+V(i*.164f,0,.012f),i<0?12:13,i<0);
        for(int i=-1;i<=1;i+=2){
            Legend(g,15,climate+V(i*.085f,.006f,.0123f),.034f,default,0xfbb969);
            for(int j=-1;j<=1;j++)Diode(g,climate+V(i*.085f+j*.013f,-.018f,.0123f),.009f,.00266f,j==1?6:1);
        }
        Display(g,3,climate+Z*.0124f,X*.114f,-Y*.0395f);
    }

    void WerkPanel(Model g)
    {
        var armor=g["machined"];var caps=g["keycap"];
        var upper=V(0,-.005f,.167f);
        armor.Round(upper-Z*.031f,V(.637f,.227f,.068f),.026f,0x55514f,6);
        Border(g["tpe"],upper,.636f,.225f,.029f,0x25221f,[(0,-.017f),(.002f,.0022f),(.004f,.003f),(.008f,-.0006f)]);
        foreach(int s in new[]{-1,1})foreach(int t in new[]{-1,1})
            Grub(g,upper+V(s*.293f,t*.089f,.0031f),.009f,.337f*s-.224f*t);
        for(int j=0;j<2;j++){
            float w=j==0?.312f:.214f;
            var baseP=upper+V(j==0?-.115f:.159f,0,.014f);
            caps.Round(baseP-Z*.01f,V(w,.183f,.033f),.015f,0x141310,4);
            Border(armor,baseP,w,.18f,.015f,0x524d49,[(0,-.016f),(.001f,.008f),(.003f,.011f),(.006f,.012f),(.016f,.012f),(.019f,.009f),(.021f,.005f)]);
            foreach(int s in new[]{-1,1})foreach(int t in new[]{-1,1})
                Grub(g,baseP+V(s*(w*.5f-.012f),t*.078f,.0121f),.0056f,s*.33f+t*.96f);
            if(j==0){
                InDash(g,baseP+V(.026f,0,.009f),.199f);
                for(int k=0;k<3;k++)BankKey(g,baseP+V(-.104f,(1-k)*.042f,.006f),.047f,.0414f,k==0?0:k==1?8:5);
            }else{
                int[] keys=[20,21,23,24,28,26],lights=[-1,-1,3,5,7,4];
                for(int i=0;i<6;i++)BankKey(g,baseP+V((i%3-1)*.056f,.032f-(i/3)*.064f,.007f),
                    .051f,.059f,keys[i],lights[i],true);
            }
        }
        var lo=V(0,-.212f,.16f);
        armor.Round(lo-Z*.024f,V(.634f,.179f,.073f),.026f,0x454240,5);
        for(int j=-1;j<=1;j+=2)Louvre(g,lo+V(j*.256f,0,.019f),.094f,.164f,true);
        caps.Round(lo+Z*.008f,V(.416f,.108f,.026f),.012f,0x0e0e0d,5);
        int[] relays=[22,29,21,32,33,11,30,-1,-1],state=[-1,-1,7,-1,1,6,2,-1,-1];
        for(int j=0;j<9;j++)BankKey(g,lo+V((j-4)*.0443f,0,.018f),.043f,.088f,relays[j],state[j],true);
        Grub(g,lo+V(-.18f,-.069f,.0132f),.0061f,1.98f);
        Grub(g,lo+V(.18f,-.069f,.0132f),.0061f,.84f);
    }
}
