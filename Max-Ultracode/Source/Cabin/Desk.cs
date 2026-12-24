using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    void Cradle(Model m,Vector3 p)
    {
        var soft=m["tpe"];var caps=m["keycap"];var metal=m["cabmetal"];
        var turn=RY(-.42f);
        soft.Round(p+Y*.006f,V(.126f,.015f,.103f),.0072f,0x141619,4,turn);
        metal.Torus(p+Y*.014f,Y,.043f,.0015f,0x55595a,44,7);
        caps.Rod(p+Y*.008f,p+Y*.027f,.041f,0x121212,39,true,.035f);
        caps.Round(p+V(.008f,.056f,-.016f),V(.042f,.086f,.039f),.012f,0x101214,4,turn*RX(-.275f));
        Model g=new();
        var b=turn*RX(-.191f);
        var phone=p+Y*.108f;
        g["tpe"].Round(-Z*.0145f-Y*.006f,V(.083f,.102f,.024f),.01f,0x161719,4);
        g["cabmetal"].Round(default,V(.081f,.163f,.0107f),.0042f,0x73706c,6);
        Border(g["cabmetal"],default,.0818f,.164f,.008f,0xcac9c6,[(0,-.004f),(.0001f,.004f),(.0007f,.0057f),(.0015f,.0059f),(.002f,.004f)]);
        g["keycap"].Round(Z*.005f,V(.0791f,.161f,.004f),.00195f,0x0b0b0b,4);
        Display(g,10,Z*.0073f,X*.072f,-Y*.149f);
        g["keycap"].Round(V(0,.0714f,.0078f),V(.025f,.0054f,.002f),.0009f,0x09090a,4);
        g["cabmetal"].Disk(V(.008f,.0716f,.009f),Z,.00146f,0x233d55,16);
        g["cabmetal"].Round(V(-.0029f,.072f,.0088f),V(.01f,.0009f,.0006f),.00027f,0x323336,2);
        for(int i=-1;i<=1;i+=2){
            var clip=V(.0436f*i,-.023f,.001f);
            g["tpe"].Round(clip-Z*.014f,V(.023f,.057f,.02f),.008f,0x232527,4);
            g["keycap"].Round(clip,V(.012f,.056f,.032f),.005f,0x131518,4);
            g["tpe"].Round(clip+Z*.013f-X*i*.0028f,V(.014f,.039f,.009f),.004f,0x27292b,3);
            g["cabmetal"].Round(V(.0406f*i,.036f,.00044f),V(.002f,.019f,.004f),.00096f,0x91968f,3);
        }
        g["keycap"].Round(V(0,-.086f,0),V(.012f,.014f,.007f),.0025f,0x161718,3);
        m.Add(g,phone,b);
        var start=phone+b*V(0,-.089f,0);
        Vector3[] lead=new Vector3[34];
        for(int j=0;j<=12;j++){
            float a=j/12f;
            lead[j]=start+b*V(.006f*a*a,-.009f*(1-(1-a)*(1-a)),.037f*a*a);
        }
        var curve=lead[12];var target=V(.564f,p.Y+.002f,-.909f);
        for(int j=13;j<34;j++){
            float q=(j-12)/21f;
            lead[j]=curve.Lerp(target,q)-X*(.021f*Sin(q*PI))+Z*(.017f*Sin(q*PI));
        }
        caps.Tube(lead,.00246f,0x19191b,8,true);
        caps.Rod(target-Y*.004f,target+Y*.009f,.0091f,0x0e1013,13);
    }
    void Billfold(Model m,Vector3 p)
    {
        var mat=m["milled"];var leather=m["nappa"];var metal=m["cabmetal"];
        var r=RY(-.246f);
        for(int i=0;i<4;i++){
            var mid=p+Y*(.003f+.0052f*i);
            mat.Round(mid,V(.156f,.007f,.109f),.0034f,i is 0 or 3?0x925432u:0x6d3c25u,4,r);
            leather.Round(mid+r*V(-.021f,.003f,.006f),V(.084f,.0011f,.081f),.00048f,0xbfb8a4,2,r);
        }
        mat.Round(p+r*V(.074f,.013f,-.001f),V(.014f,.024f,.111f),.0064f,0x7d4827,5,r);
        var edge=p+Y*.023f;
        mat.Round(edge,V(.159f,.008f,.113f),.0039f,0x975637u,4,r);
        for(int j=-1;j<2;j+=2){
            Thread(m,edge+r*V(-.074f,.004f,.051f*j),edge+r*V(.074f,.004f,.051f*j),0xb08255,.00357f,.00036f);
            Thread(m,edge+r*V(.074f*j,.004f,-.049f),edge+r*V(.074f*j,.004f,.049f),0xb08255,.00357f,.00036f);
        }
        mat.Round(p+r*V(-.008f,.028f,.039f),V(.031f,.0053f,.048f),.0026f,0x77412c,4,r);
        mat.Round(p+r*V(-.008f,.015f,.059f),V(.031f,.026f,.008f),.0039f,0x94512b,4,r);
        metal.Rod(p+r*V(-.008f,.029f,.031f),p+r*V(-.008f,.032f,.031f),.0074f,0xba884d,28);
        metal.Torus(p+r*V(-.008f,.032f,.031f),Y,.0066f,.00089f,0xc69858,26,6);
    }
    void Aviator(Model m,Vector3 p)
    {
        var metal=m["cabmetal"];var caps=m["keycap"];
        uint brass=luxury?0xc2874eu:0xa58d6du;
        var b=RY(-.503f)*RX(-.548f);
        Vector3 o=p+Y*.0197f;
        foreach(int sign in new[]{-1,1}){
            var a=b*RY(sign*.137f);
            var mid=o+b.X*(sign*.035f);
            var s=m["shades"];
            Vector3[] frame=new Vector3[65];
            for(int j=0;j<frame.Length;j++){
                float h=j*Tau/(frame.Length-1);
                var edge=V(.0292f*Cos(h),.0212f*Sin(h)-.0047f*Cos(h)*sign*Sat(-Sin(h)),0);
                frame[j]=mid+a*edge;
            }
            const int rings=8;
            for(int k=0;k<=rings;k++){
                float r=.0004f+.9996f*k/rings;
                for(int j=0;j<frame.Length;j++){
                    var delta=frame[j]-mid;
                    var pt=mid+delta*r+a.Z*(.0049f*(1-r*r));
                    var n=(a.Z+delta*r*12.7f).Normalized();
                    int id=s.Vert(pt,n,new(delta.Dot(a.X)*15f*r+.5f,delta.Dot(a.Y)*19f*r+.5f),0x6a4830);
                    if(k>0&&j>0)s.SmartGrid(id-66,id-65,id,id-1);
                }
            }
            metal.Tube(frame,.00123f,brass,9,true);
            caps.Tube(frame.AsSpan(0,34),.00151f,0x5e381f,9,true);
            var end=frame[1];
            metal.Round(end,V(.007f,.006f,.009f),.002f,0x9b8064,3,a);
            Vector3 tip=end+b*V(-sign*.112f,.013f,-.04f);
            var bend=end+b*V(-sign*.067f,.012f,-.03f);
            var root=end+b*V(-sign*.006f,.004f,-.018f);
            metal.Tube([end,root,bend],.00141f,brass,9,true);
            caps.Tube([bend,tip,tip+b*V(-sign*.013f,-.005f,-.009f)],.0024f,0x4a2d21,10,true);
        }
        metal.Tube([o-b.X*.012f+b.Y*.013f,o+b.Y*.014f+b.Z*.001f,o+b.X*.012f+b.Y*.013f],.00127f,brass,10,true);
        metal.Tube([o-b.X*.007f,o+b.Y*.006f,o+b.X*.007f],.00118f,brass,10,true);
    }
}
