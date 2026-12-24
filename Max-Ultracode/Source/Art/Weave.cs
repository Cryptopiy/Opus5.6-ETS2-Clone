using Godot;
using System;
using static System.MathF;
namespace Kammweg;

public sealed partial class Surface
{
    // Sample a long thin triangle in strips along its principal edge. The two
    // short edges need not match in length or inclination. Interpolate the original
    // field barycentrically, preserving positions at panel seams and UV boundaries.
    public void Weave(float spacing,bool closeMirror=true)
    {
        int[] old=Triangles.ToArray();Triangles.Clear();
        int[] left=new int[32],right=new int[32];
        for(int i=0;i<old.Length;i+=3){
            int a=old[i],b=old[i+2],c=old[i+1];
            float ab=Points[a].DistanceSquaredTo(Points[b]),bc=Points[b].DistanceSquaredTo(Points[c]),ca=Points[c].DistanceSquaredTo(Points[a]);
            float length=Sqrt(Max(ab,Max(bc,ca)));
            // The silver strip and small repeater on the mirror are only a few
            // millimetres from their cap. Refine the long fan edges locally.
            var v=Points[a];
            bool cap=closeMirror&&Abs(v.X)>1.307f&&v.Y>1.785f&&v.Z<-.712f;
            float limit=cap?.0117f:spacing;
            if(length<limit*1.35f){Tri(a,b,c);continue;}
            if(bc>ab&&bc>=ca)(a,b,c)=(b,c,a);
            else if(ca>ab)(a,b,c)=(c,a,b);
            var edge=Points[b]-Points[a];
            float center=Clamp01((Points[c]-Points[a]).Dot(edge)/(length*length));
            float height=(Points[c]-Points[a]-edge*center).Length();
            float cell=cap?limit:height<.022f?spacing*2.39f:height<.048f?spacing*1.38f:spacing;
            if(length<cell*1.62f||height<(cap?.00069f:.0026f)){Tri(a,b,c);continue;}
            int lead=Math.Max(1,(int)Ceiling(length*center/cell));
            int tail=Math.Max(1,(int)Ceiling(length*(1-center)/cell));
            int rows=Math.Max(1,(int)MathF.Round(height/cell));
            if(rows+1>left.Length){left=new int[rows+1];right=new int[rows+1];}
            int l=0;
            left[0]=a;
            for(int j=1;j<=lead+tail;j++){
                float f= j<=lead?(float)j/lead:1f-(float)(j-lead)/tail;
                float u= j<=lead?center*f:1-(1-center)*f;
                int r=j==lead+tail?0:Math.Max(1,(int)MathF.Round(f*rows));
                if(r==0)right[0]=b;
                for(int k=0;k<=r&&r!=0;k++){
                    if(j==lead&&k==r){right[k]=c;continue;}
                    float z=f*k/r,y=u-z*center,x=1-y-z;
                    right[k]=Vert(Points[a]*x+Points[b]*y+Points[c]*z,
                        (Normals[a]*x+Normals[b]*y+Normals[c]*z).Normalized(),
                        Tex[a]*x+Tex[b]*y+Tex[c]*z,Tints[a]*x+Tints[b]*y+Tints[c]*z,
                        Data[a]*x+Data[b]*y+Data[c]*z);
                }
                int m=0,n=0;
                while(m<l||n<r){
                    if(m==l||(n<r&&(m+1)*r>=(n+1)*l)){
                        Tri(left[m],right[n],right[n+1]);n++;
                    }else{
                        Tri(left[m],right[n],left[m+1]);m++;
                    }
                }
                (left,right)=(right,left);l=r;
            }
        }
        static float Clamp01(float u)=>Max(0,Min(1,u));
    }
}
