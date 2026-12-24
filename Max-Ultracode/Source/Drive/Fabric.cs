using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Coated cloth or cracked laminated glass as a net of points in the lane frame. Links keep
/// the lengths, stitches hold the two rims of a tear line together until the pull parts them,
/// hooks tie single points to the vehicle. Position based, two hundred and forty steps a second.</summary>
public sealed class Fabric
{
    struct Link{public int A,B;public float Rest,Soft,Limit,Give;}
    struct Hook{public int Node,Host;public Vector3 Home;public float Limit;}
    public Vector3[] X=[],Old=[];
    /// <summary>Share of a step which has not been solved yet. In slow motion a step lasts several
    /// pictures, the points move on by themselves meanwhile.</summary>
    public float Ahead;
    public Vector3 Now(int i)=>X[i]+(X[i]-Old[i])*Ahead;
    /// <summary>Last finished state in the axes of the vehicle, by turns: place with the opening of the
    /// tear line, normal. The picture reads it while the next one is being solved.</summary>
    public Vector4[] Shown=[];Vector4[] spare=[];Vector3[] place=[];
    public void Publish(Transform3D pose)
    {
        if(spare.Length!=2*X.Length){spare=new Vector4[2*X.Length];place=new Vector3[X.Length];}
        var back=pose.AffineInverse();var turn=back.Basis;var o=spare;
        for(int i=0;i<X.Length;i++)place[i]=Now(i);
        // A stitch which holds gives a little under a shock. The picture shows no slit there, the
        // copies of a point lie together. The first copy is always A.
        for(int i=0;i<alive;i++)if(links[i].Rest==0)place[links[i].A]=(place[links[i].A]+place[links[i].B])*.5f;
        for(int i=0;i<alive;i++)if(links[i].Rest==0)place[links[i].B]=place[links[i].A];
        for(int i=0;i<X.Length;i++){
            var p=back*place[i];var n=turn*Normal[i];
            o[2*i]=new(p.X,p.Y,p.Z,Open[i]);o[2*i+1]=new(n.X,n.Y,n.Z,0);
        }
        spare=Shown;Shown=o;
    }
    float[] free=[];
    readonly List<Vector3> rest=[];readonly List<float> mass=[];
    readonly List<Link> build=[];readonly List<Hook> ties=[];
    Link[] links=[];Hook[] hooks=[];int alive,tied;
    public int Points=>rest.Count;
    /// <summary>Share of stitches and hooks which have parted.</summary>
    public int Parted {get;private set;}
    public float Drag=.9f,Thick=.012f,Damp=.35f;
    /// <summary>How hard an obstacle at this place leans on the sheet, 0 to 1. Without it any touch counts.</summary>
    public Func<Vector3,float> Bearing;
    /// <summary>How far a load runs along the threads.</summary>
    public float Spread=.9f;
    public Func<int,Transform3D> Frame;
    /// <summary>Cells for the shading, four points each, with the outer side towards the normal.</summary>
    readonly List<(int a,int b,int c,int d)> cells=[];
    public Vector3[] Normal=[];
    public void Cell(int a,int b,int c,int d)=>cells.Add((a,b,c,d));
    public int Node(Vector3 p,float inverse=1){rest.Add(p);mass.Add(inverse);return rest.Count-1;}
    public Vector3 Rest(int i)=>rest[i];
    /// <summary>With a yield strain the link keeps what it was bent beyond it.</summary>
    public void Tie(int a,int b,float soft,float limit,float give=0)=>build.Add(new(){A=a,B=b,Rest=rest[a].DistanceTo(rest[b]),Soft=soft,Limit=limit,Give=give});
    /// <summary>Two copies of one point on both rims of a tear line. The limit is the pull in metres.</summary>
    public void Stitch(int a,int b,float limit)=>build.Add(new(){A=a,B=b,Rest=0,Soft=1,Limit=limit});
    /// <summary>1 where a rim of a tear line has come off its neighbour.</summary>
    public float[] Open=[];
    public void Hang(int node,int host,float limit)=>ties.Add(new(){Node=node,Host=host,Home=rest[node],Limit=limit});
    public void Start(Transform3D pose,Func<Vector3,Vector3> speed,float h)
    {
        int n=rest.Count;
        if(X.Length!=n){X=new Vector3[n];Old=new Vector3[n];Normal=new Vector3[n];strain=new float[n];load=new float[n];Open=new float[n];free=mass.ToArray();}
        Array.Clear(strain);Array.Clear(load);Array.Clear(Open);
        for(int i=0;i<n;i++){X[i]=pose*rest[i];Old[i]=X[i]-speed(X[i])*h;}
        Ahead=0;rims.Clear();links=build.ToArray();hooks=ties.ToArray();alive=links.Length;tied=hooks.Length;Parted=0;
    }
    /// <summary>Cuts the stitches and hooks inside a ball, where a hard edge went through the sheet.</summary>
    public void Cut(Vector3 at,float radius)
    {
        float r=radius*radius;
        for(int i=0;i<alive;i++)if(links[i].Rest==0&&X[links[i].A].DistanceSquaredTo(at)<r)Part(i--);
        for(int i=0;i<tied;i++)if(X[hooks[i].Node].DistanceSquaredTo(at)<r)Unhook(i--);
    }
    // Stitches which have parted. The frayed rims show where they have moved away from each other.
    readonly List<(int a,int b)> rims=[];
    void Part(int i){if(links[i].Rest==0)rims.Add((links[i].A,links[i].B));links[i]=links[--alive];Parted++;}
    /// <summary>Hooks on bent steel follow it. The rule turns a place at rest into the present one.</summary>
    public void Shift(int host,Func<Vector3,Vector3> rule)
    {
        for(int i=0;i<tied;i++)if(hooks[i].Host==host)hooks[i].Home=rule(rest[hooks[i].Node]);
    }
    /// <summary>Parts every link between two pairs of points.</summary>
    public void Sever(int a,int b,int c,int d)
    {
        for(int i=0;i<alive;i++){
            int p=links[i].A,q=links[i].B;
            bool lowP=p<=Math.Max(a,b),lowQ=q<=Math.Max(a,b);
            if(lowP!=lowQ&&Math.Min(p,q)>=Math.Min(a,b)-2&&Math.Max(p,q)<=Math.Max(c,d)+2)Part(i--);
        }
    }
    public void Release(int node){for(int i=0;i<tied;i++)if(hooks[i].Node==node){Unhook(i);return;}}
    void Unhook(int i){(hooks[i],hooks[tied-1])=(hooks[tied-1],hooks[i]);tied--;Parted++;}
    readonly struct Drum(Vector3 x,Vector3 axis,float half,float radius,Vector3 v)
    {
        public readonly Vector3 X=x,Axis=axis,V=v;public readonly float Half=half,Radius=radius;
    }
    readonly List<Drum> drums=[];
    readonly List<(Transform3D pose,Transform3D back,Vector3 half,Vector3 v)> boxes=[];
    public void Obstacles(){drums.Clear();boxes.Clear();}
    public void Add(Chunk c)
    {
        if(c.Drum)drums.Add(new(c.X,c.R.X,c.Half.X,c.Half.Y,c.V));
        else Add(c.Pose,c.Half,c.V);
    }
    public void Add(Transform3D pose,Vector3 half,Vector3 v)=>boxes.Add((pose,pose.AffineInverse(),half,v));
    public void Step(float h,Vector3 wind,int rounds)
    {
        Move(h,wind);
        for(int k=0;k<rounds;k++){
            Pull();
            Hold();
        }
        Rip();
        Push(h);
    }
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Move(float h,Vector3 wind)
    {
        // The drag of a thin sheet is far larger than its weight, so it flutters and sinks slowly.
        float keep=Exp(-Damp*h),air=1-Exp(-Drag*h);var pull=Y*(-9.81f*h*h);var gust=wind*h;
        for(int i=0;i<X.Length;i++){
            var step=X[i]-Old[i];float l=step.LengthSquared();
            if(l>.0225f)step*=.15f/Sqrt(l);
            Old[i]=X[i];
            step=step*keep+(gust-step)*air;
            X[i]+=step+pull;
        }
    }
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Pull()
    {
        var x=X;var l=links;
        for(int i=0;i<alive;i++){
            ref var t=ref l[i];
            var d=x[t.B]-x[t.A];
            if(t.Rest==0){d*=.5f;x[t.A]+=d;x[t.B]-=d;continue;}
            float s=d.LengthSquared();if(s<1e-10f)continue;
            float len=Sqrt(s),e=len-t.Rest;
            // Cloth resists a pull and folds under pressure.
            float k=(e>0?.5f:.5f*t.Soft)*e/len;
            d*=k;x[t.A]+=d;x[t.B]-=d;
        }
    }
    void Hold()
    {
        int last=-1;var pose=Transform3D.Identity;
        for(int i=0;i<tied;i++){
            var k=hooks[i];
            if(k.Host!=last){last=k.Host;pose=Frame(last);}
            X[k.Node]=pose*k.Home;
        }
    }
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Rip()
    {
        // A sheet pulls hardest where it has just been torn, the rip runs on from point to point.
        for(int i=0;i<alive;i++){
            ref var t=ref links[i];
            // Its own weight never tears the sheet, only cargo or bent steel which leans on it.
            if(load[t.A]+load[t.B]<.12f)continue;
            float d=X[t.A].DistanceTo(X[t.B]);
            if(t.Give>0){float s=d/t.Rest-1;if(Abs(s)>t.Give)t.Rest+=(d-t.Rest*(1+Sign(s)*t.Give))*.35f;continue;}
            if(t.Rest==0?d>t.Limit:d>t.Rest*(1+t.Limit))Part(i--);
        }
        for(int i=0;i<tied;i++){
            var k=hooks[i];
            // The hook took the point back to its place. The strain of its links tells the load.
            if(k.Limit<strain[k.Node]&&load[k.Node]>.06f)Unhook(i--);
        }
    }
    float[] strain=[],load=[];
    public void Press(int node,float amount)=>load[node]=Max(load[node],amount);
    /// <summary>Largest stretch of the links at every point, for the hooks.</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public void Weigh()
    {
        Array.Clear(strain);
        for(int i=0;i<load.Length;i++)load[i]*=.985f;
        for(int i=0;i<alive;i++){
            ref var t=ref links[i];
            // The load runs along the threads to the neighbours.
            float m=Max(load[t.A],load[t.B])*(t.Rest==0?.97f:Spread);
            if(m>load[t.A])load[t.A]=m;else if(m>load[t.B])load[t.B]=m;
            if(t.Rest==0)continue;
            float e=X[t.A].DistanceTo(X[t.B])/t.Rest-1;
            if(e>strain[t.A])strain[t.A]=e;if(e>strain[t.B])strain[t.B]=e;
        }
    }
    public void Shade()
    {
        Array.Clear(Normal);
        foreach(var (a,b,c,d) in cells){
            var n=(X[c]-X[b]).Cross(X[d]-X[a]);
            Normal[a]+=n;Normal[b]+=n;Normal[c]+=n;Normal[d]+=n;
        }
        // The rims of a line which still holds are shaded as one sheet.
        for(int i=0;i<alive;i++){
            ref var t=ref links[i];if(t.Rest!=0)continue;
            var n=Normal[t.A]+Normal[t.B];Normal[t.A]=Normal[t.B]=n;
        }
        Array.Clear(Open);
        foreach(var (a,b) in rims){
            float o=S(.02f,.09f,X[a].DistanceTo(X[b]));
            Open[a]=Max(Open[a],o);Open[b]=Max(Open[b],o);
            if(o<.5f){var n=(Normal[a]+Normal[b])*.5f;Normal[a]=Normal[a].Lerp(n,1-2*o);Normal[b]=Normal[b].Lerp(n,1-2*o);}
        }
        for(int i=0;i<Normal.Length;i++){float l=Normal[i].Length();Normal[i]=l>1e-9f?Normal[i]/l:Y;}
    }
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Push(float h)
    {
        for(int i=0;i<X.Length;i++){
            var p=X[i];bool hit=false;
            foreach(var d in drums){
                var q=p-d.X;float along=q.Dot(d.Axis);
                if(Abs(along)>d.Half+.03f)continue;
                var r=q-d.Axis*along;float l=r.Length(),need=d.Radius+Thick;
                if(l>=need||l<.05f)continue;
                p+=r*((need-l)/l);hit=true;load[i]=Max(load[i],Bearing?.Invoke(p)??1);
            }
            foreach(var (pose,back,half,_) in boxes){
                var q=back*p;var a=q.Abs()-half-Vector3.One*Thick;
                if(a.X>=0||a.Y>=0||a.Z>=0)continue;
                if(a.Y>a.X&&a.Y>a.Z)q.Y=Sign(q.Y)*(half.Y+Thick);
                else if(a.X>a.Z)q.X=Sign(q.X)*(half.X+Thick);
                else q.Z=Sign(q.Z)*(half.Z+Thick);
                p=pose*q;hit=true;
            }
            const float lying=.012f;
            if(p.Y<lying){p.Y=lying;hit=true;}
            if(hit){X[i]=p;Old[i]=Old[i].Lerp(p,.35f);}
        }
    }
}
