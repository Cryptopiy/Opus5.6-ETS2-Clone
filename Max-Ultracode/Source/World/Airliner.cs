using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public sealed partial class Airspace
{
    const uint Enamel=0xf6f5ee,Slate=0x203553,Brass=0xc68741;
    static Model Airliner()
    {
        Model model=new();
        var g=model["airframe"];
        g.Lathe(Vector3.Zero,Z,[(-31,.01f),(-30.74f,.85f),(-29.56f,1.94f),(-27.3f,2.794f),
            (-24,3.015f),(15.5f,3.015f),(19,2.91f),(24,2.16f),(28,1.405f),(31,.58f),(31.32f,.09f)],Enamel,39);
        g.Ellipsoid(V(0,-2.131f,2.95f),V(3.43f,1.177f,10.64f),0xbfc4c7,24,10);
        // Dark flight deck eyebrow with a centre mullion.
        g.Ellipsoid(V(0,1.03f,-28.43f),V(2.07f,.56f,1.18f),0x1e2b37,22,10);
        g.Box(V(0,1.033f,-29.52f),V(.099f,.901f,.28f),0xd6d7ce,RX(.162f));
        g.Lathe(Vector3.Zero,Z,[(22,2.54f),(25,2.06f),(28,1.43f),(31,.632f)],Slate,32);
        g.Lathe(Vector3.Zero,Z,[(20.6f,2.73f),(21,2.67f)],Brass,30);
        foreach(int side in new[]{-1,1}){
            for(int j=0;j<56;j++){
                float z=-24.62f+j*.717f;
                bool door=j==0||j==16||j==37||j==55;
                var p=V(side*2.99f,.41f,z);
                if(door){
                    g.Box(p,V(.084f,1.61f,1.047f),0xc0c0b9);
                    g.Box(p+X*(side*.048f),V(.035f,1.468f,.918f),Enamel);
                }
                g.Ellipsoid(p+X*(door?side*.073f:0),V(.093f,.184f,.147f),0x22303c,8,7);
            }
            // Swept wing roots, flexible outboard panels and upturned raked tips.
            Foil(g,side,[(1.45f,-8.32f,9.43f,-1.23f,1.297f),(11.3f,-3.81f,8.52f,-.572f,.896f),
                (20.2f,2.75f,9.17f,.128f,.518f),(28.62f,9.03f,12.67f,1.54f,.256f),
                (31.22f,12.78f,15.41f,2.54f,.148f),(31.61f,14.01f,15.84f,4.163f,.085f)],0xd3d9dc);
            Foil(g,side,[(.71f,21.82f,30.73f,1.53f,.752f),(12.47f,28.09f,31.97f,3.23f,.16f)],Enamel);
            for(int j=0;j<3;j++){
                float x=side*(8.61f+5.92f*j),y=-1.372f+j*.613f,z=7.53f+j*.389f;
                g.Ellipsoid(V(x,y,z),V(.376f,.496f,2.48f),0xadb4b7,14,9);
                g.Ellipsoid(V(x,y+.236f,z-.73f),V(.175f,.583f,1.77f),0xb2bdc3,12,8);
            }
            var pylon=V(10.81f*side,-3.54f,-4.88f);
            g.Ellipsoid(pylon+V(0,1.93f,2.36f),V(.531f,1.48f,3.16f),0x9ca6ad,17,8);
            g.Ellipsoid(pylon+V(0,2.55f,3.3f),V(.417f,.808f,2.55f),0x919ca5,14,8);
            g.Lathe(pylon,Z,[(-3.06f,1.63f),(-2.87f,1.946f),(-2.03f,2.03f),(.74f,1.991f),(1.84f,1.752f),
                (2.51f,1.65f),(2.64f,1.539f)],Enamel,31);
            g.Torus(pylon-Z*2.938f,Z,1.751f,.14f,0x959b9c,31,9);
            g.Disk(pylon-Z*2.79f,-Z,1.65f,0x141819,31);
            g.Rod(pylon+Z*2.11f,pylon+Z*3.89f,1.538f,0x353c3e,28,true,1.11f);
            g.Rod(pylon+Z*3.89f,pylon+Z*4.38f,.381f,0x808689,19,true,.073f);
            Vector3 a=V(.491f*side,2.1f,18.05f),b=V(.321f*side,11.73f,26.8f);
            Vector3 c=V(.282f*side,11.75f,29.88f),d=V(.142f*side,.873f,30.16f);
            g.Quad(a,b,c,d,Slate,side*X);
            g.Quad(a.Lerp(b,.58f)+X*side*.03f,a.Lerp(b,.68f)+X*side*.03f,
                d.Lerp(c,.85f)+X*side*.03f,d.Lerp(c,.79f)+X*side*.03f,Brass,side*X);
            g.Quad(a,a*V(-1,1,1),b*V(-1,1,1),b,0x86919a,-Z);
            g.Quad(d,d*V(-1,1,1),c*V(-1,1,1),c,Slate,Z);
        }
        return model;
    }
    static void Foil(Surface g,int side,(float x,float a,float b,float y,float depth)[] sections,uint tint)
    {
        Vector3 Pos(int i,float t,float top){
            var v=sections[i];
            float chord=Lerp(v.a,v.b,t);
            float slope=.58f*Pow(Max(0,Sin(t*PI)),.51f);
            return V(side*v.x,v.y+v.depth*(slope*top+.116f*(.57f-t)),chord);
        }
        const int steps=8;
        for(int i=1;i<sections.Length;i++)for(int j=0;j<steps;j++){
            float u=(float)j/steps,v=(float)(j+1)/steps;
            uint surface=j==0?0x9ca6acu:j==6?0xbcc4ccu:tint;
            foreach(int top in new[]{-1,1}){
                g.Quad(Pos(i-1,u,top),Pos(i,u,top),Pos(i,v,top),Pos(i-1,v,top),surface,Y*top);
            }
        }
    }
}
