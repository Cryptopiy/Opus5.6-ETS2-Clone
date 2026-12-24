using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{

    public Motorcade RoadUsers;
    readonly float[] warning=new float[2];
    readonly ShaderMaterial[] silvered=new ShaderMaterial[2];
    void Rearviews(Model m)
    {
        var soft=m["tpe"];var ring=m["keycap"];
        for(int j=0;j<2;j++){
            int i=2*j-1;
            var point=V(center+i*(luxury?1.493f:1.518f),i>0?-.029f:-.062f,
                         classic?-1.169f:luxury?-1.137f:-1.104f);
            if(i>0)point+=V(.009f,0,.25f);
            var tilt=RY(i<0?.345f:-.603f)*RX(.058f);
            var angle=RY(i<0?.312f:-.568f)*RX(.092f);
            var high=Wind(i,1)+V(i*.038f,-.044f,.054f);
            var low=Wind(i,.018f)+V(i*.054f,.137f,.061f);
            var upper=point+V(0,.098f,0);
            var lower=point+V(-.003f*i,-.232f,.006f);
            float width=classic?.232f:.238f;
            Stalk(m,i,point,upper,lower,high,low,tilt);
            void Lens(Vector3 p,Basis b,float w,float h,bool wide)
            {
                var outline=Card(w,h);
                for(int corner=0;corner<4;corner++){
                    float x=(corner&1)==0?-.5f:.5f, y=corner<2?-.5f:.5f;
                    edges[j,(wide?4:0)+corner]=p+b.X*(x*w)+b.Y*(y*h);
                }
                float r=wide?.037f:.04f;
                var stamp=new Die(p,b.X,b.Y,b.Z);
                var silver=m["return"+j];
                // The rubber return lip stands proud of the actual silvered glass.
                // Its rear is a press-form with a two part shell and recessed swivel.
                var rear=new Die(p,b.X,b.Y,-b.Z);
                Press(soft,rear,outline,r,classic?0x292a29u:0x222528u,
                    [(-.022f,.016f),(-.025f,.023f),(-.025f,.074f),(-.021f,.103f),
                     (-.01f,.124f),(.003f,.138f),(.028f,.153f),(.042f,.156f)],true,12);
                Border(ring,p,w+.052f,h+.052f,r+.026f,0x0d0f0f,
                    [(.0014f,-.077f),(0,-.074f),(.0003f,-.07f),(.002f,-.067f)],b);
                Border(soft,p,w+.052f,h+.052f,r+.026f,luxury?0x262625u:0x212327u,
                    [(.001f,-.051f),(.001f,-.024f),(.004f,-.003f),(.007f,.004f),(.011f,.006f),(.017f,.005f),(.022f,.001f)],b,14);
                Border(ring,p,w+.014f,h+.014f,r+.007f,0x101212,
                    [(.0001f,-.018f),(.0005f,.0038f),(.0018f,.0044f),(.0041f,.0043f),(.0061f,.0027f),(.007f,-.002f),(.008f,-.004f)],b);
                if(classic||luxury){
                    Border(classic?m["machined"]:m["cabmetal"],p,w+.049f,h+.049f,r+.0245f,
                        classic?0x5a5751u:0x797267u,[(0,-.027f),(.0002f,-.025f),(.0008f,-.023f)],b);
                }
                var border=stamp.Loop(outline,0,-.002f,r,16);
                int start=silver.Vert(p+b.Z*.001f,b.Z,new(.5f,.5f),White,new(wide?1:0,i));
                for(int k=0;k<border.Length;k++){
                    var v=b.Transposed()*(border[k]-p);
                    Vector2 uv=new(.5f+v.X/w,.5f-v.Y/h);
                    var normal=b*V(v.X*(wide?.781f:.247f),v.Y*(wide?.804f:.229f),1).Normalized();
                    int at=silver.Vert(border[k],normal,uv,White,new(wide?1:0,i));
                    if(k>0)silver.Tri(start,at-1,at);
                }
                silver.Tri(start,silver.Count-1,start+1);
            }
            Lens(upper,tilt,width,.413f,false);
            Lens(lower,angle,width-.005f,.178f,true);
        }
    }

    void Stalk(Model m,int i,Vector3 c,Vector3 upper,Vector3 lower,Vector3 head,Vector3 foot,Basis b)
    {
        var tube=m["tpe"];var rings=m["keycap"];var steel=m["cabmetal"];
        Vector3 u=b.X*i;
        var post=c-u*.173f-b.Z*.049f;
        var rail=post+Y*.213f;
        var heel=post-Y*.271f;
        Vector3 h=head+X*(i*.063f),a=foot+X*(i*.063f);
        foreach(var p in new[]{h,a}){
            var v=X*i;
            tube.Round(p,V(.224f,.142f,.154f),.055f,0x222526,7);
            rings.Round(p-v*.03f,V(.239f,.148f,.169f),.056f,0x101112,6);
            var knuckle=p+v*.097f;
            tube.Rod(knuckle-Y*.071f,knuckle+Y*.071f,.04f,0x202221,26);
            steel.Disk(knuckle+Y*.0714f,Y,.022f,0x6a6b69,18);
            steel.Disk(knuckle-Y*.0714f,-Y,.021f,0x6a6b69,19);
            foreach(int k in new[]{-1,1})
                rings.Torus(knuckle+Y*(k*.052f),Y,.04f,.0029f,0x0b0c0d,24,7);
        }
        var high=h+X*(i*.093f);
        var low=a+X*(i*.093f);
        tube.Tube([low,low.Lerp(heel,.53f)-Y*.023f,heel-Y*.049f,heel-Y*.017f,heel,rail,rail+Y*.034f,
                rail+Y*.059f+Z*.009f,(rail+Y*.114f).Lerp(high,.49f),high],.027f,0x202224,20,true);
        foreach(var q in new[]{rail-Y*.053f,heel+Y*.068f}){
            steel.Lathe(q,Y,[(-.018f,.026f),(-.0165f,.029f),(-.014f,.0297f),(.013f,.0297f),
                (.015f,.029f),(.016f,.026f)],luxury?0xaaa18bu:0x848786u,32);
            rings.Disk(q+b.Z*.0297f,b.Z,.004f,0x151719,18);
            steel.Disk(q+b.Z*.03f,b.Z,.0029f,0xb0afad,6);
        }
        foreach(var p in new[]{rail,heel}){
            tube.Tube([p,p+b.Z*.002f+u*.021f,p+u*.036f-b.Z*.006f,p+u*.077f-b.Z*.052f,
                p+u*.132f-b.Z*.064f],.028f,0x212224,18,true);
        }
        var hinge=upper-b.Z*.136f;
        tube.Beam(hinge,lower-b.Z*.117f,.083f,.102f,0x151718,X);
    }

}
