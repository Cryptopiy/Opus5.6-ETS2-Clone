using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Shipping
{
    static void WorkingDeck(Model m,Model fine)
    {
        var dark=m["gunmetal"];var chain=fine["iron"];var steel=fine["lead"];
        var zinc=fine["counter"];var ochre=m["crane_yellow"];
        // Hydraulic towing capstan, twin roller guides and the hawser fairleads.
        for(int i=-1;i<=1;i+=2){
            var pad=V(i*1.339f,4.417f,-10.873f);var cap=pad+Y*.341f;
            dark.Round(pad,V(2.059f,.32f,2.073f),.061f,0x514b44,1);
            dark.Rod(pad-Y*.247f,cap,.726f,0x403f39,17);
            dark.Lathe(cap,Y,[(0,.644f),(.163f,.644f),(.217f,.452f),(.654f,.381f),(.799f,.479f),(.891f,.592f),(.99f,.598f)],0x65594d,23);
            dark.Disk(cap+Y*.99f,Y,.601f,0x817060,23);
            ochre.Torus(cap+Y*.947f,Y,.58f,.048f,Safety,23,5);
            steel.Rod(cap+Y*.982f,cap+Y*1.081f,.224f,0x675c49,9);
            for(int j=0;j<10;j++){
                var center=cap+.524f*V(Sin(j*Tau/10),0,Cos(j*Tau/10));
                chain.Rod(center+Y*.153f,center+Y*.214f,.067f,0x473f37,6);
            }
            var begin=V(i*3.433f,5.156f,-14.003f);
            var end=cap+V(.464f*i,.469f,0);
            zinc.Tube([begin,begin+V(-.817f*i,-.107f,.634f),end,cap+V(.319f*i,.446f,.36f),cap+V(0,.419f,.481f)],.055f,0x9b8968,8);
            for(int j=0;j<5;j++)
                zinc.Torus(cap+Y*(.293f+j*.094f),Y,.493f-.013f*j,.053f,0xa5987e,20,6);
            var link=V(i*2.321f,4.561f,-13.21f);
            dark.Rod(link,link+Y*.689f,.198f,0x393631,12);
            ochre.Rod(link+Y*.688f,link+Y*.753f,.254f,Safety,12);
            var bottom=V(2.824f*i,4.131f,-7.831f);
            for(int j=0;j<4;j++){
                var bracket=bottom+Y*(j*.441f);
                steel.Rod(bracket,bracket-Z*.276f,.105f,0x6a6860,8);
                zinc.Rod(bracket-Z*.062f,bracket-Z*.343f,.119f,Whitener,9);
            }
            // Bollard stoppers and push knees on the quarter.
            for(int k=0;k<6;k++){
                var knee=V(i*3.863f,2.48f,8.441f+2.331f*(k/2)+.938f*(k%2));
                for(int l=0;l<3;l++)
                    steel.Torus(knee+Y*(.184f+l*.107f),Y,.205f,.019f,0x776453,12,5);
            }
            var pin=V(i*4.178f,2.786f,13.859f);
            zinc.Tube([V(i*4.581f,2.812f,14.334f),pin,V(i*3.844f,2.811f,14.208f),V(i*3.637f,2.819f,14.007f),V(i*3.636f,2.701f,12.606f)],.053f,0xb7a078,9);
            var tube=V(i*3.863f,2.627f,14.037f);
            for(int k=0;k<3;k++)zinc.Torus(tube+Y*(.092f*k),Y,.239f,.053f,0xb4a489,14,6);
            var low=V(i*2.156f,2.382f,i==1?11.157f:10.367f);
            for(int j=0;j<6;j++){
                for(int k=0;k<(j<4?3:2);k++){
                    var rim=low+Y*(.117f*j+.074f);
                    var rope=i==1?zinc:chain;
                    rope.Torus(rim,Y,.636f+.141f*k-.018f*j,.078f,i==1?0x998e6eu:0x564835u,27,6);
                }
            }
            for(int k=0;k<3;k++){
                float a=Tau*k/3+.682f;
                var dir=Z*Cos(a)+X*Sin(a);
                var b=low+dir*.548f;var c=low+dir*.978f;
                steel.Tube([b,b+Y*.669f,b+Y*.749f+dir*.071f,c+Y*.749f-dir*.173f,c+Y*.416f-dir*.015f,c],.033f,0x574936,6);
            }
        }
        var hatch=V(0,4.732f,-13.87f);
        dark.Round(hatch,V(1.621f,.146f,1.597f),.102f,0x766448,2);
        steel.Round(hatch+Y*.089f,V(1.489f,.089f,1.463f),.099f,0x89765a,2);
        for(int k=-1;k<=1;k+=2){
            var latch=hatch+V(.684f*k,.176f,0);
            steel.Rod(latch-Y*.078f,latch+Y*.094f,.051f,0x594a35,7);
            chain.Rod(latch+Y*.092f-Z*.153f,latch+Y*.092f+Z*.153f,.024f,0x4d483e,7);
        }
        var gunwale=V(0,3.456f,15.691f);
        dark.Round(gunwale,V(2.51f,.251f,.539f),.082f,0x544d42,2);
        steel.Rod(gunwale-X*.96f+Y*.165f,gunwale+X*.96f+Y*.165f,.128f,0x9f9072,13);
    }
}
