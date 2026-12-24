using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    // The housing sits behind the steering column, in the coordinates of the
    // tilted instrument panel. The crown projects further than the sill.
    void Binnacle(Model m,Vector3 at,Basis b)
    {
        Model g=new();
        Transform3D panel=new(b,at);
        var h=new Die(default,X,Y,Z);
        var carcass=g["tpe"];
        var metal=g["cabmetal"];var bezel=g["keycap"];
        Vector2[] edge=classic?
            [new(-.284f,-.135f),new(.284f,-.135f),new(.259f,.122f),new(-.259f,.122f)]
            :luxury?
            [new(-.294f,-.125f),new(.294f,-.125f),new(.257f,.031f),new(.183f,.125f),
                new(-.183f,.125f),new(-.257f,.031f)]
            :[new(-.288f,-.126f),new(.288f,-.126f),new(.266f,.053f),new(.186f,.123f),
                new(.089f,.139f),new(-.089f,.139f),new(-.186f,.123f),new(-.266f,.053f)];
        float r=classic?.026f:luxury?.074f:.06f;
        h.Stop(carcass,edge,.001f,.024f,r,.305f,vinyl,8);
        var shroud=classic?carcass:g["nappa"];
        int mark=shroud.Count;
        h.Roll(shroud,edge,vinyl,
            [(.004f,-.249f,r),(-.0038f,-.025f,r+.004f),(-.0029f,.047f,r+.003f),
             (0,.056f,r),(.004f,.059f,r-.004f),(.011f,.061f,r-.011f),(.016f,.059f,r-.016f),
             (.024f,.052f,r-.019f),(.028f,.039f,r-.019f),(.028f,.024f,r-.019f)],9);
        float shade=classic?.019f:luxury?.032f:.052f;
        for(int i=mark;i<shroud.Count;i++){
            Vector3 p=shroud.Points[i];
            shroud.Points[i]+=Z*shade*S(-.016f,.122f,p.Y)*S(.025f,.061f,p.Z);
        }
        h.Roll(metal,edge,classic?0x484742u:accent,
               [(.023f,.038f,r-.018f),(.0265f,.054f,r-.021f),(.029f,.056f,r-.022f),
                (.031f,.0566f,r-.023f),(.033f,.054f,r-.023f),(.0335f,.04f,r-.023f)],10);
        h.Stop(bezel,edge,.029f,.043f,r-.022f,.023f,classic?0x262524u:0x101214u,8);
        if(luxury){
            // Continuous, edge-blackened screen recessed below the curved crown.
            Border(metal,V(0,0,.043f),.477f,.193f,.025f,accent,[(0,-.013f),(.001f,.005f),
                (.0022f,.007f),(.0041f,.0072f),(.0059f,.0062f),(.0061f,0)]);
            bezel.Round(V(0,0,.038f),V(.473f,.19f,.021f),.01f,0x080a0b,5);
            Display(g,0,V(0,0,.049f),X*.457f,-Y*.177f);
            g["crystal"].Rect(V(0,0,.051f),X*.458f,-Y*.177f,White);
        }else{
            float y=classic?.031f:0;
            float w=classic?.096f:.108f,ht=classic?.063f:.111f;
            Vector3 c=V(0,y,.048f);
            Border(bezel,c,w+.014f,ht+.014f,.0095f,0x141715u,[(0,-.008f),(.002f,.0038f),(.006f,.003f),(.007f,.001f)]);
            Border(metal,c,w+.01f,ht+.01f,.009f,classic?0x907c65u:0x41494au,
                [(0,-.006f),(.0014f,.0042f),(.0023f,.0045f),(.0032f,.003f),(.0039f,-.002f)]);
            Display(g,classic?5:4,c,X*w,-Y*ht);
            g["crystal"].Rect(c+Z*.0018f,X*w,-Y*ht,White);
            var id=classic?2:0;
            float nameY=classic?.0815f:.078f;
            bezel.Round(V(0,nameY,.045f),V(.112f,.019f,.007f),.003f,0x191b1c,3);
            Emblem(g,id,V(-.018f,nameY,.0486f),X,.0069f,material:"cabmetal");
            Emblem(g,id+3,V(.0345f,nameY,.0486f),X,.00674f,material:"cabmetal");
            for(int i=0;i<2;i++){
                int side=2*i-1;
                Vector3 p=V((classic?.119f:.141f)*side,y,.049f);
                Cartridge(g,id+i,p,classic?.053f:.074f,panel);
                if(!classic)Cartridge(g,4+i,p+V(0,-.044f,.0009f),.0217f,panel);
                var turn=V((classic?.187f:.069f)*side,classic?.057f:.071f,.0443f);
                var warning=V((classic?.202f:.2285f)*side,classic?.013f:-.008f,.0443f);
                Display(g,i+6,turn,X*.039f,-Y*.0187f);
                float lamps=classic?.041f:.027f;
                Display(g,i+8,warning,X*lamps,-Y*(lamps*.89f));
                if(classic){
                    for(int j=0;j<2;j++){
                        Vector3 stud=V((j==1?.239f:.255f)*side,j==1?.091f:-.084f,.062f);
                        bezel.Disk(stud-Z*.001f,Z,.013f,0x171818,31);
                        metal.Torus(stud,Z,.009f,.0019f,0x88816e,26,6);
                        metal.Rod(stud,stud+Z*.004f,.008f,0x766f64,8);
                        bezel.Rod(stud+Z*.004f,stud+Z*.0045f,.0042f,0x161613,6);
                    }
                }
            }
            if(classic){
                for(int i=0;i<6;i++)Cartridge(g,i+6,V(.056f*(i-2.5f)+(i<3?-.034f:.034f),-.0575f,.052f),.0226f,panel);
            }
        }
        m.Add(g,panel);
    }
}
