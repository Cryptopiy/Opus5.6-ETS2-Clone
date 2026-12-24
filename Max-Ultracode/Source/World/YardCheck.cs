using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Offline clearances for stock, handling equipment and parked vehicles.
    // Oriented bounds, using the assembled game mesh and the actual road spline.
    readonly record struct ClearanceBox(string Id,Transform3D Xf,Vector3 Size,int Unit);
    internal void HardStanding(string filename)
    {
        using var report=System.IO.File.CreateText(filename);
        var solids=new System.Collections.Generic.List<ClearanceBox>();
        int group=0;
        void Register(string name,Transform3D frame,Vector3 lo,Vector3 hi){
            var bounds=hi-lo;
            var size=V(bounds.X*frame.Basis.X.Length(),bounds.Y*frame.Basis.Y.Length(),bounds.Z*frame.Basis.Z.Length());
            var tx=new Transform3D(frame.Basis.Orthonormalized(),frame*((lo+hi)*.5f));
            solids.Add(new(name,tx,size,group));
        }
        foreach(var slot in depot){
            var xf=slot.Set;
            group++;
            if(slot.Key==null){
                var spec=Fleet.Size(slot.Unit);
                var w=spec.Width*.5f;
                Register(slot.Unit+"@"+slot.S,xf,V(-w,0,spec.Front),V(w,spec.Height,Fleet.Tail(slot.Unit)));
            }else if(!slot.Key.StartsWith("bobbinT")&&slot.Key is not ("pipeclips" or "sitefinish")){
                var box=Models[slot.Key].Geometry.GetAabb();
                Register(slot.Key+"@"+slot.S.ToString("F2"),xf,box.Position,box.End);
            }
        }
        foreach(var block in units)foreach(var (pose,small,tint,close) in block){
            group++;
            float len=small?6.058f:Port.Length;
            Register("stack"+group,pose,V(-Port.Width*.5f,0,-len*.5f),V(Port.Width*.5f,Port.Height,len*.5f));
        }
        foreach(var (s,d,a) in HandlingSites){
            group++;
            var frame=route.Sample(s).T(d,.044f,a);
            int start=solids.Count;
            string key="RS"+s;
            Register(key,frame,V(-2.265f,0,-3.947f),V(2.265f,4.683f,4.287f));
            Register("boom"+key,frame,V(-1.616f,4.44f,-7.3f),V(1.616f,7.823f,2.964f));
            Register("ISO"+key,frame,V(-3.156f,2.519f,-8.067f),V(3.156f,5.958f,-5.56f));
            float margin=100;
            for(int j=start;j<solids.Count;j++)for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){
                var item=solids[j];
                var point=item.Xf*V(x*item.Size.X*.5f,0,z*item.Size.Z*.5f);
                var q=route.Sample(route.Project(point,s));
                margin=Min(margin,Sign(d)*(point-q.O).Dot(q.R)-q.Half);
            }
            report.WriteLine($"{key}  from road edge {margin:F3}");
        }
        int count=0;
        foreach(var a in solids){
            var pa=a.Xf.Origin;var A=a.Xf.Basis;var da=a.Size*.5f;
            foreach(var b in solids){
                if(a.Unit>=b.Unit)continue;
                var d=b.Xf.Origin-pa;
                if(d.LengthSquared()>1100)continue;
                var B=b.Xf.Basis;var db=b.Size*.5f;
                float Along(Vector3 u){
                    return Abs(A.X.Dot(u))*da.X+Abs(A.Z.Dot(u))*da.Z+
                           Abs(B.X.Dot(u))*db.X+Abs(B.Z.Dot(u))*db.Z-Abs(u.Dot(d));
                }
                float overlap=Min(da.Y+db.Y-Abs(d.Y),Min(Min(Along(A.X),Along(A.Z)),Min(Along(B.X),Along(B.Z))));
                if(overlap<.018f)continue;
                report.WriteLine($"{overlap,7:F3}  {a.Id}    {b.Id}    near {pa.X:F2} {pa.Z:F2}");
                count++;
            }
        }
        report.WriteLine($"Objects {solids.Count}. Bounds to inspect {count}.");
    }
}
