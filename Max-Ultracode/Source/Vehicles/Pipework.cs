using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    // A flanged union, an enclosed end and captive lanyard. Shared fittings are
    // dimensioned in metres so the rear and the recessed pump bay stay in scale.
    static void Union(Model m,Vector3 c,Vector3 n,float r,int seats=8,bool bolts=true)
    {
        Surface satin=m["brushed"],dark=m["enclosure"],shiny=m["alloy"];
        const uint alum=0x9f9e96;
        dark.Rod(c-n*r*.11f,c+n*r*.11f,r*.96f,0x292c2d,18);
        for(int i=-1;i<=1;i+=2){
            var axis=n*i;
            satin.Lathe(c,axis,[(r*.042f,r*.59f),(r*.042f,r*.974f),(r*.066f,r),
                (r*.192f,r),(r*.213f,r*.963f),(r*.213f,r*.711f),(r*.24f,r*.682f)],alum,26);
        }
        if(!bolts)return;
        Surface.Axes(n,out var u,out var v);
        for(int k=0;k<seats;k++){
            var d=u*Cos(k*Tau/seats)+v*Sin(k*Tau/seats);
            var p=c+d*(.836f*r);
            shiny.Rod(p-n*(r*.245f),p+n*(r*.257f),r*.061f,0x5c5b53,6);
            Rivet(m,p+n*(.216f*r),n,r*.087f);
            satin.Rod(p-n*(r*.282f),p-n*(r*.212f),r*.087f,0x676863,6);
        }
    }
    static void Chain(Model m,Vector3 p,Vector3 width,Vector3 dip,Vector3 n,int count,float size)
    {
        var metal=m["alloy"];
        Vector3 Pos(float a)=>p+width*a+4*a*(1-a)*dip;
        for(int i=0;i<count;i++){
            float u=(i+.5f)/count;
            var at=Pos(u);
            var end=Pos((i+1.092f)/count);
            var axis=(end-at).Normalized();
            var across=axis.Cross(n).Normalized();
            var tangent=(across*(i%2==0?1:.155f)+n*(i%2==0?.213f:.87f)).Normalized()*size;
            var d=(end-at)*.88f;
            metal.Tube([at+tangent,at+d+tangent,at+d*1.231f,at+d-tangent,at-d-tangent,
                        at-d*1.231f,at-d+tangent,at+tangent],size*.299f,0x949185,5);
        }
    }
    static void Cap(Model m,Vector3 p,Vector3 n,float r,int latches=2,bool lead=true)
    {
        Surface metal=m["brushed"],clips=m["alloy"],dark=m["rubber"];
        Surface.Axes(n,out var u,out var v);
        dark.Rod(p-n*(r*.227f),p-n*(r*.044f),r*.949f,0x303134,21);
        const uint warm=0xa7a193;
        metal.Lathe(p,n,[(-.178f*r,.768f*r),(-.142f*r,1.008f*r),(-.082f*r,1.027f*r),(-.021f*r,1.013f*r),
            (.013f*r,.953f*r),(.021f*r,.911f*r),(.009f*r,.846f*r),(.008f*r,.802f*r),
            (.026f*r,.753f*r),(.04f*r,.133f*r),(.056f*r,.089f*r),(.06f*r,.0001f)],warm,29);
        clips.Torus(p-n*.015f,n,r*.986f,r*.028f,0xb0aca6,27,6);
        for(int j=0;j<latches;j++){
            float a=Tau*j/latches;
            var outwards=u*Cos(a)+v*Sin(a);var along=n.Cross(outwards);
            var front=p+outwards*(.903f*r)+n*(.052f*r);
            var back=p+outwards*(1.042f*r)-n*(.334f*r);
            clips.Beam(front,back,r*.17f,.18f*r,0x8f8e85,along);
            metal.Beam(front,front-outwards*(.16f*r),r*.092f,r*.239f,0x89887e,along);
            clips.Rod(back-along*r*.17f,back+along*r*.17f,r*.069f,0x666762,9);
            Rivet(m,front-outwards*(.036f*r)+n*r*.068f,n,r*.061f);
        }
        if(lead)Chain(m,p+u*r*.827f,u*(-1.654f*r),-v*(r*1.535f)+n*(r*.24f),n,17,r*.062f);
    }

    static void Valve(Model m,Vector3 c,float radius)
    {
        Surface bright=m["alloy"],steel=m["brushed"];
        float r=radius;
        const uint nickel=0x96948a;
        steel.Lathe(c,Y,[(-.068f,r*.441f),(-.036f,r*.559f),(.029f,r*.493f),(.059f,r*.346f),(.15f,r*.312f),
            (.151f,r*.265f),(.159f,r*.175f),(.163f,r*.108f),(.227f,r*.108f)],nickel,17);
        Union(m,c+Y*.099f,Y,r*.628f,5);
        bright.Rod(c+Y*.178f,c+Y*.198f,.019f,0x807d70,9);
        var hub=c+Y*.226f;
        bright.Rod(hub-Y*.019f,hub+Y*.017f,r*.196f,nickel,12);
        bright.Torus(hub,Y,r,r*.084f,0xa9a89f,26,8);
        for(int i=0;i<3;i++){
            var dir=V(Cos(Tau*i/3),0,Sin(Tau*i/3));
            steel.Beam(hub-Y*.017f,hub+dir*r,r*.142f,r*.062f,0x98958e);
        }
        Rivet(m,hub+Y*.017f,Y,r*.127f);
    }
    static void Manifold(Model m,float end)
    {
        Surface zinc=m["brushed"],alloy=m["alloy"],iron=m["tow_iron"];
        var origin=V(0,1.686f,end);
        const uint nick=0xb3ada0;
        var link=origin-Z*.073f;
        zinc.Lathe(link,Z,[(-.172f,.108f),(-.15f,.144f),(-.049f,.147f),(.01f,.116f),(.121f,.09f),(.194f,.09f),
            (.246f,.084f),(.284f,.063f),(.304f,.033f),(.307f,.029f),(.308f,.0001f)],nick,32);
        var boss=link+Z*.313f;
        alloy.Rod(boss-Z*.009f,boss,.027f,0x939184,12);
        Rivet(m,boss,Z,.018f,0x8c877d);
        Union(m,link+Z*.013f,Z,.161f,10);
        Union(m,link+Z*.107f,Z,.128f,9);
        var elbow=link+Z*.22f;
        zinc.Tube([elbow,elbow-Y*.149f,elbow-Y*.187f+Z*.013f,elbow-Y*.218f+Z*.041f,
            elbow-Y*.231f+Z*.087f,elbow-Y*.231f+Z*.198f],.067f,0x9a988e,18);
        Union(m,elbow-Y*.132f,Y,.098f,7);
        var nose=elbow-Y*.231f+Z*.193f;
        Union(m,nose-Z*.092f,Z,.099f);
        Cap(m,nose,Z,.092f);
        for(int i=-1;i<=1;i+=2){
            var outwards=i*X;
            var t=V(.314f*i,1.462f,end+.124f);
            var node=V(.051f*i,1.67f,end+.134f);
            zinc.Tube([node,node+outwards*.11f,node+outwards*.157f-Y*.006f,
                node+outwards*.18f-Y*.029f,node+outwards*.191f-Y*.066f,
                t-outwards*.062f+Y*.038f,t-outwards*.05f+Y*.016f,t-outwards*.026f,t,
                t+outwards*.212f,t+outwards*.24f-Z*.009f,t+outwards*.254f-Z*.03f,t+outwards*.257f-Z*.329f],
                .035f,0x9c988e,14);
            Union(m,node+outwards*.076f,outwards,.056f,6);
            Union(m,t+outwards*.116f,outwards,.061f,6);
            Valve(m,t,.092f);
            var p=t+outwards*.134f-Y*.081f;
            iron.Round(p,V(.068f,.189f,.072f),.011f,0x716e67,2);
            iron.Round(p-Y*.105f,V(.139f,.037f,.144f),.005f,0x5f5e54,2);
            for(int j=-1;j<=1;j+=2)Rivet(m,p+V(.049f*j,-.086f,0),Y,.012f);
        }
        var deck=m["deck"];
        deck.Round(V(0,1.281f,end+.073f),V(1.707f,.041f,.509f),.007f,0x612320,2);
        m["treadplate"].Rect(V(0,1.307f,end+.093f),X*1.217f,Z*.394f,0x767777,Y,73,25);
        var hose=m["enclosure"];
        hose.Tube([V(-.699f,1.429f,end+.071f),V(-.623f,1.384f,end+.22f),V(-.569f,1.344f,end+.23f),
            V(-.167f,1.34f,end+.231f),V(-.11f,1.35f,end+.207f),V(-.086f,1.368f,end+.142f),V(-.084f,1.413f,end-.322f)],.026f,0x292b2e,12);
        alloy.Rod(V(-.422f,1.34f,end+.23f),V(-.389f,1.34f,end+.23f),.029f,0x9a9891,13);
    }
}
