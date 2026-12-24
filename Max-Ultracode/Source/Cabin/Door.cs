using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    // A mirrored pair of moulded panels. Local +X points forwards, +Y up, +Z into the cab.
    static Basis DoorPlane(int side)=>new(-Z,Y,-side*X);
    Vector3 DoorDatum(int side)=>V(center+side*(Half-.049f),-.392f,-.402f);

    void DoorPanel(Model m,int side,float outer)
    {
        Model g=new();
        var soft=g["nappa"];var shell=g["tpe"];var caps=g["keycap"];
        var metal=g["cabmetal"];var facet=classic?g["machined"]:luxury?g["ash"]:soft;
        // The shut face overlaps the floor and the pillar's inner flange. The rubber
        // strip turns the corner before the deep equipment pocket starts.
        shell.Round(V(.155f,-.392f,0),V(1.68f,.861f,.123f),.038f,0x151619,5);
        shell.Round(V(.173f,-.741f,.042f),V(1.61f,.138f,.105f),.018f,leather,5);
        soft.Round(V(.161f,-.335f,.040f),V(1.49f,.755f,.074f),.035f,baseColor,6);
        for(int i=0;i<3;i++){
            var p=V(.193f,.048f,.006f+i*.014f);
            caps.Round(p,V(1.497f,.024f,.0132f),.006f,i==0?0x0d0e0eu:0x191b1au,4);
        }
        // Curved shoulder and double topstitching.
        soft.Round(V(.16f,.006f,.049f),V(1.427f,.079f,.094f),.036f,vinyl,7);
        var die=new Die(default,X,Y,Z);
        uint color=luxury?0x89633fu:classic?0x48433fu:vinyl;
        float drop=side<0?.0f:-.134f;
        Vector2[] outline=[new(-.528f,-.339f),new(.042f+drop,-.339f),new(.233f+drop,-.157f),new(.389f+drop,-.127f),
            new(.412f+drop,.007f),new(.222f+drop,.007f),new(.097f+drop,-.021f),new(-.528f,-.038f)];
        Press(facet,die,outline,.036f,color,[(0,.06f),(.001f,.088f),(.004f,.095f),(.01f,.098f),(.018f,.099f)],true,8);
        var ledge=new Vector3[72];
        for(int k=0;k<ledge.Length;k++){
            float u=k/71f;
            float x=Lerp(-.469f,.343f+drop,u);
            ledge[k]=V(x,-.018f-.014f*(1-S(.022f+drop,.214f+drop,x)),.099f);
        }
        shell.Tube(ledge,.0021f,0x151618,9,true);
        Vector3 last=default;
        for(int line=0;line<2;line++){
            for(int k=0;k<=180;k++){
                float u=k/180f;
                float x=Lerp(-.463f,.35f+drop,u);
                var pt=V(x,.0025f+.0054f*line-.0175f*(1-S(.007f+drop,.181f+drop,x)),.096f);
                if(k>0)g["suit"].Rod(last.Lerp(pt,.18f),pt,.00051f,seam,4,false);
                last=pt;
            }
        }
        if(luxury){
            var rail=die.Loop(outline,.0031f,.097f,.027f,10);
            metal.Tube(rail,.0026f,accent,10,true);
        }
        if(classic){
            foreach(var p in new[]{V(-.431f,-.052f,.099f),V(.31f+drop,-.027f,.099f),
                    V(-.391f,-.321f,.099f),V(.022f+drop,-.306f,.099f)})
                Grub(g,p,.008f,163*p.X);
        }
        // A stepped speaker enclosure beside the pull lever.
        var centre=V(.263f+drop,-.243f,.094f);
        Speaker(g,centre);
        PullHandle(g,V(-.086f+drop,-.219f,.101f));
        DoorControls(g,side,drop);
        DoorPocket(g,drop);
        var seal=V(.449f+drop,-.305f,.074f);
        caps.Round(seal,V(.016f,.724f,.023f),.007f,0x0a0a0b,4);
        shell.Round(seal+X*.028f,V(.03f,.736f,.024f),.011f,0x252326,4);
        m.Add(g,DoorDatum(side),DoorPlane(side));
    }

    void Speaker(Model g,Vector3 c)
    {
        var stamp=new Die(c,X,Y,Z);
        Vector2[] shape=classic?[new(-.185f,-.085f),new(.102f,-.085f),new(.124f,-.061f),
            new(.124f,.079f),new(.105f,.096f),new(-.001f,.096f),new(-.04f,.084f),new(-.185f,-.046f)]:
            [new(-.19f,-.089f),new(.131f,-.089f),new(.131f,.101f),new(.008f,.101f),new(-.045f,.084f)];
        var caps=g["keycap"];var metal=g["cabmetal"];var frame=classic?g["machined"]:g["nappa"];
        float radius=classic?.019f:.037f;
        Press(frame,stamp,shape,radius,classic?0x595652u:baseColor,[(0,-.041f),(.0006f,.0f),(.002f,.004f),(.005f,.006f),(.014f,.004f)],true);
        Press(metal,stamp,shape,radius,luxury?accent:0x454549u,[(.008f,.004f),(.009f,.0067f),(.01f,.007f),(.0116f,.003f)]);
        Press(g["grates"],stamp,shape,radius,luxury?0xae9679u:0x28282au,[(.012f,.004f),(.013f,.007f),(.015f,.0095f)],true);
        if(classic){
            foreach(var p in new[]{V(-.127f,-.064f,.01f),V(.095f,.067f,.01f),V(.095f,-.058f,.01f)})
                Grub(g,p+c,.0067f,44*p.X);
        }
    }

    void PullHandle(Model g,Vector3 c)
    {
        var metal=g["cabmetal"];var shell=g["tpe"];
        if(classic){
            var plate=g["machined"];
            plate.Round(c,V(.293f,.098f,.023f),.011f,0x5c5753,6);
            for(int i=-1;i<2;i+=2){
                foreach(int j in new[]{-1,1})Grub(g,c+V(.126f*i,.03f*j,.0116f),.0073f,.329f*j);
                plate.Tube([c+X*.092f*i,c+V(.092f*i,0,.027f),c+V(.089f*i,0,.041f),
                    c+V(.079f*i,0,.052f),c+V(.068f*i,0,.055f),c+V(.051f*i,0,.055f)],.0181f,0x827c73,16,true);
            }
            var p=c+Z*.055f;
            g["wrapped"].Rod(p-X*.064f,p+X*.064f,.0189f,0x38322f,28);
            foreach(int j in new[]{-1,1})metal.Torus(p+X*.059f*j,X,.0183f,.00128f,0xb7af99,28,8);
            return;
        }
        var cut=new Die(c,X,Y,Z);
        Vector2[] shape=[new(-.18f,-.067f),new(.075f,-.067f),new(.193f,.061f),new(-.079f,.061f)];
        Press(shell,cut,shape,.023f,leather,[(0,-.01f),(.001f,.001f),(.004f,.007f),(.007f,.009f),(.009f,.008f),(.016f,.004f)],true,8);
        Press(g["keycap"],cut,shape,.023f,0x11100fu,[(.018f,.0041f),(.022f,.0057f)],true,8);
        Vector2[] lever=[new(-.112f,-.043f),new(.032f,-.043f),new(.086f,-.016f),new(.131f,.028f),
            new(.126f,.043f),new(.106f,.039f),new(.059f,.013f),new(.009f,-.004f),new(-.089f,-.01f)];
        Press(metal,cut,lever,.009f,accent,[(0,.008f),(.0006f,.026f),(.0023f,.035f),(.006f,.037f)],true);
        metal.Tube([c+V(-.086f,-.011f,.034f),c+V(.017f,-.008f,.034f),c+V(.065f,.011f,.034f),c+V(.108f,.036f,.033f)],.00125f,0xb8ab95,7);
    }
}
