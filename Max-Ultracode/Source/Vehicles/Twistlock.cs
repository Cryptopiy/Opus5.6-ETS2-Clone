using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    // Each of the three outer faces of the corner casting has its own opening.
    // The top aperture accepts a spreader, the bottom one accepts the twistlock.
    static void CastSocket(Model m,Vector3 c,int i,int j,int d)
    {
        const float u=.081f,v=.059f,w=.089f;
        Surface steel=m["containersteel"];
        var ox=X*i;var oy=Y*j;var oz=Z*d;
        SocketFace(c+ox*u,oz,oy,ox,w,v,.038f,.031f);
        SocketFace(c+oz*w,ox,oy,oz,u,v,.026f,.04f);
        SocketFace(c+oy*v,oz,ox,oy,w,u,.063f,.034f);
        Back(c-ox*u,oz,oy,ox,w,v);
        Back(c-oy*v,oz,ox,oy,w,u);
        Back(c-oz*w,ox,oy,oz,u,v);
        for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)for(int k=-1;k<=1;k+=2){
            var p=c+V(a*(u-.009f),b*(v-.009f),k*(w-.009f));
            steel.Round(p,V(.0173f,.0173f,.0173f),.006f,0xeff605,2);
        }

        void Back(Vector3 p,Vector3 r,Vector3 t,Vector3 normal,float x,float y)
        {
            var die=new Die(p,r,t,-normal);
            die.Stop(steel,Die.Rectangle(-x,-y,x,y),.002f,0,.006f,.009f,0xdcdc06,3);
            m["tow_iron"].Rect(p+normal*.01f,r*(2*x-.008f),t*(2*y-.008f),0x2d2621,normal);
        }
        void SocketFace(Vector3 p,Vector3 r,Vector3 t,Vector3 normal,float x,float y,float a,float b)
        {
            var die=new Die(p,r,t,normal);
            var border=Die.Rectangle(-x,-y,x,y);
            var slot=Die.Rectangle(-a,-b,a,b);
            var radius=Min(a,b)*.811f;
            die.Roll(steel,border,0xf5eb02,[(0,-.013f,.009f),(.001f,-.004f,.008f),(.005f,0,.008f)],5);
            var outside=die.Loop(border,.005f,0,.008f,5);
            var inside=die.Loop(slot,0,0,radius,5);
            for(int q=0;q<outside.Length;q++){
                int next=(q+1)%outside.Length;
                steel.Quad(outside[q],outside[next],inside[next],inside[q],0xefe001,normal);
            }
            die.Roll(steel,slot,0xf2f402,[(0,0,radius),(.003f,-.003f,radius-.003f),(.004f,-.006f,radius-.005f)],5);
            die.Roll(m["tow_iron"],slot,0x5c4832,[(.004f,-.006f,radius-.005f),
                (.004f,-.019f,radius-.005f),(.002f,-.021f,radius-.004f)],5);
            var inner=die.Loop(slot,.002f,-.021f,radius-.004f,5);
            var outer=die.Loop(border,.005f,-.021f,.005f,5);
            for(int q=0;q<outer.Length;q++){
                int next=(q+1)%outer.Length;
                m["tow_iron"].Quad(outer[q],outer[next],inner[next],inner[q],0x352e24,-normal);
            }
        }
    }

    static void Twistlock(Model m,Vector3 p,int i,int d)
    {
        Surface cast=m["exposed"],rib=m["enclosure"],zinc=m["exposed"],hub=m["alloy"];
        Vector3 n=X*i,f=Z*d;
        var support=p-Y*.098f;
        m["deck"].Round(support-n*.361f,V(.757f,.104f,.191f),.011f,0x4d5053,2);
        cast.Round(support,V(.207f,.132f,.214f),.008f,0x4e5050,2);
        cast.Round(p-Y*.026f,V(.192f,.051f,.209f),.011f,0x787263,3);
        rib.Round(p-Y*.008f,V(.181f,.012f,.177f),.004f,0x393631,2);
        cast.Lathe(p,Y,[(-.024f,.062f),(-.012f,.062f),(-.004f,.057f),(.002f,.044f),(.01f,.041f),
            (.015f,.029f),(.039f,.028f),(.044f,.031f),(.055f,.029f)],0x888170,12);
        zinc.Round(p+Y*.05f,V(.108f,.031f,.045f),.009f,0x8c8677,2,RY(.226f*i*d));
        var bracket=support+n*.102f;
        zinc.Round(bracket,V(.023f,.126f,.261f),.009f,0x7d7a71,2);
        rib.Round(bracket+n*.014f,V(.027f,.084f,.126f),.009f,0x292a26,2);
        var shaft=bracket+n*.034f;
        cast.Rod(bracket+n*.014f,shaft+n*.009f,.037f,0x696759,13);
        hub.Disk(shaft+n*.018f,n,.027f,0x7a776c,12);
        cast.Round(shaft-f*.091f,V(.029f,.037f,.231f),.008f,0x89857a,2);
        zinc.Round(shaft-f*.157f,V(.035f,.052f,.119f),.009f,0x827c6c,2);
        Rivet(m,shaft-f*.18f+n*.019f,n,.009f,0x747163);
        Rivet(m,bracket+f*.092f+n*.014f,n,.011f,0x747369);
        var pin=shaft+n*.014f;
        cast.Rod(pin,pin+n*.026f,.008f,0x4e5050,9);
        for(int h=0;h<5;h++)hub.Torus(pin+n*(.004f*h+.003f),n,.01f,.0019f,0x9b978c,10,5);
        hub.Torus(pin+n*.023f-Y*.022f,f,.026f,.0028f,0x89877e,17,5);
        var warning=p-f*.353f-Y*.166f+n*.105f;
        cast.Round(warning-n*.031f,V(.061f,.081f,.181f),.011f,0x444744,2);
        Marker(m,warning+n*.009f,i);
    }
}
