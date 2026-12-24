using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{

    void Drapes(Model m,int side)
    {
        var fabric=m[luxury?"canvas":"suit"];
        var metal=m["cabmetal"];var pad=m["nappa"];
        float top=classic?.612f:.706f;
        Vector3 Pos(float u,float v,float stand=0){
            float a=u*Tau*8.331f+side*.77f;
            float grab=Bell(v-.57f,.061f);
            float width=.109f+.034f*S(.684f,.998f,v)+.048f*S(.451f,.621f,1-v)-.039f*grab;
            float pleat=Sin(a+v*1.253f+.04f*Sin(v*7))+.22f*Sin(2*a+.76f+v*3.13f);
            float x=center+side*(.995f+.026f*grab)+(2*u-1)*width;
            float y=Lerp(-.481f,top,v)-.019f*S(.43f,1,v)*Sin(PI*u);
            float z=.48f-stand-.023f*grab+.031f*pleat*(1-.65f*grab)
                       +.006f*Sin(13*v+2*u)-.007f*Sin(u*77+7*v);
            return V(x,y,z);
        }
        uint tint=luxury?0xa5744cu:classic?0x3e3d3cu:0x393e4bu;
        const int W=97,H=25;
        for(int j=0;j<=H;j++)for(int i=0;i<=W;i++){
            float u=i/(float)W,v=j/(float)H;
            var p=Pos(u,v);
            var n=(Pos(u,v+.002f)-Pos(u,v-.002f)).Cross(Pos(u+.00065f,v)-Pos(u-.00065f,v)).Normalized();
            float k=Sat((p.Z-.431f)*13f);
            int point=fabric.Vert(p,n,new(u*.582f,v*1.222f),Tint(tint,1.116f-.23f*k),new(1,0));
            if(i*j>0)fabric.SmartGrid(point-W-2,point-1,point,point-W-1);
        }
        var pick=Pos(.5f,.571f);var cuff=V(pick.X,pick.Y,.452f);
        pad.Round(cuff,V(.171f,.062f,.119f),.03f,leather,6);
        for(int j=-1;j<2;j+=2){
            var p=cuff+V(0,j*.025f,-.044f);
            Thread(m,p-X*.064f,p+X*.063f,seam);
        }
        var buckle=cuff+V(-.015f*side,0,-.062f);
        Border(metal,buckle,.048f,.07f,.011f,accent,[(0,-.015f),(.001f,.002f),(.002f,.004f),(.006f,.002f),(.008f,-.008f)],RY(PI));
        metal.Rod(buckle-Y*.028f,buckle+Y*.028f,.003f,accent,12);
        var track=V(center+.962f*side,top,.476f);
        metal.Rod(track-X*.187f,track+X*.187f,.0123f,accent,19);
        for(int j=0;j<7;j++){
            var p=track+V(-.116f+j*.042f,0,0);
            metal.Torus(p,X,.018f,.0026f,accent,19,6);
        }
        foreach(float n in new[]{.02f,.97f}){
            var line=new Vector3[27];
            for(int j=0;j<=26;j++)line[j]=Pos(n,j/26f,.0024f);
            fabric.Tube(line,.0031f,tint,6);
        }
    }

    void Panelled(Model g)
    {
        var cloth=g[luxury?"nappa":"suit"];
        if(luxury){
            // A diamond-stitched skin with compressed batting at the seams.
            for(int j=0;j<=98;j++)for(int i=0;i<=236;i++){
                float x=(i-118)*.009f,y=(j-49)*.009f-.106f;
                Vector3 Quilt(float x,float y){
                    float across=Abs(Sin(PI*(x*.786f+y)/.217f));
                    float back=Abs(Sin(PI*(x*.786f-y)/.217f));
                    return V(x,y,.002f+.02f*Pow(across*back,.341f));
                }
                var v=Quilt(x,y);
                var nx=Quilt(x+.001f,y)-Quilt(x-.001f,y);
                var ny=Quilt(x,y+.001f)-Quilt(x,y-.001f);
                int ix=cloth.Vert(v,nx.Cross(ny).Normalized(),new(x,y),Tint(0x986849u,.715f+v.Z*14));
                if(j*i>0)cloth.SmartGrid(ix-238,ix-237,ix,ix-1);
            }
            foreach(int sign in new[]{-1,1})for(int band=-5;band<=5;band++){
                float x0=Max(-1.048f,(.217f*band-.402f)/.786f);
                float x1=Min(1.048f,(.217f*band+.402f)/.786f);
                if(x0>x1)continue;
                Vector3 Node(float x)=>V(x,sign*(.217f*band-.786f*x),.009f);
                Thread(g,Node(x0),Node(x1),0xb5906d,.009f,.0009f);
            }
        }else if(classic){
            var steel=g["machined"];
            for(int i=-2;i<=2;i++){
                var p=V(.424f*i,-.063f,.002f);
                cloth.Round(p,V(.42f,.899f,.034f),.014f,0x35312e,4);
                foreach(int j in new[]{-1,1})
                    foreach(int h in new[]{-1,1})Grub(g,p+V(.192f*j,.284f*h,.017f),.0077f,i+.862f*j);
            }
        }else{
            for(int j=0;j<4;j++)for(int i=-1;i<=1;i++){
                var c=V(i*.535f,j*.202f-.326f,0);
                float w=i==0?.279f:.786f;
                cloth.Round(c,V(w,.201f,.063f),.029f,0x393c42,5);
                Thread(g,c+V(-w*.5f+.027f,.081f,.0315f),c+V(w*.5f-.027f,.081f,.0315f),0x6a6b69,.007f);
            }
        }
    }

}
