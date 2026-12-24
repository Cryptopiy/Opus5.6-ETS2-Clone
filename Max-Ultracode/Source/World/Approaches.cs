using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

public sealed partial class Streaming
{
    static void Approaches(Piece p,Crossways.Link way)
    {
        var tarmac=p.Built["sideway"];
        var stone=p.Built["gravel"];
        var paint=p.Built["plain"];
        var rail=p.Built["rail"];
        var grass=p.Built["meadow"];
        var verge=way.Normal;
        var dice=new Dice(way.S*281);
        foreach(int sign in new[]{-1,1}){
            for(int i=way.Span;i<Crossways.Link.Limit;i+=4){
                float x=i*sign,k=(i+4)*sign;
                float w=way.Width(x),v=way.Width(k);
                Vector3 a=way.Point(x),b=way.Point(k);
                float y=S(way.Span+6,way.Span+38,i);
                float t=S(way.Span+6,way.Span+38,i+4);
                float width=w-1.11f,after=v-1.11f;
                var e=Y*.026f;
                tarmac.Quad(a+verge*w,b+verge*v,b-verge*v,a-verge*w,0xd2ccc3,Y,.611f*sign,(v+w)*.1555f,new(x*.15275f,0));
                if(i%12==0)paint.Quad(a-verge*.077f+e,b-verge*.077f+e,b+verge*.077f+e,a+verge*.077f+e,0xd8d4c7,Y);
                for(int j=-1;j<=1;j+=2){
                    Vector3 lateral=verge*j;
                    var m=a+lateral*w;
                    var n=b+lateral*v;
                    var from=a+lateral*width+e;
                    var to=b+lateral*after+e;
                    paint.Quad(from-lateral*.073f,to-lateral*.073f,to+lateral*.073f,from+lateral*.073f,0xdedacc,Y);
                    var rim=m+lateral*(.5f+.54f*y)-Y*.14f;
                    var next=n+lateral*(.5f+.54f*t)-Y*.14f;
                    stone.Quad(m,n,next,rim,0xb7af97,Y,.981f,.33f,new(i*.24525f,0));
                    var h=rim+lateral*2.33f-Y*1.192f;
                    var l=next+lateral*2.33f-Y*1.192f;
                    grass.Quad(rim,next,l,h,0xa5ad71,Y,.785f,.57f,new(i*.19625f,0));
                    grass.Quad(h,l,l+lateral*8-Y*6,h+lateral*8-Y*6,0x89914f,Y,.785f,2,new(i*.19625f,0));
                    if(i-way.Span<28){
                        var top=m+Y*.601f;
                        rail.Beam(top-Y*.87f,top+Y*.269f,.134f,.128f,0x838579);
                        rail.Beam(top,n+Y*.601f,.124f,.263f,0xb0b3ac);
                        if(i==way.Span+24)rail.Beam(n+Y*.601f,n+(b-a)*.948f-Y*.21f,.164f,.273f,0x909893);
                    }else if(i%44==0&&i<558){
                        paint.Beam(m-Y*.283f,m+Y*1.17f,.169f,.144f,0xe1e0cf);
                        p.Built["iron"].Beam(m+Y*.699f,m+Y*1.052f,.188f,.153f,0x28292b);
                    }
                }
            }
        }
    }
}
