using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Fabricated steel escape stairs at A-17. All local elevations are measured
    // above the slab under the wall, uprights land on independent base plates.
    static void YardStair(Model mass,Model near,Transform3D site,Piece zone,float s)
    {
        float x=-28.3f;
        const int steps=21;
        const float h=.183f,z=.264f;
        float rise=steps*h,run=steps*z;
        var rail=near["galva"];var steel=mass["freshsteel"];var dark=mass["iron"];
        var tint=near["signal"];var mesh=near["palisade"];
        var deck=V(x,rise-.086f,1.131f);
        steel.Box(deck,V(2.518f,.152f,2.139f),0x6a7074);
        var foot=V(x-1.231f-run,.018f,1.339f);
        var tail=foot+V(run,rise,0);
        const uint stock=0x757b7b;
        void Profile(Vector3 a,Vector3 b){
            steel.Beam(a,b,.12f,.133f,stock);
            for(int i=-1;i<=1;i+=2)
                rail.Beam(a+Y*(.077f*i),b+Y*(.077f*i),.171f,.021f,0x939183);
        }
        void Post(Vector3 at){
            steel.Box(at-Y*.076f,V(.294f,.116f,.317f),0x5e5952);
            dark.Box(at-Y*.129f,V(.351f,.059f,.367f),0x57534b);
            steel.Box(at+Y*1.751f,V(.126f,3.737f,.162f),0x969493);
            rail.Box(at+Y*1.767f,V(.213f,3.779f,.038f),0x7f7d73);
        }
        for(int i=-1;i<=1;i+=2){
            float d=i*.602f;
            Profile(foot+Z*d-Y*.063f,tail+Z*d-Y*.063f);
            var prior=foot+Z*d+Y*1.218f;
            for(int j=0;j<=7;j++){
                var baseAt=foot+V(z*3*j,h*3*j,d);
                var high=baseAt+Y*1.218f;
                rail.Rod(baseAt,high,.026f,0x6c7070,8);
                if(j>0){
                    rail.Rod(prior,high,.031f,0x8e9291,9);
                    rail.Rod(prior-Y*.52f,high-Y*.52f,.021f,0x74746b,7);
                }
                prior=high;
            }
            var bottom=deck+X*(i*1.095f);
            for(int j=-1;j<=1;j+=2){
                var edge=V(bottom.X,.162f,deck.Z+j*.891f);
                Post(edge);
                dark.Box(edge+Y*.788f,V(.157f,.135f,.191f),0x524e46);
                tint.Box(edge+Y*.478f,V(.156f,.452f,.185f),0xeab92d);
            }
            steel.Beam(bottom-Z*.922f,bottom+Z*.922f,.233f,.27f,0x595c5c);
            steel.Beam(bottom-Y*.083f+Z*.81f,bottom-Y*2.293f-Z*.815f,.076f,.11f,0x7c7b74);
        }
        for(int j=0;j<steps;j++){
            var mid=foot+V((j+.5f)*z,(j+1)*h-.051f,0);
            dark.Box(mid,V(z-.013f,.058f,1.165f),0x4c4941);
            rail.Box(mid-X*.118f,V(.039f,.081f,1.174f),0x8e9086);
            for(int k=-4;k<=4;k++)rail.Box(mid+X*(k*.0263f)+Y*.035f,V(.009f,.017f,1.11f),0x6e6352);
            if(j is 0 or 20)tint.Box(mid-X*.149f,V(.025f,.075f,1.15f),0xeea530);
        }
        for(int j=-1;j<=1;j++){
            var a=V(x+j*1.17f,rise,2.067f);
            rail.Rod(a,a+Y*1.15f,.033f,0x686b67,8);
            for(int k=0;k<2;k++){
                var tip=a+Y*(1.138f-.513f*k);
                if(j<1)rail.Rod(tip,tip+X*1.181f,k==0?.036f:.026f,0x877e6b,8);
                if(j==1)rail.Rod(tip,tip-Z*1.953f,.032f,0x827a69,8);
            }
        }
        mesh.Rect(V(x,rise+.524f,2.069f),X*2.313f,-Y*.927f,White,Z,2.313f,.927f);
        var jamb=V(x,rise+1.228f,.148f);
        dark.Box(jamb,V(1.447f,2.472f,.232f),0x544e42);
        mass["hatch"].Box(jamb+Z*.102f,V(1.306f,2.36f,.134f),0xada894);
        mass["window"].Box(jamb+Z*.169f+Y*.395f,V(.897f,.897f,.079f),0x576473);
        rail.Tube([jamb+V(.453f,.018f,.143f),jamb+V(.453f,.018f,.297f),jamb+V(.19f,.018f,.297f)],.027f,0x8b8680,9);
        Port.Notice(near,13,jamb+V(0,-.469f,.183f),X*.911f,Y*.45f);
        var lamp=jamb+V(0,1.62f,.34f);
        steel.Box(lamp,V(1.034f,.242f,.637f),0x686d6b);
        near["street_lamp"].Box(lamp-Y*.144f,V(.881f,.083f,.49f),0xffcf82);
        zone.Porches.Add(new(s,site*(lamp+Z*.637f-Y*.423f),0xffd69a,2.733f,7.99f));
    }
}
