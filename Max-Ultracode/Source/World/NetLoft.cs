using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public static partial class Nautical
{
    // Real reveals, partly drawn blinds and stored tools with a separate
    // reflective rain pane. No texture of a whole window or building.
    static void Glazed(Model m,Model fine,Vector3 centre,Basis f,float w,float h,int seed)
    {
        var right=f.X;var forward=f.Z;
        var trim=m["worn_paint"];
        var wood=m["pile"];
        var iron=m["ironwork"];
        const uint enamel=0xe6e1d6;
        for(int i=-1;i<=1;i+=2){
            trim.Box(centre+right*(.5f*w+.032f)*i+forward*.139f,V(.103f,h+.161f,.145f),enamel,f);
            trim.Box(centre+Y*(.5f*h+.027f)*i+forward*.143f,V(w+.183f,.082f,.141f),enamel,f);
            trim.Box(centre+forward*.227f+Y*(h*.164f*i),V(w,.033f,.051f),enamel,f);
        }
        trim.Box(centre+forward*.227f,V(.043f,h,.054f),enamel,f);
        trim.Box(centre-Y*(h*.5f+.094f)+forward*.178f,V(w+.28f,.081f,.267f),enamel,f*RX(.093f));
        iron.Box(centre+Y*(h*.5f+.116f)+forward*.154f,V(w+.274f,.026f,.313f),0x897e70,f*RX(.137f));
        if(fine==null)return;
        var r=new Dice(seed+34*(int)(100*centre.X+37*centre.Z+centre.Y*4.11f));
        var origin=centre+forward*.154f;
        fine["boutique"].Rect(centre+forward*.209f,right*w,-Y*h,0x6a8583,forward);
        float rail=r.Range(-.38f,-.21f)*h;
        fine["planks"].Box(origin+Y*rail,V(w,.043f,.089f),0x705038,f,1.52f);
        int n=r.Pick(5)+1;
        for(int j=0;j<n;j++){
            float y=h*.5f-.072f*j-.044f;
            wood.Box(centre+forward*.161f+Y*y,V(w-.011f,.069f,.022f),0x645b50,f*RX(-.171f),2.1f);
        }
        var coal=fine["ironwork"];
        int jars=r.Pick(5)+1;
        float start=r.Range(-.351f,-.076f);
        for(int i=0;i<jars;i++){
            float pos=start+.109f*i;
            if(pos>w*.458f)break;
            var at=origin+right*pos+Y*(rail+.021f);
            float top=rail+r.Range(.084f,.25f);
            var head=origin+right*pos+Y*top;
            uint tint=r.Pick(4) switch{0=>0x31383c,1=>0x494534,2=>0x5c4333,_=>0x42514b};
            coal.Rod(at,head,.037f,tint,7,true,.03f);
            coal.Rod(head,head+Y*.017f,.033f,0x927c5d,7);
        }
        for(int i=-1;i<2;i+=2){
            for(int j=-1;j<2;j+=2){
                var p=centre+forward*.211f+right*(w*.5f+.027f)*j+Y*(h*.5f-.031f)*i;
                coal.Rod(p-forward*.008f,p+forward*.007f,.0093f,0x726252,7);
            }
        }
        var ledge=centre+Y*(h*.5f+.089f);
        if(r.Coin(.631f)){
            var line=fine["layrope"];
            float extent=r.Range(.299f,h*.77f);
            var point=ledge+forward*.173f+right*(.398f*w);
            var tip=point-Y*extent;
            line.Rod(point,tip,.004f,0x544e41,5);
            coal.Rod(tip,tip-Y*.038f,.011f,0x795b43,7,true,.005f);
        }
    }

    static void MewsLamp(Model m,Model fine,Vector3 socket,bool inland)
    {
        var metal=m["ironwork"];
        var flange=socket-Z*.261f+Y*.122f;
        metal.Rod(flange-Z*.069f,flange+Z*.046f,.097f,0x504b3e,9);
        metal.Tube([flange,flange+Z*.079f+Y*.038f,flange+Z*.128f+Y*.081f,
            flange+Z*.198f+Y*.098f,flange+Z*.262f+Y*.074f,socket+Y*.11f,socket+Y*.024f],.024f,0x464339,9);
        metal.Lathe(socket,Y,[(-.028f,.35f),(-.003f,.331f),(.027f,.222f),(.061f,.107f),(.15f,.082f),(.17f,.039f),(.17f,0)],0x494238,14);
        metal.Lathe(socket,Y,[(.069f,.032f),(.033f,.129f),(-.029f,.341f)],0xcba668,14);
        metal.Torus(socket-Y*.026f,Y,.336f,.014f,0x494437,16,5);
        var bulb=socket-Y*.057f;
        m["street_lamp"].Ellipsoid(bulb,V(.102f,.125f,.102f),0xffce87,10,6);
        Glare.Quay(m,bulb-Y*.121f,inland?2.1f:1.18f,0xffad5f,-12,.226f);
        if(fine==null)return;
        for(int j=0;j<4;j++){
            var side=RY(j*PI*.5f)*X;
            fine["ironwork"].Tube([socket+side*.169f,socket+side*.094f-Y*.18f,socket-Y*.21f],.008f,0x695e50,5);
        }
        fine["ironwork"].Torus(bulb-Y*.084f,Y,.123f,.007f,0x413830,12,4);
    }
    static void Hinges(Model m,Model fine,float x,float z,int side)
    {
        var strap=m["ironwork"];
        var jamb=m["pile"];
        var post=V(x+side*.801f,1.52f,z+.127f);
        jamb.Box(post,V(.133f,3.027f,.15f),0x6a5845,default,1.657f);
        jamb.Box(V(x,2.978f,z+.127f),V(1.561f,.134f,.146f),0x735d45,default,1.941f);
        for(int j=0;j<2;j++){
            var p=V(x+side*.206f,.488f+j*1.942f,z+.189f);
            strap.Box(p,V(1.087f,.084f,.032f),0x8a5441);
            var pin=p+X*(side*.561f)+Z*.04f;
            strap.Rod(pin-Y*.089f,pin+Y*.107f,.029f,0x614032,8);
            strap.Box(pin+X*(side*.057f),V(.124f,.097f,.037f),0xa15a3a);
            if(fine==null)continue;
            for(int i=-2;i<=2;i++){
                var foot=p+X*(i*.221f);
                fine["ironwork"].Rod(foot,foot+Z*.037f,.019f,0x332723,7);
            }
        }
        var anchor=V(x-side*.653f,1.371f,z+.19f);
        strap.Tube([anchor-Y*.147f,anchor-Y*.136f+Z*.063f,anchor-Y*.115f+Z*.092f,
                     anchor+Y*.105f+Z*.092f,anchor+Y*.129f+Z*.066f,anchor+Y*.131f],.024f,0x6a4230,8);
        for(int j=-1;j<2;j+=2){
            var foot=anchor+Y*(j*.137f);
            strap.Rod(foot-Z*.018f,foot+Z*.016f,.058f,0x67452e,8);
        }
    }
}
