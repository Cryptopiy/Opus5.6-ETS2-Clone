using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Прохожие с делом: женщина ведёт велосипед, мать с ребёнком за руку, хозяйка с собакой, пара.</summary>
public sealed partial class Residents
{
    /// <summary>Путь в одну сторону. Отсчёт начинается, когда игрок подъезжает, поэтому у конца пути никто не разворачивается на глазах.</summary>
    sealed class Procession(Route route,float a,float b,int side,float lane,float stride,float speed,float size,float start):ITrack
    {
        readonly int dir=b>a?1:-1;
        readonly float length=Abs(b-a);
        public readonly float Rate=speed/stride,Stride=stride;
        public float Origin;
        public float Cycle(float clock)=>(clock-Origin)*Rate;
        public (float S,int Dir) Where(float c)
        {
            float d=start+c*Stride,left=length-d;
            if(left<Stride*1.3f){float e=Max(0,left+Stride*1.3f)/(Stride*2.6f);d=length-Stride*1.3f*e*e;}   // мягкая остановка в конце
            return (a+dir*Math.Clamp(d,0,length),dir);
        }
        public Transform3D At(float c)
        {
            var (s,d)=Where(c);var q=route.Sample(s);
            float weave=.05f*Sin(s*.31f+side)+.03f*Sin(s*.83f);
            return new(Frame(Flat(q.F).Normalized()*d,Y)*Basis.FromScale(Vector3.One*size),q.P(q.Half*side)+Flat(q.R).Normalized()*(lane+weave)*side+Y*.143f);
        }
    }
    abstract class Errand:Actor
    {
        public Procession Path;bool live;
        protected abstract void Move(float clock,float c,Transform3D root,Route route);
        protected virtual void Show(bool on)=>Man.Root.Visible=on;
        float middle;
        public float Middle{set=>middle=value;}
        public override void Tick(float clock,Route route,float station)
        {
            float c=Path.Cycle(clock);At=Path.Where(c).S;
            bool near=Abs(station-(live?At:middle))<186;
            if(near!=live){live=near;Show(live);if(live){Path.Origin=clock;c=0;At=Path.Where(0).S;}}
            if(!live)return;
            Move(clock,c,Path.At(c),route);
        }
    }
    sealed class WithBicycle:Errand
    {
        public Node3D Bike;public MeshInstance3D[] Wheels;
        protected override void Show(bool on){Man.Root.Visible=on;Bike.Visible=on;}
        protected override void Move(float clock,float c,Transform3D root,Route route)
        {
            float slope=route.Sample(At).F.Y*Path.Where(c).Dir;
            // Велосипед катится справа, руль чуть подрагивает на швах плитки
            var side=root.Orthonormalized()*V(.53f,0,-.24f);float roll=c*Path.Stride/.357f;
            Bike.Transform=new(root.Basis.Orthonormalized()*RX(Atan(slope))*RZ(-.045f+.008f*Sin(clock*2.3f))*RY(PI*.5f),side);
            foreach(var w in Wheels)w.Rotation=V(0,0,-roll);
            var hand=V(.258f,1.108f/Man.Size,-.335f);
            Man.Pose(new Motion{Track=Path,Cycle=c,Time=clock,Slope=slope,Lean=.03f,Right=Hold.Point,RightAt=hand,Curl=.9f,Look=Glance(root.Origin,.8f,clock)},root);
        }
    }
    sealed class Family:Errand
    {
        public People.Body Child;public float Ratio;
        ITrack beside;
        protected override void Show(bool on){Man.Root.Visible=on;Child.Root.Visible=on;}
        protected override void Move(float clock,float c,Transform3D root,Route route)
        {
            beside??=new Beside(Path,1/Ratio,new Transform3D(Basis.Identity,V(-.50f,0,.02f)),Child.Size);
            float slope=route.Sample(At).F.Y*Path.Where(c).Dir;
            var kid=beside.At(c*Ratio);
            // Руки встречаются между ними, ребёнок иногда подпрыгивает и тянет вперёд
            float tug=.045f*Sin(clock*2.1f)+.03f*Sin(clock*3.7f);
            var grip=root.Orthonormalized()*V(-.275f,.745f+.02f*Sin(clock*4.2f),-.07f+tug);
            var mine=root.AffineInverse()*(grip+Y*.012f);var his=kid.AffineInverse()*(grip-Y*.008f);
            var truck=Glance(root.Origin,1.1f,clock);
            Man.Pose(new Motion{Track=Path,Cycle=c,Time=clock,Slope=slope,Left=Hold.Point,LeftAt=mine,Palm=.080f,Curl=.12f,Look=truck??(Sin(clock*.4f)>.55f?kid.Origin+Y*1.05f:null)},root);
            Child.Pose(new Motion{Track=beside,Cycle=c*Ratio,Time=clock+3,Slope=slope,Right=Hold.Point,RightAt=his,Palm=.075f,Curl=.7f,Look=truck??(Sin(clock*.31f+1)>.6f?root.Origin+Y*1.5f:null)},kid);
        }
    }
    sealed class WithDog:Errand
    {
        public Hound Dog;public Leash Lead;public float Reach=1.05f,Kerb=1;
        protected override void Show(bool on){Man.Root.Visible=on;Dog.Root.Visible=on;Lead.Root.Visible=on;}
        protected override void Move(float clock,float c,Transform3D root,Route route)
        {
            float slope=route.Sample(At).F.Y*Path.Where(c).Dir;
            float ahead=Reach+.16f*Sin(clock*.43f)+.10f*Sin(clock*.97f+1),off=-.10f*Path.Where(c).Dir*Kerb+.09f*Sin(clock*.37f+2);
            Dog.Follow(Path,c,ahead,off,clock,slope);
            // Поводок: рука впереди корпуса, лёгкая слабина
            var collar=Dog.Collar;var hand=V(-.235f,.86f,-.24f)+V(0,.012f,.03f)*Sin(clock*2.7f);
            var from=root*(hand+V(0,-.075f,-.045f));
            Lead.Pull(from,collar,.05f+.16f*S(1.30f,.80f,from.DistanceTo(collar)));
            Man.Pose(new Motion{Track=Path,Cycle=c,Time=clock,Slope=slope,Left=Hold.Point,LeftAt=hand,Curl=.9f,Look=Glance(root.Origin,.9f,clock)??(Sin(clock*.33f)>.4f?collar:null)},root);
        }
    }
    sealed class Couple:Errand
    {
        public People.Body Other;public float Ratio=1;
        ITrack beside;
        protected override void Show(bool on){Man.Root.Visible=on;Other.Root.Visible=on;}
        protected override void Move(float clock,float c,Transform3D root,Route route)
        {
            beside??=new Beside(Path,1/Ratio,new Transform3D(Basis.Identity,V(.56f,0,.05f)),Other.Size);
            float slope=route.Sample(At).F.Y*Path.Where(c).Dir,turn=S(-.3f,.3f,Sin(clock*.37f));
            var b=beside.At(c*Ratio);
            Vector3? both=Glance(root.Origin,.9f,clock);
            Man.Pose(new Motion{Track=Path,Cycle=c,Time=clock,Slope=slope,Look=both??(turn>.5f&&Sin(clock*.9f)>-.2f?b.Origin+Y*1.6f:null),Talk=turn*.5f},root);
            Other.Pose(new Motion{Track=beside,Cycle=c*Ratio,Time=clock+7,Slope=slope,Look=both??(turn<.5f&&Sin(clock*.8f)>-.2f?root.Origin+Y*1.6f:null),Talk=(1-turn)*.5f},b);
        }
    }
    /// <summary>Поводок из коротких звеньев по параболе провиса.</summary>
    public sealed class Leash
    {
        public readonly Node3D Root=new(){Name="Leine",Visible=false};
        readonly MeshInstance3D[] links=new MeshInstance3D[14];
        public Leash(Node3D parent,Materials mats)
        {
            var one=new Model();one["leather"].Rod(-Z*.52f,Z*.52f,.0062f,0x3a1d12,7);var mesh=one.Bake(mats,"Leine");parent.AddChild(Root);
            for(int i=0;i<links.Length;i++){links[i]=new MeshInstance3D{Mesh=mesh,VisibilityRangeEnd=60};Root.AddChild(links[i]);}
        }
        public void Pull(Vector3 a,Vector3 b,float sag)
        {
            Vector3 At(float t)=>a.Lerp(b,t)-Y*(4*sag*t*(1-t));
            for(int i=0;i<links.Length;i++){
                var p=At(i/(float)links.Length);var q=At((i+1f)/links.Length);var d=q-p;float l=Max(d.Length(),.001f);
                links[i].Transform=new(Frame(d/l,Y)*Basis.FromScale(V(1,1,l)),(p+q)*.5f);
            }
        }
    }
    Procession Way(float a,float b,int side,float lane,People.Body man,float pace,float start)
    {
        float k=man.Cloth.K*man.Size;return new(route,a,b,side,lane,1.36f*k*pace,1.26f*pace*Sqrt(k),man.Size,start);
    }
    void Bicycle(float a,float b,int side,int who,float start)
    {
        var man=Person(who,"Radfahrerin");var bike=new Node3D{Name="Rad",Visible=false};root.AddChild(bike);
        MeshInstance3D Part(Node3D to,Mesh mesh,Vector3 at){var m=new MeshInstance3D{Mesh=mesh,Position=at,VisibilityRangeEnd=190};to.AddChild(m);return m;}
        Part(bike,Town.Wheeled(1).Bake(mats,"Damenrad"),default);var tyre=Town.Wheeled(2).Bake(mats,"Laufrad");
        var wheels=new[]{Part(bike,tyre,V(-.547f,.352f,0)),Part(bike,tyre,V(.547f,.352f,0))};
        cast.Add(new WithBicycle{Man=man,Foot=Footing(man),Bike=bike,Wheels=wheels,Path=Way(a,b,side,.66f,man,.93f,start),Middle=a+(b>a?start:-start)});
    }
    void Household(float a,float b,int side,int who,int child,float start)
    {
        var man=Person(who,"Mutter");var kid=Person(child,"Kind");var way=Way(a,b,side,.98f,man,.80f,start);
        Footing(kid);                                                               // ребёнок семенит: на два шага матери три своих
        cast.Add(new Family{Man=man,Foot=Footing(man),Child=kid,Ratio=1.42f,Path=way,Middle=a+(b>a?start:-start)});
    }
    void DogWalk(float a,float b,int side,int who,float start)
    {
        var man=Person(who,"Hundehalterin");var dog=new Hound(root,mats);var lead=new Leash(root,mats);
        cast.Add(new WithDog{Man=man,Foot=Footing(man),Dog=dog,Lead=lead,Kerb=side,Path=Way(a,b,side,.95f,man,.97f,start),Middle=a+(b>a?start:-start)});
    }
    void Pair(float a,float b,int side,int who,int other,float start)
    {
        var man=Person(who,"Paar");var second=Person(other,"Paar2");Footing(second);
        cast.Add(new Couple{Man=man,Foot=Footing(man),Other=second,Ratio=(man.Cloth.K*man.Size)/(second.Cloth.K*second.Size),Path=Way(a,b,side,.62f,man,.90f,start),Middle=a+(b>a?start:-start)});
    }
}
/// <summary>Собака из того же генератора: четыре следа, рысь, хвост и уши.</summary>
public sealed class Hound
{
    public readonly Node3D Root;
    public Vector3 Collar;
    readonly People.Kit kit;
    readonly MeshInstance3D[] levels;
    readonly Transform3D[] bones=new Transform3D[People.Bones];
    Rid frame;
    const float Stride=.86f;
    public Hound(Node3D parent,Materials mats)
    {
        kit=People.Load(mats,"dog");Root=new Node3D{Name="Hund",Visible=false};parent.AddChild(Root);
        frame=RenderingServer.SkeletonCreate();RenderingServer.SkeletonAllocateData(frame,People.Bones);
        levels=new MeshInstance3D[kit.Lods.Length];
        for(int i=0;i<levels.Length;i++){
            levels[i]=People.Level(Root,kit.Lods[i],frame,i,levels.Length,150,new Aabb(V(-.4f,-.05f,-.75f),V(.8f,.95f,1.5f)));
        }
        Root.TreeExiting+=()=>{if(frame.IsValid)RenderingServer.FreeRid(frame);frame=default;};
    }
    sealed class Lead(ITrack man,float rate,float ahead,float off):ITrack
    {
        // Путь собаки: та же дорога, сдвинутая вперёд и вбок
        public Transform3D At(float c){var t=man.At(c/rate);t.Basis=t.Basis.Orthonormalized();return t*new Transform3D(Basis.Identity,V(off,0,-ahead));}
    }
    public void Follow(ITrack man,float cycle,float ahead,float off,float time,float slope)
    {
        // Своя длина шага, путь общий
        float step=man.At(cycle).Origin.DistanceTo(man.At(cycle+.1f).Origin)*10,rate=Max(.2f,step)/Stride;
        var track=new Lead(man,1.55f,ahead,off);float c=cycle*1.55f;
        var root=track.At(c);Root.Transform=root;
        if(!frame.IsValid)return;
        Solve(track,c,Sat(step/.8f),time,slope,root);
        for(int i=0;i<bones.Length;i++)RenderingServer.SkeletonBoneSetTransform(frame,i,bones[i]);
    }
    Vector3 J(int i)=>kit.J[i];
    void Set(int b,Basis r,Vector3 p)=>bones[b]=new(r,p-r*J(b));
    static Basis Align(Vector3 a,Vector3 b)
    {
        a=a.Normalized();b=b.Normalized();var h=V(1,0,0);static Basis F(Vector3 d,Vector3 h){h=(h-d*h.Dot(d)).Normalized();return new Basis(d,h,d.Cross(h));}
        return F(b,h)*F(a,h).Transposed();
    }
    void Solve(ITrack track,float c,float act,float T,float slope,Transform3D root)
    {
        const int hips=0,spine=1,chest=2,neck=3,head=4,jaw=8,earR=6,earL=7,tail0=27,tail1=28,tail2=29;
        float ph=Tau*c;var inv=root.AffineInverse();
        var body=RX(Atan(slope)*.9f);float bob=.012f*act*Cos(2*ph);
        var P=body*J(hips)+V(0,bob-.004f,0);var rh=body*RY(.045f*act*Sin(ph))*RZ(.05f*act*Sin(ph+.6f));Set(hips,rh,P);
        var ps=P+rh*(J(spine)-J(hips));var rs=body*RY(-.02f*act*Sin(ph));Set(spine,rs,ps);
        var pc=ps+rs*(J(chest)-J(spine))+V(0,.010f*act*Cos(2*ph+1.4f),0);var rc=body*RY(-.05f*act*Sin(ph))*RZ(-.045f*act*Sin(ph+.6f));Set(chest,rc,pc);
        float sniff=S(.55f,.9f,Sin(T*.23f+1)),look=.5f*Sin(T*.41f)+.25f*Sin(T*1.13f);
        var rn=rc*RY(look*.4f)*RX(-.10f-.85f*sniff+.05f*act*Cos(2*ph+.5f));var pn=pc+rc*(J(neck)-J(chest));Set(neck,rn,pn);
        var rhd=rc*RY(look*.9f)*RX(-.02f-.25f*sniff+.04f*Sin(T*2.1f))*RZ(.08f*Sin(T*.6f));var ph0=pn+rn*(J(head)-J(neck));Set(head,rhd,ph0);
        Set(jaw,rhd*RX(-.10f-.07f*Max(0,Sin(T*9.2f))),ph0+rhd*(J(jaw)-J(head)));
        float flap=.18f*act*Sin(2*ph+.8f);Set(earR,rhd*RZ(-flap*.5f)*RX(flap),ph0+rhd*(J(earR)-J(head)));Set(earL,rhd*RZ(flap*.5f)*RX(flap),ph0+rhd*(J(earL)-J(head)));
        for(int i=5;i<=5;i++)Set(i,rhd,ph0);
        Collar=root*(pn+rn*(kit.Pupil[0]-J(neck)));
        float wag=.45f*Sin(T*7.3f)*(.35f+.65f*S(-.2f,.6f,Sin(T*.29f)));
        var r0=rh*RY(wag*.5f)*RX(.10f+.06f*Sin(2*ph)*act);var p0=P+rh*(J(tail0)-J(hips));Set(tail0,r0,p0);var r1=r0*RY(wag*.6f);var p1=p0+r0*(J(tail1)-J(tail0));Set(tail1,r1,p1);var r2=r1*RY(wag*.7f);Set(tail2,r2,p1+r1*(J(tail2)-J(tail1)));
        // Ноги: рысь парами по диагонали, отпечаток на своём месте
        void Leg(int a,int b,int f,int paw,float phase,Basis from,Vector3 fromP,int root0,bool hind)
        {
            float x=c+phase,n=Floor(x),t=x-n,mid=.25f,duty=.52f;
            var A=inv*track.At(n+mid-phase);var B=inv*track.At(n+1+mid-phase);
            var rest=J(paw);var pa=A*V(rest.X*.9f,rest.Y,rest.Z);var pb=B*V(rest.X*.9f,rest.Y,rest.Z);float move=S(.03f,.4f,pa.DistanceTo(pb));
            Vector3 q;float bend=0;
            if(t<duty){q=pa;bend=-.55f*move*S(duty*.62f,duty,t);}else{float u=(t-duty)/(1-duty);q=pa.Lerp(pb,u*u*(3-2*u));q.Y+=(hind?.070f:.085f)*move*Sin(PI*Pow(u,.8f));bend=-.55f*move*(1-S(0,.3f,u))-1.1f*move*Sin(PI*u)*.7f;}
            var hip=fromP+from*(J(a)-J(root0));
            // плюсна наклоняется вместе с лапой
            var shank=(J(f)-J(paw));var fr=RX(bend*.8f);var ank=q+fr*shank;
            float l1=(J(b)-J(a)).Length(),l2=(J(f)-J(b)).Length();var u0=ank-hip;float d=Math.Clamp(u0.Length(),Abs(l1-l2)+.01f,(l1+l2)*.998f);u0=u0.Normalized();
            var pole=V(0,0,hind?-1:1);var pp=(pole-u0*pole.Dot(u0)).Normalized();float k=(l1*l1+d*d-l2*l2)/(2*d);var knee=hip+u0*k+pp*Sqrt(Max(0,l1*l1-k*k));var end=hip+u0*d;
            Set(a,Align(J(b)-J(a),knee-hip),hip);Set(b,Align(J(f)-J(b),end-knee),knee);Set(f,fr,end);Set(paw,RX(Max(bend,-1.2f)*.35f),end-fr*shank);
        }
        Leg(10,11,12,13,0,rc,pc,chest,false);Leg(15,16,17,18,.5f,rc,pc,chest,false);Leg(19,20,21,22,.5f,rh,P,hips,true);Leg(23,24,25,26,0,rh,P,hips,true);
        foreach(int i in new[]{9,14,30,31,32,33,34,35})Set(i,rc,pc+rc*(J(i)-J(chest)));
    }
}
