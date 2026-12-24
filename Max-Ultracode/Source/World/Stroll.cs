using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

/// <summary>Отрезок туда и обратно в долях шага: разгон, ровный шаг, остановка, разворот на месте мелкими шагами.</summary>
public abstract class Stretch(float length,float stride,float speed,float rest,float offset):ITrack
{
    const float Ramp=1.3f,Turn=2.6f;
    public readonly float Rate=speed/stride;
    readonly float legs=length/stride+Ramp;
    public float Cycle(float clock)=>clock*Rate+offset;
    protected (float D,float T,int Dir) Along(float c)
    {
        float half=legs+rest+Turn;c=Wrap(c,2*half);int dir=1;if(c>=half){c-=half;dir=-1;}
        float d=length;
        if(c<legs){
            float e=legs-c;d=c<Ramp?stride*c*c/(2*Ramp):stride*(c-Ramp*.5f);
            if(e<Ramp)d=length-stride*e*e/(2*Ramp);
        }
        return (d,S(0,1,(c-legs-rest)/Turn),dir);
    }
    public abstract Transform3D At(float cycle);
}
/// <summary>Жители на тротуарах: ходят, останавливаются, разговаривают, оглядываются на фуру.</summary>
public sealed partial class Residents
{
    readonly Route route;
    abstract class Actor
    {
        public People.Body Man;
        public MeshInstance3D Foot;
        public float At;
        public abstract void Tick(float clock,Route route,float station);
    }
    /// <summary>Прогулка туда и обратно по тротуару.</summary>
    sealed class Walk(Route route,float a,float b,int side,float lane,float back,float stride,float speed,float size,float rest,float offset)
        :Stretch(b-a,stride,speed,rest,offset)
    {
        public (float S,int Dir) Where(float c){var m=Along(c);return (m.Dir>0?a+m.D:b-m.D,m.Dir);}
        public override Transform3D At(float c)
        {
            var m=Along(c);float s=m.Dir>0?a+m.D:b-m.D,l=m.Dir>0?Lerp(lane,back,m.T):Lerp(back,lane,m.T);var q=route.Sample(s);
            return new(Frame(Flat(q.F).Normalized()*m.Dir,Y)*RY(PI*m.T*-m.Dir*side)*Basis.FromScale(Vector3.One*size),q.P(q.Half*side)+Flat(q.R).Normalized()*l*side+Y*.143f);
        }
    }
    sealed class Post(Transform3D place):ITrack{public Transform3D At(float c)=>place;}
    sealed class Beside(ITrack lead,float ratio,Transform3D offset,float size):ITrack
    {
        public Transform3D At(float c){var t=lead.At(c*ratio)*offset;t.Basis=t.Basis.Orthonormalized()*Basis.FromScale(Vector3.One*size);return t;}
    }
    sealed class Stroller:Actor
    {
        public Walk Path;public Hold Right,Left;public float Curious;
        public override void Tick(float clock,Route route,float station)
        {
            float c=Path.Cycle(clock);var w=Path.Where(c);At=w.S;
            bool live=Abs(station-At)<186;
            if(live!=Man.Root.Visible)Man.Root.Visible=live;
            if(!live)return;
            var q=route.Sample(At);
            var root=Path.At(c);
            Man.Pose(new Motion{Track=Path,Cycle=c,Time=clock,Slope=w.Dir*q.F.Y,Right=Right,Left=Left,Look=Glance(root.Origin,Curious,clock)},root);
            Foot.Basis=RX(Atan(w.Dir*q.F.Y));
        }
    }
    sealed class Neighbour:Actor
    {
        public Post Place;public float Talk,Listen;public Hold Right,Left;public Vector3? Friend;public float Curious;
        public override void Tick(float clock,Route route,float station)
        {
            bool live=Abs(station-At)<186;
            if(live!=Man.Root.Visible)Man.Root.Visible=live;
            if(!live)return;
            // Собеседники говорят по очереди
            float turn=S(-.25f,.25f,Sin(clock*.33f+At));float say=Friend==null?0:Talk>0?turn:1-turn;
            var root=Place.At(0);
            Vector3? look=Glance(root.Origin,Curious,clock)??Friend;
            Man.Pose(new Motion{Track=Place,Time=clock,Still=true,Talk=say*Max(Abs(Talk),Listen),Listen=(1-say)*Listen,Right=Right,Left=Left,Look=look},root);
        }
    }
    /// <summary>Взгляд на проезжающую фуру: замечают её с двадцати пяти метров, не все и не сразу.</summary>
    static Vector3? Glance(Vector3 at,float curious,float clock)
    {
        float d=at.DistanceTo(People.Truck);
        return d<27*curious&&curious>.2f?People.Truck:null;
    }
    readonly List<Actor> cast=new();
    readonly Node3D root;
    readonly Mesh shadow;
    readonly Materials mats;
    int number;
    MeshInstance3D Footing(People.Body b)
    {
        var m=new MeshInstance3D{Mesh=shadow,Name="Footing",CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=69};
        b.Root.AddChild(m);return m;
    }
    People.Body Person(int who,string name)
    {
        var f=People.Folk[who]with{Seed=Hash(who*71+number++*13+3)*10};
        var b=People.Add(root,mats,f,186,name);b.Root.Visible=false;b.Size=f.Size;return b;
    }
    void Walking(float a,float b,int side,float start,int who,float rest=9,Hold right=Hold.Free,Hold left=Hold.Free)
    {
        var random=new Dice((int)(a*3)+who);var man=Person(who,"Resident"+cast.Count);
        float size=man.Size*random.Range(.975f,1.03f),k=man.Cloth.K*size;
        bool old=People.Folk[who].Head is "alter" or "oma";
        float stride=(old?1.06f:random.Range(1.33f,1.46f))*k,speed=(old?.86f:random.Range(1.20f,1.42f))*Sqrt(k);
        float lane=random.Range(.62f,.80f);
        var path=new Walk(route,a,b,side,lane,lane+.42f,stride,speed,size,rest,(start-a)/stride);
        cast.Add(new Stroller{Man=man,Foot=Footing(man),Path=path,Right=right,Left=left,Curious=random.Range(.1f,1.15f)});
    }
    void Standing(float s,int side,float lane,float yaw,int who,float talk=0,float listen=0,Vector3? friend=null,Hold right=Hold.Free,Hold left=Hold.Free)
    {
        var man=Person(who,"Neighbour"+cast.Count);var q=route.Sample(s);
        var place=new Transform3D(Frame(Flat(q.F).Normalized(),Y)*RY(yaw)*Basis.FromScale(Vector3.One*man.Size),q.P(q.Half*side)+Flat(q.R).Normalized()*lane*side+Y*.143f);
        man.Root.Transform=place;
        cast.Add(new Neighbour{Man=man,Foot=Footing(man),At=s,Place=new(place),Talk=talk,Listen=listen,Friend=friend,Right=right,Left=left,Curious=Hash((int)s+who)*.9f+.3f});
    }
    // Двое лицом друг к другу
    void Chat(float s,int side,float lane,int a,int b,float apart=1.05f,float turn=.0f,Hold rightA=Hold.Free,Hold leftB=Hold.Free)
    {
        var q=route.Sample(s);var p=q.P(q.Half*side)+Flat(q.R).Normalized()*lane*side;var f=Flat(q.F).Normalized();
        Vector3 Head(float d,int who)=>p+f*d+Y*(.143f+1.60f*(People.Folk[who].Outfit is "cardi" or "trench" or "quilt"?.93f:1));
        Standing(s-apart*.5f,side,lane,turn,a,1,.9f,Head(apart*.5f,b),rightA);
        Standing(s+apart*.5f,side,lane+.14f,PI+turn*.6f,b,-.8f,1,Head(-apart*.5f,a),Hold.Free,leftB);
    }
    public Residents(Node3D world,Route road,Materials library)
    {
        route=road;mats=library;
        var shade=new Model();shade["contact_foot"].Rect(Y*.018f,X*.82f,-Z*.92f,0xffffff,Y);shadow=shade.Bake(mats,"Contact");
        root=new Node3D{Name="Dorfstraße"};world.AddChild(root);
        Chat(25066,-1,1.18f,14,7,1.44f,.12f);
        Standing(25138.6f,-1,1.30f,-1.35f,2,right:Hold.Pocket,left:Hold.Pocket);
        Chat(25302.7f,-1,1.22f,4,12,1.44f,-.1f,leftB:Hold.Pocket);
        Standing(26697.2f,1,1.35f,1.4f,8,right:Hold.Pocket,left:Hold.Pocket);
        Walking(24852,24949,-1,24916,5);Household(24962,25060,-1,10,11,16);
        Walking(25077,25131,-1,25110,3);Walking(25146,25226,-1,25199,0);
        DogWalk(25237,25297,-1,9,17);Walking(25309,25379,-1,25366,8,left:Hold.Pocket);
        Walking(25384,25448,-1,25413,2);Bicycle(25570,25455,-1,1,34);
        Walking(25587,25723,-1,25686,13);Walking(25658,25713,1,25664,6);
        Walking(26608,26691,1,26630,2);Pair(26702,26797,1,4,0,14);Bicycle(26815,26957,1,1,22);Walking(26612,26690,1,26672,3);
        Walking(3912,4009,1,3967,0);DogWalk(3941,4056,-1,9,44);Walking(4048,4124,1,4099,8);Walking(4089,4166,-1,4151,3);
    }
    public void Tick(float clock,float s)
    {
        foreach(var a in cast)a.Tick(clock,route,s);
    }
}
