using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    // Valve bank behind a tinted shield. Build looking into the bay, then
    // transform the entire assembly onto the service side of the trailer.
    static void LockerBay(Model m,float bogie)
    {
        Model part=new();
        Surface metal=part["brushed"],shiny=part["alloy"],dark=part["enclosure"],steel=part["tow_iron"];
        Surface red=part["deck"];
        const uint alum=0x9c9b91,maroon=0x702422;
        const float span=1.074f;
        var surround=new Die(Vector3.Zero,X,Y,Z);
        var rim=Die.Rectangle(-span,-.324f,span,.329f);
        dark.Round(V(0,0,-.469f),V(span*2,.642f,.049f),.014f,0x2d3030,2);
        surround.Roll(red,rim,maroon,[(0,-.47f,.024f),(0,-.058f,.024f),(.002f,-.044f,.023f),
            (.006f,-.024f,.023f),(.019f,-.016f,.018f)],3);
        surround.Roll(metal,rim,alum,[(.007f,-.017f,.016f),(.014f,.004f,.013f),(.042f,.004f,.011f),
            (.049f,-.004f,.011f),(.05f,-.031f,.013f),(.05f,-.44f,.013f)],3);
        var lip=V(0,-.274f,-.128f);
        part["treadplate"].Rect(lip,X*2.013f,Z*.227f,0x8e8d85,Y,143,17);
        for(int i=-1;i<=1;i+=2){
            for(int j=-4;j<=4;j++)
                Rivet(part,V(j*.245f,.301f*i,.008f),Z,.008f);
            for(int j=-1;j<=1;j++)
                Rivet(part,V(i*1.044f,j*.23f,.008f),Z,.009f);
            var beam=V(.853f*i,.341f,-.244f);
            red.Box(beam,V(.135f,.069f,.511f),maroon);
            red.Beam(beam-Z*.23f,V(.864f*i,-.192f,-.49f),.094f,.08f,maroon);
            var pin=V(.533f*i,.31f,-.004f);
            steel.Round(pin,V(.198f,.051f,.058f),.009f,0x4c504b,2);
            shiny.Rod(pin-X*.097f+Z*.019f,pin+X*.097f+Z*.019f,.017f,0x9f9e94,11);
            var bottom=V(.618f*i,-.295f,.007f);
            metal.Round(bottom,V(.103f,.085f,.042f),.01f,0x797970,3);
            dark.Round(bottom+Z*.016f,V(.08f,.049f,.019f),.008f,0x272829,2);
            shiny.Rod(bottom+V(-.043f,0,.026f),bottom+V(.043f,0,.026f),.012f,0x7f7d73,10);
            var marker=V(.893f*i,.3f,.011f);
            part["sides"].Round(marker,V(.113f,.033f,.021f),.007f,0xc57721,2);
        }
        steel.Box(V(0,-.133f,-.316f),V(1.74f,.081f,.143f),0x494a48);
        uint[] colours=[0xd49719,0x234d86,0x276649,0x923129,0xd58422];
        for(int j=0;j<5;j++){
            uint col=colours[j];
            var p=V((j-2)*.247f-.061f,-.097f,-.094f);
            var elbow=p-Z*.144f;
            metal.Lathe(p,Z,[(-.252f,.041f),(-.203f,.077f),(-.157f,.079f),(-.11f,.07f),(-.043f,.07f),
                (-.031f,.078f),(-.016f,.074f),(-.009f,.041f)],0x8e8b81,22);
            Union(part,p-Z*.091f,Z,.099f,6);
            Cap(part,p,Z,.079f);
            metal.Tube([elbow,elbow+Y*.23f,elbow+Y*.262f-Z*.011f,elbow+Y*.291f-Z*.042f,
                elbow+Y*.307f-Z*.079f,elbow+Y*.307f-Z*.219f],.042f,alum,13);
            Union(part,elbow+Y*.128f,Y,.061f,4);
            Union(part,elbow+Y*.254f,Y,.061f,4);
            red.Rod(elbow+Y*.19f,elbow+Y*.216f,.044f,col,14);
            var stem=p-Y*.009f-Z*.122f;
            shiny.Rod(stem,stem+Y*.119f,.024f,0xaaa79a,11);
            var knob=stem+Y*.108f;
            shiny.Beam(knob,knob+V(.04f,.035f,.0f),.033f,.021f,alum,Z);
            red.Round(knob+V(.078f,.032f,0),V(.116f,.032f,.037f),.009f,col,3);
            Rivet(part,knob+Y*.014f,Y,.014f);
            var t=elbow+V(-.093f,.248f,-.008f);
            steel.Round(t,V(.056f,.092f,.063f),.009f,0x505150,2);
            shiny.Round(t+Z*.031f,V(.041f,.062f,.008f),.003f,0x858579,1);
        }
        var gauge=V(-.871f,.134f,-.099f);
        metal.Round(gauge-Y*.132f,V(.233f,.491f,.122f),.012f,0x8f8e83,2);
        var center=gauge+Z*.072f;
        dark.Rod(center-Z*.021f,center+Z*.007f,.082f,0x242628,26);
        shiny.Torus(center+Z*.009f,Z,.076f,.007f,alum,27,6);
        part["boards"].Disk(center+Z*.01f,Z,.071f,0xdfded1,30);
        for(int j=0;j<31;j++){
            var axis=RZ(-2.31f+j*.153f).Y;
            var p=center+Z*.013f+axis*.065f;
            dark.Beam(p,p-axis*(j%5==0?.015f:.007f),.002f,.003f,0x232527,Z);
        }
        red.Beam(center+Z*.015f,center+V(.037f,.034f,.015f),.004f,.002f,0x712a21,Z);
        Rivet(part,center+Z*.017f,Z,.006f);
        for(int j=0;j<5;j++){
            bool big=j==4;
            var button=center+V(big?.029f:(j%2-.5f)*.104f,-.15f-.081f*(j/2),-.013f);
            dark.Rod(button-Z*.009f,button+Z*.016f,big?.046f:.03f,0x2e3332,13);
            red.Rod(button+Z*.013f,button+Z*.038f,big?.039f:.021f,big?0x9f281cu:colours[j+1],18);
        }
        for(int j=0;j<4;j++){
            float r=.176f-j*.024f;
            var centre=V(.806f-.004f*j,.013f,-.205f-j*.043f);
            dark.Torus(centre,Z,r,.023f,0x202428,33,8);
            red.Torus(centre+Z*.02f,Z,r,.004f,j%2==0?0xc8891au:0x858674u,27,4);
        }
        for(int j=0;j<2;j++){
            var brace=V(.814f,.013f,-.397f)+Y*((j==0?1:-1)*.142f);
            metal.Round(brace,V(.053f,.143f,.111f),.009f,0x64645b,2);
            dark.Beam(brace+Y*.02f,brace+Z*.217f,.087f,.043f,0x2d3031);
            metal.Round(brace+Z*.216f,V(.082f,.146f,.017f),.008f,0x616359,2);
            Rivet(part,brace+Z*.228f,Z,.014f);
        }
        BayLighting(part);
        part["bay_cover"].Rect(V(0,0,-.003f),X*2.056f,-Y*.549f,0x5d6d6c,Z);
        var basis=new Basis(Z,Y,-X);
        m.Add(part,V(-1.207f,.824f,(bogie+.634f)*.5f),basis);
        static void BayLighting(Model part)
        {
            for(int i=-1;i<=1;i+=2){
                var p=V(.649f*i,.25f,-.119f);
                part["enclosure"].Round(p,V(.336f,.039f,.134f),.009f,0x383836,2);
                part["sides"].Round(p-Y*.027f,V(.281f,.021f,.088f),.008f,0xe6cf9b,2);
            }
        }
    }
}
