using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

/// <summary>What a collision with the player has left on the body of a road user. Only the picture
/// reads it, the driver behind the wheel goes on as before.</summary>
public struct Bruise
{
    /// <summary>1 rear, 2 front, 3 left, 4 right side of the vehicle.</summary>
    public int Face,Seed;
    public float Middle,Half,Plane,Depth,Low,High;
    public readonly Vector4 Dent=>new(Middle,Half,Plane,Depth);
    /// <summary>Flat doors of a box or trailer, which do not follow the folds of the sheet.</summary>
    public bool Flat;
    public readonly Vector4 Blow=>new(Face,(Flat?-1:1)*(.004f+Seed%97*.0103f),Low,High);
    /// <summary>Joins another blow. The deeper one decides on the side, a longer scrape widens the strip.</summary>
    public bool Add(in Bruise b)
    {
        if(Face==0||Face!=b.Face){
            if(b.Depth<=Depth+.004f)return false;
            this=b;return true;
        }
        float low=Min(Middle-Half,b.Middle-b.Half),high=Max(Middle+Half,b.Middle+b.Half);
        bool more=b.Depth>Depth+.004f||high-low>2*Half+.06f;
        if(!more)return false;
        Middle=(low+high)*.5f;Half=(high-low)*.5f;Depth=Max(Depth,b.Depth);return true;
    }
}

public sealed partial class Flow
{
    /// <summary>One new blow for the flying parts: place in the world, axes of the road, speeds.</summary>
    public readonly record struct Blow(Vector3 At,Vector3 Out,Vector3 Up,Vector3 Ahead,float Wide,float Ours,float Theirs,float Depth,uint Paint,bool Side,bool Rear);
    public readonly List<Blow> Blows=new(16);
    void Mark(Dynamics car,float center,int sign,Traveller other,in Stopped stationary,float lo,float hi,float direction,float overlap,float force,bool side,bool ahead)
    {
        var kind=other?.Kind??stationary.Kind;var size=Fleet.Size(kind);
        float t=side?(lo+hi)*.5f:ahead?lo:hi;
        var q=route.Sample(car.S+t);
        float ours=PlayerSide(car,t,q),theirs=other!=null?Offset(other,q):q.Lane+stationary.Offset;
        var b=new Bruise{Seed=other?.Id??stationary.S,Low=.1f,High=9};
        bool large=Fleet.Large(kind);float place;
        if(side){
            b.Face=direction*sign<0?3:4;b.Plane=size.Width*.5f*(b.Face==3?-1:1);
            float z0=-(lo-center)*sign,z1=-(hi-center)*sign;
            b.Middle=(z0+z1)*.5f;b.Half=Abs(z1-z0)*.5f;b.Low=large?.5f:.3f;b.High=large?2.2f:1.25f;
            b.Depth=Math.Clamp(.018f+overlap*.8f+force*.0035f,.02f,large?.07f:.13f);
            place=b.Middle;
        }else{
            // The near end of the other vehicle meets the nose, the far end our tail.
            bool rear=ahead==(sign==1);
            b.Face=rear?1:2;b.Plane=rear?Fleet.Tail(kind):size.Front;place=b.Plane;
            float x=(ours-theirs)*sign,w=size.Width*.5f,l=Max(-w,x-1.25f),r=Min(w,x+1.25f);
            b.Middle=(l+r)*.5f;b.Half=Max(.1f,(r-l)*.5f);
            // The doors of a lorry give way as one wall.
            b.Flat=large&&rear;if(b.Flat&&b.Half>.6f){b.Middle=0;b.Half=1.7f;}
            b.Depth=Min(large?.34f:.54f,(large?.0011f:.0027f)*force*force+.012f*force);
        }
        if(b.Depth<.02f||force<1.1f&&!side)return;
        bool aft=Fleet.Long(kind)&&place>1.6f,fresh;float was;
        if(other!=null){
            ref var d=ref aft?ref other.Aft:ref other.Dented;
            was=d.Face==b.Face?d.Depth:0;fresh=d.Add(b);if(fresh)other.Marks++;
        }else{
            int i=Closure.Cars.Length-1;while(i>=0&&Closure.Cars[i].S!=stationary.S)i--;
            if(i<0)return;
            ref var d=ref Closure.Dents[i];was=d.Face==b.Face?d.Depth:0;fresh=d.Add(b);if(fresh)Closure.Marks++;
        }
        if(!fresh||Blows.Count>12)return;
        uint paint=other!=null?Fleet.Colour(kind,other.Id):Fleet.Colour(kind,1);
        float edge=side?theirs+Sign(ours-theirs)*size.Width*.5f:theirs+(b.Middle*sign);
        Blows.Add(new(q.P(edge,.021f),side?q.R*Sign(ours-theirs):q.F*(ahead?-1:1),q.U,q.F,side?b.Half:b.Half,car.Velocity,other?.Velocity*sign??0,b.Depth-was,paint,side,b.Face==1));
    }
    /// <summary>Test view: every road user near the camera carries a print of a blow at this speed.</summary>
    internal void Batter(float force)
    {
        foreach(var list in new[]{Away,Toward})foreach(var u in list){
            var b=Sample(u.Kind,u.Id,1+u.Id%4,force);
            if(Fleet.Long(u.Kind)&&b.Face==1)u.Aft.Add(b);else u.Dented.Add(b);
            u.Marks++;
        }
    }
    /// <summary>Print of a typical blow against one side of a vehicle, for the tests.</summary>
    internal static Bruise Sample(Vehicle kind,int id,int face,float force)
    {
        var s=Fleet.Size(kind);bool large=Fleet.Large(kind);
        var b=new Bruise{Face=face,Seed=id,Low=.1f,High=9};
        if(face<3){b.Plane=face==1?Fleet.Tail(kind):s.Front;b.Middle=(Hash(id)-.5f)*.8f;b.Half=.6f+.4f*Hash(id*3);b.Flat=large&&face==1;if(b.Flat){b.Middle=0;b.Half=1.7f;}b.Depth=Min(large?.34f:.54f,(large?.0011f:.0027f)*force*force+.012f*force);}
        else{b.Plane=s.Width*(face==3?-.5f:.5f);b.Half=1.2f;b.Low=large?.5f:.3f;b.High=large?2.2f:1.25f;b.Depth=large?.07f:.12f;}
        return b;
    }
}

/// <summary>Bumper plastic, lamp glass and dirt which fly off a road user.</summary>
public sealed class Splinters
{
    const int N=220;
    struct Bit{public Vector3 X,V,Spin,Theta,Size,Ground,Up;public Color Tint;public float Age,Life,Skin;public bool Live,Still;}
    readonly Bit[] bits=new Bit[N];readonly float[] data=new float[16*N];
    readonly MultiMesh all;readonly MultiMeshInstance3D node;
    int next,alive;Dice dice=new(907);
    public Splinters(Node3D root,Materials mats)
    {
        var chip=new Model();mats.Standard("fragment",.38f,.05f,true);
        chip["fragment"].Plate([V(-.62f,0,-.469f),V(.42f,-.08f,-.371f),V(.566f,.045f,.177f),V(-.15f,.0f,.59f)],Y*.42f,White);
        all=new(){TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,InstanceCount=N,Mesh=chip.Bake(mats,"RoadShard")};
        root.AddChild(node=new(){Name="RoadSplinters",Multimesh=all,Layers=64,Visible=false});
    }
    public void Clear(){Array.Clear(bits);alive=0;node.Visible=false;}
    Vector3 Any(float a)=>V(dice.Range(-a,a),dice.Range(-a,a),dice.Range(-a,a));
    void Throw(in Flow.Blow b,Vector3 at,Vector3 v,Vector3 size,uint tint,float life)
    {
        bits[next]=new(){X=at,V=v,Size=size,Tint=C(tint),Ground=b.At,Up=b.Up,Life=life,Skin=Min(size.Y,.02f)*.25f+.004f,Live=true,
            Spin=Any(16),Theta=Any(3)};
        next=(next+1)%N;
    }
    public void Tick(float dt,List<Flow.Blow> blows)
    {
        foreach(var b in blows)Burst(b);
        blows.Clear();
        if(alive==0&&!node.Visible)return;
        alive=0;var middle=Vector3.Zero;
        for(int i=0;i<N;i++){
            ref var p=ref bits[i];int j=16*i;
            if(!p.Live){Array.Clear(data,j,16);continue;}
            p.Age+=dt;
            if(p.Age>p.Life){p.Live=false;Array.Clear(data,j,16);continue;}
            if(!p.Still){
                p.V+=(Y*-9.81f-p.V*(.12f+.05f*p.V.Length()))*dt;p.X+=p.V*dt;p.Theta+=p.Spin*dt;
                float h=(p.X-p.Ground).Dot(p.Up)-p.Skin;
                if(h<0){
                    p.X-=p.Up*h;float n=p.V.Dot(p.Up);var slide=p.V-p.Up*n;
                    p.V=slide*(n<-1?.72f:Max(0,1-dt*6))+p.Up*(n<-.6f?-n*.26f:0);
                    p.Spin*=n<-.6f?.6f:Max(0,1-dt*8);
                    // At rest it lies flat.
                    if(n>-.6f){p.Theta.X=Damp(p.Theta.X,Round(p.Theta.X/PI)*PI,9,dt);p.Theta.Z=Damp(p.Theta.Z,Round(p.Theta.Z/PI)*PI,9,dt);}
                    if(p.V.LengthSquared()<.02f&&p.Spin.LengthSquared()<.2f)p.Still=true;
                }
            }
            if(alive++==0)middle=p.X;
            var turn=RY(p.Theta.Y)*RX(p.Theta.X)*RZ(p.Theta.Z)*Basis.FromScale(p.Size*Sat((p.Life-p.Age)*2));
            data[j]=turn.X.X;data[j+1]=turn.Y.X;data[j+2]=turn.Z.X;data[j+3]=p.X.X;
            data[j+4]=turn.X.Y;data[j+5]=turn.Y.Y;data[j+6]=turn.Z.Y;data[j+7]=p.X.Y;
            data[j+8]=turn.X.Z;data[j+9]=turn.Y.Z;data[j+10]=turn.Z.Z;data[j+11]=p.X.Z;
            data[j+12]=p.Tint.R;data[j+13]=p.Tint.G;data[j+14]=p.Tint.B;data[j+15]=1;
        }
        node.Visible=alive>0;
        if(alive>0){all.Buffer=data;node.CustomAabb=new(middle-V(90,20,90),V(180,40,180));}
    }
    void Burst(Flow.Blow b)
    {
        alive++;
        float k=Sat(b.Depth*2.1f+.08f);var carry=b.Ahead*Lerp(b.Theirs,b.Ours,b.Side?.35f:.6f);
        Vector3 Place(float low,float high)=>b.At+b.Up*dice.Range(low,high)+(b.Side?b.Ahead:b.Up.Cross(b.Ahead))*dice.Range(-b.Wide,b.Wide)+b.Out*dice.Range(0,.12f);
        Vector3 Way(float s)=>carry+b.Out*dice.Range(.3f,2.6f)*s+b.Up*dice.Range(.2f,3.4f)*s+Any(1.5f*s);
        // Torn bumper skin in body colour and the black foam and grille behind it.
        for(int i=0;i<4+16*k;i++){
            float s=dice.Range(.04f,.13f)*(dice.Coin(.25f)?2.3f:1);
            Throw(b,Place(.3f,.85f),Way(.5f+k),V(s,s*dice.Range(.03f,.12f),s*dice.Range(.35f,1.2f)),dice.Coin(.46f)?b.Paint:Blend(0x141619,0x2b2d30,dice.Next()),dice.Range(24,60));
        }
        for(int i=0;i<34*k;i++){
            float s=dice.Range(.009f,.03f);
            uint glass=b.Side?0xcbd8d6u:b.Rear?(dice.Coin(.7f)?0xb3161cu:0xe88a1eu):(dice.Coin(.8f)?0xdfe9eau:0xe88a1eu);
            Throw(b,Place(.55f,.95f),Way(.7f+k),V(s,s*.25f,s*dice.Range(.5f,1.3f)),glass,dice.Range(18,40));
        }
        if(!b.Side)for(int i=0;i<30*k;i++){
            float s=dice.Range(.006f,.02f);
            Throw(b,Place(.25f,.5f),Way(.4f+.4f*k),V(s,s,s),Blend(0x4a4036,0x75695a,dice.Next()),dice.Range(8,20));
        }
    }
}
