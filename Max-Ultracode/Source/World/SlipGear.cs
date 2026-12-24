using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public static partial class Nautical
{
    // A mix of gear on the side aprons. All boards are aligned with the
    // individual shed and there is a walking space between posts and wall.
    static void DockGoods(Model fine,float w,float l,int seed)
    {
        if(fine==null)return;
        var metal=fine["ironwork"];
        var wood=fine["pile"];
        var paint=fine["worn_paint"];
        var rope=fine["layrope"];
        var r=new Dice(seed+8947);
        int side=r.Coin()?-1:1;
        var baseAt=V((w*.5f+.203f)*side,r.Range(.714f,.968f),l*.176f);
        int count=r.Pick(3)+1;
        for(int i=0;i<2;i++){
            var brace=baseAt+Z*(i==0?-.981f:.981f);
            metal.Tube([brace-X*(.224f*side),brace+X*(.133f*side),brace+X*(.171f*side)+Y*.028f,brace+X*(.171f*side)+Y*.211f],.024f,0x765737,6);
            wood.Box(brace-X*(.117f*side),V(.059f,.432f,.091f),0x6a4830,default,1.3f);
        }
        for(int i=0;i<count;i++){
            float dz=r.Range(-.227f,.06f);
            var grip=baseAt+V(.058f*side,.051f+i*.049f,dz);
            int direction=i==1?-1:1;
            var ox=Z*direction;
            var oar=grip+ox*1.285f;
            wood.Rod(grip-ox*1.42f,grip+ox*1.385f,.023f,0xe3b469,8,true,.031f,1.25f);
            wood.Rod(grip-ox*1.297f,grip-ox*1.454f,.031f,0xcf994a,8,true,.033f,.74f);
            var wing=X*.106f;
            paint.Plate([oar-ox*.116f,oar-wing+ox*.166f,oar-wing+ox*.656f,oar-wing*.85f+ox*.713f,
                 oar+wing*.88f+ox*.713f,oar+wing+ox*.656f,oar+wing+ox*.166f],Y*.019f,Tint(i==1?0x735034u:0xb2905au,r.Range(.94f,1.14f)));
            paint.Box(oar+ox*.522f+Y*.01f,V(.213f,.021f,.043f),i==0?0xc2c3bcu:0x9a3e23u);
        }
        var centre=V((-w*.5f-.102f)*side,r.Range(.961f,1.15f),l*r.Range(.111f,.243f));
        int pieces=r.Pick(3)+2;
        for(int i=0;i<pieces;i++){
            var stud=centre+Z*(.348f*i);
            var at=stud-X*(.141f*side)-Y*r.Range(.351f,.795f);
            metal.Rod(stud+X*(.091f*side),stud-X*(.173f*side),.019f,0x5b4837,8);
            rope.Tube([stud+X*.043f*side,stud-X*.011f*side+Y*.029f,stud-X*.091f*side+Y*.013f,at+Y*.18f],.013f,0x967547,6);
            paint.Ellipsoid(at,V(.142f,.181f,.146f),r.Coin(.341f)?0xdab85au:0xbc4922u,10,7);
            metal.Rod(at+Y*.168f,at+Y*.212f,.051f,0x252c2b,8,true,.028f);
        }
        for(int i=0;i<5;i++){
            var hook=V((-w*.5f-.117f)*side,.815f,-.163f*l);
            if(i==0)
                metal.Rod(hook+X*(.114f*side)+Y*.322f,hook-X*(.196f*side)+Y*.322f,.024f,0x645337,7);
            var rim=hook-X*side*(.041f*i);
            rope.Torus(rim,X,.291f+.017f*Cos(i),.021f,0xb7a078,21,5);
        }
    }
}
