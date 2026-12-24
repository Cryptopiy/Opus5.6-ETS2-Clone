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
    float PlateHeight=>Van?.699f:Compact?.369f:Utility?.639f:Saloon?.577f:.612f;

    void TailgateTrim(int i)
    {
        float h=Elbow(Edge(1)),low=Rocker+.064f;
        uint dark=0x23272bu;
        var casing=Van?Gasket:Trim;
        float cutoff=Van?.529f:Utility?.472f:Compact?.314f:.302f;
        Rib(casing,1,i,[new(0,Rocker+.007f,cutoff),new(.686f,Rocker+.009f,cutoff),
            new(.879f,Rocker+.011f,cutoff+.006f),new(1.026f,Rocker+.045f,cutoff+.009f),
            new(Tangent,Rocker+.056f,cutoff-.039f)],
            Van?.037f:.017f,Van?0x36393du:0x272b2eu,.003f,3);
        if(Utility){
            Rib(Alloy,1,i,[new(0,.281f,.422f),new(.416f,.281f,.432f),
                new(.549f,.321f,.431f),new(.693f,.367f,.418f),new(.729f,.393f,.414f)],
                .048f,0x939698,.008f,3);
            Rib(Trim,1,i,[new(0,.307f,.384f),new(.39f,.313f,.386f),new(.435f,.343f,.372f)],.057f,dark,.048f,2);
        }else if(!Van){
            Rib(Trim,1,i,[new(0,low-.024f,low+.014f),new(.631f,low-.023f,low+.026f),
                new(.818f,low+.005f,low+.056f),new(1.018f,low+.038f,low+.059f)],.042f,0x42464a,.022f,2);
            if(!far){
                WrapLine(Alloy,1,i,[new(0,low+.016f),new(.615f,low+.027f),new(.926f,low+.066f)],
                    .05f,0x959b99,.011f);
                for(int j=0;j<2;j++){
                    var exhaust=Face(1,i*(.439f+j*.124f),Rocker+.055f,.036f);
                    if(!Saloon&&j>0)continue;
                    Alloy.Rod(exhaust-Z*.162f,exhaust+Z*.039f,.046f,0x838682,12);
                    Gasket.Disk(exhaust+Z*.041f,Z,.038f,0x131618,12);
                }
            }
        }
        if(!Van){
            float h0=PlateHeight-.091f,h1=PlateHeight+.119f;
            float mid=PlateHeight+.079f;
            Rib(Compact?Gasket:Paint,1,i,[new(0,h0,h1),new(.329f,h0,h1),new(.468f,h0,mid+.006f),
                new(.603f,h0+.026f,h0+.053f)],.027f,Compact?dark:0xd9d9d9u,.003f,3);
            if(!far)WrapLine(Trim,1,i,[new(0,h1),new(.336f,h1),new(.464f,mid+.006f),
                new(.578f,h0+.037f)],.033f,0x474a4b,.007f);
            if(!far){
                var end=Face(1,i*.788f,h-.019f,.009f);
                WrapLine(Gasket,1,i,[new(0,h0-.021f),new(.577f,h0-.021f),new(.649f,h0+.005f),new(.706f,h0+.107f),
                    new(.769f,h-.117f),new(.788f,h-.019f)],.009f,0x292d30,.006f);
                Gasket.Beam(end,Screen(1,i*.871f,.039f)+Z*.007f,.006f,.009f,0x282b2d,X);
                if(close)WrapLine(Gasket,1,i,[new(0,cutoff+.089f),new(.698f,cutoff+.089f),
                    new(1.078f,cutoff+.126f),new(Tangent,cutoff+.151f)],.009f,0x323537,.004f);
            }
        }
        if(far)return;
        if(!Utility){
            if(Van){
                Rib(Tape,1,i,[new(.844f,.37f,.461f),new(.909f,.37f,.461f)],.048f,0x962216,.041f,2);
            }else{
                float y=Rocker+.142f;
                Rib(Gasket,1,i,[new(.547f,y-.01f,y+.014f),new(.654f,y-.023f,y+.059f),
                    new(.847f,y+.006f,y+.081f),new(.916f,y+.045f,y+.068f)],.03f,0x181a1d,.012f,2);
                Rib(Tape,1,i,[new(.616f,y+.018f,y+.032f),new(.678f,y+.011f,y+.041f),
                    new(.832f,y+.032f,y+.061f),new(.877f,y+.048f,y+.058f)],.039f,0xb52116,.029f,2);
            }
        }
    }

    void BrakeBand(int i)
    {
        float h=Elbow(Edge(1)),y=h-.117f;
        var red=pieces["lens"];
        void Led(ReadOnlySpan<Vector2> line,float dia=.023f)
            =>WrapLine(Tail,1,i,line,.047f,0xce201c,dia);
        void Light(Cut[] outline){
            Rib(Trim,1,i,outline,.032f,0x321f22,.003f);
            Cut[] lens=new Cut[outline.Length];
            for(int j=0;j<outline.Length;j++){
                var a=outline[j];float step=Min(.014f,.267f*(a.Upper-a.Lower));
                lens[j]=new(a.U,a.Lower+step,a.Upper-step);
            }
            Rib(red,1,i,lens,.038f,0x761b20,.029f,3,true);
        }
        if(Estate||Saloon){
            y=h-(Saloon?.133f:.148f);
            Light([new(.327f,y+.044f,y+.058f),new(.457f,y-.015f,y+.076f),new(.746f,y-.049f,y+.091f),
                new(.957f,y-.046f,y+.081f),new(1.072f,y-.039f,y+.066f),new(1.183f,y-.012f,y+.049f),
                new(1.254f,y+.031f,y+.035f)]);
            if(Saloon){
                Rib(red,1,i,[new(0,y+.021f,y+.081f),new(.496f,y+.023f,y+.073f)],.039f,0x641a1d,.008f,2);
                Led([new(0,y+.05f),new(.527f,y+.048f)],.021f);
            }
            Led([new(.414f,y+.04f),new(.753f,y+.052f),new(.923f,y+.033f),new(1.081f,y+.012f),new(1.194f,y+.026f)]);
            if(!far){
                Led([new(.502f,y+.011f),new(.743f,y+.011f),new(.943f,y+.006f),new(.9f,y+.049f)],.014f);
                WrapLine(Amber,1,i,[new(.671f,y-.019f),new(.934f,y-.019f),new(1.026f,y-.012f)],
                    .043f,0x9b4726,.014f);
                if(close)WrapLine(Gasket,1,i,[new(.758f,y-.045f),new(.771f,y+.09f)],.049f,0x241e1f,.006f);
            }
        }else if(Compact){
            y=h-.135f;
            Light([new(.438f,y-.01f,y+.003f),new(.612f,y-.036f,y+.071f),new(.742f,y-.06f,y+.092f),
                new(.786f,y-.138f,y+.091f),new(.929f,y-.107f,y+.089f),
                new(1.116f,y+.023f,y+.073f),new(1.199f,y+.051f,y+.06f)]);
            Led([new(.513f,y+.006f),new(.767f,y+.05f),new(.88f,y+.048f),
                new(.921f,y+.026f),new(.915f,y-.04f),new(.865f,y-.084f),new(.788f,y-.112f)],.026f);
            WrapLine(Amber,1,i,[new(.646f,y-.011f),new(.83f,y+.002f)],.049f,0xc45d33,.017f);
        }else if(Utility){
            y=h-.114f;
            Light([new(.358f,y+.033f,y+.052f),new(.492f,y-.01f,y+.064f),new(.762f,y-.031f,y+.077f),
                new(.92f,y-.063f,y+.059f),new(1.107f,y+.003f,y+.052f),new(1.246f,y+.054f,y+.067f)]);
            Led([new(.402f,y+.038f),new(.801f,y+.047f),new(.912f,y-.007f),new(1.127f,y+.027f)]);
            if(!far){
                Rib(Gasket,1,i,[new(.701f,.571f,.794f),new(.754f,.531f,.816f),
                    new(.942f,.547f,.821f),new(.986f,.631f,.772f)],.023f,0x202428,.008f);
                Rib(red,1,i,[new(.745f,.664f,.763f),new(.922f,.677f,.76f)],.037f,0x77221e,.021f,2);
                for(int k=-1;k<=1;k++)Led([new(.758f,.713f+.023f*k),new(.911f,.717f+.023f*k)],.012f);
                WrapLine(Amber,1,i,[new(.758f,.618f),new(.911f,.626f)],.033f,0xae4c2b,.029f);
            }
        }else{
            y=h-.311f;
            Light([new(.776f,y-.251f,y+.221f),new(.887f,y-.259f,y+.258f),
                new(1.023f,y-.229f,y+.246f),new(1.133f,y-.191f,y+.104f)]);
            Led([new(.847f,y-.188f),new(.903f,y-.131f),new(.903f,y+.157f),new(.848f,y+.133f)]);
            if(!far){
                Rib(Amber,1,i,[new(.793f,y-.026f,y+.047f),new(.893f,y-.019f,y+.067f)],
                    .052f,0xa85533,.033f,2);
                Rib(Tail,1,i,[new(.806f,y-.135f,y-.057f),new(.863f,y-.115f,y-.05f)],
                    .052f,0xbc201a,.033f,2);
            }
        }
        if(kind!=Vehicle.DamageVan)Glare.Sprite(pieces["glare"],Face(1,(Van?.872f:.762f)*i,y+.031f,.076f),
            Z,.481f,0xff281a,-3);
    }

    void SlamDoors()
    {
        var slab=Screen(1,0,.962f);
        if(!far){
            var v=new List<Vector3>();
            for(int j=0;j<12;j++)v.Add(Face(1,0,Lerp(.509f,Elbow(Edge(1)),j/11f),.011f));
            for(int j=0;j<10;j++)v.Add(Screen(1,0,j*.108f)+Z*.008f);
            Gasket.Tube(v.ToArray(),.008f,Dark,6);
            var grip=Face(1,.101f,1.139f,.03f);
            Gasket.Round(grip,V(.097f,.213f,.076f),.037f,0x15181b,Fillet);
            Trim.Round(grip+Z*.039f,V(.046f,.144f,.028f),.013f,0x424548,2);
            for(int i=-1;i<=1;i+=2){
                for(int k=0;k<2;k++){
                    var hinge=k==0?Face(1,.955f*i,.646f,.025f):Screen(1,.971f*i,.612f)+Z*.023f;
                    Trim.Round(hinge,V(.13f,.073f,.091f),.017f,0x4c5051,Fillet);
                    Alloy.Rod(hinge-Y*.049f,hinge+Y*.049f,.022f,0x757675,8);
                }
                List<Vector3> loop=new();
                foreach(Vector2 pt in new Vector2[]{new(.071f,.237f),new(.757f,.237f),new(.856f,.332f),new(.856f,.807f),new(.786f,.872f),new(.122f,.872f),new(.071f,.802f),new(.071f,.237f)}){
                    loop.Add(Screen(1,i*pt.X,pt.Y)+Z*.011f);
                }
                Paint.Tube(loop.ToArray(),.014f,0xd4d8da,6);
            }
        }
        Gasket.Box(slab,V(.491f,.083f,.071f),Dark);
        Tail.Box(slab+Z*.034f,V(.402f,.047f,.023f),0xba1617);
    }
}
