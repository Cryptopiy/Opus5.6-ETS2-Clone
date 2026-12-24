using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    void RadioControl(Model g,Vector3 c,float r,float a,int legend,bool markers=false)
    {
        var cap=g["keycap"];var brass=g["cabmetal"];
        cap.Rod(c-Z*.004f,c+Z*.003f,r+.0016f,0x0b0908,25);
        brass.Torus(c+Z*.0036f,Z,r+.0011f,.0009f,0x9b7756,32,7);
        cap.Lathe(c,Z,[(.002f,r),(.014f,r),(.016f,r-.00088f),(.0167f,r-.00153f),(.0169f,.0001f)],0x29221d,28);
        for(int i=0;i<27;i++){
            float s=Tau*i/27;
            var arm=RZ(s);
            cap.Box(c+arm*V(r,.0f,.0104f),V(.00124f,.00083f,.0095f),0x111112,arm);
        }
        var dir=RZ(a);
        brass.Round(c+dir*V(.73f*r,0,.0171f),V(r*.57f,.00104f,.0009f),.00039f,0xc0ad8e,1,dir);
        if(markers){
            for(int j=0;j<=16;j++){
                var turn=RZ(3.43f-.243f*j);
                brass.Box(c+turn*V(r+.0043f,0,.00062f),V(j%4==0?.0032f:.0018f,.0008f,.00045f),0xd3a56d,turn);
            }
        }
        if(legend>=0)Legend(g,legend,c+Y*(r+.0067f)+Z*.00067f,.0136f,default,0xf2a844,0,1.44f);
    }

    void Transceiver(Model m,Vector3 p)
    {
        Model g=new();
        var iron=g["machined"];var edge=g["cabmetal"];
        var caps=g["keycap"];var polymer=g["tpe"];
        var turn=RY(-.302f);
        float y=.051f;
        for(int j=-1;j<2;j+=2){
            var foot=V(j*.138f,.003f,.006f);
            iron.Round(foot,V(.061f,.006f,.13f),.0027f,0x62615e,3);
            iron.Round(foot+V(j*.007f,.028f,.001f),V(.004f,.059f,.091f),.0019f,0x57534f,3);
            foreach(float d in new[]{-.047f,.045f}){
                var bolt=foot+V(.021f*j,.0032f,d);
                edge.Rod(bolt,bolt+Y*.0025f,.0047f,0x8c8278,6,true);
                caps.Rod(bolt,bolt+Y*.0026f,.002f,0x181615,6,true);
            }
        }
        var casework=V(0,y,-.002f);
        caps.Round(casework,V(.277f,.081f,.145f),.009f,0x0f1011,5);
        iron.Round(casework,V(.28f,.083f,.137f),.008f,0x4d4a47,6);
        for(int j=-8;j<=8;j++){
            caps.Round(casework+V(j*.009f,.0415f,-.017f),V(.0042f,.0015f,.052f),.0007f,0x0e0e0f,2);
        }
        var panel=V(0,y,.072f);
        iron.Round(panel,V(.284f,.08f,.017f),.008f,0x413d3b,5);
        Border(edge,panel,.284f,.081f,.009f,0x736557,[(0,-.013f),(.0007f,.008f),(.0018f,.0095f),(.0032f,.0093f),(.0045f,.0072f)]);
        panel+=Z*.0087f;
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
            Grub(g,panel+V(i*.131f,j*.031f,0),.0042f,1.51f*i+j*.762f);
        var lcd=panel+V(.011f,.0166f,.002f);
        caps.Round(lcd-Z*.0006f,V(.113f,.0345f,.007f),.0033f,0x110e0b,4);
        Display(g,2,lcd+Z*.0033f,X*.101f,-Y*.0269f);
        Border(edge,lcd,.111f,.034f,.0033f,0x9e774f,[(0,.0004f),(.0006f,.0031f),(.0013f,.0038f),(.002f,.003f)]);
        for(int j=0;j<2;j++)RadioControl(g,panel+V(-.1005f+.0351f*j,.0155f,0),.0123f,1.96f-j*.76f,-1,true);
        RadioControl(g,panel+V(.0986f,-.004f,0),.0213f,1.22f,-1,true);
        for(int j=0;j<6;j++){
            RadioControl(g,panel+V(-.1005f+.0313f*j,-.021f,0),.0091f,1.36f+Sin(j*13.94f),40+j);
        }
        Legend(g,48,panel+V(.098f,.03f,0),.013f,default,0xffbb60,0,1.39f);
        m.Add(g,p,turn);
        // Handset hanging beside the enclosure, with a folded steel spring clip.
        var grip=p+V(.22f,.061f,.035f);
        var b=RY(-.417f)*RZ(.294f)*RX(-.273f);
        Model mic=new();
        var body=mic["tpe"];var bakelite=mic["keycap"];
        mic["machined"].Round(-Z*.031f,V(.049f,.105f,.017f),.008f,0x544d47,4);
        body.Round(default,V(.069f,.101f,.049f),.02f,0x1b1a19,7);
        bakelite.Round(Y*.01f+Z*.016f,V(.061f,.064f,.024f),.0117f,0x302e2c,5);
        for(int i=-2;i<3;i++){
            float w=.05f-.0028f*i*i;
            bakelite.Round(V(0,.01f+i*.0094f,.0281f),V(w,.0054f,.0044f),.0021f,0x070709,4);
            body.Round(V(0,.008f+i*.0094f,.0301f),V(w-.003f,.0011f,.0014f),.0005f,0x57524d,2);
        }
        body.Round(V(-.033f,.006f,-.002f),V(.009f,.04f,.021f),.0043f,0x4b2f27,4);
        Grub(mic,V(0,-.031f,.0249f),.0042f,.13f);
        bakelite.Rod(-Y*.041f,-Y*.064f,.0094f,0x101010,16,true,.0058f);
        m.Add(mic,grip,b);
        var lead=grip-b.Y*.06f;
        var last=p+turn*V(.139f,.029f,.034f);
        Vector3 l=p+V(.331f,.0132f,.103f),r=p+V(.181f,.0132f,.124f);
        const int winding=16,count=14*winding;
        Vector3[] wire=new Vector3[count+1];
        for(int i=0;i<=count;i++){
            float f=i/(float)count;
            float a=Tau*winding*f;
            var radial=V(.158f*Cos(a),Sin(a),Cos(a));
            wire[i]=l.Lerp(r,f)+Y*(.0028f*Sin(f*PI))+radial*.0094f;
        }
        var cable=m["keycap"];
        cable.Tube([lead,lead+V(.015f,.005f,.023f),l+V(-.033f,.006f,.003f),l+V(-.01f,.003f,.007f),wire[0]],.0033f,0x191818,9);
        cable.Tube(wire,.00329f,0x151514,8);
        cable.Tube([wire[^1],r-X*.011f,r-X*.017f-Z*.01f,last],.00355f,0x191818,9,true);
    }
}
