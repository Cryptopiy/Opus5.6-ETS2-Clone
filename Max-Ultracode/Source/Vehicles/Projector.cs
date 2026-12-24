using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;

public static partial class VehicleArt
{
    // Dimensioned in metres about the centre of an optical unit. The revolved
    // reflector, cutoff shield and convex front element have independent normals.
    static void Projector(Model m,Vector3 p,Basis rot,float r,bool sealedBeam,bool high=false)
    {
        var n=-rot.Z;var u=rot.X;
        var chrome=m["chrome"];var black=m["black"];var reflector=m["lamp_bowl"];
        const int steps=36;
        void Reflector(Surface dest,float stage,uint color,ReadOnlySpan<(float radius,float lift,float slope)> profile)
        {
            Vector2 info=new(stage,high?1:0);
            for(int j=0;j<profile.Length;j++){
                var (rad,lift,slope)=profile[j];
                var center=p+n*lift;
                for(int i=0;i<=steps;i++){
                    float a=Tau*i/steps;
                    Vector2 at=new(Cos(a),Sin(a));
                    Vector3 basis=u*at.X+Y*at.Y;
                    int id=dest.Vert(center+basis*(r*rad),(n+basis*slope).Normalized(),at*rad,color,info);
                    if(i*j>0)dest.SmartGrid(id-steps-2,id-steps-1,id,id-1);
                }
            }
        }
        // Depths refer to the outside of the polycarbonate protector fitted at 51 mm.
        black.Lathe(p,n,[(-.035f,r*1.03f),(.019f,r*1.037f),(.028f,r*1.011f),(.032f,r*.96f),
            (.031f,r*.874f),(.023f,r*.846f)],0x151619,steps);
        chrome.Lathe(p,n,[(.008f,r*1.048f),(.016f,r*1.057f),(.022f,r*1.036f),(.026f,r*.971f),
            (.022f,r*.942f)],0x777a76,steps);
        chrome.Lathe(p,n,[(.024f,r*.937f),(.031f,r*.928f),(.034f,r*.877f),(.029f,r*.834f),
            (.0f,r*.788f)],0xd3cfc5,steps);
        if(!sealedBeam){
            Reflector(reflector,1,0xe6e1d7,[(.235f,-.031f,-.01f),(.541f,-.013f,-.368f),
                (.714f,.014f,-1.27f),(.828f,.024f,-1.63f)]);
            // Thin raised retaining lip, rubber isolation and an aspheric glass core.
            black.Lathe(p,n,[(-.028f,.598f*r),(.021f,.629f*r),(.026f,.612f*r),(.027f,.489f*r),
                (.0f,.461f*r)],0x1b1b1b,32);
            chrome.Torus(p+n*.025f,n,r*.511f,.002f,0x959995,32,5);
            Reflector(reflector,0,White,[(.0001f,.041f,.0001f),(.117f,.0405f,.172f),(.292f,.0353f,.412f),
                (.45f,.026f,.74f),(.552f,.019f,1.411f)]);
            chrome.Torus(p+n*.023f,n,r*.656f,.0015f,0x6f7072,32,5);
            black.Torus(p+n*.025f,n,r*.725f,.0022f,0x242629,32,5);
        }else{
            Reflector(reflector,1,0xd3cfc6,[(.002f,-.032f,-.001f),(.195f,-.031f,-.183f),(.477f,-.013f,-.711f),
                (.682f,.002f,-1.107f),(.845f,.027f,-1.313f)]);
            chrome.Lathe(p,n,[(-.03f,.148f*r),(-.009f,.164f*r),(-.005f,.146f*r),(-.007f,.085f*r)],0x696b67,18);
            Reflector(reflector,3,0xe2ddd1,[(.0001f,.003f,.001f),(.086f,.001f,.62f),(.132f,-.014f,1.37f)]);
            // The ribs cast into old sealed glass catch light along the sides.
            for(int j=-7;j<=7;j++){
                float x=j*.107f*r,span=Sqrt(.813f*.813f*r*r-x*x);
                var a=p+u*x+n*(.034f-.004f*Abs(j*.14f));
                chrome.Rod(a-Y*span,a+Y*span,.00061f,0xacb0ac,4,false);
            }
            Reflector(m["head_glass"],1,0xa7bec9,[(.0001f,.043f,.001f),(.32f,.042f,.077f),(.619f,.0385f,.137f),(.87f,.034f,.19f)]);
        }
    }

    static void Auxiliary(Model m,Die d,float center,float height,float width,float rise)
    {
        float a=width*.5f,b=rise*.5f;
        Vector2[] rim=[new(center-a,height-b),new(center+a-.022f,height-b),
            new(center+a,height+b),new(center-a-.018f,height+b)];
        d.Roll(m["enclosure"],rim,0x363738,[(-.024f,-.126f,.029f),(-.022f,.017f,.029f),
            (-.014f,.026f,.023f),(.004f,.024f,.014f),(.022f,-.007f,.008f)]);
        d.Stop(m["black"],rim,.012f,-.005f,.009f,.065f,0x17181a);
        float w=width*.341f,h=rise*.277f;
        Vector3 u=d.At(1,0,0)-d.At(0,0,0),n=d.Normal;
        var p=d.At(center-.005f,height+.001f,.008f);
        var lens=m["lamp_bowl"];
        for(int i=0;i<=12;i++){
            float x=i/6f-1;
            for(int j=0;j<=4;j++){
                float y=j*.5f-1;
                Vector3 v=p+u*(x*w)+Y*(y*h)+n*(.0072f*(x*x+y*y));
                int id=lens.Vert(v,(n-u*(x*.903f)-Y*(y*.576f)).Normalized(),new(x,y),0xc9d2d2,new(2,.736f));
                if(i*j>0)lens.SmartGrid(id-6,id-1,id,id-5);
            }
        }
        float x0=center-.005f;
        var gasket=Die.Rectangle(x0-w-.005f,height-h-.005f,x0+w+.005f,height+h+.005f);
        d.Roll(m["chrome"],gasket,0x888987,[(-.005f,-.009f,.01f),(-.003f,.022f,.008f),
            (.0013f,.027f,.006f),(.005f,.022f,.005f)]);
        d.Fill(m["head_glass"],gasket,.0005f,.026f,.006f,0x94a9b5);
        foreach(int k in new[]{-1,1}){
            var b0=p+n*.016f+u*(w-.006f)*k;
            m["black"].Disk(b0,n,.0047f,0x24231f,8);
            m["chrome"].Disk(b0+n*.0009f,n,.0023f,0x848682,6);
        }
    }
}
