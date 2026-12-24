using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{

    void NightWall(Model m)
    {
        Model g=new();
        var steel=g["cabmetal"];var trim=g["tpe"];var pad=g["nappa"];var wool=g["suit"];
        Panelled(g);
        uint body=luxury?0x664635u:classic?0x343233u:0x242729u;
        uint paint=luxury?0x9b6840u:classic?0x544e42u:0x242831u;
        var cornice=V(0,.448f,.173f);
        trim.Round(cornice,V(2.143f,.362f,.423f),.048f,body,5);
        var valance=V(0,.275f,.308f);
        g[luxury?"ash":"nappa"].Round(valance,V(2.047f,.045f,.177f),.021f,paint,5);
        if(luxury)Diode(g,valance+V(.0f,-.004f,.09f),1.955f,.003f,5,0xffac52);
        for(int s=-1;s<2;s+=2){
            var box=V(.491f*s,.44f,.414f);
            if(!classic||s>0)Coffer(g,box,.721f,.282f);
            else Webbing(g,box+Z*.049f,.773f,.269f);
            var puck=valance+V(.556f*s,-.022f,0);
            trim.Rod(puck+Y*.018f,puck-Y*.004f,.047f,0x151719,32);
            steel.Torus(puck-Y*.005f,Y,.039f,.003f,accent,37,8);
            g["room"].Disk(puck-Y*.0067f,-Y,.037f,0xffde9d,33);
        }
        var centerVent=V(0,.449f,.401f);
        trim.Round(centerVent,V(.226f,.284f,.041f),.02f,0x181917,4);
        g["grates"].Round(centerVent+Y*.062f+Z*.018f,V(.183f,.083f,.02f),.009f,0x4c4946,3);
        Border(steel,centerVent+Y*.061f+Z*.029f,.192f,.089f,.015f,accent,[(0,-.013f),(.001f,.002f),(.004f,.003f),(.007f,-.009f)]);
        for(int j=0;j<4;j++)Key(g,centerVent+V((j-1.5f)*.044f,-.023f,.024f),.04f,.035f,16+j);
        for(int j=0;j<2;j++){
            var plug=centerVent+V(-.049f+j*.094f,-.084f,.021f);
            trim.Rod(plug-Z*.005f,plug+Z*.009f,.028f,0x191818,24);
            steel.Torus(plug+Z*.009f,Z,.026f,.00128f,accent,24,7);
            trim.Box(plug+Z*.009f,V(.024f,.008f,.002f),0x060707);
        }
        if(!classic){
            var bracket=V(-.419f,.125f,.047f);
            steel.Lathe(bracket,Z,[(-.036f,.056f),(.0f,.056f),(.008f,.049f),(.015f,.033f),(.018f,.007f)],accent,36);
            var line=new Vector3[27];
            for(int j=0;j<line.Length;j++){
                float s=j/(float)(line.Length-1);
                line[j]=bracket+V(-.088f*s,.059f*Sin(PI*s)-.094f*s,.011f+.161f*Sin(1.42f*s));
                if(j%2==1)trim.Torus(line[j],line[j]-line[j-1],.008f,.0016f,0x313233,14,6);
            }
            steel.Tube(line,.007f,accent,14);
            var cap=line[^1];
            var direction=V(.057f,-.878f,.439f).Normalized();
            trim.Rod(cap-direction*.019f,cap+direction*.069f,.0234f,0x121414,24,false,.047f);
            steel.Lathe(cap,direction,[(-.011f,.006f),(-.012f,.026f),(.0f,.029f),(.064f,.048f),(.071f,.0481f),(.0715f,.045f),(.065f,.039f)],accent,33);
            g["room"].Disk(cap+direction*.0692f,direction,.041f,0xffd69a,36);
        }else{
            var at=V(-.482f,.047f,.068f);
            trim.Round(at,V(.277f,.184f,.11f),.045f,0x211c19,5);
            g["room"].Round(at+Z*.043f,V(.228f,.132f,.074f),.034f,0xffac51,5);
            for(int i=-3;i<=3;i++)
                trim.Tube([at+V(i*.033f,-.084f,.023f),at+V(i*.033f,-.073f,.083f),at+V(i*.033f,-.042f,.09f),
                    at+V(i*.033f,.056f,.09f),at+V(i*.033f,.077f,.081f),at+V(i*.033f,.09f,.024f)],.0037f,0x3e3931,9);
            foreach(int i in new[]{-1,1})
                trim.Tube([at+V(-.136f,.026f*i,.036f),at+V(-.111f,.026f*i,.088f),at+V(.111f,.026f*i,.088f),
                    at+V(.132f,.026f*i,.037f)],.0032f,0x353330,9);
            var bag=V(.117f,-.192f,.178f);
            var canvas=g["canvas"];
            canvas.Round(bag,V(.514f,.209f,.225f),.087f,0x93612c,8,RY(.083f));
            canvas.Round(bag+V(.029f,0,.089f),V(.292f,.129f,.053f),.026f,0x966737,5);
            for(int i=-1;i<=1;i+=2){
                var p=bag+V(.15f*i,0,.117f);
                pad.Round(p,V(.043f,.181f,.019f),.008f,0x412c22,4);
                Border(steel,p+Z*.012f,.057f,.042f,.008f,0x99805e,[(0,-.011f),(.002f,.003f),(.006f,.002f),(.008f,-.004f)]);
            }
            pad.Tube([bag+V(-.148f,.061f,.098f),bag+V(-.124f,.162f,.044f),bag+V(-.092f,.193f,.027f),
                bag+V(.088f,.188f,.024f),bag+V(.131f,.153f,.051f),bag+V(.151f,.049f,.103f)],.013f,0x302019,12);
        }
        m.Add(g,V(center,0,.973f),RY(PI));
    }

}
