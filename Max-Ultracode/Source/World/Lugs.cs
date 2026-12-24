using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

using static Kammweg.VehicleArt;
namespace Kammweg;

public static partial class Fieldwork
{
    internal static readonly float[] Radii=[.797f,1.016f,.567f];
    internal const float Span=2.946f;
    const uint Olive=0x5c7424,Lime=0x839d39,Framer=0x28292b,Sash=0x191b1d,Slate=0x4a4b4d;
    // Raised lugs follow the toroidal casing. Their high central spine
    // sweeps towards the rear, changing direction at the inner shoulder.
    internal static Model Tyre(int kind,bool close)
    {
        Model kit=new();
        var tread=kit["dirtTyre"];var hub=kit["enamel"];var wheel=kit["iron"];
        float size=Radii[kind],h=kind==1?.321f:kind==0?.263f:.21f;
        float rim=size*(kind==2?.501f:.565f);
        float land=size-(kind==2?.024f:.079f);
        if(!close){
            tread.Lathe(default,X,[
              (-h*.9f,rim-.036f),(-h*.982f,rim+.047f),(-h,land*.89f),
              (-h*.83f,land),(-h*.478f,land+.012f),(0,land+.021f),(h*.478f,land+.012f),
              (h*.83f,land),(h,land*.9f),(h*.972f,rim+.042f),(h*.903f,rim-.031f)],0x292627,39);
            uint paint=kind==2?0xa2a39cu:0xd9c298u;
            hub.Lathe(default,X,[(h*.912f,rim+.044f),(h*.924f,rim+.007f),(h*.857f,rim-.028f),
              (h*.703f,rim-.047f),(h*.34f,rim*.771f),(-h*.42f,rim*.807f),
              (-h*.763f,rim-.055f),(-h*.89f,rim-.021f),(-h*.934f,rim+.054f)],paint,39);
            hub.Disk(X*h*.277f,X,rim+.026f,paint,39,rim*.61f);
            hub.Rod(-X*h*.547f,X*h*.48f,rim*.822f,paint,29,true,rim*.797f);
            wheel.Rod(X*h*.426f,X*h*.706f,rim*.512f,0x948f82,23,true,rim*.422f);
            wheel.Rod(X*h*.741f,X*h*.966f,rim*.296f,0x4f4c47,21,true,rim*.253f);
            return kit;
        }
        var steel=kit["steel"];
        hub.Torus(X*h*.94f,X,rim,.022f,0xe8cead,32,5);
        tread.Torus(X*h*.994f,X,rim+.079f,.009f,0x191715,32,3);
        tread.Torus(X*h*.993f,X,rim+.126f,.007f,0x383435,32,3);
        for(int i=0;i<10;i++){
            float a=Tau*i/10;
            var at=V(h*.647f,rim*.362f*Cos(a),rim*.362f*Sin(a));
            steel.Rod(at,at+X*.063f,.027f,kind==2?0x9c937du:0xd26624u,6);
            var point=V(h*.423f,rim*.62f*Cos(a),rim*.62f*Sin(a));
            hub.Rod(point,point+X*.063f,.031f,0x49453d,8);
        }

        var rubber=kit["dirtTyre"];
        int ribs=kind==1?21:kind==2?29:19;
        for(int i=0;i<ribs;i++){
            for(int sign=-1;sign<=1;sign+=2){
                int steps=kind==2?2:4;
                float theta=Tau*(i+(sign>0?.5f:0))/ribs;
                for(int j=0;j<steps;j++){
                    float a=j/(float)steps,b=(j+1)/(float)steps;
                    Vector3 Span(float z,float edge,float top){
                        float t=theta+z*(kind==2?.101f:.319f)+(edge-.42f)*(.09f-.009f*z);
                        var rad=V(0,Cos(t),Sin(t));
                        float r=land-.021f+(size-land+.024f)*top-
                                (kind==2?.067f:.102f)*z*z*z;
                        return X*((.058f+.925f*z)*h*sign)+rad*r;
                    }
                    var u=Span(a,0,1);var v=Span(a,1,1);
                    var w=Span(b,1,1);var x=Span(b,0,1);
                    var lo=Span(a,0,0);var hi=Span(a,1,0);
                    var ro=Span(b,0,0);var ri=Span(b,1,0);
                    uint clay=Blend(0x282522,0x443c32,Hash(i*923+j*53));
                    rubber.Quad(u,v,w,x,clay,u);
                    tread.Quad(lo,u,x,ro,0x282423,u-v);
                    tread.Quad(hi,ri,w,v,0x272321,v-u);
                    if(j==0)tread.Quad(lo,hi,v,u,0x393631,-sign*X);
                    if(j==steps-1)tread.Quad(x,w,ri,ro,0x4c4237,sign*X);
                }
            }
        }
        // Valve stem and wheel weight.
        var valve=V(h*.647f,rim-.036f,.092f);
        steel.Rod(valve,valve+V(.066f,-.049f,0),.009f,0x383232,5);
        steel.Box(V(h*.931f,-rim+.047f,0),V(.034f,.064f,.163f),0x726f62);
        return kit;
    }
}
