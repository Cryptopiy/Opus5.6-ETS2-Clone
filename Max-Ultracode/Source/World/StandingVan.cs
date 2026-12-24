using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class Port
{
    // Same pleat profile as the drivable curtainsider, sampled more sparsely.
    // The local forward bulkhead is at +Z, on the yard side of the dock.
    static Model ReadyToLoad()
    {
        Model kit=new();
        var light=kit["freshsteel"];var steel=kit["galva"];var dark=kit["iron"];
        var rubber=kit["rubber"];var yellow=kit["signal"];var foil=kit["reflector"];
        var trim=kit["steel"];
        var sheet=new Model();
        for(int i=-1;i<=1;i+=2)Rig.CanvasSheet(sheet,11.816f,i,true);
        kit.Add(sheet,Z*5.117f,RY(PI));
        dark.Box(Y*1.221f,V(2.484f,.173f,13.418f),0x484742);
        light.Box(Y*3.939f,V(2.518f,.083f,13.473f),0xd6d2c8);
        light.Box(V(0,2.597f,6.677f),V(2.389f,2.589f,.061f),0xb9b8af);
        dark.Box(V(0,2.604f,-6.661f),V(2.459f,2.627f,.087f),0x57534c);
        for(int j=0;j<4;j++){
            float y=1.637f+j*.649f;
            light.Box(V(0,y,6.71f),V(2.316f,.645f,.021f),j==0?0xb1b1aau:0xc2bfb7u);
            for(int i=-4;i<=4;i++){
                var bolt=V(.269f*i,y+.307f,6.719f);
                steel.Rod(bolt,bolt+Z*.013f,.0095f,0x777367,6);
            }
        }
        for(int j=0;j<5;j++){
            var boss=V(-.928f+j*.464f,2.882f,6.74f);
            light.Round(boss,V(.097f,1.694f,.076f),.034f,0xb7b5af,3);
        }
        for(int side=-1;side<=1;side+=2){
            dark.Box(V(side*.713f,.993f,-.41f),V(.174f,.381f,11.96f),0x3e3a34);
            dark.Beam(V(side*.74f,.379f,3.8f),V(side*.764f,1.113f,2.421f),.089f,.07f,0x39362f);
            dark.Beam(V(side*.74f,.496f,3.8f),V(-side*.287f,1.13f,3.8f),.059f,.041f,0x48433a);
            trim.Box(V(side*.767f,.401f,3.804f),V(.167f,.637f,.166f),0x3e3b36);
            dark.Box(V(side*.76f,.866f,3.804f),V(.209f,.635f,.207f),0x302d28);
            dark.Box(V(side*.762f,.381f,3.804f),V(.231f,.103f,.213f),0x4c4942);
            yellow.Box(V(side*.763f,.046f,3.802f),V(.351f,.092f,.291f),0xe2a729);
            dark.Box(V(side*.759f,.101f,3.807f),V(.276f,.044f,.222f),0x5c5140);
            for(int j=-1;j<=1;j+=2){
                var pillar=V(side*1.188f,2.598f,6.678f*j);
                steel.Round(pillar,V(.167f,2.649f,.179f),.061f,0xadafac,2);
                for(int l=-1;l<=1;l+=2)
                    steel.Round(pillar+Y*(1.281f*l),V(.18f,.161f,.197f),.043f,0x888780,2);
            }
            light.Box(V(side*.575f,2.597f,-6.709f),V(1.122f,2.533f,.022f),0xd9d8d0);
            steel.Box(V(side*1.211f,3.955f,0),V(.132f,.101f,13.51f),0x9a988e);
            dark.Box(V(side*1.187f,1.239f,0),V(.144f,.137f,13.439f),0x4c4943);
            for(int j=-1;j<=1;j+=2){
                var lug=V(side*(.587f+j*.357f),2.602f,-6.746f);
                trim.Rod(lug-Y*1.249f,lug+Y*1.249f,.029f,0x81827f,8);
                var cam=lug-Y*.823f-Z*.04f;
                dark.Box(cam,V(.086f,.131f,.084f),0x363330);
                steel.Box(cam+X*(side*-.113f)-Z*.045f,V(.293f,.045f,.03f),0xa7a699);
                for(int l=-1;l<=1;l+=2)
                    dark.Box(lug+Y*(1.202f*l),V(.09f,.08f,.1f),0x615d52);
            }
            for(int i=0;i<5;i++){
                var hinge=V(side*1.082f,1.56f+.521f*i,-6.79f);
                steel.Box(hinge,V(.282f,.074f,.041f),0xadaea7);
                trim.Rod(hinge+V(side*.132f,-.062f,0),hinge+V(side*.132f,.062f,0),.026f,0x4d4a47,7);
            }
            foil.Box(V(side*1.058f,2.597f,-6.729f),V(.059f,2.488f,.009f),0xba2117);
            foil.Box(V(side*.558f,3.825f,-6.729f),V(.994f,.054f,.009f),0xc22817);
            foil.Box(V(side*.49f,1.433f,-6.733f),V(.445f,.137f,.011f),0xeab542);
            dark.Box(V(.711f*side,.593f,-6.482f),V(.091f,1.006f,.117f),0x38332d);
            rubber.Box(V(side*.977f,.494f,-5.942f),V(.532f,.771f,.043f),0x242320);
            var tail=V(side*.967f,.762f,-6.669f);
            dark.Box(tail,V(.436f,.21f,.164f),0x29251f);
            for(int k=-1;k<=1;k++){
                var lens=tail+V(.126f*k*side,0,-.093f);
                foil.Box(lens,V(.112f,.149f,.035f),k==1?0xd38423u:k==0?0xc22518u:0x99231cu);
            }
            for(int j=0;j<24;j++){
                var strap=V(side*1.245f,1.43f,(j-11.5f)*.559f);
                rubber.Box(strap,V(.029f,.309f,.051f),0x23201c);
                steel.Box(strap+X*(.011f*side),V(.038f,.099f,.063f),0x656462);
                yellow.Box(strap+X*(.026f*side)+Y*.031f,V(.014f,.037f,.063f),0xd29b27);
                if(j%4==0){
                    dark.Box(strap-Y*.196f,V(.052f,.076f,.16f),0x292321);
                    foil.Box(strap+X*(.029f*side)-Y*.196f,V(.019f,.051f,.112f),0xde8e16);
                }
            }
            trim.Round(V(side*.971f,.797f,2.792f),V(.49f,.543f,1.152f),.021f,0x4e4c47,1);
            dark.Box(V(side*1.219f,.792f,2.792f),V(.023f,.497f,1.104f),0x373632);
            steel.Box(V(side*1.241f,.961f,2.794f),V(.022f,.086f,.154f),0x93928f);
            for(int j=-1;j<=1;j+=2){
                var bar=V(side*1.19f,.761f+j*.153f,.131f);
                light.Box(bar,V(.078f,.117f,3.887f),0x979b9c);
                trim.Box(V(side*1.113f,.821f,.13f+1.57f*j),V(.101f,.778f,.087f),0x46423c);
            }
            for(int k=0;k<3;k++){
                var point=V(side*.992f,.487f,-2.786f-k*1.283f);
                dark.Rod(point,point-X*(.999f*side),.103f,0x454239,8);
                var mount=point-X*(.357f*side);
                dark.Box(mount+Y*.109f,V(.116f,.326f,.68f),0x48433a);
                dark.Rod(mount+Z*.276f+Y*.109f,mount+Z*.276f+Y*.38f,.135f,0x2d2925,9);
                var axis=X*side;
                rubber.Lathe(point,axis,[(-.21f,.295f),(-.21f,.421f),(-.171f,.487f),(.127f,.487f),(.173f,.459f),(.201f,.374f),(.195f,.28f)],0x292725,20);
                var hub=point+axis*.196f;
                trim.Rod(point-axis*.148f,hub,.297f,0x95948c,15);
                trim.Torus(hub,axis,.262f,.03f,0x878887,16,5);
                dark.Rod(hub,hub+axis*.021f,.139f,0x4e4c46,14);
                for(int l=0;l<8;l++){
                    var lug=hub+.212f*V(0,Cos(l*PI/4),Sin(l*PI/4));
                    dark.Disk(lug+axis*.003f,axis,.036f,0x232423,7);
                }
            }
        }
        dark.Box(V(0,.841f,-6.522f),V(2.366f,.246f,.154f),0x3c3934);
        light.Box(V(0,.767f,-6.641f),V(.552f,.133f,.074f),0x99978c);
        Notice(kit,26,V(0,.767f,-6.68f),-X*.534f,Y*.126f);
        light.Round(V(0,.241f,-6.56f),V(2.343f,.167f,.121f),.021f,0xa19e96,2);
        for(int i=-1;i<=1;i+=2)
            foil.Box(V(i*.903f,.241f,-6.624f),V(.413f,.054f,.014f),0xa71b14);
        var shaft=V(0,.957f,3.791f);
        trim.Rod(shaft-X*1.166f,shaft+X*.791f,.054f,0x534c3e,9);
        trim.Tube([shaft-X*1.107f,shaft-X*1.261f,shaft-X*1.271f-Y*.263f,shaft-X*1.412f-Y*.268f],.024f,0x76736b,8);
        yellow.Rod(shaft-X*1.316f-Y*.268f,shaft-X*1.442f-Y*.268f,.032f,0xe6a022,8);
        var bank=V(-.171f,1.842f,6.826f);
        steel.Round(bank,V(.992f,.248f,.19f),.021f,0x818082,1);
        for(int i=-1;i<=1;i+=2){
            trim.Box(bank+X*(i*.416f)-Y*.252f,V(.069f,.612f,.072f),0x605e58);
            var saddle=bank+X*(i*.416f)-Y*.531f;
            dark.Box(saddle,V(.089f,.11f,.227f),0x504738);
        }
        for(int i=-3;i<=3;i++){
            var socket=bank+V(i*.128f,.019f,.089f);
            dark.Rod(socket,socket+Z*.072f,.053f,0x1d1b19,10);
            kit["enamel"].Rod(socket+Z*.067f,socket+Z*.093f,.043f,i==1?0x9b2820u:i==-1?0xcbc8c0u:0x272525u,10);
        }
        var loop=V(.589f,2.47f,6.851f);
        steel.Box(loop+Y*.23f,V(.057f,.172f,.246f),0x767371);
        for(int n=-1;n<=1;n++)
            rubber.Torus(loop+Z*(n*.026f),Z,.194f+n*.004f,.023f,0x211d19,22,6);
        rubber.Tube([loop+X*.191f,loop+V(.192f,-.197f,0),bank+V(.837f,.088f,.061f),bank+V(.801f,-.132f,.049f)],.018f,0x282625,7);
        light.Box(V(0,1.303f,6.776f),V(2.239f,.069f,.152f),0x99978c);
        trim.Box(V(0,1.193f,6.691f),V(2.358f,.192f,.083f),0x48453f);
        for(int i=-7;i<=7;i++)dark.Disk(V(.149f*i,1.196f,6.737f),Z,.037f,0x191816,9);
        return kit;
    }
}
