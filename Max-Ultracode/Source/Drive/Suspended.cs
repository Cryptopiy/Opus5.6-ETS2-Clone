using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

public sealed partial class Wreck
{
    /// <summary>Permanent travel of the cab on the frame and its slow swing on four springs.</summary>
    public Vector3 CabShift,CabTilt,CabSwing;
    public float CabHeave;
    Vector3 swingRate,lastSpeed;
    float heaveRate,pressed=1;
    public float Depth=>Nose.Deepest(0,1.4f);
    public float Flank=>Max(Left.Deepest(),Right.Deepest());
    /// <summary>Whole front, 0 at a parking bump and 1 at the solid core.</summary>
    public float Severity=>Sat(Max(Depth/1.6f,Flank*1.35f));
    float Upper(float x)=>(Nose.Sample(x,1.25f)+Nose.Sample(x,1.75f)+Nose.Sample(x,2.25f))*(1/3f);
    void FrontAxle()
    {
        float a=Nose.Sample(-.95f,.55f),b=Nose.Sample(.95f,.55f);
        for(int i=0;i<2;i++){
            var t=Treads[i];
            float d=i==0?a:b,other=i==0?b:a;
            float reach=Truck.Tip+.11f-.53f-.12f;
            t.Shift.Z=Max(t.Shift.Z,Min(1.02f,Max(0,d-reach)+.13f*d));
            var net=i==0?Left:Right;
            float e=net.Sample(-Truck.Base,.55f);
            t.Shift.X=-t.Side*Max(0,e-.03f)*.66f;
            float bend=S(.55f,1.5f,d);
            t.Toe=-t.Side*(.31f*bend)+t.Side*.27f*S(.04f,.3f,e);
            t.Lean=.23f*bend+.19f*S(.06f,.34f,e);
            // The left side takes the first bite when both corners meet a flat face.
            if(d>(d-other>-.04f&&(i==0||d-other>.1f)?.6f:.98f)||e>.125f)t.Flat=true;
            if(t.Flat){
                t.Burst+=Step;
                t.Sink=Min(.108f,t.Burst*.52f);
            }
            if(!t.Lost&&Entry>21.5f&&(d>1.4f&&(i==0?d>other-.05f:d>other+.12f)||e>.37f)){
                t.Lost=true;Shed(t);
            }
        }
        float left=Upper(-.9f),right=Upper(.9f),mean=(left+right)*.5f;
        CabShift=Z*Max(CabShift.Z,.43f*S(.3f,1.7f,mean));
        float skew=left-right;
        CabTilt=V(-.034f*S(.45f,1.6f,mean),Math.Clamp(-skew*.047f,-.085f,.085f),Math.Clamp(skew*.041f,-.075f,.075f));
        Swing();
    }
    void Swing()
    {
        var a=Tractor.R.Transposed()*((Tractor.V-lastSpeed)/Step);
        lastSpeed=Tractor.V;
        pressed=bite?0:pressed+Step;
        a=a.Clamp(V(-60,-60,-60),V(60,60,60));
        if(!Struck)return;
        const float w=9.1f,c=2*.2f*w;
        float free=S(.02f,.12f,pressed);
        var drive=V(a.Z*.062f,0,a.X*.071f)*free;
        swingRate+=(-CabSwing*w*w-swingRate*c-drive)*Step;
        if(free<1)swingRate*=1-Step*60*(1-free);
        CabSwing+=swingRate*Step;
        var stop=V(.075f,0,.066f);
        for(int i=0;i<3;i++){
            if(Abs(CabSwing[i])<=stop[i])continue;
            CabSwing[i]=Sign(CabSwing[i])*stop[i];
            if(swingRate[i]*CabSwing[i]>0)swingRate[i]*=-.28f;
        }
        heaveRate+=(-CabHeave*150-heaveRate*5.2f-Math.Clamp(a.Y,-40,40)*.52f)*Step;
        CabHeave=Math.Clamp(CabHeave+heaveRate*Step,-.075f,.066f);
    }
}
public sealed partial class Wreck
{
    /// <summary>Deepest point of the deformed outline inside the concrete, for the tests. The
    /// outline is sampled between the probes, where the interpolation has to hold.</summary>
    public float Intrusion(out string where)
    {
        float worst=0;string place="";
        void Probe(Vector3 p,string name)
        {
            foreach(var wall in Walls){
                if(wall.Rail)continue;
                float d=-wall.Gap(p);
                if(d>worst){worst=d;place=name;}
            }
        }
        void Outline(Mass body,Fold fold,float half,float z0,float z1,float top,string name)
        {
            for(float y=.3f;y<=top;y+=.17f){
                for(float x=-half;x<=half+.001f;x+=.1f)Probe(body.At(fold.Move(V(x,y,z0))),name+" front");
                for(float z=z0;z<=z1;z+=.13f)for(int s=-1;s<=1;s+=2)Probe(body.At(fold.Move(V(half*s,y,z))),name+(s<0?" left":" right"));
            }
        }
        Outline(Tractor,Body,1.24f,Datum+.01f,-Truck.Base+1.3f,3.1f,"cab");
        Outline(Trailer,Box,1.26f,-1.58f,Catalog.Tail[(int)Load],Load==Kammweg.Body.Lowbed?1.9f:3.9f,"semi");
        Span<Vector3> hull=stackalloc Vector3[8];
        foreach(var c in Cargo){int n=c.Hull(Z,hull);for(int i=0;i<n;i++)Probe(hull[i],"cargo");}
        foreach(var c in Scrap){int n=c.Hull(Z,hull);for(int i=0;i<n;i++)Probe(hull[i],"scrap");}
        where=place;
        return worst;
    }
}
