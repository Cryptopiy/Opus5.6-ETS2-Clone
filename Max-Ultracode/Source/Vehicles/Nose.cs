using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class VehicleArt
{
    /// <summary>Separate nose assembly so mounts and panels can fail in the filmed impact.</summary>
    public static Model FrontModules(TruckSpec t,Garage spec)
    {
        Model m=new();
        float f=-t.Tip;
        var body=m["coach"];var gaps=m["black"];var trim=m["ribs"];var metal=m["chrome"];
        bool a=spec.Tractor==Tractor.Veldra,b=spec.Tractor==Tractor.Rovant,c=spec.Tractor==Tractor.Brannar;
        float belt=c?1.779f:b?1.819f:1.877f;
        Pressings(m,t,spec.Tractor);
        // Distinct grille treatments. Every slat has a front edge, a top and a return.
        if(a){
            Blade(trim,.257f,1.733f,.474f,.942f,f-.088f,.063f,0x272b2e,.0f,.017f,.108f);
            Blade(m["grille"],.339f,1.689f,.412f,.856f,f-.103f,.061f,0x323539,.007f,.012f,.026f);
            for(int j=0;j<7;j++){
                float h=.431f+j*.186f;
                float lo=.459f+.0582f*j;
                Blade(trim,h,h+.052f,lo,lo+.018f,f-.165f,.071f,0x414549,.037f,.0f,.062f);
                Blade(m["alloy"],h+.052f,h+.065f,lo+.015f,lo+.02f,f-.164f,.071f,0x777e81,.0f,.017f,.048f);
                Blade(gaps,h-.01f,h+.014f,lo,lo+.01f,f-.13f,.069f,0x101112,.016f,-.004f,.041f);
            }
            Blade(gaps,1.704f,belt,.914f,1.008f,f-.105f,.069f,0x26292a,.0f,.051f,.139f);
            for(int side=-1;side<=1;side+=2){
                var points=new Vector3[5];
                for(int i=0;i<5;i++){
                    float v=i*.25f;
                    float x=.443f+.443f*v;
                    points[i]=V(x*side,Lerp(.306f,1.709f,v),f-.17f+.064f*x*x);
                }
                metal.Tube(points,.027f,0xccccbf,12);
                for(int j=0;j<4;j++){
                    body.Beam(points[j]+X*side*.065f+Z*.057f,points[j+1]+X*side*.065f+Z*.057f,.136f,.088f,White,Z);
                    metal.Beam(points[j]+X*side*.024f,points[j+1]+X*side*.024f,.024f,.053f,0xbfbfb8,Z);
                }
            }
        }
        else if(b){
            Blade(trim,.255f,1.689f,.488f,.864f,f-.087f,.073f,0x26292a,0,.011f,.084f);
            Blade(m["grille"],.353f,1.657f,.462f,.839f,f-.105f,.068f,0x434545,.01f,.012f,.029f);
            for(int j=0;j<5;j++){
                float y=.601f+j*.206f;
                float lo=.633f+j*.053f;
                Blade(body,y,y+.092f,lo,lo+.088f,f-.152f,.073f,White,.037f,0,.081f);
                Blade(body,y+.092f,y+.121f,lo+.088f,lo+.076f,f-.152f,.073f,White,0,.033f,.052f);
            }
            Blade(body,1.606f,belt,.826f,.961f,f-.121f,.063f,White,.004f,.041f,.136f);
            Blade(metal,1.633f,1.655f,.807f,.867f,f-.134f,.073f,0xbbbbbb);
            Blade(m["alloy"],.438f,.46f,.553f,.57f,f-.128f,.071f,0x939390);
        }
        else{
            Blade(m["poly"],.363f,1.603f,.625f,.772f,f-.107f,.037f,0x343536,0,.014f,.11f);
            Blade(m["grille"],.427f,1.539f,.57f,.696f,f-.128f,.042f,0x414345,.011f,.015f,.075f);
            Blade(body,1.559f,belt,.789f,1.013f,f-.136f,.043f,White,.021f,.057f,.17f);
            Blade(metal,1.546f,1.591f,.805f,.884f,f-.171f,.042f,0xe7e2db,0,.018f);
            Blade(m["drl"],1.563f,1.588f,.796f,.83f,f-.184f,.042f,0xf0f0d7);
            for(int i=0;i<5;i++){
                float y=.561f+i*.193f;
                Blade(gaps,y,y+.047f,.595f+.026f*i,.598f+.026f*i,f-.181f,.041f,0x242628,.037f);
                Blade(trim,y+.047f,y+.066f,.598f+.026f*i,.602f+.026f*i,f-.181f,.041f,0x4c5051,0,.031f);
            }
            for(int i=-1;i<=1;i+=2){
                var edge=V(i*.713f,1.536f,f-.107f);
                trim.Beam(edge,V(i*.595f,.411f,f-.114f),.078f,.082f,0x25282b,Z);
            }
        }
        float wordY=belt-.088f;
        float rake=a?.051f/(belt-1.704f):b?.037f/(belt-1.606f):.036f/(belt-1.559f);
        float wordZ=f+(a?-.054f:b?-.08f:-.079f)-rake*.088f;
        Emblem(m,(int)spec.Tractor,V(0,wordY,wordZ-.0016f),-X,a?.068f:b?.065f:.062f,a?.069f:b?.063f:.043f,rake);
        Blade(trim,.246f,.419f,.356f,.368f,f-.143f,.026f,0x151819);
        Plate(m,(int)spec.Tractor,V(0,.334f,f-.163f),RY(PI));
        for(int i=-1;i<=1;i+=2){
            Optics(m,i,f,spec.Tractor);
        }
        if(spec.Bar)Bullbar(m,f,b);
        return m;
    }
    static void Bullbar(Model m,float f,bool compact)
    {
        float width=compact?.62f:1.044f;
        float h=compact?.741f:1.136f;
        var metal=m["chrome"];
        float z=f-.271f;
        metal.Tube([V(-width,.244f,z+.115f),V(-width,.298f,z),V(-width+.055f,h-.069f,z),V(-width+.103f,h-.014f,z),
            V(-width+.193f,h,z-.021f),V(width-.193f,h,z-.021f),V(width-.103f,h-.014f,z),V(width-.055f,h-.069f,z),
            V(width,.298f,z),V(width,.244f,z+.115f)],.041f,0xd1cdc0,12,true);
        metal.Rod(V(-width,.242f,z),V(width,.242f,z),.036f,0xb7b9b6,12);
        metal.Rod(V(-width+.02f,.522f,z),V(width-.02f,.522f,z),.032f,0xb7b9b6,12);
        for(int i=-1;i<=1;i+=2){
            m["steel"].Box(V(i*.428f,.245f,f-.14f),V(.071f,.072f,.329f),0x343537);
            if(!compact)metal.Beam(V(i*.61f,.247f,z),V(i*.67f,h,z),.058f,.07f,0xbbbbb7,Z);
        }
    }
}
