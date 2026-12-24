using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    // Rubber cut to clear the bracket. Longitudinal ribs are formed on the
    // inner face to carry runoff and leave the visible side almost flat.
    static void SplashApron(Model m,float z,int i)
    {
        var rubber=m["enclosure"];var bright=m["brushed"];var iron=m["tow_iron"];
        var c=V(1.006f*i,0,z+1.975f);
        var die=new Die(c,X,Y,Z);
        var shape=Die.Rectangle(-.229f,.103f,.229f,.673f);
        die.Stop(rubber,shape,0,.01f,.024f,.024f,0x292a29,4);
        for(int k=-6;k<=6;k++)
            rubber.Box(c+X*(k*.031f)+Y*.348f-Z*.014f,V(.014f,.447f,.011f),0x212222);
        die.Roll(rubber,shape,0x2d2e2f,[(.008f,.009f,.021f),(.012f,.014f,.018f),(.023f,.015f,.014f),(.028f,.01f,.011f)],3);
        rubber.Round(c+Y*.133f,V(.435f,.039f,.036f),.009f,0x292925,2);
        iron.Round(c+Y*.629f-Z*.041f,V(.47f,.099f,.079f),.011f,0x353934,2);
        bright.Round(c+Y*.627f+Z*.018f,V(.446f,.06f,.015f),.006f,0x777973,2);
        for(int j=-2;j<=2;j++)
            Rivet(m,c+V(.095f*j,.628f,.027f),Z,.011f);
    }

    static void Locker(Model m,float tail,int i)
    {
        var rubber=m["enclosure"];var bright=m["brushed"];var iron=m["tow_iron"];
        var steel=m["steel"];var dark=m["rubber"];var ring=m["alloy"];
        var n=i*X;
        var p=V(i*.946f,.798f,tail-.941f);
        for(int k=-1;k<=1;k+=2){
            var clip=p+Z*(.421f*k);
            iron.Round(clip-n*.07f+Y*.26f,V(.571f,.054f,.09f),.011f,0x333632,2);
            iron.Beam(clip-n*.222f-Y*.144f,clip-n*.269f+Y*.342f,.054f,.061f,0x424649,Z);
            iron.Round(clip-n*.083f-Y*.247f,V(.449f,.042f,.082f),.009f,0x373c3b,2);
        }
        rubber.Round(p-n*.069f,V(.421f,.469f,1.103f),.021f,0x252728,3);
        var die=new Die(p,Z,Y,n);
        var rect=Die.Rectangle(-.556f,-.243f,.556f,.245f);
        die.Roll(rubber,rect,0x2b2d2e,[(.011f,.025f,.042f),(.003f,.047f,.039f),(0,.067f,.038f),
            (0,.176f,.039f),(.006f,.201f,.036f),(.011f,.208f,.029f)],3);
        die.Fill(dark,rect,.011f,.208f,.029f,0x181818);
        die.Roll(rubber,rect,0x303334,[(.016f,.209f,.029f),(.018f,.241f,.026f),(.024f,.251f,.023f),
            (.039f,.261f,.023f),(.081f,.261f,.021f),(.087f,.255f,.018f),(.1f,.248f,.019f)],4);
        die.Fill(rubber,rect,.1f,.248f,.019f,0x2e3031);
        for(int k=-3;k<=3;k++){
            var groove=die.At(k*.152f,.238f,.109f);
            rubber.Round(groove,V(.166f,.028f,.056f),.011f,0x393a3a,3);
        }
        for(int k=-1;k<=1;k+=2){
            var latch=die.At(.336f*k,.126f,.261f);
            var tool=new Die(latch,Z,Y,n);
            var lockShape=Die.Rectangle(-.057f,-.076f,.057f,.069f);
            tool.Roll(dark,lockShape,0x191c1e,[(0,-.015f,.012f),(0,.005f,.012f),(.004f,.007f,.009f)],3);
            tool.Roll(bright,lockShape,0xafa99a,[(.005f,0,.01f),(.009f,.015f,.009f),(.016f,.016f,.007f),
                (.019f,.011f,.005f),(.021f,.005f,.004f)],3);
            tool.Fill(iron,lockShape,.021f,.005f,.004f,0x454947,2);
            bright.Round(latch+n*.02f-Y*.014f,V(.028f,.069f,.075f),.01f,0x88867e,2);
            for(int j=-1;j<=1;j+=2){
                var end=latch+n*.023f+Z*(j*.041f);
                steel.Rod(end,end+Y*.052f,.007f,0x8d8986,10);
                Rivet(m,latch+Z*(j*.033f)+Y*.053f+n*.013f,n,.006f);
            }
            ring.Rod(latch+n*.017f-Z*.05f+Y*.012f,latch+n*.017f+Z*.05f+Y*.012f,.013f,0xafa997,12);
            ring.Rod(latch+n*.032f-Y*.021f,latch+n*.041f-Y*.021f,.013f,0xa2a298,13);
            dark.Box(latch+n*.042f-Y*.021f,V(.003f,.006f,.016f),0x2d3031);
            rubber.Round(die.At(.213f*k,-.212f,.264f),V(.059f,.043f,.119f),.01f,0x232527,2);
            steel.Rod(die.At(.213f*k-.061f,-.211f,.266f),die.At(.213f*k+.061f,-.211f,.266f),.009f,0x686966,10);
        }
        for(int j=-2;j<=2;j++)
            Rivet(m,p+V(.109f*i,.091f*j,.556f),Z,.01f,0x76746d);
    }
}
