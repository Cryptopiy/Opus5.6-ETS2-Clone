using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    // The local axes travel with the suspended cab. Each needle turns
    // about the pivot of its own cartridge, in front of the printed scale.
    sealed class Dial
    {
        public int Slot;
        public float Radius,Value;
        public Vector3 Pivot;
        public Basis Axes;
        public MeshInstance3D Needle;
    }
    readonly System.Collections.Generic.List<Dial> dials=[];
    void Cartridge(Model g,int code,Vector3 centre,float radius,Transform3D panel)
    {
        bool inset=code==4||code==5;
        int n=code<4?97:56;
        float h=code<4?.0093f:inset?.0042f:.0068f;
        var ring=g["cabmetal"];var bezel=g["keycap"];
        uint metal=classic?0x9b9383u:0xa2aaaeu;
        float lip=inset?.0011f:code<4?.00414f:.0025f;
        bezel.Lathe(centre,Z,[(-.013f,radius+lip*1.67f),(h*.69f,radius+lip*1.49f),
            (h,radius+lip),(h,radius+lip*.22f),(.003f,radius)],0x111314,n);
        ring.Lathe(centre,Z,[(h*.42f,radius+lip*1.47f),(h+.00061f,radius+lip*1.17f),
            (h+.0011f,radius+lip*.53f),(h+.00061f,radius-.0004f),(h*.6f,radius-lip*.29f),
            (h*.4f,radius-lip*.374f)],metal,n);
        bezel.Lathe(centre,Z,[(h*.61f,radius-lip*.328f),(.0001f,radius-.0007f)],0x0f1113,n);
        if(code<4){
            ring.Torus(centre+Z*(h+.0009f),Z,radius+lip*.31f,.00044f,0xdddddc,91,5);
            bezel.Torus(centre+Z*(h+.0003f),Z,radius+lip*1.22f,.00073f,0x353330,91,6);
        }
        var print=g["movements"];
        int mark=print.Count;
        print.Disk(centre,Z,radius,White,n);
        for(int i=mark;i<print.Count;i++){
            Vector2 uv=print.Tex[i];
            print.Tex[i]=new Vector2((code%4+.003f+.994f*uv.X)*.25f,(code/4+.003f+.994f*uv.Y)/3);
        }
        // The small dials are behind the same cover as the main dials.
        if(!inset)Crystal(g,centre+Z*h,radius-lip*.43f,n);
        dials.Add(new Dial{Slot=code,Radius=radius,Axes=panel.Basis,
            Pivot=panel*(centre+Z*(h*(inset?.463f:.578f)))});
    }

    static void Crystal(Model m,Vector3 c,float radius,int steps)
    {
        var glass=m["crystal"];
        int n=glass.Count;
        glass.Disk(c,Z,radius,White,steps);
        for(int i=n;i<glass.Count;i++){
            var p=glass.Points[i]-c;
            glass.Normals[i]=(Z+p*(.127f/radius)).Normalized();
            if(i==n)glass.Points[i]+=Z*radius*.032f;
        }
    }

    void MountNeedles()
    {
        foreach(var d in dials){
            var hand=new Model();
            float r=d.Radius;
            bool small=d.Slot>=4;
            float w=r*(small?.049f:.027f),length=small?.772f:.838f;
            float depth=small?.00061f:.00106f;
            var rim=hand["keycap"];var tip=hand["luminous"];
            Vector3 a=V(-r*.154f,w,0),b=V(-r*.154f,-w,0);
            Vector3 c=V(r*length,-w*.315f,0),e=V(r*length,w*.315f,0);
            rim.Plate([a-Z*.00017f,b-Z*.00017f,c-Z*.00017f,e-Z*.00017f],-Z*depth,0x591612);
            tip.Quad(a,b,c,e,0xec2614,Z);
            tip.Quad(a*.682f+Z*.00014f,b*.682f+Z*.00014f,c+Z*.00014f,e+Z*.00014f,0xff4630,Z);
            float cap=small?r*.105f:r*.086f;
            rim.Lathe(default,Z,[(-depth*1.52f,cap),(depth*.86f,cap),(depth*1.59f,cap*.837f),
                (depth*1.81f,cap*.665f),(depth*1.857f,.000076f)],0x141619,24);
            hand["cabmetal"].Torus(Z*depth*.925f,Z,cap*.959f,.00028f,0x464445,21,5);
            d.Needle=Put(hand,"Pointer"+d.Slot);
        }
    }
    void Readings(float dt)
    {
        bool live=car.EngineRunning;
        bool lights=Lights>1||Lights==0&&air.AutoLights;
        float ignition=car.Impacted||live?1f:0;
        mats.ShaderMat("movements").SetShaderParameter(Word.Of("lighting"),new Vector2(ignition,lights?1:0));
        mats.ShaderMat("luminous").SetShaderParameter(Word.Of("lighting"),new Vector2(ignition,lights?1:0));
        foreach(var d in dials){
            int id=d.Slot;
            float x=id switch{
                0 or 3=>car.Speed/140f,1 or 2=>car.Rpm/2500f,
                4 or 11=>car.TankGauge,
                5 or 7=>(car.Coolant-60)/60,
                6=>car.Oil/8,8=>(car.BusVolts-18)/14,
                9=>car.Reservoir/12,_=>car.Auxiliary/12
            };
            if(!live&&id!=9&&id!=10&&id!=0&&id!=3)x=0;
            x=Sat(x);
            d.Value=frame<=1?x:Damp(d.Value,x,id<4?21:6,dt);
            float alpha=id<2?142+256*d.Value:id<4?151+238*d.Value:155+230*d.Value;
            d.Needle.Transform=new(d.Axes*RZ(-alpha*Deg),d.Pivot);
        }
    }
}
