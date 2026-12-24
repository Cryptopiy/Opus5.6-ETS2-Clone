using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{

    const float Carpet=-1.1455f;
    static readonly Vector3 RestPedal=V(-.22f,-1.039f,-.707f);
    static readonly Vector3 Treadle=V(.158f,-1.035f,-.711f);
    static readonly Vector3 BrakeShoe=V(-.011f,-1.024f,-.711f);
    void Footwells(Model m)
    {
        var rubber=m["tpe"];var metal=m["machined"];var edge=m["nappa"];var key=m["keycap"];
        rubber.Round(V(center,-.842f,-.946f),V(2.403f,.803f,.175f),.024f,0x151719,3);
        rubber.Round(V(center,-1.141f,-.811f),V(2.39f,.154f,.145f),.037f,0x121418,4,RX(-.67f));
        for(int i=-1;i<=1;i+=2){
            var where=V(i<0?-.017f:center*1.967f+.017f,Carpet,-.442f);
            var tilt=RX(-PI*.5f);
            var block=V(center+i*(Half-.118f),-1.153f,-.374f);
            rubber.Round(block,V(.227f,.109f,1.56f),.041f,0x191b1d,4);
            var plate=block+Y*.053f;
            metal.Round(plate,V(.121f,.008f,.864f),.0035f,classic?0x716f68u:0x57595au,4);
            for(int j=-2;j<=2;j++){
                key.Round(plate+Y*.005f+X*(j*.019f),V(.009f,.006f,.814f),.0025f,0x181a1b,2);
            }
            rubber.Round(where-Y*.012f,V(.783f,.027f,.872f),.012f,0x1d1d1e,3);
            Border(edge,where,.785f,.874f,.054f,luxury?0x564432u:0x222325u,
                [(.001f,-.017f),(.003f,.006f),(.009f,.014f),(.015f,.015f),(.021f,.005f)],tilt);
            uint rib=classic?0x323132u:luxury?0x282527u:0x27282au;
            for(int n=-5;n<=5;n++){
                int bands=7;
                float length=.11f;
                for(int k=0;k<bands;k++){
                    var mid=where+V(n*.063f,.002f,length*(k-(bands-1)*.5f));
                    rubber.Round(mid,V(.053f,.0095f,length-.012f),.0045f,Tint(rib,1+.083f*Cos(k*4+n*1.7f)),2);
                }
            }
            for(int j=-1;j<2;j+=2){
                var stud=where+V(j*.343f,.007f,.306f);
                rubber.Rod(stud-Y*.007f,stud+Y*.006f,.019f,0x121415,16);
                metal.Disk(stud+Y*.0061f,Y,.0081f,0x68635bu,13);
            }
        }
        void Pedal(Vector3 p,float w,float h,float a,bool vertical=false){
            var r=RX(a);
            var up=r.Y;
            rubber.Beam(p-Y*.065f-Z*.113f,p-r.Z*.017f,.038f,.032f,0x141619,X);
            metal.Round(p-r.Z*.013f,V(w+.002f,h,.026f),.009f,0x55575a,3,r);
            key.Round(p,V(w,h,.012f),.005f,0x111314,3,r);
            if(vertical){
                for(int n=-2;n<=2;n++){
                    metal.Round(p+r.Z*.005f+X*(n*.167f*w),V(.006f,h-.025f,.004f),.0019f,0x676463,2,r);
                }
            }else{
                for(float s=.013f-h*.5f;s<h*.5f-.009f;s+=.02f){
                    rubber.Round(p+r.Z*.006f+up*s,V(w-.02f,.012f,.007f),.003f,0x343536,3,r);
                }
            }
        }
        Pedal(RestPedal,.107f,.179f,-.881f);
        Pedal(BrakeShoe,.124f,.10f,-.606f);
        Pedal(Treadle,.076f,.195f,-.529f,true);
    }

}
