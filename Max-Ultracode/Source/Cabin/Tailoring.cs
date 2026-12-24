using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    // A soft edge return around a convex or gently concave pattern. Share the
    // normal at a turn, retaining sharp joints only between separate parts.
    static void Press(Surface s,Die die,Vector2[] outline,float fillet,uint tint,
                      ReadOnlySpan<(float inset,float height)> profile,bool close=false,int steps=9)
    {
        Vector3[][] ring=new Vector3[profile.Length][];
        for(int p=0;p<ring.Length;p++){
            (float distance,float depth)=profile[p];
            ring[p]=die.Loop(outline,distance,depth,Max(.0002f,fillet-distance),steps);
        }
        int count=ring[0].Length;
        for(int p=0;p<ring.Length;p++){
            int next=Math.Min(ring.Length-1,p+1),prev=Math.Max(0,p-1);
            var row=ring[p];
            for(int j=0;j<count;j++){
                Vector3 v=row[j];
                var ahead=(row[(j+1)%count]-v).Normalized();
                var behind=(v-row[(j+count-1)%count]).Normalized();
                var d=(ring[next][j]-v).Normalized()+(v-ring[prev][j]).Normalized();
                var n=(ahead+behind).Cross(d).Normalized();
                float sense=(row[1]-row[0]).Cross(row[count/2]-row[0]).Dot(die.Normal);
                if(sense<0)n=-n;
                if(close&&next==p)n=die.Normal;
                if(n.LengthSquared()<.1f)n=die.Normal;
                s.Vert(v,n,new(v.X,v.Y),tint);
            }
            if(p>0){
                int first=s.Count-count;
                for(int j=0;j<count;j++){
                    int k=first+j,l=first+(j+1)%count;
                    s.SmartGrid(k-count,l-count,l,k);
                }
            }
        }
        if(close)s.Polygon(ring[^1],die.Normal,tint);
    }
    static void Seam(Surface s,ReadOnlySpan<Vector3> loop,float pitch,float r,uint tint)
    {
        float total=0;
        for(int k=0;k<loop.Length;k++)total+=loop[k].DistanceTo(loop[(k+1)%loop.Length]);
        int count=Math.Max(2,(int)(total/pitch));
        pitch=total/count;
        float start=0,end=0;
        int j=0;
        Vector3 v=default;
        for(int k=0;k<2*count;k++){
            float point=(k>>1)*pitch+pitch*((k&1)==0?.04f:.783f);
            while(point>=end&&j<loop.Length){
                start=end;end+=loop[j].DistanceTo(loop[(j+1)%loop.Length]);
                j++;
            }
            var p=loop[j-1].Lerp(loop[j%loop.Length],(point-start)/Max(.0000001f,end-start));
            if((k&1)!=0)s.Rod(v,p,r,tint,5,false);
            v=p;
        }
    }
    static float Bell(float t,float spread)=>Exp(-t*t/(spread*spread));
}
