using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Things which hang on a net of narrow bands: webbing over a load, or the posts and slats
/// behind a curtain. Every band is a row of point pairs along a line.</summary>
public abstract class Rigging
{
    protected sealed class Band{public int Owner,First,Rows,Weak,Stride=2;public Vector3 Across=Z;public Vector3[] Way;public bool Torn;}
    public readonly Fabric Net=new();
    protected readonly List<Band> bands=[];
    public bool Loose {get;protected set;}
    /// <summary>A bar keeps its section, a strap lies on the net with its whole width.</summary>
    public virtual bool Bars=>false;
    protected float carry;protected Transform3D bed;
    Band Of(int node)
    {
        foreach(var s in bands)if(node>=s.First&&node<s.First+s.Stride*s.Rows)return s;
        return bands[0];
    }
    /// <summary>Direction of the band at a point of the net, and across it.</summary>
    public (Vector3 along,Vector3 across) Axes(int node)
    {
        var s=Of(node);int q=Math.Min((node-s.First)/s.Stride,s.Rows-2);
        return ((s.Way[q+1]-s.Way[q]).Normalized(),s.Across);
    }
    /// <summary>Band nearest to a place on the undamaged vehicle, the row and the rest.</summary>
    public (int a,int b,int c,int d,float u,float v,Vector3 mid) Bind(Vector3 p)
    {
        Band best=null;float least=99;
        foreach(var s in bands)for(int q=0;q+1<s.Rows;q++){
            var a=s.Way[q];var e=s.Way[q+1]-a;float w=Sat((p-a).Dot(e)/Max(1e-6f,e.LengthSquared()));
            // The width of a bar must not make its neighbour the nearer one.
            float d=(a+e*w-p).LengthSquared();if(d<least){least=d;best=s;}
        }
        int row=0;float t=0,near=99;
        for(int q=0;q+1<best.Rows;q++){
            var a=best.Way[q];var e=best.Way[q+1]-a;float w=Sat((p-a).Dot(e)/Max(1e-6f,e.LengthSquared())),d=(a+e*w).DistanceTo(p);
            if(d<near){near=d;row=q;t=w;}
        }
        int n=best.First+best.Stride*row,m=n+best.Stride;var mid=best.Way[row].Lerp(best.Way[row+1],t);
        float half=Net.Rest(n).DistanceTo(Net.Rest(n+1));
        return (n,n+1,m,m+1,Math.Clamp((p-mid).Dot(best.Across)/half+.5f,-.4f,1.4f),t,mid);
    }
    public virtual void Start(Wreck w){Net.Start(w.TrailerPose,w.Trailer.Speed,1/240f);foreach(var s in bands)s.Torn=false;Loose=true;carry=0;bed=w.TrailerPose;Net.Shade();Net.Publish(bed);}
    public void Stop(){Loose=false;}
    protected int rounds=8;protected bool weigh;
    protected virtual void After(){}
    /// <summary>Takes over poses and obstacles from the solver. After this the net can be solved on another thread.</summary>
    public abstract void Load(Wreck w);
    public void Solve(float dt,Vector3 wind)
    {
        carry=Min(carry+dt,.05f);
        while(carry>=1/240f){carry-=1/240f;Net.Step(1/240f,wind,rounds);if(weigh)Net.Weigh();After();}
        Net.Ahead=carry*240;Net.Shade();Net.Publish(bed);
    }
    public void Step(Wreck w,float dt,Vector3 wind){Load(w);Solve(dt,wind);}
}

/// <summary>Sliding posts behind the curtains of the semitrailer. A reel which leans on one bends it
/// for good and tears its foot out of the floor, the post stays hanging from the roof rail. The
/// slats between them are stiff boards, they leave as pieces of their own.</summary>
public sealed class Stakes:Rigging
{
    public const float X0=1.214f,Foot=1.30f,Head=3.845f;
    public static readonly float[] Heights=[1.76f,2.33f,2.90f,3.44f];
    public const int Posts=3;
    /// <summary>Two sides, four bays, four heights, and every board breaks into two.</summary>
    public const int Slats=2*(Posts+1)*4*2;
    public static float Post(int k,float end)=>Lerp(Tarpaulin.Front,end,k/(Posts+1f));
    public static (int side,float z0,float z1,float y,int seed) Slat(int i,float end)
    {
        int half=i&1,row=i>>1&3,bay=i>>3&3,side=i>>5;float a=Post(bay,end)+.062f,b=Post(bay+1,end)-.062f,at=Lerp(a,b,.32f+.36f*Hash(i/2*19+5));
        return (side==0?-1:1,half==0?a:at,half==0?at:b,Heights[row],i/2);
    }
    /// <summary>Distance along the board to the place where it will break.</summary>
    public static float Break(Vector3 p,float end)
    {
        float least=9;
        for(int i=0;i<Slats;i+=2){var s=Slat(i,end);if(s.side*p.X>0&&Abs(p.Y-s.y)<.09f)least=Min(least,Abs(p.Z-s.z1));}
        return least;
    }
    /// <summary>Splintered end of a broken board: every fibre has a length of its own.</summary>
    public static float Fibre(float y,int seed)=>.055f*Sin(y*41+seed*1.7f)+.034f*Sin(y*103+seed*2.9f)+.012f*Sin(y*229+seed);
    public override bool Bars=>true;
    readonly float end;
    public Stakes(float tail)
    {
        end=tail-.123f;Net.Drag=.1f;Net.Thick=.008f;Net.Damp=1.1f;rounds=16;weigh=true;
        Dice r=new(733);
        for(int s=-1;s<=1;s+=2)for(int k=1;k<=Posts;k++){
            const int rows=11;var way=new Vector3[rows];
            for(int q=0;q<rows;q++)way[q]=V(s*X0,Lerp(Foot,Head,q/(rows-1f)),Post(k,end));
            var b=Truss(way,Z,V(s*.05f,0,0),.044f,.0035f);
            for(int e=0;e<3;e++){Net.Hang(b.First+3*(rows-1)+e,0,r.Range(.05f,.12f));Net.Hang(b.First+e,0,r.Range(.004f,.012f));}
        }
    }
    // Three chords with diagonals: stiff in bending without a turning axis of its own.
    Band Truss(Vector3[] way,Vector3 across,Vector3 deep,float half,float give)
    {
        var b=new Band{First=Net.Points,Rows=way.Length,Stride=3,Way=way,Across=across};
        foreach(var p in way){Net.Node(p-across*half);Net.Node(p+across*half);Net.Node(p+deep);}
        for(int q=0;q<way.Length;q++){
            int i=b.First+3*q;
            for(int e=0;e<3;e++)Net.Tie(i+e,i+(e+1)%3,1,9);
            if(q+1==way.Length)break;
            for(int e=0;e<3;e++)for(int n=0;n<3;n++)Net.Tie(i+e,i+3+n,1,9,give);
            Net.Cell(i,i+1,i+3,i+4);
        }
        bands.Add(b);return b;
    }
    /// <summary>Tells whether the curtain in front of a place has gone.</summary>
    public Func<Vector3,bool> Torn;
    readonly bool[] held=new bool[2*Posts];readonly float[] give=new float[2];Transform3D pose,back;Vector3 ride;
    // The sheet in front of a post keeps it from swinging out.
    protected override void After()
    {
        for(int i=0;i<held.Length;i++){
            if(!held[i])continue;
            // One which has lost its foot stays well behind the cloth, or its bright edge would come through.
            var b=bands[i];float side=i<Posts?-1:1,limit=Down[i]?X0-.045f:X0+.004f+.35f*give[i<Posts?0:1];
            for(int n=b.First;n<b.First+3*b.Rows;n++){
                var p=back*Net.X[n];float most=limit+((n-b.First)%3==2?.05f:0);
                // Torn off at both ends it still lies in the box and rides along.
                float z=Math.Clamp(p.Z,b.Way[4].Z-.9f,b.Way[4].Z+1),y=Max(p.Y,Foot-.02f);
                if(z!=p.Z||y!=p.Y){p.Z=z;p.Y=y;if(p.X*side>most)p.X=most*side;Net.X[n]=pose*p;Net.Old[n]=Net.X[n]-ride;continue;}
                if(p.X*side<=most)continue;
                p.X=most*side;Net.X[n]=pose*p;Net.Old[n]=Net.Old[n].Lerp(Net.X[n],.5f);
            }
        }
    }
    /// <summary>True once the foot has left the floor.</summary>
    public readonly bool[] Down=new bool[2*Posts];
    public override void Start(Wreck w){base.Start(w);Array.Clear(Down);}
    public override void Load(Wreck w)
    {
        bed=pose=w.TrailerPose;back=pose.AffineInverse();ride=w.Trailer.V/240;var now=pose;Net.Frame=_=>now;Net.Obstacles();
        for(int i=0;i<2;i++)give[i]=w.Swell[i];
        for(int i=0;i<held.Length;i++)held[i]=Torn!=null&&!Torn(bands[i].Way[4]);
        for(int i=0;i<Down.Length;i++)if(!Down[i]){int n=bands[i].First+3;Down[i]=(back*Net.X[n]).DistanceSquaredTo(Net.Rest(n))>.0025f;}
        foreach(var c in w.Cargo)Net.Add(c);
        Net.Add(pose*new Transform3D(Basis.Identity,V(0,1.128f,(end+Tarpaulin.Front)*.5f)),V(1.235f,.16f,(end-Tarpaulin.Front)*.5f),w.Trailer.V);
        foreach(var wall in w.Walls)if(!wall.Rail)Net.Add(wall.Pose,wall.Half,Vector3.Zero);
    }
}
