using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;
public static partial class VehicleArt
{
    // One horizontal section of the cab. The front is at smaller local Z.
    public readonly record struct Rib(float Y,float Half,float Front,float End,float Radius,float Crown=.031f);

    /// <summary>Rounded plan body loft, with a lightly bowed centre,
    /// unbroken side reflections and hard return flanges at top and bottom.</summary>
    public static void Loft(Surface panel,ReadOnlySpan<Rib> ribs,uint paint,int turns=5,bool lid=true,bool top=true)
    {
        int start=panel.Count,n=turns*4+4+14,count=ribs.Length;
        for(int j=0;j<ribs.Length;j++){
            var r=ribs[j];
            float rad=Min(r.Radius,Min(r.Half,(r.End-r.Front)*.5f));
            var prev=ribs[Math.Max(0,j-1)];var next=ribs[Math.Min(ribs.Length-1,j+1)];
            int local=0;
            void Vertex(Vector3 pos,Vector3 normal)
            {
                float dy=next.Y-prev.Y;
                float dr=(next.Half-prev.Half)*Abs(normal.X);
                dr+=(normal.Z>0?next.End-prev.End:next.Front-prev.Front)*normal.Z;
                var m=(normal*Max(.005f,dy)-Y*dr).Normalized();
                int index=panel.Vert(pos,m,new((float)local/n,j/(float)(count-1)),paint);
                if(local>0&&j>0)panel.SmartGrid(index-n-1,index-n,index,index-1);
                local++;
            }
            // Travel clockwise in plan, from the left-hand side of the windscreen.
            for(int k=0;k<4;k++){
                float sx=k==0||k==3?-1:1,sz=k<2?-1:1;
                if(k==1){
                    for(int i=1;i<=14;i++){
                        float f=i/15f;
                        float x=(2*f-1)*(r.Half-rad);
                        float dip=4*r.Crown*f*(1-f);
                        Vertex(V(x,r.Y,r.Front-dip),V((f-.5f)*r.Crown*4,0,-1).Normalized());
                    }
                }
                var corner=V(sx*(r.Half-rad),r.Y,sz<0?r.Front+rad:r.End-rad);
                for(int h=0;h<=turns;h++){
                    float a=PI+(k+h/(float)turns)*PI*.5f;
                    Vector3 normal=V(Cos(a),0,Sin(a));
                    Vertex(corner+normal*rad,normal);
                }
            }
            int last=panel.Count-1;
            if(j>0)panel.SmartGrid(last-n,last-2*n+1,last-n+1,last);
        }
        if(lid){
            Vector3[] border=new Vector3[n];
            for(int i=0;i<n;i++)border[i]=panel.Points[start+i];
            panel.Polygon(border,-Y,paint);
            for(int i=0;i<n;i++)border[i]=panel.Points[start+(ribs.Length-1)*n+i];
            // Use an explicit centre fan for the slightly convex windscreen arc.
            if(top)panel.Polygon(border,Y,paint);
        }
    }

    /// <summary>A bent aluminium or moulded fascia strip on the cab front.</summary>
    public static void Blade(Surface skin,float low,float high,float lo,float hi,float depth,float curve,uint tint,
                            float zLow=0,float zHigh=0,float back=.036f)
    {
        const int n=16;
        Vector3 Pos(int i,bool upper,float offset)
        {
            float t=2f*i/n-1;
            float x=t*(upper?hi:lo);
            return V(x,upper?high:low,depth+curve*x*x+(upper?zHigh:zLow)+offset);
        }
        for(int j=0;j<n;j++){
            Vector3 a=Pos(j,false,0),b=Pos(j+1,false,0),c=Pos(j+1,true,0),d=Pos(j,true,0);
            Vector3 r=Z*back;
            skin.Quad(a,b,c,d,tint,-Z);
            if(back>0){
                skin.Quad(a,a+r,b+r,b,Tint(tint,.71f),-Y);
                skin.Quad(c,c+r,d+r,d,tint,Y);
                if(j==0)skin.Quad(d,d+r,a+r,a,tint,-X);
                if(j==n-1)skin.Quad(b,b+r,c+r,c,tint,X);
            }
        }
    }
    public static void ArchCover(Model m,string material,Vector3 center,int sign,float width,float radius,uint tint,
                          float start=-.27f,float end=3.41f,float thickness=.047f,bool lip=true)
    {
        var shell=m[material];
        Vector3 offset=X*sign*width*.5f;
        const int n=32;
        for(int j=0;j<n;j++){
            float a=Lerp(start,end,j/(float)n),b=Lerp(start,end,(j+1)/(float)n);
            var u=V(0,Sin(a),Cos(a));var v=V(0,Sin(b),Cos(b));
            var a0=center+u*radius;var a1=center+v*radius;
            var b0=center+u*(radius+thickness);var b1=center+v*(radius+thickness);
            shell.Quad(b0+offset,b0-offset,b1-offset,b1+offset,tint,u);
            m["black"].Quad(a0+offset,a0-offset,a1-offset,a1+offset,0x151515,-u);
            shell.Quad(a0+offset,b0+offset,b1+offset,a1+offset,tint,X*sign);
            if(lip){
                var trim=m["rubber"];var ridge=offset+X*(.004f*sign);
                trim.Quad(a0+ridge,a1+ridge,a1+ridge+v*.019f,a0+ridge+u*.019f,0x282728,X*sign);
                trim.Quad(b0+ridge,b1+ridge,b1+ridge-v*.012f,b0+ridge-u*.012f,0x2a2926,X*sign);
            }
            if(j==0||j==n-1){
                var lower=j==0?a0:a1;var upper=j==0?b0:b1;
                shell.Quad(lower-offset,lower+offset,upper+offset,upper-offset,tint,-Y);
            }
        }
    }

    public static void ShadowPatch(Surface surf,Vector3 p,float x,float z,float opacity)
    {
        surf.Rect(p,X*x,Z*z,Palette.Tint(White,opacity),Y);
    }
}
