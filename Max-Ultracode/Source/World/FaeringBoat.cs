using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public static partial class Nautical
{
    // Irregular concentric coils, with a loose bight leaving the bundle.
    static void Flemish(Model m,Vector3 centre,float radius,float gauge,uint col,int turns)
    {
        int n=19*turns;
        var path=new Vector3[n+1];
        for(int i=0;i<=n;i++){
            float a=Tau*i/19;
            float b=radius-(turns-i/19f)*gauge*1.94f;
            float r=b*(1+.082f*Sin(a*3+1.3f)+.034f*Cos(a*7));
            path[i]=centre+V(r*Cos(a),gauge*(1.16f+.28f*Cos(a*3)+.21f*Sin(a*5)),.862f*r*Sin(a));
        }
        m["layrope"].Tube(path,gauge,col,6,true);
        m["layrope"].Tube([path[n],path[n]+Z*.068f,centre+Z*(radius*.96f)+X*(radius*.83f)+Y*gauge,centre+Z*radius*1.224f+Y*gauge],gauge,col,6,true);
    }
    static void Faering(SheerPlan s,Model m,Model fine)
    {
        var motor=m["poly"];var rim=fine["ironwork"];var paint=m["worn_paint"];
        var oak=m["planks"];var fuel=fine["worn_paint"];
        void Board(float z,float h,float extent,float gauge,uint tint)
        {
            float a=z-extent*.5f,b=z+extent*.5f;
            float x0=Max(.009f,s.Inboard(a,h-gauge*.5f)-.005f);
            float x1=Max(.009f,s.Inboard(b,h-gauge*.5f)-.005f);
            float y=h-gauge*.5f;
            oak.Plate([V(-x0,y,a),V(x0,y,a),V(x1,y,b),V(-x1,y,b)],Y*gauge,tint,3.019f);
        }
        for(int i=-1;i<=1;i++){
            float z=i*.931f;
            float h=.316f+.044f*i*i;
            for(int j=-1;j<=1;j+=2){
                float w=Min(s.Inboard(z-.121f,h-.064f),s.Inboard(z+.121f,h-.064f));
                var p=V(j*(w-.027f),h-.048f,z);
                oak.Box(p,V(.068f,.063f,.218f),0xcba781,default,1.3f);
                for(int k=-1;k<=1;k+=2)rim.Rod(p+V(-.031f*j,.069f,k*.067f),p+V(-.031f*j,.081f,k*.067f),.009f,0x897965,7);
            }
            Board(z,h,.271f,.052f,0xe4d7c6);
        }
        for(int j=-1;j<=1;j+=2){
            var beads=new Vector3[26];
            for(int i=0;i<=25;i++)beads[i]=s.Edge(.044f+i*.91f/25,.217f,j,-.061f);
            fine["oak"].Tube(beads,.024f,0xddb291,7);
            var p=s.Edge(.418f,0,j,-.019f);
            rim.Rod(p-Y*.113f,p+Y*.097f,.017f,0x726655,7);
            rim.Torus(p+Y*.095f,Z,.038f,.0093f,0x897c70,11,5);
            float z=s.Length*.5f-.024f;
            paint.Plate([V(.24f*j,.443f,z),V(.558f*j,.443f,z),V(.628f*j,.443f,z-.447f),V(.349f*j,.443f,z-.4f)],Y*.022f,Chalk);
        }
        for(int i=0;i<6;i++) Board(-2.01f+i*.097f,.452f,.093f,.043f,0xcdc0a9);
        Flemish(fine,V(0,.473f,-1.747f),.228f,.014f,0xbca582,6);
        for(int j=-3;j<=3;j++)m["strake"].Box(V(j*.157f,.083f,.216f),V(1.99f+.165f*(3-Abs(j)),.026f,.150f),0xc6bcac,RY(PI*.5f+.00057f*j),1.846f);
        // A portable tank, cap, priming bulb and hose.
        var f=V(.25f,.243f,1.57f);
        fuel.Round(f,V(.367f,.313f,.582f),.054f,0xa93421,2);
        fine["rubber"].Rod(f+V(0,.156f,.144f),f+V(0,.193f,.144f),.058f,0x383531,11);
        fine["poly"].Tube([f+V(0,.14f,-.161f),f+V(0,.21f,-.151f),f+V(0,.214f,-.023f),f+V(0,.133f,.012f)],.026f,0x502524,7);
        fine["rubber"].Tube([f+V(0,.156f,.153f),V(.14f,.447f,1.75f),V(-.17f,.31f,1.67f),V(-.39f,.373f,1.966f),V(-.241f,.581f,2.196f),V(.016f,.643f,2.37f)],.011f,0x292928,6);
        fine["rubber"].Ellipsoid(V(-.105f,.351f,1.693f),V(.082f,.025f,.028f),0x212327,9,5,RZ(.37f));
        // Forward-facing saddle clamps and an offset outboard.
        Model block=new();var cast=block["ironwork"];var gloss=block["lacquer"];
        for(int j=-1;j<2;j+=2){
            float x=.097f*j;
            cast.Tube([V(x,.266f,-.062f),V(x,.559f,-.062f),V(x,.58f,-.039f),V(x,.58f,.113f),V(x,.347f,.243f)],.029f,0x353639,7);
            cast.Rod(V(x,.39f,-.135f),V(x,.39f,.007f),.016f,0x838579,7);
            cast.Rod(V(x,.39f,-.123f)-Y*.051f,V(x,.39f,-.123f)+Y*.051f,.008f,0x42413b,7);
        }
        var c=V(0,.761f,.241f);
        cast.Rod(c-Y*.229f,V(.012f,-.318f,.31f),.131f,0x252928,9,true,.063f);
        cast.Round(V(.006f,.128f,.289f),V(.23f,.037f,.36f),.016f,0x292a2b,1);
        gloss.Round(c+Y*.037f,V(.343f,.383f,.52f),.111f,0x3b4146,3,RX(-.115f));
        gloss.Round(c-Y*.051f,V(.351f,.069f,.529f),.034f,0x5c3030,1,RX(-.057f));
        gloss.Round(c-Y*.134f,V(.339f,.133f,.507f),.061f,0x292c2e,1);
        block["rubber"].Round(c+V(0,.115f,.25f),V(.167f,.051f,.036f),.017f,0x141619,1);
        for(int j=-1;j<2;j+=2){
            for(int i=0;i<5;i++){
                block["rubber"].Box(c+V(.17f*j,.017f,.065f+i*.022f),V(.006f,.051f,.014f),0x11151c,RX(.171f));
            }
            cast.Box(c+V(.168f*j,.033f,-.104f),V(.006f,.062f,.092f),0xc9c9b8);
        }
        block["poly"].Tube([V(.14f,.649f,.106f),V(.193f,.618f,-.017f),V(.242f,.639f,-.18f),V(.282f,.559f,-.437f)],.034f,0x3a3b3d);
        block["rubber"].Rod(V(.282f,.559f,-.437f),V(.296f,.533f,-.543f),.041f,0x1b1a1b);
        m.Add(block,Z*2.186f,RY(.127f));
    }
}
