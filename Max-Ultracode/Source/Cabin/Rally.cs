using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    // Each bored section joins the four sides of a tapered stamping to
    // both lips of a through-hole. Underneath the steel the column shows.
    void Rally(Model m)
    {
        var metal=m["machined"];
        var bright=m["cabmetal"];var polymer=m["tpe"];
        var cover=m["antique"];
        var o=V(0,-.019f,0);
        uint steel=0x938b81u;
        for(int p=0;p<3;p++){
            bool lower=p==2;
            var axis=lower?-Y:p==0?-X:X;
            var rise=Z.Cross(axis);
            float slope=lower?-.001f:p==0?-.086f:.086f;
            float inner=lower?.038f:.033f;
            float outside=lower?.018f:.019f;
            Vector3 Face(float u,float v,float z)=>o+axis*u+rise*(v+slope*(u-.053f))+Z*z;
            float Width(float u)=>Lerp(inner,outside,(u-.048f)/.172f);
            Vector3 Side(float u,int j,float z)=>Face(u,j*Width(u),z);
            for(int j=-1;j<=1;j+=2){
                var normal=rise*j;
                metal.Quad(Side(.048f,j,.006f),Side(.216f,j,.006f),
                    Side(.216f,j,-.007f),Side(.048f,j,-.007f),0xb4a89c,normal);
                bright.Rod(Side(.047f,j,.006f),Side(.214f,j,.006f),.00121f,0xbfb8af,9,false);
            }
            for(int cell=0;cell<(lower?1:2);cell++){
                float begin=cell==0?.048f:.137f;
                float end=cell==0&&!lower?.137f:.216f;
                float mid=lower?.131f:cell==0?.109f:.159f;
                float rad=lower?.0137f:cell==0?.0126f:.0118f;
                Vector3 c=Face(mid,0,.006f);
                const int seg=12;
                for(int face=0;face<2;face++){
                    float offset=-.013f*face;
                    var n=face==0?Z:-Z;
                    Vector3[] box=[Side(end,1,.006f),Side(begin,1,.006f),
                                   Side(begin,-1,.006f),Side(end,-1,.006f)];
                    for(int i=0;i<4;i++)for(int j=0;j<=seg;j++){
                        float a=PI*.25f+PI*.5f*(i+j/(float)seg);
                        var dir=axis*Cos(a)+rise*Sin(a);
                        var outsideP=box[i].Lerp(box[(i+1)%4],j/(float)seg)+Z*offset;
                        var bore=c+dir*(rad+.0008f)+Z*offset;
                        int k=metal.Vert(outsideP,n,new(outsideP.X,outsideP.Y),steel);
                        metal.Vert(bore,n,new(bore.X,bore.Y),steel);
                        if(j>0)metal.SmartGrid(k-2,k,k+1,k-1);
                    }
                }
                metal.Lathe(c,Z,[(.0001f,rad+.0009f),(-.0008f,rad),(-.0123f,rad),(-.013f,rad+.0008f)],
                    0xb5ab9d,48);
                bright.Torus(c,Z,rad+.00038f,.00064f,0xb7ac9f,48,6);
            }
            // Small countersunk screws, black isolator and reinforced leather cuff.
            var b=new Basis(axis,rise,Z);
            var grip=Face(.212f,0,0);
            polymer.Round(grip,V(.028f,.046f,.024f),.006f,0x151515,6,b);
            cover.Round(grip+axis*.006f,V(.034f,.051f,.033f),.009f,0xb19c87,5,b);
            for(int j=-1;j<=1;j+=2){
                var screw=Face(.1885f,j*.0098f,.0062f);
                polymer.Disk(screw,Z,.0053f,0x201c17,24);
                metal.Lathe(screw,Z,[(0,.0044f),(.0013f,.0044f),(.0023f,.00351f),(.0027f,.00004f)],0xd6c6a9,22);
                polymer.Box(screw+Z*.00265f,V(.0063f,.00093f,.00021f),0x241e1a,RZ(.274f+j*.52f+p*1.25f));
            }
        }
        m["tpe"].Lathe(o,Z,[(-.037f,.052f),(-.022f,.062f),(-.008f,.071f),(.006f,.071f),(.009f,.044f)],0x1e1a18,79);
        metal.Lathe(o,Z,[(-.006f,.069f),(.003f,.0705f),(.0115f,.069f),(.018f,.065f),
            (.020f,.0605f),(.017f,.056f),(.012f,.056f)],0xc8b6a4,96);
        polymer.Torus(o+Z*.017f,Z,.0577f,.0026f,0x161410,91,9);
        cover.Lathe(o,Z,[(.01f,.056f),(.023f,.0562f),(.026f,.0552f),(.028f,.0536f),
            (.0296f,.0515f),(.0301f,.047f),(.0308f,.036f),(.03123f,.001f)],0xe0d5c9,94);
        cover.Disk(o+Z*.03126f,Z,.0012f,0x847164);
        bright.Torus(o+Z*.0301f,Z,.048f,.00061f,0x83664b,88,7);
        Emblem(m,2,o+Z*.0317f,X,.0083f,material:"machined",tone:0xdeae79);
    }
}
