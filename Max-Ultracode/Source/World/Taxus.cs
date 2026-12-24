using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;
public sealed partial class Streaming
{
    // One closed, continuously shaded hedge run, with cut corners, fallen tips and gaps.
    static void Taxus(Piece p,Vector3 start,Vector3 end,float height,float width,int seed)
    {
        float length=start.DistanceTo(end);
        if(length<.21f)return;
        var along=Flat(end-start).Normalized();
        var outwards=along.Cross(Y);
        var r=new Dice(seed+993034);
        float shift=r.Range(.0f,31.72f);
        var mat=p.Built["hedgerow"];
        var twig=p.Built["heckzweig"];
        const int rows=11;
        int n=(int)Ceiling(length/.40f);
        var cap=new Vector3[rows];
        var tone=Blend(0xc9cfb0,0xf2efd2,r.Next());
        // The clipped envelope: upright faces, a slightly soft shoulder, uneven regrowth.
        (Vector3 At,Vector3 Out) Skin(float u,float angle,float body){
            float top=height*(.955f+.030f*Sin(u*length*1.31f+shift)+.022f*Cos(u*length*2.7f+shift*2))*body;
            float w=width*.45f*(1+.050f*Sin(u*length*1.87f+shift*3+angle*2))*body;
            float x=Sin(angle),y=Cos(angle);
            float across=Sign(x)*Pow(Abs(x),.46f)*w;
            float rise=(Sign(y)*Pow(Abs(y),.40f)*.53f+.47f)*top;
            return(start.Lerp(end,u)+outwards*across+Y*rise,(outwards*(x*x*x)+Y*(y*y*y)).Normalized());
        }
        for(int i=0;i<=n;i++){
            float u=(float)i/n;
            float body=(i==0||i==n)?.90f:1;
            float girth=0;
            var before=Skin(u,.117f,body).At;
            for(int j=0;j<=rows;j++){
                var(pos,norm)=Skin(u,Tau*j/rows+.117f,body);
                girth+=pos.DistanceTo(before);before=pos;
                uint leafy=Tint(tone,r.Range(.93f,1.07f)*(.74f+.30f*Sat((pos.Y-Lerp(start.Y,end.Y,u))*1.2f)));
                int ix=mat.Vert(pos,norm,new(u*length+shift,girth),leafy);
                if(i*j>0)mat.SmartGrid(ix-rows-2,ix-rows-1,ix,ix-1);
                if(j<rows)cap[j]=pos;
            }
            if(i==0||i==n)mat.Polygon(cap,i==0?-along:along,tone,1f);
            if(i==n)break;
            // Shoots that have outgrown the shears break up the outline.
            for(int k=0;k<11;k++){
                float at=(i+r.Next())/n;
                float angle=r.Coin(.55f)?r.Range(-1.0f,1.0f):r.Sign()*r.Range(1.0f,1.9f);
                var(pos,norm)=Skin(at,angle,1);
                float size=r.Range(.15f,.27f);
                var up=(norm*r.Range(.25f,.75f)+Y*r.Range(.15f,.7f)+along*r.Range(-.7f,.7f)).Normalized();
                var side=up.Cross(norm);
                if(side.LengthSquared()<.03f)side=along;
                side=side.Normalized().Rotated(up,r.Range(-.7f,.7f))*(size*.5f);
                pos-=norm*.05f;
                int cell=r.Pick(4);
                float u0=cell%2*.5f+.006f,v0=cell/2*.5f+.006f;
                uint tint=Tint(tone,r.Range(.84f,1.10f));
                float vigor=.62f+.32f*Sat(norm.Y+.3f);
                int v=twig.Vert(pos-side,norm,new(u0,v0+.488f),tint,new(vigor*.7f,0));
                twig.Vert(pos+side,norm,new(u0+.488f,v0+.488f),tint,new(vigor*.7f,0));
                twig.Vert(pos+side+up*size,norm,new(u0+.488f,v0),tint,new(vigor,1));
                twig.Vert(pos-side+up*size,norm,new(u0,v0),tint,new(vigor,1));
                twig.Grid(v,v+1,v+2,v+3);
            }
        }
    }
}
