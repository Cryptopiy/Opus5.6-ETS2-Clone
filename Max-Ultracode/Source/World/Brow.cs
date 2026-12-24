using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static System.MathF;

namespace Kammweg;
public static partial class Cattle
{
    static void Muzzle(Surface a)
    {
        int begin=a.Count;
        for(int side=-1;side<=1;side+=2){
            float sign=side;
            var r=new Dice(43662+side);
            for(int i=0;i<28;i++){
                var from=V(r.Range(1.549f,1.639f),r.Range(1.142f,1.208f),.112f*sign);
                var to=from+V(r.Range(.02f,.075f),r.Range(-.048f,.031f),.054f*sign);
                a.Rod(from,to,.00079f,0xd9ccb5,4,false,.00015f);
            }
        }
        Label(a,begin,1,6);

    }
    static void Horn(Surface a,int side)
    {
        var root=V(1.141f,1.643f,.096f*side);
        const int steps=23,sides=13;
        int begin=a.Count;
        Vector3 Neck(float t)=>root+V(.041f*t*t-.014f*Sin(t*PI),.075f*t+.114f*t*t*t,(.226f*t-.069f*t*t*t)*side);
        for(int i=0;i<=steps;i++){
            float r=i/(float)steps;
            var at=Neck(r);
            var up=(Neck(r+.01f)-Neck(r-.01f)).Normalized();
            float rad=.0418f*(1-.459f*r-.501f*Pow(r,15))+.0015f*Sin(76*r)*(1-r);
            uint tone=Blend(0xcbbc98,0x684d34,S(.543f,.996f,r));
            tone=Blend(0xb59878,tone,.23f+.71f*S(.1f,.49f,r));
            float ring=r<.32f&&i%2==0?.741f:1;
            var tangent=up.Cross(X).Normalized();
            for(int j=0;j<sides;j++){
                var n=tangent.Rotated(up,Tau*j/sides);
                a.Vert(at+n*rad,n,new(r,0),Tint(tone,ring));
            }
            if(i==0)continue;
            for(int j=0;j<sides;j++){
                int k=begin+i*sides+j,u=begin+i*sides+(j+1)%sides;
                a.SmartGrid(k-sides,u-sides,u,k);
            }
        }
        Label(a,begin,1,0);
    }

    static void Eye(Surface a,int side)
    {
        int begin=a.Count;
        var pos=V(1.334f,1.487f,side*.161f);
        var tilt=RY(side*.528f)*RZ(-.056f);
        Vector3 normal=tilt.Z*side;
        Vector3 Point(float x,float y,float depth)=>pos+tilt.X*x+tilt.Y*y+normal*depth;
        a.Ellipsoid(pos,V(.042f,.033f,.026f),0x986857,15,9,tilt);
        a.Ellipsoid(Point(0,.026f,.004f),V(.048f,.017f,.016f),0xe1ccad,17,9,tilt);
        a.Ellipsoid(Point(0,-.021f,.005f),V(.049f,.016f,.017f),0xc69573,17,8,tilt);
        Label(a,begin,1,5);
        begin=a.Count;
        a.Ellipsoid(Point(0,0,.013f),V(.033f,.022f,.021f),0x51321b,18,11,tilt);
        a.Ellipsoid(Point(.003f,0,.017f),V(.029f,.019f,.019f),0x160f0c,16,10,tilt);
        a.Ellipsoid(Point(.006f,.009f,.034f),V(.005f,.0026f,.0016f),0xdad7c8,6,5,tilt);
        Label(a,begin,1,10);
        begin=a.Count;
        for(int l=-1;l<=1;l+=2){
            Vector3 prev=default;
            for(int i=0;i<=14;i++){
                float f=PI*i/14f;
                var pin=Point(.038f*Cos(f),l*(.018f*Sin(f)+.002f),.014f+Sin(f)*.016f);
                if(i>0)a.Rod(prev,pin,.0037f,l>0?0x51382eu:0xa2735au,6,false);
                prev=pin;
                if(l>0&&i>1&&i<13){
                    var tip=pin+normal*(.015f+.005f*Sin(i*1.17f))+Y*(.013f+.004f*Cos(i*2.15f));
                    a.Rod(pin,tip,.00129f,0x6e5136,4,false,.0002f);
                }
            }
        }
        Label(a,begin,1,9);
    }

    static void Forelock(Surface a)
    {
        var r=new Dice(389297);
        int begin=a.Count;
        for(int j=0;j<263;j++){
            float side=r.Range(-.129f,.126f);
            float x=r.Range(1.113f,1.267f)-.061f*Abs(side);
            float len=r.Range(.039f,.139f);
            float y=1.713f-.443f*Abs(side)-.192f*Abs(x-1.189f);
            float curl=r.Range(.013f,.04f);
            uint c=Blend(0xaa9879,0xe0d4be,r.Range(.117f,.982f));
            float w=r.Range(.0011f,.0062f);
            Vector3 t=V(x,y,side);
            for(int i=0;i<=5;i++){
                float k=i*.2f;
                var along=t+V(len*k,curl*Sin(k*PI)-.044f*k*k,side*k*.247f+.0156f*Cos(j+k*6));
                if(along.X>1.246f)along.Y-=5.1f*Pow(along.X-1.246f,2);
                var hairs=V(0,.433f*Sin(j),.876f+.343f*Cos(k*7+j))*w*(1-.942f*k);
                var normal=V(.748f*k,1,side*4).Normalized();
                int ix=a.Vert(along-hairs,normal,new(k,0),c);
                a.Vert(along+hairs,normal,new(k,1),c);
                if(i>0)a.SmartGrid(ix-2,ix-1,ix+1,ix);
            }
        }
        Label(a,begin,1,5);
    }
}
