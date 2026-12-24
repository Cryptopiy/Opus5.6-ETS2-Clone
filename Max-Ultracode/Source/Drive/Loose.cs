using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>A part which has left its mounts. A box, or a drum lying along local X.</summary>
public sealed class Chunk
{
    public Vector3 X,V,W,Half,Inertia;
    public Basis R=Basis.Identity;
    public float Weight,Bounce=.16f,Rub=.52f,Lag;
    /// <summary>Hardest closing speed since the sound stage last looked, m/s.</summary>
    public float Knock;
    public bool Drum,Asleep,Ghost;
    public int Id;
    float calm;
    public Transform3D Pose
    {
        get{
            if(Asleep||Lag<=0)return new(R,X);
            float a=W.Length()*Lag;
            return new(a>1e-6f?new Basis(W.Normalized(),a)*R:R,X+V*Lag);
        }
    }
    public Chunk(Transform3D pose,Vector3 half,float weight,bool drum=false)
    {
        R=pose.Basis.Orthonormalized();X=pose.Origin;Half=half;Weight=weight;Drum=drum;
        var s=half*half;
        Inertia=drum?V(.5f*s.Y,(3*s.Y+4*s.X)/12,(3*s.Y+4*s.X)/12)*weight:V(s.Y+s.Z,s.X+s.Z,s.X+s.Y)*(weight/3);
        Inertia=Inertia.Max(Vector3.One*(weight*.0009f));
    }
    public Vector3 Turn(Vector3 t)=>R*((R.Transposed()*t)/Inertia);
    public Vector3 Speed(Vector3 p)=>V+W.Cross(p-X);
    public Vector3 At(Vector3 local)=>X+R*local;
    /// <summary>Flat dent in the hull, in body axes: where, which way inwards and how deep.</summary>
    public struct Dent{public Vector3 At,In;public float Depth,Wide;}
    public const int MostDents=6;
    public readonly Dent[] Dents=new Dent[MostDents];
    public int Dented,Marks;
    /// <summary>Metres of dent for the square of the closing speed. Zero is a hard body.</summary>
    public float Soft;
    public void Bruise(Vector3 p,Vector3 n,float speed,float most=.5f,float wide=1)
    {
        if(Soft<=0||speed<2)return;
        float depth=Min(most,Soft*(speed-1.6f)*(speed-1.6f));
        var back=R.Transposed();var at=back*(p-X);var into=back*n;int slot=-1;
        for(int i=0;i<Dented;i++)if(Dents[i].In.Dot(into)>.86f&&Dents[i].At.DistanceTo(at)<2.6f){slot=i;break;}
        if(slot<0){
            if(depth<.03f)return;
            if(Dented<MostDents)slot=Dented++;
            else{slot=0;for(int i=1;i<MostDents;i++)if(Dents[i].Depth<Dents[slot].Depth)slot=i;if(Dents[slot].Depth>depth)return;Dents[slot]=default;}
            Dents[slot]=new(){At=at,In=into,Depth=depth,Wide=wide};Marks++;return;
        }
        ref var d=ref Dents[slot];
        if(depth<=d.Depth+.004f)return;
        d.At=d.At.Lerp(at,.4f);d.In=d.In.Lerp(into,.3f).Normalized();d.Depth=depth;d.Wide=Max(d.Wide,wide);Marks++;
    }
    public void Kick(Vector3 r,Vector3 j){V+=j/Weight;W+=Turn(r.Cross(j));}
    public void Wake(){Asleep=false;calm=0;}
    /// <summary>Points of the hull which can touch a surface with the given normal.</summary>
    public int Hull(Vector3 n,Span<Vector3> list)
    {
        if(!Drum){
            for(int i=0;i<8;i++)list[i]=At(Half*V((i&1)*2-1,(i&2)-1,(i&4)*.5f-1));
            return 8;
        }
        var axis=R.X;var down=-(n-axis*n.Dot(axis));
        float tilt=down.Length();
        if(tilt>.09f){
            down*=Half.Y/tilt;
            list[0]=X+axis*Half.X+down;list[1]=X-axis*Half.X+down;
            return 2;
        }
        for(int i=0;i<8;i++){
            float a=(i&3)*PI*.5f;
            list[i]=X+axis*(i<4?Half.X:-Half.X)+(R.Y*Cos(a)+R.Z*Sin(a))*Half.Y;
        }
        return 8;
    }
    public void Meet(Vector3 p,Vector3 n,float depth,Vector3 surface,float rub,float bounce)
    {
        var r=p-X;
        var v=Speed(p)-surface;
        float vn=v.Dot(n);
        float k=1/Weight+n.Dot(Turn(r.Cross(n)).Cross(r));
        float j=vn<0?-(1+(vn<-.9f?bounce:0))*vn/k:0;
        if(j>0){
            Knock=Max(Knock,-vn);
            if(Soft>0&&vn<-2)Bruise(p,n,-vn);
            Kick(r,n*j);
            v=Speed(p)-surface;v-=n*v.Dot(n);
            float s=v.Length();
            if(s>.0002f){
                v/=s;
                float side=1/Weight+v.Dot(Turn(r.Cross(v)).Cross(r));
                Kick(r,v*-Min(s/side,rub*j));
            }
        }
        X+=n*(Max(0,depth-.0015f)*.31f);
    }
    public void Drift(float h)
    {
        X+=V*h;
        float a=W.Length()*h;
        if(a>1e-8f){
            // Keep the angular momentum: a rolling wheel stays upright by itself.
            var l=R*((R.Transposed()*W)*Inertia);
            R=(new Basis(W/(a/h),a)*R).Orthonormalized();
            W=Turn(l);
        }
        W*=1-h*.16f;
    }
    public void Rest(float h,bool stand)
    {
        bool still=stand&&V.LengthSquared()<.0052f&&W.LengthSquared()<.032f;
        calm=still?calm+h:0;
        if(calm>.32f){Asleep=true;V=W=Vector3.Zero;}
    }
}

/// <summary>Box fixed to one of the two moving vehicles, or a wall of the site.</summary>
public struct Shelf
{
    public Vector3 Centre,Half;
    public Mass Body;
    public bool Off;
    public Shelf(Mass body,Vector3 low,Vector3 high){Body=body;Centre=(low+high)*.5f;Half=(high-low)*.5f;Off=false;}
}

public sealed partial class Wreck
{
    const float Slow=.002f;
    public readonly List<Chunk> Scrap=new(48);
    float wait;
    // Torn parts and shifted cargo take a coarser step than the crush zone, but in time with it: the
    // lashings feel the trailer of this moment and not the one at the end of the picture.
    void Loosen()
    {
        if(!Struck){
            for(int i=0;i<Cargo.Count;i++){
                var c=Cargo[i];var pose=Trailer.Pose*HomePose(i);
                c.X=pose.Origin;c.R=pose.Basis;c.V=Trailer.Speed(c.X);c.W=Trailer.W;
            }
            return;
        }
        wait+=Step;
        if(wait<Slow-1e-6f)return;
        wait-=Slow;
        Stow(Slow);
        foreach(var c in Scrap)Fall(c,Slow);
    }
    void Fall(Chunk c,float h)
    {
        if(c.Asleep)return;
        c.V-=Y*(9.81f*h);
        bool stand=Ground(c);
        if(c.Id>=200+Kammweg.Piece.Slat)stand|=Floor(c);
        Barriers(c);
        c.Drift(h);
        c.Rest(h,stand);
        if(c.X.Y<-3||!c.X.IsFinite()){c.Asleep=true;c.Ghost=true;}
    }
    // Light boards can come to rest on the deck they stood on.
    bool Floor(Chunk c)
    {
        if(Shelves.Length==0)return false;
        ref var s=ref Shelves[0];
        if(Abs(s.Body.Local(c.X).Y-s.Centre.Y)>s.Half.Y+c.Half.Length())return false;
        Span<Vector3> hull=stackalloc Vector3[8];
        int n=c.Hull(Trailer.R.Y,hull);bool touch=false;
        for(int i=0;i<n;i++){
            var p=s.Body.Local(hull[i])-s.Centre;var over=p.Abs()-s.Half;
            if(over.X>=0||over.Y>=0||over.Z>=0||p.Y<0||over.Y<-.2f)continue;
            c.Meet(hull[i],s.Body.R.Y,-over.Y,s.Body.Speed(hull[i]),c.Rub,.1f);touch=true;
        }
        return touch&&Trailer.V.LengthSquared()<.002f;
    }
    bool Ground(Chunk c)
    {
        Span<Vector3> hull=stackalloc Vector3[8];
        int n=c.Hull(Y,hull);
        bool touch=false;
        for(int i=0;i<n;i++){
            var p=hull[i];
            if(p.Y>=0)continue;
            c.Meet(p,Y,-p.Y,Vector3.Zero,c.Rub,c.Bounce);
            touch=true;
        }
        if(touch&&c.Drum)c.W*=1-.0011f;
        return touch;
    }
    void Barriers(Chunk c)
    {
        float size=c.Half.Length();
        Span<Vector3> hull=stackalloc Vector3[8];
        foreach(var wall in Walls){
            float gap=wall.Gap(c.X);
            if(gap>size)continue;
            Rim(c,wall);
            var q=wall.Local(c.X);
            var n=Exit(q,wall.Half);
            int count=c.Hull(wall.Pose.Basis*n,hull);
            for(int i=0;i<count;i++){
                var p=wall.Local(hull[i]);
                var over=p.Abs()-wall.Half;
                if(over.X>=0||over.Y>=0||over.Z>=0)continue;
                var face=Exit(p,wall.Half);
                float depth=-face.Abs().Dot(over);
                c.Meet(hull[i],wall.Pose.Basis*face,depth,Vector3.Zero,.45f,.2f);
            }
        }
    }
    // A long piece can lie across the rim of the wall, where none of its own corners touch.
    static void Rim(Chunk c,in Slab wall)
    {
        if(wall.Rail)return;
        var q=wall.Local(c.X);
        float size=c.Half.Length();
        var inv=c.R.Transposed();
        // The upper rims, and the upright arrises where a drum leans round the corner.
        bool level=wall.Half.Y<=q.Y+size&&wall.Half.Y>=q.Y-size;
        if(level)for(int s=-1;s<=1;s+=2)for(int i=-3;i<=3;i++)
            Touch(V(Math.Clamp(q.X+i*size*.28f,-wall.Half.X,wall.Half.X),wall.Half.Y,s*wall.Half.Z),wall);
        if(c.Drum)for(int s=0;s<4;s++){
            float x=(s&1)==0?-wall.Half.X:wall.Half.X,z=(s&2)==0?-wall.Half.Z:wall.Half.Z;
            if(Abs(q.X-x)>size||Abs(q.Z-z)>size)continue;
            for(int i=-3;i<=3;i++)Touch(V(x,Math.Clamp(q.Y+i*size*.28f,-wall.Half.Y,wall.Half.Y),z),wall);
        }
        void Touch(Vector3 p,in Slab wall)
        {
            var world=wall.Pose*p;
            var l=inv*(world-c.X);
            float ax=Abs(l.X)-c.Half.X,d;Vector3 n;
            if(ax>=0)return;
            if(c.Drum){
                float r=Sqrt(l.Y*l.Y+l.Z*l.Z);d=r-c.Half.Y;
                if(d>=0||r<.001f)return;
                n=ax>d?X*Sign(l.X):V(0,l.Y/r,l.Z/r);d=Max(d,ax);
            }else{
                var over=l.Abs()-c.Half;
                if(over.X>=0||over.Y>=0||over.Z>=0)return;
                n=Exit(l,c.Half);d=n.Abs().Dot(over);
            }
            c.Meet(world,c.R*-n,-d,Vector3.Zero,.4f,.08f);
        }
    }
    /// <summary>Normal of the nearest face of a box, for a point in box axes.</summary>
    static Vector3 Exit(Vector3 p,Vector3 half)
    {
        var over=p.Abs()-half;
        if(over.X>over.Y&&over.X>over.Z)return X*Sign(p.X);
        return over.Y>over.Z?Y*Sign(p.Y):Z*Sign(p.Z);
    }
    public readonly Chunk[] Wheels=new Chunk[2];
    void Shed(Tread t)
    {
        int i=t.Side<0?0:1;
        var hub=Tractor.At(t.Home+t.Shift+Y*.5f);
        var speed=Tractor.Speed(hub);
        var c=new Chunk(new(Tractor.R*RY(t.Toe),hub),V(.15f,.512f,.512f),116,true){Id=100+i,Bounce=.36f,Rub=.66f};
        c.V=speed*.55f+Tractor.R*V(t.Side*(2.1f+.05f*Entry),1.35f,1.6f);
        c.W=Tractor.R*V(-Entry*.52f,-t.Side*1.1f,t.Side*.7f);
        Wheels[i]=c;Scrap.Add(c);
    }
}
