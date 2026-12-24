using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    void DoorControls(Model g,int side,float drop)
    {
        bool driver=side<0;
        var soft=g["nappa"];var shell=g["tpe"];
        var caps=g["keycap"];var steel=g["cabmetal"];
        float dx=driver?.0f:-.163f;
        // The elbow pad ends before the vent. The bank of switches continues
        // down a shallow ramp under the raised stitching of the window ledge.
        var baseP=V(-.132f+dx*.5f,-.089f,.131f);
        soft.Round(baseP,V(.75f+dx,.102f,.147f),.038f,leather,7);
        var pad=V(-.331f+dx*.37f,-.084f,.173f);
        soft.Round(pad,V(.349f+dx*.82f,.092f,.079f),.037f,vinyl,8);
        var corner=V(.022f+dx,-.0796f,.151f);
        var r=RZ(.067f)*RX(-.5f*PI);
        var bank=corner+r.Z*.042f;
        caps.Round(corner,V(.368f,.12f,.079f),.028f,0x141519,5,r);
        Border(classic?g["machined"]:steel,bank,.368f,.122f,.03f,classic?0x76706au:accent,
            [(0,-.021f),(.0003f,-.002f),(.0018f,.002f),(.0038f,.0027f),(.006f,-.002f)],r);
        new Die(bank,r.X,r.Y,r.Z).Stop(caps,[new(-.179f,-.056f),new(.179f,-.056f),
            new(.179f,.056f),new(-.179f,.056f)],0,.00186f,.025f,.0123f,0x141619,9);
        var control=bank+r*V(.112f,0,.0036f);
        if(driver){
            // Four-way adjustment pad and a pair of L/R selectors.
            steel.Torus(control,r.Z,.043f,.0024f,accent,44,8);
            caps.Rod(control,control+r.Z*.013f,.04f,0x1d1b19,40,true,.036f);
            caps.Torus(control+r.Z*.012f,r.Z,.0359f,.00172f,0x2d3033,44,8);
            caps.Disk(control+r.Z*.0134f,r.Z,.012f,0x101213,32);
            for(int j=0;j<4;j++){
                var turn=r*RZ(j*PI*.5f);
                var p=control+r.Z*.014f+turn.X*.025f;
                Icon(g,2,p,turn.X*.012f,-turn.Y*.012f,switches);
            }
            for(int j=-1;j<2;j+=2){
                var p=bank+r*V(.043f,j*.022f,.005f);
                caps.Round(p,V(.041f,.039f,.012f),.005f,0x27292b,3,r);
                Icon(g,23,p+r.Z*.0065f,r.X*.021f,-r.Y*.021f,switches);
            }
        }else{
            soft.Round(bank+r*V(.079f,.0f,.005f),V(.156f,.094f,.011f),.0053f,leather,5,r);
            Border(steel,bank+r*V(.079f,0,.011f),.127f,.058f,.016f,accent,[(0,-.004f),(.001f,.001f),(.002f,.0009f),(.003f,-.002f)],r);
            for(int k=-3;k<=3;k++){
                var p=bank+r*V(.079f+.012f*k,0,.012f);
                steel.Round(p,V(.0023f,.025f,.002f),.00094f,accent,2,r*RZ(-.35f));
            }
        }
        // Raised leading edge on the electric window paddles, rubber hinge return.
        for(int k=0;k<4;k++){
            var mid=bank+r*V(-.018f-(k/2)*.063f,.0243f*(2*(k%2)-1),.0052f);
            var tilt=r*RY(.127f);
            shell.Round(mid,V(.057f,.044f,.017f),.0064f,0x2d2e31,4,tilt);
            caps.Round(mid-tilt.X*.018f+tilt.Z*.008f,V(.015f,.041f,.008f),.003f,0x111314,3,tilt);
            steel.Round(mid-tilt.X*.022f+tilt.Z*.0122f,V(.005f,.036f,.0028f),.0013f,accent,2,tilt);
            Icon(g,k%2==0?14:15,mid+tilt.X*.004f+tilt.Z*.0098f,tilt.X*.021f,-tilt.Y*.021f,switches);
        }
        var lockAt=bank+r*V(-.14f,0,.003f);
        BankKey(g,lockAt,.039f,.074f,34,7,true,false,r);
        for(int j=0;j<2;j++)Thread(g,pad+V(-.106f,.009f-j*.005f,.0394f),pad+V(.101f,.009f-j*.005f,.0394f),
            luxury?seam:classic?0x8f6951u:0x869ab2u,.0047f,.00061f);
        if(classic){
            foreach(int j in new[]{-1,1}){
                Grub(g,baseP+V(j*.231f,-.007f,.073f),.0063f,.04f*j);
            }
        }
    }

    void DoorPocket(Model g,float drop)
    {
        var soft=g["nappa"];var shell=g["tpe"];
        var black=g["keycap"];var trim=g["cabmetal"];
        var die=new Die(default,X,Y,Z);
        uint finish=luxury?0x6a4833u:classic?0x3e3a35u:0x22262au;
        float reach=.318f+drop;
        Vector2[] lip=[new(-.45f,-.665f),new(reach-.092f,-.665f),new(reach,-.568f),new(reach,-.472f),new(reach-.079f,-.445f),new(-.45f,-.467f)];
        Vector2[] back=[new(-.473f,-.674f),new(reach-.095f,-.674f),new(reach+.026f,-.565f),new(reach+.069f,-.358f),new(-.473f,-.358f)];
        Press(shell,die,back,.038f,baseColor,[(0,.056f),(.0006f,.096f),(.006f,.102f),(.011f,.100f)],true);
        Press(black,die,back,.038f,luxury?0x281a14u:0x101213u,[(.014f,.093f),(.016f,.105f),(.023f,.108f)],true);
        Press(classic?g["machined"]:soft,die,lip,.041f,finish,
            [(0,.154f),(.001f,.179f),(.004f,.191f),(.011f,.196f),(.017f,.197f)],true);
        var border=die.Loop(lip,.007f,.195f,.031f,9);
        shell.Tube(border,.0037f,classic?0x211e1cu:leather,9,true);
        if(!classic)Seam(g["suit"],die.Loop(lip,.016f,.198f,.023f,7),.0051f,.00055f,seam);
        shell.Round(V(-.125f+drop*.5f,-.627f,.14f),V(.554f+drop,.047f,.118f),.022f,leather,5);
        shell.Round(V(-.431f,-.54f,.141f),V(.044f,.153f,.098f),.022f,finish,4);
        shell.Round(V(reach-.029f,-.53f,.139f),V(.056f,.124f,.098f),.022f,finish,4);
        if(luxury){
            var curve=new Vector3[41];
            for(int j=0;j<curve.Length;j++){
                float x=Lerp(-.466f,reach+.036f,j/40f);
                curve[j]=V(x,-.348f+.015f*S(.024f+drop,.307f+drop,x),.097f);
            }
            trim.Tube(curve,.0025f,accent,9,true);
            for(int j=1;j<curve.Length;j++){
                var c=curve[j].Lerp(curve[j-1],.5f)-Y*.0042f;
                Diode(g,c,curve[j].DistanceTo(curve[j-1])+.00061f,.00185f,1,0xf99451);
            }
        }
        if(classic)for(int j=0;j<4;j++)
            Grub(g,V(-.367f+j*(.16f+.33f*drop),-.621f,.197f),.0064f,j*3.13f);
    }
}
