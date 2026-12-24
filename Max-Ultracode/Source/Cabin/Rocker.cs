using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    void Rocker(Model m,int side)
    {
        // Six separately moulded caps surround a hollow for a grooved thumb wheel.
        var die=new Die(default,X*side,Y,Z);
        uint trim=luxury?0x29211eu:0x1d1e20u;
        uint symbols=luxury?0xdbcab7u:0xd9dddeu;
        int[] keys=side<0?[4,6,16,5,8,7]:[10,12,11,21,0,13];
        int index=0;
        for(int row=0;row<2;row++)for(int col=0;col<3;col++){
            float[] xx=[.0965f,.1243f,.156f,.189f];
            float Top(float x)=>.0252f-(x-.094f)*.067f;
            float Bottom(float x)=>-.0366f+(x-.094f)*.153f;
            float a=xx[col]+.00064f,b=xx[col+1]-.00064f;
            float t0=row==0?Top(a):col==1?-.0129f:-.0038f;
            float t1=row==0?Top(b):col==1?-.0129f:-.0038f;
            float y0=row==0?(col==1?.008f:-.0026f):Bottom(a);
            float y1=row==0?(col==1?.008f:-.0026f):Bottom(b);
            Vector2[] outline=[new(a,y0),new(b-(col==2?.007f*y1+.002f:0),y1),
                new(b-(col==2?.124f*t1+.005f:0),t1),new(a,t0)];
            Press(m["keycap"],die,outline,col==2?.0051f:.0031f,trim,
                [(0,.02f),(.00025f,.0258f),(.00067f,.0268f),(.0017f,.02733f)],true,5);
            float x=.5f*(a+b)-(col==2?.00315f:0),y=.25f*(y0+y1+t0+t1);
            float r=col==1?.0122f:.0152f;
            Icon(m,keys[index++],die.At(x,y,.0276f),X*r,-Y*r,symbols);
        }
        var p=V(.1402f*side,-.0024f,.0254f);
        var roller=m["cabmetal"];var polymer=m["keycap"];
        uint nickel=luxury?0xd4ba8fu:0x999998u;
        polymer.Rod(p-X*.016f,p+X*.016f,.00785f,0x101214,28);
        roller.Lathe(p,X,[(-.0137f,.0079f),(-.0127f,.0086f),(-.0117f,.0086f),(-.0107f,.0076f),
            (.0107f,.0076f),(.0117f,.0086f),(.0127f,.0086f),(.0137f,.0079f)],nickel,35);
        for(int i=0;i<32;i++){
            float a=Tau*i/32;
            var u=Y*Cos(a)+Z*Sin(a);
            var n=Z*Cos(a)-Y*Sin(a);
            roller.Rod(p-X*.0106f+u*.0077f,p+X*.0106f+u*.0077f+n*.00095f,.00051f,nickel,5,false);
        }
        for(int i=-2;i<=2;i++)
            polymer.Torus(p+X*(.004f*i),X,.00803f,.00019f,0x463c36,28,4);
    }
}
