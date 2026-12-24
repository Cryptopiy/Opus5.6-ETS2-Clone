using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Extrude the W-section into a flared shoe, closed at the exposed end. The
    // colour courses follow the sloping face in either travel direction.
    static void Nose(Piece p,Section q,float x,int face,int approach,ReadOnlySpan<(float w,float h)> profile)
    {
        Vector3 u=q.R*face,h=q.U,n=q.F*approach;
        Vector3 origin=q.P(x);
        Vector3 P(float dx,float y,float t)=>origin+u*dx+h*y+n*t;
        var postFrame=q.Basis*(face<0?RY(PI):Basis.Identity);
        var centre=P(-.112f,0,.444f);
        p.Group.Place("anchor",centre,postFrame);
        p.Group.Place("anchor_nuts",centre,postFrame);
        Vector3 Roll(float d,float y,float t)
        {
            float k=t*t*(3-2*t);
            float top=Max(0,y-.659f)/.167f;
            float btm=Max(0,.659f-y)/.167f;
            float r=d*(1-.933f*k)+.055f*k;
            return P(r,y+(.028f*top-.227f*btm)*k,t*.512f);
        }
        var zinc=p.Built["zinc"];
        var grey=p.Built["galva"];
        for(int i=1;i<=8;i++){
            float s=(i-1)/8f,t=i/8f;
            for(int j=1;j<profile.Length;j++){
                var (a,y)=profile[j-1];var (b,z)=profile[j];
                var before=Roll(a,y,s);var after=Roll(a,y,t);var low=Roll(b,z,t);var foot=Roll(b,z,s);
                var normal=(low-after).Cross(before-after).Normalized();
                if(normal.Dot(u)<0)normal=-normal;
                zinc.Quad(before,after,low,foot,0x8d9596,normal,.064f,y-z,new(1.34f+s*.512f,.826f-y));
            }
            for(int side=-1;side<=1;side+=2){
                var (w,y)=side==1?profile[0]:profile[^1];
                var v=Roll(w,y,s);var e=Roll(w,y,t);
                var m=Roll(-.081f,y,s)-u*(.127f*s);var a=Roll(-.081f,y,t)-u*(.127f*t);
                grey.Quad(v,e,a,m,0x8b8d88,h*side,.22f,.33f);
                grey.Quad(m,a,a-h*.024f*side,m-h*.024f*side,0x767871,-u);
            }
            var top1=Roll(-.081f,.826f,s)-u*(.127f*s);
            var top2=Roll(-.081f,.826f,t)-u*(.127f*t);
            var low1=Roll(-.081f,.494f,s)-u*(.127f*s);
            var low2=Roll(-.081f,.494f,t)-u*(.127f*t);
            grey.Quad(top1,top2,low2,low1,0x5d6160,-u,.125f,.4f);
        }
        var footplate=p.Near["form"];
        footplate.Round(P(-.092f,-.044f,.462f),V(.361f,.161f,.44f),.018f,0x87887f,2,q.Basis,.47f);
        Vector3 axis=(n+h*.085f).Normalized();
        Vector3 vertical=(h-n*.085f).Normalized();
        Vector3 head=P(-.05f,.463f,.595f);
        Vector3 across=vertical.Cross(axis).Normalized();
        var d=new Die(head,across,vertical,axis);
        ReadOnlySpan<Vector2> rim=[new(-.13f,-.417f),new(.13f,-.417f),new(.13f,.365f),new(.106f,.389f),new(-.106f,.389f),new(-.13f,.365f)];
        d.Stop(grey,rim,.001f,.002f,.031f,.159f,0x8a8b86);
        d.Roll(p.Near["galva"],rim,0x969b98,
            [(0,-.041f,.029f),(0,-.005f,.029f),(.003f,.002f,.027f),(.012f,.008f,.018f),(.021f,.008f,.011f),(.026f,.003f,.009f)]);
        ReadOnlySpan<Vector2> patch=[new(-.09f,-.331f),new(.09f,-.331f),new(.09f,.322f),new(-.09f,.322f)];
        d.Stop(p.Near["black"],patch,-.006f,.014f,.013f,.012f,0x414341);
        var foil=p.Built["reflector"];
        d.Fill(foil,patch,0,.016f,.013f,0xfffcf4);
        for(int i=-1;i<=1;i++){
            float y=i*.274f;
            float slope=.082f*Sign(across.Dot(u));
            float a=Max(-.328f,y-slope-.067f),b=Max(-.328f,y+slope-.067f);
            float c=Min(.318f,y+slope+.067f),e=Min(.318f,y-slope+.067f);
            const float dx=.0897f;
            if(a>e||b>c){
                float tab=i==1?.318f:-.328f;
                float snip=(tab-y+.067f*i)/slope*dx;
                if(b>c)foil.Polygon([d.At(-dx,a,.019f),d.At(snip,tab,.019f),d.At(-dx,e,.019f)],axis,0xa8100a);
                else foil.Polygon([d.At(dx,b,.019f),d.At(snip,tab,.019f),d.At(dx,c,.019f)],axis,0xa8100a);
            }else foil.Quad(d.At(-dx,a,.019f),d.At(dx,b,.019f),d.At(dx,c,.019f),d.At(-dx,e,.019f),0xa8100a,axis);
        }
        var bolt=p.Close["steel"];var rust=p.Close["iron"];
        for(int i=-1;i<=1;i+=2){
            var v=d.At(0,i*.298f,.018f);
            rust.Rod(v,v+axis*.005f,.024f,0x53463a,14);
            bolt.Lathe(v,axis,[(.004f,.02f),(.009f,.019f),(.012f,.016f),(.012f,.0004f)],0xacb2b1,16,true);
            bolt.Rod(v+axis*.011f,v+axis*.016f,.012f,0x8e9391,6);
            for(int j=0;j<=1;j++){
                float s=.216f+j*.225f;
                var w=Roll(-.039f,.659f+i*.049f,s);
                rust.Rod(w-u*.026f,w+u*.002f,.025f,0x735134,14);
                bolt.Rod(w,w+u*.01f,.021f,0x898e8c,12);
                bolt.Rod(w+u*.008f,w+u*.023f,.015f,0x969a97,6);
            }
        }
    }
}
