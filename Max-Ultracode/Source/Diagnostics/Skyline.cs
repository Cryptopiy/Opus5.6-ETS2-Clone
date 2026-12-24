using Godot;
using System;
using System.Runtime.InteropServices;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

// Offline reduction of all world terrain into an 8 m surface for light visibility.
// Sample the triangles after bending them to the road. Multiple layers can occupy
// one plan location. A 16-bit pixel holds the topmost z-buffer value in decimetres.
public static partial class Horizon
{
    const int Width=3584,H=3584;
    const float Cell=8,X0=-14336,Z0=-16000;
    static Vector3 GridPoint(Vector3 p)=>V((p.X-X0)/Cell,p.Y,(p.Z-Z0)/Cell);
    public static void Draw(Route road,string filename)
    {
        ushort[] height=new ushort[Width*H];
        void Set(int k,float h){
            if(h*10>height[k])height[k]=(ushort)Math.Clamp(Round(h*10),0,65000);
        }
        static float Cross(Vector3 a,Vector3 b)=>a.X*b.Z-a.Z*b.X;
        void Tri(Vector3 a,Vector3 b,Vector3 c){
            if(a.Y<=0&&b.Y<=0&&c.Y<=0)return;
            int x0=Math.Max(0,(int)Ceiling(Min(a.X,Min(b.X,c.X))));
            int x1=Math.Min(Width-1,(int)Floor(Max(a.X,Max(b.X,c.X))));
            int y0=Math.Max(0,(int)Ceiling(Min(a.Z,Min(b.Z,c.Z))));
            int y1=Math.Min(H-1,(int)Floor(Max(a.Z,Max(b.Z,c.Z))));
            if(x0>x1||y0>y1)return;
            var u=b-a;var v=c-a;
            float det=Cross(u,v);
            if(Abs(det)<.000001f)return;
            float r=1/det;
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                var d=V(x,0,y)-a;
                float alpha=Cross(d,v)*r,beta=Cross(u,d)*r;
                if(alpha<-.00001f||beta<-.00001f||alpha+beta>1.00001f)continue;
                Set(x+Width*y,a.Y+alpha*u.Y+beta*v.Y);
            }
        }
        void Modelled(Model body){
            foreach(var s in body.Parts.Values){
                var points=s.Points;
                var tr=s.Triangles;
                for(int i=0;i<tr.Count;i+=3)
                    Tri(GridPoint(points[tr[i]]),GridPoint(points[tr[i+1]]),GridPoint(points[tr[i+2]]));
            }
        }
        for(int i=0;i<Landscape.Ranges;i++){
            string key=Landscape.Survey(i);
            byte[] data=Godot.FileAccess.GetFileAsBytes("res://Textures/"+(key=="mountain"?"oberland":key)+".dat");
            Modelled(Landscape.MountainRange(i,data));
        }
        GD.Print("Glaciated ranges");
        foreach(bool upper in new[]{true,false}){
            var coast=new HighCoast(upper);
            for(int y=0;y<1800;y++)for(int x=0;x<Width;x++){
                var p=V(X0+x*Cell,0,Z0+y*Cell);
                Set(x+y*Width,coast.Elevation(HighCoast.Along(p),HighCoast.Inward(p)));
            }
        }
        GD.Print("Norwegian relief");
        var land=new Landscape(road);
        var workers=new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=3};
        Model[] groups=new Model[12];
        int n=Landscape.Blocks*3;
        for(int i=0;i<n;i+=groups.Length){
            int count=Math.Min(n-i,groups.Length);
            System.Threading.Tasks.Parallel.For(0,count,workers,j=>{
                int id=i+j;
                groups[j]=land.Soil(id/3,id%3==0?-1:id%3);
            });
            for(int j=0;j<count;j++){
                Modelled(groups[j]);
                groups[j]=null;
            }
        }
        using var target=System.IO.File.Create(filename);
        target.Write(MemoryMarshal.AsBytes(height.AsSpan()));
        GD.Print("Solar heights ",target.Length);
    }
}
