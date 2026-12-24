using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static System.MathF;

namespace Kammweg;
public static partial class Cattle
{
    static void Auditory(Surface a,int side)
    {
        int begin=a.Count;
        var ear=V(1.115f,1.552f,side*.13f);
        const int steps=14,sides=16;
        Vector3 Edge(float t,float phi){
            float fold=Sin(phi);
            float sail=Pow(Max(.018f,Sin(PI*t)),.637f);
            float size=.024f*(1-t)+.066f*sail;
            float cup=-.049f*sail*(1-fold*fold);
            float x=.029f*Cos(phi)*sail+cup;
            float y=fold*size;
            return ear+V(x-.135f*y-.227f*t*t+.196f*t*t*t,y+.049f*sail-.014f*t,t*.243f*side);
        }
        var move=new Surface();
        for(int j=0;j<=steps;j++){
            float r=j/(float)steps;
            for(int i=0;i<sides;i++){
                float f=Tau*i/sides;
                var pos=Edge(r,f);
                var normal=V(Cos(f),Sin(f),(.1f+r*r)*side).Normalized();
                uint brown=Blend(0x7d432b,0xcd8963,S(.11f,.86f,r));
                if(Cos(f)<.437f)brown=Blend(0x7b3d21,0xae6034,r);
                move.Vert(pos,normal,new(r,f),brown);
            }
            if(j==0)continue;
            for(int i=0;i<sides;i++){
                int k=j*sides+i,q=j*sides+(i+1)%sides;
                move.SmartGrid(k-sides,q-sides,q,k);
            }
        }
        int last=move.Count-sides;
        for(int j=1;j<sides-1;j++){
            int b=last+j;
            if(side>0)move.Tri(last,b,b+1);else move.Tri(last,b+1,b);
        }
        move.SmoothNormals();
        a.Append(move,Transform3D.Identity,Colors.White);
        var r0=new Dice(side+363011);
        for(int j=0;j<147;j++){
            float u=r0.Range(.178f,.996f);
            float f=(j%2==1?-1:1)*r0.Range(.6f,1.73f);
            float len=r0.Range(.014f,.039f);
            var p=Edge(u,f);
            var dir=V(.39f,-.41f+.377f*Sin(f),side*.764f);
            var w=V(0,.0018f,.001f);
            a.FlatTri(p-w,p+w,p+dir*len,Blend(0x985434,0xd19b63,r0.Next()),dir.Normalized());
        }
        Label(a,begin,1,7);
        begin=a.Count;
        var tag=Edge(.692f,-.62f)+X*.049f-Y*.031f;
        var tilt=RY(.22f*side)*RX(-.171f*side);
        a.Round(tag+Y*.023f,V(.004f,.041f,.018f),.0014f,0xcb8929,1,tilt);
        a.Round(tag-Y*.009f,V(.005f,.048f,.061f),.002f,0xda9c26,1,tilt);
        a.Rod(tag+Y*.033f-X*.022f,tag+Y*.033f+X*.014f,.007f,0x966737,8);
        for(int j=0;j<6;j++){
            var p=tag+tilt*V(.003f,-.011f,.007f*(j-2.5f));
            a.Box(p,V(.001f,.012f,.002f),0x6d4526,tilt);
            a.Box(p+tilt*V(0,.0036f,.0014f),V(.001f,.0024f,.0047f),0x704126,tilt);
        }
        Label(a,begin,1,8);
    }
    static void Bell(Surface a)
    {
        const int steps=68;
        int begin=a.Count;
        // The underside comes forward to clear the dewlap. Two edges and a grain
        // change run along the grain side of the leather, with a riveted buckle.
        Vector3 Pin(float t,float offset,float lift=0){
            float u=Cos(t),v=Sin(t);
            float x=.978f+offset-u*.033f;
            float up=.248f+.004f*v+.009f*u;
            float w=.151f+.013f*v*v-.41f*offset;
            return V(x,1.314f+.593f*offset+(up+lift)*u,(w+lift)*v);
        }
        for(int k=0;k<steps;k++){
            float t=k*Tau/steps,next=(k+1)*Tau/steps;
            var n=V(-.17f,Cos(t),Sin(t)).Normalized();
            a.Quad(Pin(t,-.033f),Pin(t,.033f),Pin(next,.033f),Pin(next,-.033f),0x72412d,n);
            for(int l=-1;l<=1;l+=2){
                a.Rod(Pin(t,.032f*l),Pin(next,.032f*l),.0042f,0x4a2d21,6,false);
                if(k%2==0)a.Rod(Pin(t,.026f*l,.002f),Pin(next,.026f*l,.002f),.0014f,0xab8763,4,false);
            }
            if(k%8==4)a.Rod(Pin(t,0,.001f),Pin(t,0,.007f),.008f,0xa1825c,9);
        }
        for(int side=-1;side<=1;side+=2){
            float t=1.987f*side;
            var ring=new[]{Pin(t-.11f,-.041f,.009f),Pin(t-.11f,.041f,.009f),
                Pin(t+.11f,.041f,.009f),Pin(t+.11f,-.041f,.009f),Pin(t-.11f,-.041f,.009f)};
            a.Tube(ring,.0051f,0xa48c66,8);
            a.Rod(Pin(t-.128f,0,.011f),Pin(t+.116f,0,.014f),.003f,0x958459,6);
        }
        Label(a,begin,1,11);
        begin=a.Count;
        Vector3 anchor=Pin(PI,0);
        a.Torus(anchor-Y*.021f,X,.032f,.006f,0x887044,19,7);
        var hub=anchor-Y*.062f;
        a.Lathe(hub,-Y,[(-.013f,.012f),(-.009f,.034f),(.014f,.059f),(.062f,.063f),
            (.084f,.076f),(.093f,.079f),(.097f,.075f),(.095f,.071f),(.021f,.046f)],0xcd9d57,23);
        a.Torus(hub-Y*.073f,Y,.07f,.0026f,0x966926,21,6);
        a.Rod(hub,hub-Y*.101f,.009f,0x835727,7);
        a.Ellipsoid(hub-Y*.096f,V(.019f,.027f,.019f),0x644025,9,6);
        Label(a,begin,1,4);
    }
}
