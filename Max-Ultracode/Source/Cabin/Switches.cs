using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    // Indicator circuits: ignition, cruise, beacon, four-way, lamps, demist, brake, main beam.
    void PowerBus()
    {
        bool on=car.EngineRunning;
        bool amber=on&&unit.Beacons&&(car.Build.Beacon||car.Build.Trailer==Body.Lowbed);
        bool head=Lights==0?air.AutoLights:Lights>=2;
        var pcb=mats.ShaderMat("pictogram");
        pcb.SetShaderParameter(Word.Of("bus_a"),new Vector4(on?1:0,car.Autodrive&&on?1:0,amber?1:0,car.Hazard&&car.FlashOn?1:0));
        pcb.SetShaderParameter(Word.Of("bus_b"),new Vector4(on&&head?1:0,on&&(air.Rain>.075f||air.Snow>.1f)?1:0,car.Handbrake?1:0,on&&Lights==3?1:0));
    }
    void Legend(Model g,int id,Vector3 c,float side,Basis b=default,uint color=0,int led=0,float aspect=1)
    {
        if(id<0)return;
        if(b==default)b=Basis.Identity;
        var s=g["pictogram"];int first=s.Count;
        s.Rect(c,b.X*side*aspect,-b.Y*side,color==0?switches:color,default,.125f,.125f,new((id%8)*.125f,(id/8)*.125f));
        for(int i=first;i<s.Count;i++)s.Data[i]=new(led,0);
    }
    static void Diode(Model g,Vector3 p,float w,float h,int led,uint color=0xffa232,Basis b=default)
    {
        if(b==default)b=Basis.Identity;
        var s=g["pictogram"];int first=s.Count;
        s.Rect(p,b.X*w,-b.Y*h,color);
        for(int i=first;i<s.Count;i++)s.Data[i]=new(led,1);
    }
    void BankKey(Model g,Vector3 pt,float w,float h,int id,int led=-1,bool rocker=false,bool bright=false,Basis basis=default)
    {
        var syn=g["keycap"];var face=bright?g["machined"]:syn;
        var b=basis==default?Basis.Identity:basis;
        float reach=rocker?.023f:.012f;
        syn.Round(pt-b.Z*.007f,V(w+.0008f,h+.0009f,.024f),.0044f,0x0d0e0f,2,b);
        uint color=id==26?0x93231au:bright?0xd4c0a7u:classic?0x262524u:0x282b2eu;
        var angle=b*(rocker?RX(-.182f):Basis.Identity);
        var ctr=pt+b.Z*.005f;
        face.Round(ctr,V(w-.0015f,h-.0015f,reach),.004f,color,3,angle);
        var top=ctr+angle.Z*(reach*.5f+.00057f);
        float size=Min(w,h)*(id==26?.9f:rocker?.779f:.727f);
        Legend(g,id,top+angle.Y*(led>=0?h*(rocker?.105f:.064f):0),size,angle,id==26?0xffefe0u:bright?0xfff6dcu:0);
        if(led>=0){
            var cell=top-angle.Y*(h*.333f);
            float width=Min(.0275f,w*.477f);
            syn.Round(cell-b.Z*.00042f,V(width,.0051f,.0012f),.00056f,0x0c0d0f,2,angle);
            Diode(g,cell+angle.Z*.00039f,width-.004f,.00229f,led,led==4?0xff5135u:led==5?0x71ee96u:led==8?0x4c9dffu:0xffac37u,angle);
        }
        if(rocker){
            float tall=h*.5f-.0061f;
            syn.Round(top+angle.Y*tall,V(w*.674f,.002f,.002f),.00091f,0x343432,1,angle);
        }
    }
    static void Grub(Model g,Vector3 p,float r=.0061f,float roll=0)
    {
        var steel=g["machined"];var dark=g["keycap"];
        dark.Rod(p-Z*.008f,p+Z*.0005f,r*1.41f,0x101010,17);
        steel.Lathe(p,Z,[(.0001f,r*1.07f),(.0015f,r),(.0024f,r*.88f),(.0026f,r*.53f),(.0023f,r*.475f),(-.0001f,r*.454f)],0x8e8279,18);
        dark.Rod(p+Z*.0001f,p+Z*.00233f,r*.528f,0x101011,6);
        for(int j=0;j<2;j++)dark.Box(p+Z*.00259f,V(r*1.464f,r*.27f,.00029f),0x171614,RZ(roll+j*PI*.5f));
    }
    void Turbine(Model g,Vector3 p,float width)
    {
        float r=.5f*width;
        var metal=g["cabmetal"];var dark=g["keycap"];
        dark.Rod(p-Z*.038f,p-Z*.011f,r,0x080808,58);
        dark.Lathe(p,Z,[(-.037f,r),(-.004f,r+.004f),(.002f,r+.003f),(.004f,r-.001f),(.004f,r-.008f),(.001f,r-.011f),(-.012f,r-.014f)],0x281e18,56);
        metal.Lathe(p,Z,[(0,r+.001f),(.005f,r+.001f),(.008f,r),(.0095f,r-.0038f),(.009f,r-.0063f),(.0078f,r-.008f),
            (.005f,r-.0093f),(-.007f,r-.012f),(-.013f,r-.015f)],accent,56);
        metal.Torus(p+Z*.009f,Z,r-.0068f,.00079f,0xffe6c6,51,6);
        float hub=r*.255f;
        for(int i=0;i<14;i++){
            float a=Tau*i/14;
            var blade=RZ(a)*RX(.51f);
            float start=hub-.003f,span=r-.0088f-start;
            var origin=p+RZ(a)*V(start+span*.5f,0,-.00092f);
            dark.Round(origin,V(span,.0022f,.019f),.0009f,0x181310,1,blade);
            metal.Box(origin+blade.Z*.0098f,V(span-.0006f,.00167f,.00082f),0x93806c,blade);
        }
        dark.Rod(p-Z*.011f,p+Z*.011f,hub+.001f,0x15120f,32);
        metal.Lathe(p,Z,[(.003f,hub),(.012f,hub),(.014f,hub*.94f),(.0145f,hub*.71f),(.0162f,hub*.25f),(.0162f,0)],0xe0c7a6,38);
        metal.Torus(p+Z*.013f,Z,hub*.927f,.001f,0x91806a,37,8);
        for(int i=0;i<32;i++){
            float a=Tau*i/32;
            metal.Box(p+RZ(a)*V(hub,.0f,.011f),V(.0012f,.00085f,.0042f),0xac977a,RZ(a));
        }
    }
}
