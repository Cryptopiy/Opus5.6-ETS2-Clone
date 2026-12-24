using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;
public sealed partial class Cabin
{
    void Passenger(Model m,Vector3 chair,Basis tilt)
    {
        var soft=m["suit"];var pad=m["nappa"];var hard=m["keycap"];
        uint inner=Blend(baseColor,cloth,.67f);
        soft.Round(chair+tilt*V(0,.044f,-.103f),V(.381f,.699f,.111f),.055f,inner,6,tilt);
        soft.Round(chair+tilt*V(0,.523f,-.043f),V(.263f,.195f,.074f),.036f,inner,5,tilt);
        soft.Round(chair+tilt*V(0,-.165f,-.274f),V(.383f,.073f,.41f),.035f,inner,5,tilt);
        for(int j=0;j<13;j++){
            float y=-.251f+j*.049f;
            soft.Round(chair+tilt*V(0,y,-.153f),V(.344f,.049f,.033f),.015f,inner,5,tilt);
        }
        foreach(int i in new[]{-1,1}){
            Vector3 side=chair+X*(i*.207f);
            pad.Round(side+tilt*V(0,.054f,-.114f),V(.121f,.68f,.171f),.058f,leather,6,RY(-i*.197f)*tilt);
            pad.Round(side+tilt*V(0,-.207f,-.313f),V(.132f,.131f,.403f),.064f,leather,5,tilt);
            Thread(m,side+tilt*V(i*.037f,-.201f,-.19f),side+tilt*V(i*.037f,.365f,-.19f),seam,.008f,.00092f);
            var arm=side+V(i*.101f,.017f,-.174f);
            hard.Rod(arm+Z*.107f-X*.063f,arm+Z*.107f+X*.063f,.058f,0x15181b,23);
            pad.Round(arm-Z*.084f,V(.097f,.086f,.411f),.037f,leather,6);
            Thread(m,arm+V(i*.049f,.012f,-.243f),arm+V(i*.049f,.012f,.026f),seam);
        }
        var lockAt=chair+V(-.3f,-.194f,-.202f);
        hard.Round(lockAt,V(.045f,.118f,.078f),.014f,0x191b1d,3,RX(-.36f));
        hard.Round(lockAt+V(0,.049f,-.024f),V(.044f,.022f,.064f),.007f,0xd6311c,3,RX(-.36f));
        soft.Beam(chair+V(.281f,.385f,.058f),chair+V(.27f,-.245f,.017f),.051f,.008f,0x202327,Z);
        var bracket=V(center+.518f,-1.082f,-.094f);
        hard.Round(bracket,V(.513f,.368f,.471f),.043f,0x101214,4);
        for(int j=0;j<5;j++)hard.Box(bracket+V(0,.135f+.019f*j,0),V(.524f,.013f,.476f),0x21252a);
    }
    void Sleeper(Model m,Model tray)
    {
        var trim=tray["tpe"];
        Bedding(m);
        NightWall(m);
        var join=V(center,-.992f,-.544f);
        trim.Round(join,V(.433f,.52f,.667f),.076f,baseColor,5);
        trim.Round(join+V(0,.266f,.081f),V(.373f,.044f,.413f),.022f,0x111215,4);
        for(int j=-1;j<=1;j+=2){
            var cup=join+V(.088f*j,.294f,.101f);
            trim.Torus(cup,Y,.069f,.009f,0x2a2c2e,30,7);
            trim.Disk(cup,Y,.065f,0x0d0e0e,32);
        }
    }
}
