using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Webbing over the three pieces on the step deck. Every strap is a band of points from one
/// shackle over the load to the other. It holds with the load, tears near a buckle and whips.</summary>
public sealed class Lashings:Rigging
{
    const float Half=.029f;
    // Same figures as the builder of the load: middle of the bed, height, half width, straps and anchors.
    static readonly (float bed,float z,float rise,float half,float strap,float anchor,float foot)[] Loads=[
        (1.435f,-.123f,.595f,.934f,.538f,.66f,.143f),(.695f,4.851f,1.714f,.988f,.649f,1.12f,.059f),(1.304f,8.85f,1.538f,1.013f,.738f,1.095f,.059f)];
    public Lashings()
    {
        Net.Drag=.5f;Net.Thick=.012f;Net.Damp=.9f;
        Dice r=new(77);
        for(int k=0;k<Loads.Length;k++){
            var l=Loads[k];
            for(int j=-1;j<=1;j+=2){
                var way=new List<Vector3>();float z=l.z+j*l.strap,foot=l.z+j*l.anchor;
                Vector3 Low(int i)=>V(i*1.262f,l.bed+l.foot,foot);
                Vector3 Top(float x)=>V(x,l.bed+l.rise,z);
                void Run(Vector3 a,Vector3 b,int n){for(int q=0;q<n;q++)way.Add(a.Lerp(b,(float)q/n));}
                Run(Low(-1),Top(-l.half),k==0?6:10);Run(Top(-l.half),Top(l.half),12);Run(Top(l.half),Low(1),k==0?6:10);way.Add(Low(1));
                var s=new Band{Owner=k,First=Net.Points,Rows=way.Count,Way=way.ToArray()};
                for(int q=0;q<way.Count;q++){
                    Net.Node(way[q]-Z*Half);Net.Node(way[q]+Z*Half);
                }
                int At(int q,int e)=>s.First+2*q+e;
                s.Weak=(int)((r.Coin()?r.Range(.16f,.27f):r.Range(.73f,.84f))*(way.Count-1));
                for(int q=0;q<way.Count;q++){
                    Net.Tie(At(q,0),At(q,1),1,9);
                    if(q+1<way.Count){
                        Net.Tie(At(q,0),At(q+1,0),.3f,9);Net.Tie(At(q,1),At(q+1,1),.3f,9);Net.Tie(At(q,0),At(q+1,1),.3f,9);
                        Net.Cell(At(q,0),At(q,1),At(q+1,0),At(q+1,1));
                    }
                    if(q+2<way.Count){Net.Tie(At(q,0),At(q+2,0),.06f,9);Net.Tie(At(q,1),At(q+2,1),.06f,9);}
                }
                for(int e=0;e<2;e++){Net.Hang(At(0,e),0,9);Net.Hang(At(way.Count-1,e),0,9);}
                // While the load sits, the strap lies on it and does not move at all.
                for(int q=1;q+1<way.Count;q++)for(int e=0;e<2;e++)Net.Hang(At(q,e),10+k,9);
                bands.Add(s);
            }
        }
    }
    /// <summary>Place of the ratchet on the strap next to a point, if the point belongs to one.</summary>
    public static Vector3? Ratchet(Vector3 p)
    {
        float s=Sign(p.X);
        if(Abs(p.X)<1f)return null;
        foreach(var l in Loads)for(int j=-1;j<=1;j+=2){
            var low=V(s*1.262f,l.bed+l.foot,l.z+j*l.anchor);var top=V(s*l.half,l.bed+l.rise,l.z+j*l.strap);
            var axis=(top-low).Normalized();float along=(p-low).Dot(axis);
            if(along<-.05f||along>.72f||(p-low-axis*along).Length()>.095f)continue;
            return low+axis*(l.rise<1?.274f:.453f);
        }
        return null;
    }
    public override void Load(Wreck w)
    {
        foreach(var s in bands){
            if(s.Torn||!w.Parted(s.Owner))continue;
            s.Torn=true;
            for(int q=1;q+1<s.Rows;q++)for(int e=0;e<2;e++)Net.Release(s.First+2*q+e);
            Net.Sever(s.First+2*s.Weak,s.First+2*s.Weak+1,s.First+2*s.Weak+2,s.First+2*s.Weak+3);
        }
        bed=w.TrailerPose;var now=bed;var moved=new Transform3D[w.Cargo.Count];
        for(int i=0;i<moved.Length;i++)moved[i]=w.Cargo[i].Pose*w.HomePose(i).AffineInverse();
        Net.Frame=k=>k<10?now:moved[k-10];
        Net.Obstacles();
        foreach(var c in w.Cargo)Net.Add(c.Pose,c.Half+V(.02f,.09f,.02f),c.V);
        foreach(var s in w.Shelves)if(s.Body==w.Trailer)Net.Add(w.TrailerPose*new Transform3D(Basis.Identity,s.Centre),s.Half,w.Trailer.V);
        foreach(var wall in w.Walls)if(!wall.Rail)Net.Add(wall.Pose,wall.Half,Vector3.Zero);
    }
}
