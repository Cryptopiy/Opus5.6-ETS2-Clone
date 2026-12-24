using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using B=Kammweg.People.B;
namespace Kammweg;

public enum Hold{Free,Pocket,Point,Wheel}
/// <summary>Путь человека: положение корня для любой доли шага. Отпечатки стоп берутся отсюда, поэтому опорная нога не скользит.</summary>
public interface ITrack{Transform3D At(float cycle);}
public struct Motion
{
    public ITrack Track;
    public float Cycle,Time,Talk,Lean,Slope,Bend,Listen;
    public Hold Right,Left;
    public Vector3 RightAt,LeftAt;
    public Vector3? Look;
    public float Curl,Shift,Palm;                  // Palm - цель задана для середины ладони, а не запястья
    public bool Still;
}
/// <summary>Поза скелета: стопы по отпечаткам, таз как перевёрнутый маятник, встречный поворот плеч, взгляд, речь и моргание.</summary>
public sealed class Gait
{
    readonly People.Kit k,f;
    readonly float seed,vigor;
    readonly Vector3 hipR,hipL;
    readonly float thigh,shin,ankle;
    readonly float heel,ball,tip,reach;
    Vector3 gaze=V(0,0,-1);
    float last=-1;
    internal Vector3 FootR,FootL;
    public (float R,float L) Planted;
    public float Missed;
    internal Gait(People.Kit cloth,People.Kit face,People.Figure who)
    {
        k=cloth;f=face;seed=who.Seed;vigor=.86f+.28f*Hash((int)(seed*97)+5);
        hipR=J(B.ThighR);hipL=J(B.ThighL);
        thigh=(J(B.ShinR)-hipR).Length();shin=(J(B.FootR)-J(B.ShinR)).Length();ankle=J(B.FootR).Y;
        heel=.060f*k.K;ball=J(B.ToeR).Z-J(B.FootR).Z;tip=-.205f*k.K;reach=thigh+shin;
    }
    Vector3 J(B b)=>k.J[(int)b];
    static Basis Align(Vector3 d0,Vector3 h0,Vector3 d1,Vector3 h1)
    {
        static Basis F(Vector3 d,Vector3 h){d=d.Normalized();h=(h-d*h.Dot(d)).Normalized();return new Basis(d,h,d.Cross(h));}
        return F(d1,h1)*F(d0,h0).Transposed();
    }
    // Стопа в опоре: перекат с пятки на носок в координатах отпечатка. y, z лодыжки, наклон стопы, сгиб носка
    (Vector2 Ankle,float Pitch,float Toe) Roll(float t,float amp)
    {
        float up=amp*.36f*(1-S(0,.105f,t)),x=Sat((t-.29f)/.33f),off=-amp*1.02f*Pow(x,2.3f);
        if(t<.2f){
            float c=Cos(up),s=Sin(up);                           // опора на пятке (0, heel)
            return (new(ankle*c-(-heel)*s,heel+(ankle*s+(-heel)*c)),up,0);
        }
        float co=Cos(off),so=Sin(off);                               // опора на подушечке (0, ball)
        return (new(ankle*co-(-ball)*so,ball+(ankle*so+(-ball)*co)),off,Max(-off-.10f,0)*.94f);
    }
    struct Leg{public Vector3 Ankle;public Basis Foot;public float Toe,Load;}
    Leg Step(in Motion m,float cycle,float side,Transform3D inv,Vector3 hip,out Vector3 planted)
    {
        float c=cycle+(side>0?0:.5f),n=Floor(c),t=c-n,off=side>0?0:-.5f;
        // Отпечаток ставится там, где таз пройдёт над стопой
        var A=inv*m.Track.At(n+.262f+off);var B=inv*m.Track.At(n+1.262f+off);
        float move=A.Origin.DistanceTo(B.Origin)+.26f*A.Basis.Z.AngleTo(B.Basis.Z);
        var back=inv*m.Track.At(n-.738f+off);
        float prev=A.Origin.DistanceTo(back.Origin)+.26f*A.Basis.Z.AngleTo(back.Basis.Z);
        float full=.95f*k.K,ampA=S(.05f,full,prev),ampB=S(.05f,full,move);
        var side0=V(hip.X*.92f,0,0);
        float x=-side*.024f*ampB;                                                          // при ходьбе след ложится ближе к средней линии
        Leg leg=new();
        var outward=RY(-side*.10f);
        Vector3 Spot(Transform3D p,Vector2 a)=>p*(side0+V(x,0,0)+outward*V(0,a.X,a.Y));
        planted=default;
        if(t<.62f){
            var (a,pitch,toe)=t<.2f?Roll(t,ampA):Roll(t,ampB);
            leg.Ankle=Spot(A,a);leg.Foot=A.Basis*RY(-side*.10f)*RX(pitch+Atan(m.Slope));leg.Toe=toe;leg.Load=S(0,.12f,t)*S(.62f,.48f,t);
            planted=A*(side0+V(x,0,0)+outward*V(0,0,ball));
            return leg;
        }
        float u=(t-.62f)/.38f;
        var (a0,p0,t0)=Roll(.62f,ampB);var (a1,p1,_)=Roll(0,ampB);
        var P0=Spot(A,a0);var P1=Spot(B,a1);
        float w=u*u*u*(u*(u*6-15)+10);w=Lerp(w,u*u*(3-2*u),.35f);
        var pos=P0.Lerp(P1,w);
        // Лодыжка идёт высоко первую половину маха - колено сгибается до 55-60 градусов, как в живом шаге
        float arc=ampB*k.K*(.112f*Exp(-Pow((u-.25f)/.19f,2))+.022f*Exp(-Pow((u-.76f)/.16f,2)));
        pos.Y=Lerp(P0.Y,P1.Y,S(.06f,.80f,u))+arc+(ampB<.999f?(1-ampB)*S(.02f,.2f,move)*.055f*Sin(PI*u):0);
        pos.X+=side*.016f*ampB*Sin(PI*u);
        float q=p0*(1-S(-.02f,.66f,u))-.05f*ampB*Exp(-Pow((u-.1f)/.1f,2))+p1*S(.50f,.98f,u);
        leg.Ankle=pos;leg.Foot=A.Basis.Orthonormalized().Slerp(B.Basis.Orthonormalized(),S(.1f,.8f,u))*RY(-side*.10f)*RX(q+Atan(m.Slope));leg.Toe=t0*(1-S(0,.25f,u))-.12f*ampB*S(.3f,.6f,u);
        return leg;
    }
    static void Two(Vector3 a,Vector3 c,float l1,float l2,Vector3 pole,out Vector3 mid,out Vector3 hinge,out Vector3 end)
    {
        var u=c-a;float D=u.Length();float d=Math.Clamp(D,Abs(l1-l2)+.01f,(l1+l2)*.9992f);u/=Max(D,.0001f);end=a+u*d;
        var p=(pole-u*pole.Dot(u)).Normalized();float x=(l1*l1+d*d-l2*l2)/(2*d);
        mid=a+u*x+p*Sqrt(Max(0,l1*l1-x*x));hinge=u.Cross(p).Normalized();
    }
    internal void Solve(in Motion motion,Transform3D root,Transform3D[] o,Transform3D[] h,bool fine)
    {
        var m=motion;
        float T=m.Time+seed*37.7f,dt=last<0?0:Math.Clamp(m.Time-last,0,.2f);last=m.Time;
        void Set(B b,Basis r,Vector3 p)=>o[(int)b]=new(r,p-r*J(b));
        float C=m.Cycle,ph=Tau*C;
        // Доля ходьбы - по реальному смещению корня
        float act=0;Transform3D inv=default;
        if(!k.Seated&&m.Track!=null){
            inv=m.Track.At(C).AffineInverse();
            var ahead=inv*m.Track.At(C+.22f);var behind=inv*m.Track.At(C-.22f);
            act=S(.06f,.34f*k.K,ahead.Origin.DistanceTo(behind.Origin))*(m.Still?0:1);
        }
        float idle=1-act;
        float sway=Sin(T*.37f)+.4f*Sin(T*.83f+1.3f);sway=Math.Clamp(sway*1.7f,-1,1)*idle;
        float breath=Sin(T*1.55f);
        // Таз: перенос веса на опорную ногу, поворот и наклон
        float shift=k.K*(.021f*act*Cos(ph-1.90f)+.036f*sway+m.Shift);
        float yawP=act*.088f*Cos(ph)+.05f*sway,list=.058f*act*Cos(ph-1.62f)+.060f*sway;      // бедро опорной ноги выше, свободная сторона опускается
        float tilt=-(.045f*act+m.Lean*.25f);
        var pel=RY(yawP)*RZ(list)*RX(tilt);
        var hips=J(B.Hips);
        Leg r=default,l=default;Vector3 pr=default,pl=default;
        var P=hips+X*shift;
        if(!k.Seated&&m.Track!=null){
            r=Step(m,C,1,inv,hipR,out pr);l=Step(m,C,-1,inv,hipL,out pl);
            // Высота таза такая, чтобы обе опорные ноги доставали до следов: сам собой выходит подъём в середине опоры
            float Limit(Leg g,Vector3 hip,float lim){var q=P+pel*(hip-hips);float dx=g.Ankle.X-q.X,dz=g.Ankle.Z-q.Z;float v=lim*lim-dx*dx-dz*dz;return g.Ankle.Y+Sqrt(Max(v,.05f))-(q.Y-P.Y);}
            float t1=Wrap(C,1),t2=Wrap(C+.5f,1);
            float slackR=(t1<.62f?0:1)*(S(.62f,.72f,t1)*S(1,.9f,t1))*.5f,slackL=(t2<.62f?0:1)*(S(.62f,.72f,t2)*S(1,.9f,t2))*.5f;
            float a=Limit(r,hipR,reach*.9925f)+slackR,b=Limit(l,hipL,reach*.9925f)+slackL;
            float e=.022f*k.K,mn=Min(a,b)-e*.25f*Pow(Max(e-Abs(a-b),0)/e,2);
            float want=hips.Y-k.K*(.0015f+.0025f*act+.007f*Abs(sway));
            float d=want-mn;P.Y=want-(d>0?d+.0f:0)-.25f*.012f*Pow(Max(.012f-Abs(d),0)/.012f,2);
            P.Y=Min(P.Y,mn+.0005f);
        }
        P.Z+=.012f*act*Cos(2*ph-.6f);
        Set(B.Hips,pel,P);
        Vector3 Hip(Vector3 at)=>P+pel*(at-hips);
        if(!k.Seated&&m.Track!=null){
            Missed=0;
            void Limb(Leg g,Vector3 hip,float side,B th,B kn,B sh,B hp,B ft,B toe)
            {
                var H=Hip(hip);var fwd=g.Foot*V(side*.10f,0,-1);fwd.Y=0;
                Two(H,g.Ankle,thigh,shin,fwd.Normalized()+V(side*.03f,0,0),out var K,out var hn,out var A);
                if(g.Load>.02f)Missed=Max(Missed,A.DistanceTo(g.Ankle));
                var h0=V(1,0,0);var R1=Align(J(sh)-hip,h0,K-H,hn);var R2=Align(J(ft)-J(sh),h0,A-K,hn);
                Set(th,R1,H);Set(sh,R2,K);var mid=R1.Orthonormalized().Slerp(R2.Orthonormalized(),.5f);
                float flex=1-Sat(R1.Y.Dot(R2.Y));Set(kn,mid,K+mid*V(0,0,-.012f*flex*k.K));
                Set(hp,pel.Slerp(R1.Orthonormalized(),.5f),H);
                Set(ft,g.Foot,A);Set(toe,g.Foot*RX(g.Toe),A+g.Foot*(J(toe)-J(ft)));
            }
            Limb(r,hipR,1,B.ThighR,B.KneeR,B.ShinR,B.HipR,B.FootR,B.ToeR);
            Limb(l,hipL,-1,B.ThighL,B.KneeL,B.ShinL,B.HipL,B.FootL,B.ToeL);
            FootR=root*pr;FootL=root*pl;Planted=(r.Load,l.Load);
        }else for(B b=B.ThighR;b<=B.ToeL;b++)Set(b,Basis.Identity,J(b)+P-hips);
        if(k.Seated){Set(B.KneeR,Basis.Identity,J(B.KneeR));Set(B.KneeL,Basis.Identity,J(B.KneeL));Set(B.HipR,Basis.Identity,J(B.HipR));Set(B.HipL,Basis.Identity,J(B.HipL));}
        // Позвоночник: плечи идут навстречу тазу, голова стоит спокойно
        float yawC=-act*.112f*vigor*Cos(ph-.22f)+idle*(.07f*Sin(T*.27f+.7f)+.05f*m.Talk*Sin(T*1.25f)),lean=.050f*act+m.Lean+.012f*idle*Sin(T*.61f)+.010f*breath*.4f;
        float bend=m.Bend-list*.72f;
        var sp=pel.Slerp(RY((yawP+yawC)*.5f)*RZ(bend*.45f)*RX(-lean*.55f),.72f);
        var ps=Hip(J(B.Spine));Set(B.Spine,sp,ps);
        var ch=RY(yawC)*RZ(bend*.30f)*RX(-lean-.010f*breath);
        var pc=ps+sp*(J(B.Chest)-J(B.Spine));Set(B.Chest,ch,pc);
        Vector3 Chest(Vector3 at)=>pc+ch*(at-J(B.Chest));
        // Взгляд
        var pn=Chest(J(B.Neck));
        var face=V(Sin(T*.21f+2*Sin(T*.103f))*(.10f+.42f*idle*(1-.7f*m.Talk)),-.05f+.05f*Sin(T*.33f)-.05f*act,-1).Normalized();
        float hold=0;
        if(m.Look is Vector3 at){
            var d=(root.Basis.Orthonormalized().Transposed()*(at-(root*(J(B.Head)+Y*.08f)))).Normalized();
            hold=S(-.05f,.45f,-d.Z);                            // назад через плечо не выворачиваются
            if(d.Z>0){d.X=Sign(d.X)*Max(Abs(d.X),.8f);d.Z=-.12f;d=d.Normalized();}
            face=face.Lerp(d,Max(hold,.25f)).Normalized();
        }
        gaze=dt<=0?face:gaze.Lerp(face,Damping(4.2f,dt)).Normalized();
        float yaw=Atan2(-gaze.X,-gaze.Z),pit=Asin(Math.Clamp(gaze.Y,-.8f,.8f));
        yaw=Math.Clamp(yaw,-1.25f,1.25f);
        float nod=.022f*Sin(T*.41f)+m.Talk*.05f*Sin(T*2.3f+Sin(T*.7f))+m.Listen*.055f*Max(0,Sin(T*.55f))*Sin(T*5.1f),rollH=.05f*Sin(T*.31f+1)*idle-list*.25f;
        var hd=RY(yaw*.80f)*RX(pit*.65f+nod)*RZ(rollH);
        var nk=ch.Slerp(hd,.46f);
        Set(B.Neck,nk,pn);var ph0=pn+nk*(J(B.Head)-J(B.Neck));Set(B.Head,hd,ph0);
        // Руки
        void Arm(float side,Hold hold,Vector3 target,B cl,B ar,B el,B fo,B ha,B fi,B tw)
        {
            float cph=ph+(side>0?PI:0),w=T+side*1.7f;
            float talk=m.Talk*idle*(side>0?1:.35f+.65f*S(.1f,.8f,Sin(w*.43f)));
            var S0=J(ar);var E0=J(fo);var W0=J(ha);
            float lift=act*vigor*(.02f+.33f*Cos(cph+.12f))+idle*.03f*Sin(w*.53f);
            var c1=ch*RZ(side*.02f*breath);
            var pcl=Chest(J(cl));float shrug=talk*.05f*Max(0,Sin(w*.9f));c1=ch*RZ(side*shrug);
            Set(cl,c1,pcl);
            var pS=pcl+c1*(S0-J(cl));
            Basis up,lo,hn;Vector3 pE,pW;
            if(hold==Hold.Free||k.Seated&&hold!=Hold.Wheel&&hold!=Hold.Point){
                // Сетка сшита с отведёнными руками, в жизни они висят у самого корпуса
                float swing=lift+talk*(.32f+.14f*Sin(w*1.7f)),wide=side*(.05f*talk-k.Hang*(1-.55f*talk)-.02f*act*Max(0,Cos(cph)));
                float flex=act*vigor*(.16f+.20f*S(-.6f,1,Cos(cph-.35f)))+idle*.05f*Sin(w*.39f)+talk*(1.05f+.30f*Sin(w*2.1f+Sin(w*.9f)));
                if(k.Seated){swing=.02f*Sin(w*.7f);flex=.03f*Sin(w*.5f);wide=0;}
                var body=RY(yawC*.45f)*RX(-lean*.4f);
                up=body*RZ(wide)*RX(swing)*RY(-side*talk*(.25f+.2f*Sin(w*1.3f)));
                pE=pS+up*(E0-S0);
                var hinge=(E0-S0).Cross(W0-E0).Normalized();if(hinge.X<0)hinge=-hinge;
                lo=up*new Basis(hinge,flex);pW=pE+lo*(W0-E0);
                // Кисть свисает, ладонь повёрнута к бедру и немного назад
                hn=lo*RX((-.12f-.15f*act*Cos(cph))*(1-talk)+talk*.25f*Sin(w*2.6f))*RY(side*(.32f*(1-talk)+talk*(.7f+.4f*Sin(w*1.1f))));
            }else{
                bool deep=hold==Hold.Pocket;
                if(deep)target=P+pel*(V(side*k.Pocket.X,k.Pocket.Y+.004f*Sin(w),k.Pocket.Z)-hips);
                var pole=deep?V(side*.80f,-.10f,.95f):V(side*.55f,-.72f,.35f);
                Two(pS,target,(E0-S0).Length(),(W0-E0).Length(),pole,out pE,out var hng,out pW);
                if(m.Palm>0)for(int i=0;i<3;i++)Two(pS,target-(pW-pE).Normalized()*m.Palm*k.K,(E0-S0).Length(),(W0-E0).Length(),pole,out pE,out hng,out pW);
                // Ось сгиба в покое считается от плеча к предплечью, у Two она обратная
                var h0=(E0-S0).Cross(W0-E0).Normalized();hng=-hng;
                up=Align(E0-S0,h0,pE-pS,hng);lo=Align(W0-E0,h0,pW-pE,hng);
                hn=lo;
                if(deep){
                    // Кисть уходит в карман: сжата у запястья и повёрнута вниз вдоль бедра, наружу виден только рукав
                    var palm=(J(fi)-W0).Normalized();hn=Align(palm,X,V(-side*.10f,-.95f,-.18f),X)*Basis.FromScale(Vector3.One*.42f);
                }
            }
            Set(ar,up,pS);Set(tw,c1.Slerp(up.Orthonormalized(),.55f),pS);Set(fo,lo,pE);
            Set(el,up.Orthonormalized().Slerp(lo.Orthonormalized(),.5f),pE);
            Set(ha,hn,pW);
            float curl=m.Curl+(hold==Hold.Free?.36f*(1-.8f*talk)+.08f*Sin(w*.6f)+talk*-.25f*Sin(w*2.2f):0);
            var axis=(J(fi)-W0).Cross(X).Normalized();
            Set(fi,hn*new Basis(axis.LengthSquared()<.5f?Z:axis,side*curl*-1),pW+hn*(J(fi)-W0));
        }
        Arm(1,m.Right,m.RightAt,B.ClavR,B.ArmR,B.ElbR,B.ForeR,B.HandR,B.FingR,B.TwR);
        Arm(-1,m.Left,m.LeftAt,B.ClavL,B.ArmL,B.ElbL,B.ForeL,B.HandL,B.FingL,B.TwL);
        for(B b=B.Lids;b<=B.Jaw;b++)Set(b,hd,ph0);
        Set(B.Aux,pel,P);
        // Голова: своя сетка, начало координат между глазами
        var eye=k.Eye;
        void Top(int i,Basis q,Vector3 p,Vector3 joint)=>h[i]=new(q,p-q*joint);
        Top(0,ch,pc,J(B.Chest)-eye);Top(1,nk,pn,J(B.Neck)-eye);Top(2,hd,ph0,J(B.Head)-eye);
        var centre=(f.Pupil[0]+f.Pupil[1])*.5f;var base0=new Transform3D(hd,ph0-hd*(J(B.Head)-eye));
        float ex=0,ey=0;
        if(fine){
            var local=hd.Transposed()*gaze;
            float flick=Hash((int)(T*.9f)+(int)(seed*991))-.5f,flick2=Hash((int)(T*.9f)*3+17+(int)(seed*991))-.5f;
            ex=Math.Clamp(Atan2(-local.X,-local.Z)+flick*.16f*(1-.6f*hold),-.55f,.55f);ey=Math.Clamp(Asin(Math.Clamp(local.Y,-.9f,.9f))+flick2*.08f,-.35f,.3f);
        }
        for(int i=0;i<2;i++){var c=f.Pupil[i];var q=hd*RY(ex)*RX(ey);h[4+i]=new(q,base0*c-q*c);}
        float period=2.6f+2.6f*Hash((int)(seed*331)+3),bt=Wrap(T,period),blink=S(0,.07f,bt)*(1-S(.10f,.24f,bt));
        if(Hash((int)Floor(T/period)*7+3)>.8f){float b2=bt-.34f;blink=Max(blink,S(0,.07f,b2)*(1-S(.10f,.24f,b2)));}
        // В покое верхнее веко прикрывает край радужки, иначе взгляд удивлённый
        var lid=hd*RX(-.74f*blink+ey*.55f*(1-blink)-.095f)*Basis.FromScale(Vector3.One*(1+.045f*blink));   // сомкнутое веко огибает роговицу
        h[3]=new(lid,base0*centre-lid*centre);
        float say=m.Talk*S(-.25f,.35f,Sin(T*.8f+seed*9))*(.45f+.55f*Sin(T*17.3f+3*Sin(T*5.1f)))*Sat(1);
        var pivot=V(0,-.018f,.078f);var jaw=hd*RX(-.040f*Max(0,say));h[6]=new(jaw,base0*pivot-jaw*pivot);
    }
}
