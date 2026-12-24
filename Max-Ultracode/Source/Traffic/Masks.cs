using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    void Masks()
    {
        for(int i=-1;i<=1;i+=2){
            AirDam(i);
            Headlamps(i);
            TailgateTrim(i);
            BrakeBand(i);
        }
        float low=Van?.582f:Utility?.509f:Compact?.523f:.435f;
        float back=PlateHeight;
        float shift=Van?-.421f:0;
        var front=Face(-1,0,low,.081f);
        var rear=Face(1,0,back,.074f)+X*shift;
        if(!far){
            Trim.Round(front+Z*.032f,V(.581f,.148f,.072f),.019f,0x1e2022,Fillet);
            Trim.Round(rear-Z*.027f,V(.566f,.14f,.069f),.021f,0x1e2022,Fillet);
            if(close){
                var ledge=rear+Y*.093f-Z*.028f;
                (Van?Gasket:Paint).Round(ledge,V(.621f,.036f,.077f),.016f,Van?0x25282au:0xebebe9u,2);
                for(int sign=-1;sign<=1;sign+=2){
                    Pilot.Box(ledge+V(sign*.164f,-.017f,.012f),V(.059f,.008f,.027f),0xaaa79c);
                    Trim.Rod(ledge-Y*.014f-X*.084f,ledge+Y*.016f-X*.084f,.014f,0x26292a,7);
                }
            }
        }
        Plate(front-Z*.01f,-1);
        Plate(rear+Z*.009f,1);
        if(Van)SlamDoors();
    }

    void AirDam(int i)
    {
        var grid=pieces["mesh"];
        float sill=Rocker+.042f;
        uint coat=Van?0x393d40u:0xf2f2f2u;
        uint metal=0x9ca09fu;
        var cowl=Van?Gasket:Paint;
        Rib(Gasket,-1,i,[new(0,Rocker,sill),new(.686f,Rocker+.008f,sill+.012f),
            new(.974f,Rocker+.027f,sill+.028f),new(1.137f,Rocker+.033f,sill+.016f)],
            .009f,0x222528,.002f,2);
        // Dark recessed return and bright leading edge on the upper radiator.
        void Inlet(float bottom,float top,float a,float b,float belly,bool plated,bool small,int blades){
            float d=top-bottom;
            float mid=bottom+d*.541f;
            float amount=Min(.027f,d*.1f);
            var border=plated?Alloy:cowl;
            uint tint=plated?metal:coat;
            Rib(border,-1,i,[new(0,bottom-amount,top+amount),new(a-.051f,bottom-amount,top+amount),
                new(a+.036f,bottom-.003f,top+amount),new(belly+.042f,mid-.073f*d,top+amount),
                new(b+.037f,top-d*.168f,top+amount),new(b+.049f,top-.012f,top+.009f)],
                .024f,tint,.001f);
            Rib(grid,-1,i,[new(0,bottom,top),new(a-.026f,bottom,top),new(a,bottom+.009f,top),
                new(belly,mid,top),new(b-.016f,top-d*.166f,top),new(b,top-.009f,top-.004f)],
                .03f,0x16191b,.022f);
            if(far)return;
            WrapLine(plated?Alloy:Trim,-1,i,[new(0,top),new(b-.041f,top),new(b,top-.006f)],
                .043f,plated?0xc1c4c0u:0x393a3du,small?.011f:.019f);
            for(int j=1;j<=blades;j++){
                float level=j/(blades+1f);
                float y=Lerp(bottom,top,level);
                float width=Lerp(a,belly,level);
                if(level>.51f)width=Lerp(belly,b,2*level-1);
                width-=.016f;
                float r=small?.0075f:.01f;
                Rib(Trim,-1,i,[new(0,y-r,y+r),new(width,y-r,y+r)],.041f,0x282c30,.03f,1);
                if(close)WrapLine(Alloy,-1,i,[new(0,y+r),new(width-.006f,y+r)],.046f,
                    small?0x424749u:plated?0x878b8du:0x44484au,.005f);
            }
            if(close)for(int j=0;j<3;j++){
                float x=(.216f+j*.269f)*a;
                Gasket.Beam(Face(-1,i*x,bottom,.037f),Face(-1,i*x,top,.037f),.014f,.011f,0x262829,X);
            }
        }
        if(Estate||Saloon){
            float top=Elbow(Edge(-1))-.028f;
            Inlet(Saloon?.516f:.526f,top,Saloon?.409f:.411f,.655f,.555f,true,false,Saloon?4:3);
            // Lower opening with its narrow end at the top.
            Rib(Trim,-1,i,[new(0,.204f,.389f),new(.471f,.204f,.389f),new(.577f,.204f,.334f),
                new(.718f,.219f,.235f)],.026f,0x15181b,.006f);
            if(!far){
                for(int j=0;j<3;j++){
                    float y=.237f+.057f*j;
                    Rib(Gasket,-1,i,[new(0,y-.012f,y+.014f),new(.658f-j*.067f,y-.01f,y+.01f)],.039f,0x292c2e,.026f,1);
                }
                WrapLine(Alloy,-1,i,[new(0,.202f),new(.562f,.204f),new(.765f,.217f),
                    new(.891f,.236f),new(.93f,.258f)],.043f,0xa7a9a7,.014f);
                // Brake duct follows the flare at the corner of the bumper.
                Rib(Trim,-1,i,[new(.613f,.407f,.42f),new(.778f,.381f,.434f),new(.885f,.265f,.445f),
                    new(.921f,.236f,.426f),new(.969f,.232f,.336f),new(.976f,.251f,.287f)],
                    .024f,0x212529,.005f);
                WrapLine(Gasket,-1,i,[new(.618f,.411f),new(.886f,.437f),new(.92f,.425f),new(.967f,.283f)],
                    .032f,0x1a1d1e,.019f);
                if(close)for(int j=0;j<3;j++)
                    WrapLine(Trim,-1,i,[new(.868f-j*.022f,.317f+j*.031f),new(.953f-j*.016f,.318f+j*.031f)],
                        .03f,0x353639,.009f);
            }
        }else if(Compact||Utility){
            float lo=Utility?.356f:.223f,hi=Utility?.749f:.452f;
            float a=Utility?.631f:.688f,b=Utility?.453f:.519f;
            Rib(Gasket,-1,i,[new(0,lo-.012f,hi+.019f),new(b,lo-.012f,hi+.019f),new(b+.079f,lo-.01f,hi-.019f),
                new(a+.037f,lo,lo+(hi-lo)*.268f),new(a+.052f,lo+.027f,lo+.043f)],.028f,0x181a1d,.006f);
            Rib(grid,-1,i,[new(0,lo,hi),new(b,lo,hi),new(b+.049f,lo,hi-.038f),
                new(a,lo+.004f,lo+.048f)],.03f,Dark,-1,4);
            int r=Utility?6:4;
            if(!far){
                WrapLine(Utility?Alloy:Gasket,-1,i,[new(0,hi+.004f),new(b,hi+.004f),new(b+.058f,hi-.019f),
                    new(a+.031f,lo+.046f),new(a+.048f,lo+.014f)],.04f,Utility?0x83888au:0x25292bu,.014f);
                for(int j=1;j<=r;j++){
                    float u=j/(r+1f),y=Lerp(lo,hi,u);
                    Rib(Trim,-1,i,[new(0,y-.012f,y+.012f),new(Lerp(a,b,u),y-.012f,y+.012f)],.042f,0x2d3034,.033f,1);
                }
            }
            if(Utility){
                Rib(Gasket,-1,i,[new(0,.245f,.329f),new(.654f,.253f,.397f),new(1.024f,.294f,.358f),
                    new(1.195f,.242f,.302f)],.024f,0x303336,.004f);
                Rib(Alloy,-1,i,[new(0,.289f,.351f),new(.41f,.291f,.358f),new(.476f,.29f,.388f),
                    new(.614f,.303f,.391f),new(.726f,.321f,.336f)],.062f,0x909394,.036f);
            }else if(!far){
                Rib(Trim,-1,i,[new(.686f,.458f,.472f),new(.737f,.336f,.509f),
                    new(.81f,.277f,.493f),new(.891f,.228f,.281f)],.029f,0x272b2f,.007f);
                WrapLine(Gasket,-1,i,[new(.69f,.457f),new(.747f,.502f),new(.796f,.489f),new(.867f,.254f)],
                    .035f,0x191c1e,.013f);
            }
        }else {
            Rib(Gasket,-1,i,[new(0,.284f,.853f),new(.619f,.273f,.853f),new(.891f,.28f,.814f),
                new(1.166f,.314f,.668f)],.013f,0x3a3e41,.001f);
            Inlet(.701f,.991f,.363f,.543f,.47f,false,false,4);
            Rib(Trim,-1,i,[new(0,.351f,.462f),new(.473f,.351f,.462f),new(.517f,.357f,.438f)],.027f,Dark,.013f);
            if(!far){
                Rib(Trim,-1,i,[new(.573f,.539f,.57f),new(.713f,.542f,.705f),new(.871f,.553f,.728f),
                    new(.906f,.622f,.728f)],.028f,0x26292c,.014f);
                var light=Face(-1,i*.812f,.426f,.032f);
                Gasket.Rod(light+Z*.016f,light-Z*.034f,.064f,0x17191b,12);
                Alloy.Rod(light-Z*.023f,light-Z*.043f,.041f,0x95969a,12);
            }
        }
    }
}
