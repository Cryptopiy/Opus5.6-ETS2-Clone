using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{

    static Vector2[] Card(float w,float h)=>[new(-w*.5f,-h*.5f),new(w*.5f,-h*.5f),new(w*.5f,h*.5f),new(-w*.5f,h*.5f)];
    // The central pull occupies a separate recessed pressing. Lip, shadow
    // gap, padded fascia and the panel above it have independent edge radii.
    void Coffer(Model s,Vector3 c,float w,float h)
    {
        var shell=s["tpe"];var pad=s["nappa"];var steel=s["cabmetal"];var dark=s["keycap"];
        var die=new Die(c,X,Y,Z);
        uint body=luxury?0x795944u:classic?0x3a3936u:0x28292cu;
        var casing=Card(w,h);
        Press(shell,die,casing,.035f,0x101212,
            [(.0004f,-.069f),(0,-.013f),(.002f,-.008f),(.006f,-.008f)],true,6);
        Press(luxury?pad:s["suit"],die,casing,.034f,body,
            [(.004f,-.009f),(.005f,-.0046f),(.008f,.002f),(.013f,.0047f),(.021f,.0053f)],true,7);
        if(luxury){
            var curve=die.Loop(casing,.021f,.0062f,.018f,9);
            Seam(s["suit"],curve,.006f,.00071f,0xbb976a);
        }
        var p=c-Y*(h*.5f-.048f);
        var socket=new Die(p,X,Y,Z);
        Vector2[] arch=[new(-.093f,-.019f),new(.093f,-.019f),new(.081f,.024f),new(-.081f,.024f)];
        Press(dark,socket,arch,.013f,0x0d0e0e,
            [(0,.001f),(.0006f,.008f),(.0024f,.011f),(.004f,.0116f),(.007f,.0073f)],true);
        Press(steel,socket,arch,.012f,accent,[(.005f,.006f),(.0054f,.0128f),(.0063f,.0132f),(.007f,.0112f)]);
        steel.Round(p+V(0,-.002f,.0117f),V(.131f,.019f,.0095f),.00472f,accent,5,RX(-.36f));
        steel.Round(p+V(0,-.01f,.0182f),V(.147f,.009f,.012f),.0043f,0xd3c6b7,5);
        if(classic){
            Grub(s,c+V(w*.5f-.031f,h*.5f-.033f,.0061f),.006f,.871f);
            Grub(s,c+V(-w*.5f+.031f,h*.5f-.033f,.0061f),.006f,-1.23f);
        }
    }

    void Vessel(Model s,Vector3 p,bool lit)
    {
        var ribs=s["keycap"];var steel=classic?s["machined"]:s["cabmetal"];
        var contour=new Die(p,X,Y,Z);
        var edge=Card(.238f,.062f);
        Press(ribs,contour,edge,.026f,0x0c0d0d,[(0,-.017f),(.001f,.002f),(.003f,.006f),(.007f,.0058f)],true);
        Press(steel,contour,edge,.026f,accent,[(.004f,.004f),(.005f,.008f),(.008f,.009f),(.009f,.0056f)]);
        uint light=luxury?0xffbe6cu:classic?0xff9d31u:0xffe6c6u;
        Press(lit?s["room"]:s["keycap"],contour,edge,.026f,lit?light:0xb1b5b4u,
            [(.0095f,.007f),(.012f,.0115f),(.019f,.0126f)],true);
        for(int i=-24;i<=24;i++){
            float y=.019f-.009f*S(21,24,Abs(i));
            var pos=p+V(i*.00425f,0,.0122f);
            ribs.Rod(pos-Y*y,pos+Y*y,.00079f,lit?Tint(light,.54f):0x686b6du,6,false);
        }
        foreach(int j in new[]{-1,1}){
            var q=p+X*(.162f*j);
            steel.Torus(q,Z,.021f,.0023f,accent,28,8);
            ribs.Rod(q-Z*.006f,q+Z*.0035f,.019f,0x101112,24);
            s["grates"].Disk(q+Z*.004f,Z,.0188f,luxury?0xbe9874u:0x546068u,24);
            for(int k=-1;k<=1;k+=2){
                var slit=p+V(.224f*j,.0051f*k,.0022f);
                ribs.Round(slit,V(.052f,.0056f,.005f),.0023f,0x0a0c0d,3);
            }
        }
    }

    void Logger(Model c,Vector3 center)
    {
        var shell=c["tpe"];var key=c["keycap"];var steel=c["cabmetal"];
        var die=new Die(center,X,Y,Z);
        Vector2[] arch=Card(.418f,.099f);
        Press(shell,die,arch,.024f,0x0f1011,
            [(0,-.046f),(.001f,-.0012f),(.0037f,.003f),(.0064f,.0048f)],true);
        Press(classic?c["machined"]:key,die,arch,.02f,classic?0x524c43u:0x2a2928u,
            [(.0077f,.002f),(.0079f,.0078f),(.0097f,.0127f),(.014f,.0141f)],true);
        var pivot=center+V(-.011f,.006f,.016f);
        key.Round(pivot,V(.239f,.064f,.008f),.004f,0x111314,4);
        Display(c,11,pivot+Z*.005f,X*.218f,-Y*.0432f);
        for(int j=0;j<2;j++){
            var slot=center+V(-.008f,-.0341f+.0053f*j,.014f);
            key.Round(slot,V(.211f,.003f,.002f),.00091f,0x050607,2);
            steel.Round(slot-X*.123f,V(.018f,.002f,.0018f),.0007f,accent,2);
        }
        Knob(c,center+V(.161f,.0f,.017f),.0263f, -1,1.816f);
        for(int i=0;i<2;i++){
            var pos=center+V(-.178f+i*.03f,.006f,.015f);
            for(int j=-1;j<2;j+=2){
                var p=pos+Y*(.0151f*j);
                BankKey(c,p,.0261f,.028f,(i==0?8:16)+(j+1)/2);
            }
            Diode(c,pos-Y*.036f+Z*.003f,.011f,.0024f,i==0?1:2,i==0?0x9bd683u:0xffbb33u);
        }
        for(int j=0;j<3;j++)
            Diode(c,center+V(.121f,.018f*(j-1),.015f),.008f,.0037f,1,classic?0xffb33bu:0xdcffdbu);
    }

}
