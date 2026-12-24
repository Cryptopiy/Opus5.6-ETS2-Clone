using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

using static Kammweg.VehicleArt;
namespace Kammweg;

public static partial class Fieldwork
{
    internal static void Puller(Model shell,Model trim)
    {
        var coat=shell["enamel"];var dark=shell["black"];var metal=shell["iron"];
        var zinc=trim["steel"];var alloy=trim["alloy"];var black=trim["poly"];
        var stripe=trim["enamel"];var pane=shell["glass"];
        var lamp=trim["white"];var glow=shell["marker"];
        shell["contact_foot"].Rect(V(0,.097f,-1.34f),X*3.579f,Z*7.37f,White,Y);
        // Reduction housings, axle webs and linkage behind the cab.
        dark.Round(V(0,.927f,-1.436f),V(.872f,.693f,4.87f),.117f,Framer,2);
        foreach(int type in new[]{0,1}){
            float z=type==0?-Span:0,y=Radii[type];
            dark.Rod(V(-1.04f,y,z),V(1.04f,y,z),.154f,Slate,13);
            metal.Ellipsoid(V(0,y,z),V(.644f,.317f,.416f),0x433f37,14,9);
            foreach(int sign in new[]{-1,1}){
                var pos=V(.913f*sign,y,z);
                metal.Rod(pos-X*sign*.227f,pos-X*sign*.041f,.267f,Framer,11);
                ArchCover(shell,type==1?"enamel":"black",pos+X*(sign*.026f),sign,type==0?.58f:.696f,
                        type==0?.866f:1.074f,type==1?Olive:Slate,type==1?.34f:.83f,type==1?2.54f:2.249f,.084f);
                if(type==1){
                    ArchCover(trim,"black",pos+X*(sign*.33f),sign,.116f,1.073f,Sash,.361f,2.553f,.077f,false);
                    glow.Box(V(.984f*sign,1.797f,.948f),V(.376f,.128f,.119f),0xe03616,RX(-.152f));
                }
            }
        }
        dark.Box(V(0,.736f,.998f),V(.473f,.41f,.447f),Framer);
        metal.Box(Binding.Coupling-Y*.092f,V(.367f,.112f,.438f),0x5e5950);
        metal.Rod(Binding.Coupling-Y*.244f,Binding.Coupling+Y*.172f,.061f,Iron,10);
        for(int i=-1;i<=1;i+=2){
            zinc.Beam(V(i*.346f,.632f,.567f),V(i*.227f,.631f,1.286f),.078f,.087f,0x444546);
            zinc.Rod(V(i*.427f,1.421f,.338f),V(i*.301f,.658f,1.106f),.064f,Slate,8);
            zinc.Rod(V(i*.446f,1.407f,.416f),V(i*.306f,1.071f,.878f),.094f,0x25282b,8);
        }
        Loft(coat,[
           new(1.063f,.474f,-3.739f,-1.069f,.128f),
           new(1.249f,.525f,-3.823f,-1.068f,.131f),
           new(1.75f,.603f,-3.943f,-1.067f,.147f),
           new(1.976f,.633f,-4.014f,-1.079f,.169f),
           new(2.044f,.594f,-3.978f,-1.123f,.17f),
           new(2.131f,.568f,-3.706f,-1.127f,.161f),
           new(2.246f,.547f,-3.115f,-1.131f,.164f),
           new(2.317f,.498f,-2.445f,-1.176f,.15f),
           new(2.34f,.374f,-1.962f,-1.273f,.119f)
        ],Olive,4);
        var nose=V(0,1.556f,-3.916f);
        var rake=RX(-.21f);
        dark.Round(nose,V(.924f,.843f,.186f),.082f,Sash,3,rake);
        for(int i=-10;i<=10;i++){
            black.Round(nose+X*(i*.04f)+rake.Z*-.099f,V(.013f,.741f,.013f),.005f,0x302f2b,1,rake);
        }
        for(int sign=-1;sign<=1;sign+=2){
            var mask=V(sign*.364f,1.891f,-4.004f);
            var tilt=RY(-.38f*sign)*RZ(sign*.201f);
            dark.Round(mask,V(.474f,.24f,.171f),.069f,Sash,3,tilt);
            for(int j=0;j<2;j++){
                var bulb=mask+tilt*V(sign*(.074f-j*.145f),.019f,-.082f);
                alloy.Rod(bulb,bulb-tilt.Z*.027f,.073f,0x9ca5a6,12);
                lamp.Disk(bulb-tilt.Z*.029f,-tilt.Z,.042f,0xffeee0,10);
            }
            var under=mask+tilt*V(0,-.076f,-.103f);
            lamp.Tube([under+tilt.X*(sign*.206f),under-tilt.X*(sign*.113f),under+tilt*V(-sign*.182f,.063f,0)],.016f,0xfff1de,7);
            stripe.Beam(V(sign*.554f,2.036f,-3.836f),V(sign*.543f,2.258f,-2.39f),.037f,.034f,Lime);
            black.Plate([V(sign*.581f,1.941f,-3.733f),V(sign*.574f,1.365f,-3.806f),V(sign*.574f,1.472f,-3.537f),
                V(sign*.602f,1.829f,-3.304f),V(sign*.601f,1.99f,-2.258f),V(sign*.592f,2.174f,-2.082f)],X*(sign*.057f),0x222522);
            for(int j=0;j<10;j++)
                black.Beam(V(sign*.608f,1.689f,-2.53f+.077f*j),V(sign*.61f,1.922f,-2.391f+.077f*j),.032f,.037f,0x272a29);
            var rail=V(sign*.334f,.941f,-3.69f);
            metal.Beam(rail,rail+V(0,-.406f,-.611f),.131f,.161f,0x4c4942);
            zinc.Beam(rail+Y*.26f,rail+V(0,-.116f,-.744f),.102f,.136f,0x484441);
            for(int l=0;l<3;l++)alloy.Rod(rail+V(0,.126f*l,-.023f),rail+V(sign*.1f,.126f*l,-.023f),.037f,0xaca68e,7);
        }
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<7;j++){
                var p=V(.606f*s,2.046f-j*.024f,-2.698f+j*.059f);
                zinc.Beam(p,p-Z*.284f,.018f,.012f,0x434640);
            }
            stripe.Box(V(.628f*s,1.908f,-3.381f),V(.019f,.058f,.196f),0xca8b46,RX(.171f));
            var lampBox=V(s*.319f,1.203f,-3.904f);
            dark.Round(lampBox,V(.25f,.148f,.139f),.053f,Sash);
            lamp.Rod(lampBox,lampBox-Z*.082f,.048f,0xffe6c6,11);
        }
        // Removable cast front ballast slabs.
        for(int j=-4;j<=4;j++){
            dark.Round(V(j*.15f,.647f,-4.398f),V(.145f,.64f,.613f),.056f,0x3c3935,2);
            zinc.Box(V(j*.15f,.964f,-4.414f),V(.053f,.033f,.124f),0x242321);
        }
        // Laminated windscreen and opening side doors, under a double roof cap.
        dark.Round(V(0,1.28f,-.32f),V(1.438f,.291f,1.934f),.101f,0x393834,3);
        dark.Round(V(0,1.711f,-.047f),V(.58f,.194f,.588f),.09f,0x272823,3);
        black.Round(V(0,2.089f,.164f),V(.603f,.816f,.235f),.091f,0x222428,3,RX(.137f));
        black.Round(V(0,2.551f,.216f),V(.416f,.231f,.154f),.05f,0x28282a,3,RX(.13f));
        black.Round(V(0,1.733f,-.862f),V(.794f,.658f,.487f),.122f,0x1d2123);
        var column=V(0,2.107f,-.568f);
        zinc.Rod(V(0,1.809f,-.968f),column,.06f,0x282a31,13);
        black.Torus(column,V(0,.853f,.522f),.226f,.024f,0x181b1e,34,7);
        black.Box(column,V(.421f,.06f,.068f),0x191b1d);
        pane.Quad(V(-.722f,3.126f,-1.135f),V(.722f,3.126f,-1.135f),V(.722f,1.68f,-1.331f),V(-.722f,1.68f,-1.331f),0x89a4a8,-Z);
        pane.Quad(V(-.721f,3.122f,.601f),V(.721f,3.122f,.601f),V(.721f,1.679f,.497f),V(-.721f,1.679f,.497f),0x93aaad,Z);
        dark.Beam(V(0,1.631f,-1.338f),V(0,1.715f,-1.274f),1.441f,.089f,0x28282a);
        dark.Box(V(0,1.51f,.54f),V(1.54f,.416f,.123f),0x141418);
        dark.Round(V(0,3.133f,-.309f),V(1.686f,.177f,2.057f),.084f,0x1e2022,3);
        coat.Round(V(0,3.257f,-.351f),V(1.798f,.184f,2.162f),.091f,Olive,4);
        coat.Round(V(0,3.357f,-.121f),V(1.686f,.114f,1.581f),.054f,0x6a7c39,3);
        black.Round(V(0,3.416f,-.522f),V(.814f,.044f,.777f),.021f,Framer,2);

        for(int s=-1;s<=1;s+=2){
            float x=.732f*s;
            var a=V(x,3.126f,-1.135f);var f=V(x,1.375f,-1.387f);
            var u=V(x,3.122f,.601f);var v=V(x,1.375f,.476f);
            pane.Quad(a,u,v,f,0x80999d,X*s);
            dark.Beam(a,f,.098f,.094f,Sash);
            dark.Beam(u,v,.109f,.121f,Sash);
            dark.Beam(a.Lerp(u,.694f),f.Lerp(v,.611f),.084f,.097f,Sash);
            dark.Beam(v,f,.171f,.064f,Sash);
            zinc.Beam(v-Z*.66f+Y*.406f,a.Lerp(f,.751f),.051f,.059f,0x242526);
            var handle=V(x*1.097f,1.976f,-.79f);
            black.Tube([handle,handle+X*.074f*s,handle+V(.074f*s,.218f,0),handle+Y*.218f],.024f,0x222528,8);
            metal.Beam(a-Y*.103f,a+V(s*.664f,-.131f,0),.049f,.041f,0x373733);
            var mirror=a+V(.629f*s,-.311f,0);
            dark.Round(mirror,V(.224f,.386f,.119f),.05f,Sash,3,RY(-.293f*s));
            trim["window"].Round(mirror+Z*.057f,V(.197f,.346f,.019f),.009f,0x738a91,2,RY(-.293f*s));
            var flasher=V(.737f*s,3.397f,.337f);
            black.Rod(flasher-Y*.104f,flasher+Y*.077f,.112f,0x27292a);
            glow.Rod(flasher+Y*.077f,flasher+Y*.236f,.096f,0xf88910,13,true,.074f);
            var upper=V(s*.572f,3.21f,-1.402f);
            dark.Round(upper,V(.438f,.173f,.18f),.067f,Sash);
            for(int j=-1;j<2;j++){
                var bulb=upper+X*(j*.12f);
                zinc.Rod(bulb,bulb-Z*.101f,.059f,0x878487,12);
                lamp.Disk(bulb-Z*.102f,-Z,.039f,0xffeee0,10);
            }
            dark.Round(V(s*.685f,.957f,-1.429f),V(.558f,.95f,.615f),.091f,0x282728,3);
            var step=V(s*.858f,.341f,-1.394f);
            for(int j=0;j<4;j++){
                var tread=step+Y*(.293f*j);
                metal.Box(tread,V(.424f,.056f,.641f),0x433f37);
                for(int l=-4;l<=4;l++)black.Box(tread+Y*.036f+Z*(l*.066f),V(.426f,.012f,.026f),0x222320);
            }
            for(int j=-1;j<=1;j+=2)metal.Box(step+Y*.442f+Z*(j*.326f),V(.411f,1.04f,.031f),0x393834);
        }
        var pipe=V(-.667f,1.381f,-1.672f);
        metal.Tube([pipe,pipe+Y*1.81f,pipe+V(0,1.947f,-.167f)],.088f,0x292a29,14);
        dark.Rod(pipe+Y*.411f,pipe+Y*1.64f,.124f,0x343536,14);
        zinc.Rod(pipe+Y*.676f,pipe+Y*1.57f,.128f,0x52514d,14);
        for(int i=0;i<19;i++)
            black.Rod(pipe+Y*(.691f+i*.046f),pipe+Y*(.721f+i*.046f),.132f,0x272522,14,false);
        for(int i=0;i<2;i++){
            Vector3 foot=V(i*.106f-.047f,1.232f,.542f);
            var old=foot;
            for(int j=0;j<=96;j++){
                float t=j/96f;
                var p=foot+V(.043f*Sin(t*74.13f),.043f*Cos(t*74.13f)-.167f*Sin(PI*t),t*.898f);
                black.Rod(old,p,.012f,i==0?0x362a21u:0x313236u,5,false);
                old=p;
            }
        }
        zinc.Rod(V(0,3.34f,.151f),V(0,3.886f,.227f),.013f,0x111315,6,false,.006f);
        black.Beam(V(-.06f,2.067f,-1.301f),V(-.516f,2.923f,-1.184f),.026f,.027f,0x181816);
    }
}
