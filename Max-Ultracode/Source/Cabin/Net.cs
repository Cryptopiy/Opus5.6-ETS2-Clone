using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{

    // Stretched rope, two end hooks and the objects retained behind the mesh.
    // The top cord sags in the middle. Diagonals cross on opposite faces.
    void Webbing(Model m,Vector3 c,float width,float height)
    {
        var rim=m["machined"];var key=m["keycap"];var cord=m["suit"];
        var die=new Die(c,X,Y,Z);
        var contour=Card(width,height);
        Press(rim,die,contour,.037f,0x514f49,[(0,-.071f),(.001f,-.004f),(.003f,.006f),
            (.006f,.009f),(.012f,.008f),(.015f,.005f),(.019f,-.003f),(.021f,-.013f)]);
        Press(key,die,contour,.037f,0x101213,[(.019f,-.005f),(.021f,-.022f),(.021f,-.073f)],true,9);
        float span=width-.027f;
        Vector3 Grid(float f,float v){
            float mild=1-Pow(2*f-1,2);
            return c+V((f-.5f)*span,Lerp(-height*.5f+.009f,height*.36f-.053f*mild,v),.006f+.008f*mild+.024f*v*mild);
        }
        var top=new Vector3[51];
        for(int i=0;i<top.Length;i++)top[i]=Grid(i*.02f,1);
        key.Tube(top,.0053f,0x191819,9);
        int n=(int)Round(span/.061f);
        for(int dir=-1;dir<=1;dir+=2)for(int j=-4;j<=n+4;j++){
            Vector3 last=default;
            for(int k=0;k<=9;k++){
                float f=Sat((j+dir*(k*.301f))/n);
                var p=Grid(f,k/9f)+Z*(dir*.0018f);
                if(last!=default&&last.X!=p.X)cord.Rod(last,p,.0023f,0x302b26,6,false);
                last=p;
            }
        }
        foreach(var pos in new[]{top[0],top[^1]})Grub(m,pos,.0087f,1.9f);
        var book=c+X*(width*-.208f)-Y*.002f-Z*.028f;
        for(int j=0;j<3;j++){
            var mid=book+X*(.143f*j)+Z*(j*.007f);
            var tilt=RZ(-.145f+j*.094f);
            var part=j==2?m["nappa"]:cord;
            part.Round(mid,V(.148f,.162f,.017f),.006f,j==0?0xc2a987u:j==1?0x273b4bu:0x44332bu,3,tilt);
            if(j==1){
                Border(rim,mid+Z*.009f,.131f,.149f,.012f,0xa48d61,[(0,-.004f),(.001f,.002f),(.003f,.002f),(.004f,-.001f)],tilt);
                for(int k=-2;k<=2;k++)
                    rim.Box(mid+Z*.01f+tilt.Y*k*.005f,V(.061f+.004f*k,.0019f,.001f),0xd6c696,tilt);
                for(int k=-7;k<=7;k++)
                    rim.Torus(mid+tilt*V(-.069f,k*.0097f,.002f),tilt.Y,.012f,.0009f,0xb4a995,12,5);
            }else if(j==0){
                m["documents"].Rect(mid+Z*.0098f,tilt.X*.132f,-tilt.Y*.143f,0xffefd8,Z,.271f,.317f,new(.584f,.006f));
            }
        }
        var flashlight=c+V(width*.391f,.0f,-.023f);
        var d=RZ(-.602f).Y;
        key.Rod(flashlight-d*.108f,flashlight+d*.068f,.026f,0x151719,23);
        rim.Lathe(flashlight,d,[(.02f,.025f),(.052f,.029f),(.063f,.037f),(.094f,.038f),
            (.099f,.034f),(.097f,.026f),(.084f,.007f)],0xac9f87,29);
        for(int i=-4;i<=3;i++)
            rim.Torus(flashlight-d*(.014f+.009f*i),d,.025f,.0018f,0x494945,18,6);
        for(int k=-1;k<=1;k+=2){
            var roll=c+V(width*(k<0?-.387f:.238f),-.022f,-.022f);
            var r=RZ(k*.226f);
            cord.Round(roll,V(.168f,.122f,.073f),.036f,k<0?0x2d3031u:0x69543e,5,r);
            for(int j=0;j<3;j++)
                cord.Round(roll+r*V(0,.022f*j-.021f,.034f),V(.156f,.008f,.009f),.003f,k<0?0xce933cu:0x896a48u,3,r);
            if(k>0)for(int j=0;j<4;j++){
                var p=roll+r*V(-.061f+.023f*j,-.006f,.036f);
                m["milled"].Round(p,V(.0256f,.088f-.008f*j,.026f),.012f,0x966437,5,r*RX(-.275f));
            }
        }
    }

}
