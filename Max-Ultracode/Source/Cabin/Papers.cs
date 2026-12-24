using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    void WaybillClip(Model m,Vector3 p)
    {
        Model g=new();
        var board=g["keycap"];var steel=g["cabmetal"];var page=g["suit"];
        var paper=g["documents"];
        board.Round(Y*.0043f,V(.319f,.0086f,.214f),.0042f,0x263e59,4);
        for(int j=0;j<6;j++){
            var mid=Y*(.0091f+.00054f*j);
            var tilt=RY(.009f*.99f*(j%3-1));
            page.Box(mid,V(.298f,.00064f,.203f),j%2==1?0xe5dfcfu:0xbbaf9fu,tilt);
        }
        paper.Rect(Y*.01236f,-Z*.202f,-X*.295f,White,Y,.497f,.697f,new(.001f,.001f));
        var clamp=V(.132f,.014f,0);
        steel.Round(clamp,V(.044f,.0036f,.109f),.0017f,0x97928a,4);
        foreach(int j in new[]{-1,1}){
            var rivet=clamp+V(.011f,.002f,j*.044f);
            steel.Disk(rivet,Y,.005f,0x626461,24);
            steel.Torus(rivet,Y,.003f,.00084f,0xcdcaba,20,7);
            steel.Rod(clamp+V(-.007f,.004f,j*.033f),clamp+V(-.007f,.009f,j*.033f),.0048f,0xabaaa4,12);
        }
        steel.Rod(clamp+V(-.007f,.008f,.041f),clamp+V(-.007f,.008f,-.041f),.0025f,0xdbdad2,18);
        for(int k=-13;k<=13;k++)
            steel.Torus(clamp+V(-.007f,.008f,k*.0018f),Z,.0033f,.00087f,0xadaea9,12,5);
        var hook=clamp-X*.014f;
        steel.Tube([hook+V(.006f,.009f,-.036f),hook+V(-.016f,.007f,-.046f),hook+V(-.024f,.001f,-.045f),
            hook+V(-.025f,.001f,.045f),hook+V(-.016f,.007f,.046f),hook+V(.006f,.009f,.036f)],.00189f,0xd3cfc6,10,true);
        steel.Tube([hook+V(.008f,.007f,-.031f),hook+V(.013f,.019f,-.024f),hook+V(.021f,.026f,-.015f),
            hook+V(.021f,.026f,.015f),hook+V(.013f,.019f,.024f),hook+V(.008f,.007f,.031f)],.0013f,0xe3e0d9,9,true);
        var pos=V(-.043f,.0189f,.047f);
        var f=RY(-.187f)*X;
        steel.Lathe(pos,f,[(-.073f,.0006f),(-.07f,.0012f),(-.067f,.0014f),(-.052f,.005f),(-.046f,.005f),(-.044f,.0049f)],0xb8b8b2,22);
        board.Rod(pos-f*.046f,pos+f*.065f,.0054f,0x112f5c,28);
        steel.Rod(pos+f*.062f,pos+f*.073f,.0057f,0xa7a29a,26,true,.0048f);
        steel.Rod(pos+f*.073f,pos+f*.079f,.003f,0x736d69,21);
        steel.Tube([pos+f*.07f,pos+f*.069f+Y*.006f,pos+f*.066f+Y*.007f,pos+f*.024f+Y*.007f,pos+f*.022f+Y*.0053f],.00145f,0xdbd6c9,7);
        foreach(float d in new[]{-.041f,-.038f,.016f,.022f})steel.Torus(pos+f*d,f,.00545f,.00061f,0xd8d1b4,21,5);
        m.Add(g,p,RY(-.088f));
    }

    void Folded(Model m,Vector3 p)
    {
        var paper=m["suit"];var print=m["documents"];
        var b=RY(-.115f);
        for(int page=0;page<=4;page++){
            var angle=b*RY((page%3-1)*.0251f);
            int nx=54,ny=22;
            float w=.268f;
            float d=.189f;
            // Creased sections spring open unevenly at the edge facing the driver.
            var s=page==4?print:paper;
            Vector3 Node(float u,float v)
            {
                float creases=Abs(Sin(u*PI*3));
                float curl=(.0007f+.0035f*page*.25f)*Pow(Abs(2*v-1),3);
                float y=.001f+.00109f*page+(.0027f+.0012f*page)*creases+
                    (.00087f*Sin(v*15+u*5)+.00126f*Sin(u*21+.15f*page))*v+curl;
                return p+angle*V(w*(u-.5f),y,d*(v-.5f));
            }
            for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
                float u=i/(float)nx,v=j/(float)ny;
                var n=(Node(u,v+.012f)-Node(u,v-.012f)).Cross(Node(u+.005f,v)-Node(u-.005f,v)).Normalized();
                int k=s.Vert(Node(u,v),n,new((1032+1008*u)/2048,(9+766*v)/2048),
                    page==4?0xfffaeeu:page%2==1?0xc1aa8bu:0xe9dbc1u);
                if(i>0&&j>0)s.SmartGrid(k-nx-2,k-nx-1,k,k-1);
                if(j==ny&&i>0)paper.Rod(Node(u,v),Node(u-1f/nx,v),.00046f,0xe3cb9c,5,false);
            }
        }
    }

    void Receipts(Model m,Vector3 p)
    {
        for(int t=0;t<3;t++){
            var angle=RY(-.53f+.29f*t);
            var mid=p+V((t-1)*.012f,.0022f+.0024f*t,.003f*(t-1));
            var face=m["documents"];
            Vector3 N(float u,float v)
            {
                float bend=Pow(Abs(u*2-1),3)*(.0084f+.0026f*Sin(7*v+t*.31f));
                float y=.001f+.00088f*Sin(u*19)+.00085f*Cos((v+u)*12)+bend;
                return mid+angle*V((u-.5f)*.155f,y,(v-.5f)*.076f);
            }
            for(int j=0;j<=12;j++)for(int i=0;i<=41;i++){
                float u=i/41f,v=j/12f;
                var n=(N(u,v+.04f)-N(u,v-.04f)).Cross(N(u+.02f,v)-N(u-.02f,v)).Normalized();
                int k=face.Vert(N(u,v),n,new((1044+331*t+v*310)/2048,(808+u*716)/2048),0xeedbc0);
                if(i>0&&j>0)face.SmartGrid(k-43,k-42,k,k-1);
                if(j==12&&i>0)m["suit"].Rod(N(u,v),N(u-1f/41,v),.00055f,0xd3b489,4,false);
            }
        }
    }
}
