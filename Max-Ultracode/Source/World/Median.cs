using System;
using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

public sealed partial class Streaming
{
    static bool Precast(float s)=>s<3132||s>=29820;
    static void RegisterMedian(Materials mats)
    {
        ShaderMaterial m=mats.Custom("divider","divider",true);
        m.SetShaderParameter("concrete",mats.Tex("slab.jpg"));
        m.SetShaderParameter("concrete_nr",mats.Tex("slab_nr.png"));
        m.SetShaderParameter("spall",mats.Tex("form.jpg"));
        m.SetShaderParameter("stain",mats.Tex("oxidation.jpg"));
        m.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
    }

    // 6 m segments, in metres above the asphalt. The curb flares out gradually
    // below the knee, with a radius on the upper edge to catch a grazing light.
    static void Median(Piece p,Section a,Section b,int s,bool reveal,bool closing)
    {
        ReadOnlySpan<(float w,float h)> profile=[(.394f,-.044f),(.394f,.102f),(.389f,.139f),(.218f,.349f),
              (.199f,.388f),(.131f,.948f),(.124f,.972f),(.105f,.986f),(0,.986f)];
        int cell=s/6;
        int slice=s%6;
        float begin=(slice==0||reveal)?.014f:0;
        float end=(slice==4||closing)?.014f:0;
        var stone=p.Built["divider"];
        uint hue=Blend(0xbab9aeu,0xe6e1d7u,Hash(cell+734));
        uint jamb=Tint(hue,.588f);
        float start=s%132;
        Vector3 A(float w,float y)=>a.P(w,y,begin);
        Vector3 B(float w,float y)=>b.P(w,y,-end);
        for(int side=-1;side<=1;side+=2){
            for(int j=1;j<profile.Length;j++){
                var (w0,h0)=profile[j-1];var(w1,h1)=profile[j];
                w0*=side;w1*=side;
                Vector3 n=(a.R*side*(h1-h0)+a.U*Abs(w1-w0)).Normalized();
                float span=j==8?.105f:h1-h0;
                stone.Quad(A(w0,h0),B(w0,h0),B(w1,h1),A(w1,h1),hue,n,2-begin-end,span,new(start+begin,h0));
                if(h1<=h0)continue;
                if(begin>0)stone.Quad(A(w0,h0),A(w1,h1),A(0,h1),A(0,h0),jamb,-a.F,h1-h0,Abs(w0),new(start,h0));
                if(end>0)stone.Quad(B(w0,h0),B(w1,h1),B(0,h1),B(0,h0),jamb,b.F,h1-h0,Abs(w0),new(start,h0));
            }
            Vector3 outward=(a.R*side+a.U*.119f).Normalized();
            float holeY=.588f+Hash(cell)*.021f;
            Vector3 hole=a.P(side*(.199f-(holeY-.388f)*.12143f),holeY,1);
            p.Near["plain"].Disk(hole+.0026f*outward,outward,.037f,0x72685a,13);
            p.Near["plain"].Disk(hole+.0048f*outward+a.U*.002f,outward,.029f,0x3c3933,11);
            p.Close["plain"].Disk(hole+.0059f*outward+a.U*.005f,outward,.022f,0x201e1a,12);
            if(slice==0&&cell%2==0){
                float shift=side>0?.169f:.224f;
                Vector3 marker=a.P(.178f*side,.681f,shift);
                var frame=a.Basis*RZ(.119f*side);
                p.Built["iron"].Box(marker,V(.067f,.154f,.056f),0x2d2927,frame);
                p.Near["reflector"].Box(marker+outward*.035f,V(.016f,.119f,.044f),0xf5ac44,frame);
                p.Built["reflector"].Box(marker-a.F*.033f*side,V(.059f,.123f,.011f),0xffad31,frame);
                for(int k=-1;k<=1;k+=2)p.Close["steel"].Disk(marker+outward*.044f+a.U*(k*.052f),outward,.006f,0x757570,7);
            }
            if(slice==4){
                // Shadow in the lifting slot, dirt and fragments at the foot.
                p.Near["plain"].Box(b.P(side*.394f,.025f,-.52f),V(.007f,.056f,.31f),0x302d28,b.Basis);
                if(Hash(cell*7+side)>.18f)
                    p.Group.Place("chips",b.P( .58f*side,-.004f,-1.074f),b.Basis*Basis.FromScale(V(.50f,.63f,1.95f)),0xa8a393);
            }
        }
        if(begin>0&&!reveal){
            p.Built["plain"].Box(a.P(0,.462f),V(.223f,.934f,.033f),0x4e473e,a.Basis);
        }
    }
}
