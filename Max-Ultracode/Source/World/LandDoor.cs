using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public static partial class Nautical
{
    static void ShoreDoor(Model m,Model fine,float l,float w,float high,int seed)
    {
        if(fine==null)return;
        var back=V(0,0,-l*.5f);
        var dark=m["pile"];var trim=m["worn_paint"];var steel=m["ironwork"];
        var board=fine["planks"];var metal=fine["ironwork"];
        var door=back-Z*.099f;
        dark.Box(door+Y*1.117f,V(1.37f,2.284f,.176f),0x726857,default,1.97f);
        uint color=(seed%3)==1?0x686b66u:0x687579u;
        for(int i=-3;i<=3;i++)
            trim.Box(door+V(i*.158f,1.122f,-.099f),V(.154f,2.112f,.041f),Tint(color,.93f+.13f*Hash(i+seed)),default,1.49f);
        for(int j=-1;j<2;j+=2){
            trim.Box(door+V(.609f*j,1.116f,-.083f),V(.112f,2.252f,.129f),0xefe9d9);
            steel.Box(door+V(.372f,1.11f+.767f*j,-.139f),V(.477f,.056f,.032f),0x593e32);
            trim.Box(door+V(0,1.11f+.995f*j,-.074f),V(1.197f,.093f,.144f),0xd8d2ba);
        }
        var lockAt=door+V(-.425f,1.036f,-.133f);
        metal.Rod(lockAt,lockAt-Z*.056f,.049f,0x443a33,8);
        metal.Rod(lockAt-Z*.074f,lockAt-Z*.074f+X*.187f,.016f,0x483624,6);
        for(int i=-1;i<2;i+=2)
            metal.Box(door+V(.568f,1.11f+.765f*i,-.168f),V(.036f,.137f,.033f),0x473224);
        var pane=door+V(0,1.684f,-.132f);
        dark.Box(pane,V(.819f,.591f,.057f),0x34261c,default,1.73f);
        m["window"].Box(pane-Z*.041f,V(.733f,.502f,.041f),0x4f5656);
        for(int j=-1;j<=1;j+=2)
            trim.Box(pane-Z*.068f+X*(.116f*j),V(.026f,.529f,.043f),0xc9c7bc);
        metal.Box(door+V(0,2.301f,-.144f),V(1.669f,.046f,.501f),0x695a4d,RX(-.146f));
        // Upper louvre.
        var vent=back+Y*(high+.198f)-Z*.064f;
        m["rubber"].Box(vent,V(.917f,.612f,.064f),0x191913);
        for(int i=0;i<5;i++)
            trim.Box(vent-Z*.063f+Y*((i-2)*.107f),V(.826f,.121f,.031f),0x99978c,RX(.723f));
        for(int j=-1;j<=1;j+=2)
            trim.Box(vent-Z*.049f+X*(.449f*j),V(.069f,.691f,.104f),0xcfcac2);
        // The pier meets a short timber sill. At the spit it is extended into
        // a landing, with a second stair down to the strip around the wall.
        if(seed!=12188)return;
        dark.Box(back+V(0,-.193f,-.822f),V(2.936f,.32f,1.689f),0x95836f,default,2.44f);
        for(int i=-1;i<2;i+=2){
            var leg=back+V(i*1.275f,0,-1.462f);
            dark.Rod(leg-Y*3,leg+Y*.81f,.086f,0xac9f87,9,true,.079f,1.38f);
            dark.Beam(leg+Y*.72f,leg+Y*.72f+Z*1.45f,.082f,.077f,0xa79d89,default,1.26f);
            steel.Rod(leg+Y*.673f,leg+Y*.739f,.104f,0x5c5145,9);
        }
        for(int k=0;k<8;k++)
            board.Box(back+V(0,-.019f,-.106f-.214f*k),V(2.959f,.054f,.209f),0xbbada1,default,2.39f);
        for(int k=0;k<3;k++)
            dark.Box(back+V(-1.697f-k*.252f,-.149f-.147f*k,-.976f),V(.282f,.17f,1.296f),0xa19788,default,2.11f);
    }
}
