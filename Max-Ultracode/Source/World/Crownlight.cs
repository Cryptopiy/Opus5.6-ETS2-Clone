using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Light inside a crown. The foliage of a model is collected in a coarse grid, rays
/// through it give the share of the sky and the transmission towards the sun for every vertex.
/// The latter is fitted to a vector and a constant, so one mesh serves all hours of the day.
/// Broadleaf trees carry the same data from the nursery file.</summary>
public sealed class Crownlight
{
    const float Cell=.45f,Stride=.42f;
    const int Rays=42,Steps=18;
    readonly Vector3 low;
    readonly int nx,ny,nz;
    readonly float[] leafage;
    readonly float[][] light;
    static readonly Vector3[] ray=new Vector3[Rays];
    static readonly float[] sky=new float[Rays];
    static readonly Vector4[] fit=new Vector4[Rays];
    static Crownlight()
    {
        float total=0;
        // Least squares for T(d)=a.d+b, rays from below the horizon hardly count.
        var m=new double[4,8];
        for(int i=0;i<Rays;i++){
            float k=i+.5f,y=1-2*k/Rays,r=Sqrt(1-y*y),a=PI*(1+Sqrt(5))*k;
            ray[i]=V(Cos(a)*r,y,Sin(a)*r);
            sky[i]=y>0?.30f+.70f*y:.16f;total+=sky[i];
            float w=y>-.05f?1:.12f;
            float[] v=[ray[i].X,ray[i].Y,ray[i].Z,1];
            for(int p=0;p<4;p++)for(int q=0;q<4;q++)m[p,q]+=w*v[p]*v[q];
        }
        for(int i=0;i<4;i++)m[i,4+i]=1;
        for(int i=0;i<4;i++){
            double d=m[i,i];
            for(int q=0;q<8;q++)m[i,q]/=d;
            for(int p=0;p<4;p++){
                if(p==i)continue;
                double f=m[p,i];
                for(int q=0;q<8;q++)m[p,q]-=f*m[i,q];
            }
        }
        for(int i=0;i<Rays;i++){
            sky[i]/=total;
            float w=ray[i].Y>-.05f?1:.12f;
            double[] v=[ray[i].X,ray[i].Y,ray[i].Z,1];
            float Row(int p){double s=0;for(int q=0;q<4;q++)s+=m[p,4+q]*v[q];return (float)s*w;}
            fit[i]=new(Row(0),Row(1),Row(2),Row(3));
        }
    }
    /// <summary>cover is the share of a card that is really leaf.</summary>
    public Crownlight(IEnumerable<Surface> foliage,float cover)
    {
        Vector3 a=Vector3.One*1e9f,b=-a;
        var all=new List<Surface>(foliage);
        foreach(var s in all)foreach(var p in s.Points){a=a.Min(p);b=b.Max(p);}
        low=a-Vector3.One*Cell*1.5f;
        var size=(b-a)/Cell;
        nx=(int)size.X+4;ny=(int)size.Y+4;nz=(int)size.Z+4;
        leafage=new float[nx*ny*nz];light=new float[nx*ny*nz][];
        foreach(var s in all)for(int i=0;i<s.Triangles.Count;i+=3){
            var p=s.Points[s.Triangles[i]];var q=s.Points[s.Triangles[i+1]];var r=s.Points[s.Triangles[i+2]];
            float area=(q-p).Cross(r-p).Length()*.5f*cover/(Cell*Cell*Cell)*.25f;
            var c=(p+q+r)/3;
            foreach(var at in new[]{c,c.Lerp(p,.6f),c.Lerp(q,.6f),c.Lerp(r,.6f)})leafage[Index(at)]+=area;
        }
        for(int pass=0;pass<2;pass++)Soften();
    }
    int Index(Vector3 p)
    {
        var g=(p-low)/Cell;
        return Math.Clamp((int)g.X,0,nx-1)+nx*(Math.Clamp((int)g.Y,0,ny-1)+ny*Math.Clamp((int)g.Z,0,nz-1));
    }
    void Soften()
    {
        var old=(float[])leafage.Clone();
        for(int z=1;z<nz-1;z++)for(int y=1;y<ny-1;y++)for(int x=1;x<nx-1;x++){
            int i=x+nx*(y+ny*z);
            leafage[i]=.4f*old[i]+.1f*(old[i-1]+old[i+1]+old[i-nx]+old[i+nx]+old[i-nx*ny]+old[i+nx*ny]);
        }
    }
    float[] At(int i)
    {
        if(light[i]!=null)return light[i];
        int x=i%nx,y=i/nx%ny,z=i/(nx*ny);
        var centre=low+V(x+.5f,y+.5f,z+.5f)*Cell;
        var r=new float[5];
        for(int k=0;k<Rays;k++){
            float depth=0;
            for(int j=1;j<=Steps;j++){
                var g=(centre+ray[k]*(j*Stride-.10f)-low)/Cell;
                if(g.X<0||g.Y<0||g.Z<0||g.X>=nx||g.Y>=ny||g.Z>=nz)break;
                depth+=leafage[(int)g.X+nx*((int)g.Y+ny*(int)g.Z)];
            }
            float t=Exp(-.5f*Stride*depth);
            r[0]+=sky[k]*t;
            r[1]+=fit[k].X*t;r[2]+=fit[k].Y*t;r[3]+=fit[k].Z*t;r[4]+=fit[k].W*t;
        }
        return light[i]=r;
    }
    void Read(Vector3 p,Span<float> v)
    {
        var g=(p-low)/Cell-Vector3.One*.5f;
        int x=Math.Clamp((int)Floor(g.X),0,nx-2),y=Math.Clamp((int)Floor(g.Y),0,ny-2),z=Math.Clamp((int)Floor(g.Z),0,nz-2);
        float fx=Sat(g.X-x),fy=Sat(g.Y-y),fz=Sat(g.Z-z);
        v.Clear();
        for(int c=0;c<8;c++){
            float w=((c&1)==0?1-fx:fx)*((c&2)==0?1-fy:fy)*((c&4)==0?1-fz:fz);
            if(w<1e-4f)continue;
            var q=At(x+(c&1)+nx*(y+(c>>1&1)+ny*(z+(c>>2))));
            for(int k=0;k<5;k++)v[k]+=w*q[k];
        }
    }
    /// <summary>The trunk and the limbs inside the crown stand in its shade.</summary>
    public void Dim(Surface wood,float floor=.48f)
    {
        Span<float> v=stackalloc float[5];
        for(int i=0;i<wood.Count;i++){
            Read(wood.Points[i]+wood.Normals[i]*.2f,v);
            float k=Lerp(floor,1,S(.10f,.78f,v[0]));
            var c=wood.Tints[i];wood.Tints[i]=new(c.R*k,c.G*k,c.B*k,c.A);
        }
    }
    /// <summary>Openness to the sky goes to UV2.x, the transmission of sunlight to CUSTOM0.</summary>
    public void Bake(Surface s,float gain=0)
    {
        s.Extra.Clear();
        Span<float> v=stackalloc float[5];
        for(int i=0;i<s.Count;i++){
            Read(s.Points[i]+s.Normals[i]*.16f,v);
            s.Data[i]=new(v[0]*(gain>0?Lerp(1,Min(1.25f,s.Data[i].X),gain):1),s.Data[i].Y);
            for(int k=1;k<4;k++)s.Extra.Add((byte)Math.Clamp((int)Round((v[k]*.5f+.5f)*255),0,255));
            s.Extra.Add((byte)Math.Clamp((int)Round(v[4]*255),0,255));
        }
    }
}
