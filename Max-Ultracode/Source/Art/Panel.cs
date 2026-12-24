using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace Kammweg;

public sealed partial class Surface
{
    // Bisect the longest edge in the impact volume. Use the same midpoint on
    // adjacent faces and keep the original UVs at welded seams.
    public void RefineFront(float spacing)
    {
        Dictionary<ulong,int> midpoints=[];
        int Half(int a,int b)
        {
            ulong edge=(ulong)(uint)Math.Min(a,b)<<32|(uint)Math.Max(a,b);
            if(midpoints.TryGetValue(edge,out int i))return i;
            return midpoints[edge]=Vert((Points[a]+Points[b])*.5f,(Normals[a]+Normals[b]).Normalized(),
                (Tex[a]+Tex[b])*.5f,Tints[a].Lerp(Tints[b],.5f),(Data[a]+Data[b])*.5f);
        }
        void Refine(int a,int b,int c)
        {
            var u=Points[a];var v=Points[b];var w=Points[c];
            if(Min(u.Z,Min(v.Z,w.Z))<.32f&&Min(u.Y,Min(v.Y,w.Y))<2.32f){
                float ab=u.DistanceSquaredTo(v),bc=v.DistanceSquaredTo(w),ca=w.DistanceSquaredTo(u);
                if(Max(ab,Max(bc,ca))>spacing*spacing){
                    if(bc>ab&&bc>=ca)(a,b,c)=(b,c,a);
                    else if(ca>ab)(a,b,c)=(c,a,b);
                    int m=Half(a,b);
                    Refine(a,m,c);Refine(m,b,c);
                    return;
                }
            }
            Tri(a,b,c);
        }
        int[] old=Triangles.ToArray();Triangles.Clear();
        for(int i=0;i<old.Length;i+=3)Refine(old[i],old[i+2],old[i+1]);
    }
}
