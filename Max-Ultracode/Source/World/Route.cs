using Godot;
using System;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

/// <summary>Math in metres, seconds, radians. World up +Y. Vehicle forward -Z.</summary>
public static class M
{
    public const float Deg = MathF.PI / 180;
    public static float Sat(float x) => Math.Clamp(x,0f,1f);
    public static float Lerp(float a,float b,float t) => a+(b-a)*t;
    public static float S(float a,float b,float x) { float t=Sat((x-a)/(b-a)); return t*t*(3-2*t); }
    public static float Band(float x,float a,float b,float k) => S(a-k,a,x)*S(b+k,b,x);
    public static float Damping(float rate,float dt) => 1-Exp(-rate*dt);
    public static float Damp(float from,float to,float rate,float dt) => Lerp(from,to,Damping(rate,dt));
    public static float Wrap(float v,float max) => v-Floor(v/max)*max;
    public static float Rad(float a) => Wrap(a+PI,Tau)-PI;
    public static Vector3 V(float x,float y,float z) => new(x,y,z);
    public static Vector3 Flat(Vector3 v) => new(v.X,0,v.Z);
    public static Vector3 Heading(float yaw) => new(-Sin(yaw),0,-Cos(yaw));
    public static Basis Rot(float x,float y,float z) => Basis.FromEuler(V(x,y,z));
    public static Basis RX(float a) => new(Vector3.Right,a);
    public static Basis RY(float a) => new(Vector3.Up,a);
    public static Basis RZ(float a) => new(Vector3.Back,a);
    public static Basis Frame(Vector3 front,Vector3 up)
    {
        Vector3 r=front.Cross(up).Normalized();
        return new Basis(r,r.Cross(front),-front);
    }
    public static float Yaw(Vector3 f) => Atan2(-f.X,-f.Z);
    public static uint Mix(uint v)
    {
        v ^= v >> 16; v *= 0x7feb352dU; v ^= v >> 15; v *= 0x846ca68bU; return v ^ (v >> 16);
    }
    public static float Hash(int seed) => (Mix((uint)seed) >> 8) * (1f/16777216);
    public static float Noise(float x,float y)
    {
        int i=(int)Floor(x),j=(int)Floor(y);
        float u=x-i,v=y-j; u=u*u*(3-2*u);v=v*v*(3-2*v);
        int n=i+1376312589*j;
        return Lerp(Lerp(Hash(n),Hash(n+1),u),Lerp(Hash(n+1376312589),Hash(n+1376312590),u),v);
    }
    public static float Fbm(float x,float y) =>
        Noise(x,y)*.53f + Noise(x*1.63f+y*1.32f,y*1.63f-x*1.32f)*.265f+
        Noise(x*.62f+y*4.3f,y*.62f-x*4.3f)*.135f+Noise(x*7-y*5.7f,y*7+x*5.7f)*.07f;
    public static float Fbm(Vector3 p,float scale) => Fbm(p.X/scale,p.Z/scale);
    public static Vector3 X=Vector3.Right,Y=Vector3.Up,Z=Vector3.Back;
}

public struct Dice
{
    uint state;
    public Dice(int seed){state=Mix((uint)seed)+1;}
    public float Next()
    {
        uint s=state;
        s^=s<<13; s^=s>>17; s^=s<<5; state=s;
        return (s>>8)*(1f/16777216);
    }
    public bool Coin(float probability=.5f) => Next()<probability;
    public float Range(float a,float b) => a+(b-a)*Next();
    public int Pick(int n)=>(int)(Next()*n);
    public int Sign()=>Coin()?1:-1;
}

public enum Region { Alps, Fjord, Harbour, Autobahn, Village }
public record struct Passage(int A,int B,int Id)
{
    public bool In(float s,float margin=0)=> s>=A-margin && s<=B+margin;
    public float Depth(float s)=>Min(s-A,B-s);
    public float Blend(float s,float fade)=>Band(s,A,B,fade);
}

public readonly struct Section
{
    public readonly float S,Width,Shoulder,Median,Split,Extra;
    public readonly Vector3 O,F,R,U;
    public readonly float Bank;
    public readonly Region Area;
    public readonly float Half,Line;
    public Basis Basis => new(R,U,-F);
    public float Lane => Line-Width*.5f;
    public float Inner => Median+.5f*Width;
    public float LaneAt(int fromOutside)=>Lane-Width*Min(Split+Extra,fromOutside);
    public Section(float s,Vector3 p,Vector3 f,float bank)
    {
        S=s; O=p;F=f;Bank=bank;
        R=f.Cross(Y).Normalized().Rotated(f,bank);
        U=R.Cross(F);
        Area=Route.Area(s);
        Split=Route.Divide(s); Extra=Route.Third(s);
        float rural=Band(s,23800,27850,450);
        Width=Lerp(3.64f,3.27f,rural);
        Median=Split*1.38f+Extra*.32f;
        Line=Median+Width*(1+Split+Extra);
        Shoulder=Lerp(.76f-rural*.35f,2.14f+Extra*.17f,Split)+Route.Docks(s)*.59f;
        Half=Line+Shoulder;
    }
    public Vector3 P(float side,float high=0,float along=0)=> O+R*side+U*high+F*along;
    public Transform3D T(float side=0,float high=0,float yaw=0)=>new(Basis*RY(yaw),P(side,high));
}

/// <summary>Stationing is horizontal arc length. Two harmonic coefficients close the alignment,
/// without straightening the join or teleporting any vehicle, even on repeat laps.</summary>
public sealed class Route
{
    public const int Len=30000;
    public const int Start=1060, Incident=17820, Impact=20300;
    public static readonly int[] Stops={Start,7710,13680,16650,25180};
    public static readonly string[] Names={"Штайнйох","Сольвик","Нордхафен","Весткрайц","Линденау"};
    public static readonly string[] Signs={"Steinjoch","Solvik","Nordhafen","Westkreuz","Lindenau"};
    public static readonly string[] Landscapes={"Альпы","Фьорд","Грузовой порт","Автобан","Деревня"};
    public static readonly Passage[] Tunnels={new(2030,2480,0),new(5260,5540,1),new(9830,10240,2)};
    public static readonly Passage[] Bridges={new(1600,1970,0),new(4430,4720,1),new(8770,9500,2),new(11740,11940,3),new(27100,27250,4)};
    public static readonly Passage[] Streets={new(24840,25740,0),new(26600,26970,1),new(3900,4180,2)};
    public static readonly Passage[] Interchanges={new(18350,19250,0),new(21450,22350,1)};
    readonly Vector3[] path=new Vector3[Len+1],dir=new Vector3[Len+1];
    readonly float[] banks=new float[Len+1], curvature=new float[Len+1];
    public static float Mod(float s)=>Wrap(s,Len);
    public static float Diff(float to,float from)=>Wrap(to-from+Len*.5f,Len)-Len*.5f;
    public static float Ahead(float to,float from)=>Mod(to-from);
    public static Region Area(float s) => s switch { <7000=>Region.Alps,<12600=>Region.Fjord,<16000=>Region.Harbour,<23500=>Region.Autobahn,<28200=>Region.Village,_=>Region.Alps };
    public static float Alps(float s)=>Band(s>18000?s-Len:s,-1650,6200,1400);
    public static float Fjord(float s)=>Band(s,7110,12160,940);
    public static float Docks(float s)=>Band(s,12760,15600,520);
    public static float Divide(float s)=>Max(Band(s>28000?s-Len:s,-580,3290,320),Band(s,16270,23000,350));
    public static float Third(float s)=>Band(s,16600,22700,270);
    public static int Find(Passage[] sections,float s,float margin=0)
    {
        foreach(var t in sections) if(t.In(s,margin))return t.Id;
        return -1;
    }
    public static float Depth(Passage[] sections,float s)
    {
        float w=-Len;foreach(var t in sections) w=Max(w,t.Depth(s));return w;
    }
    public static float Expansion(float s)
    {
        foreach(var span in Bridges){
            if(!span.In(s,4))continue;
            float mid=50*Round(s/50);
            float joint=Min(Abs(s-span.A),Abs(s-span.B));
            return span.Depth(mid)>12?Min(joint,Abs(s-mid)):joint;
        }
        return Len;
    }
    public static float Elevation(float s)
    {
        // Piecewise Hermite. Knot grades are slopes, not angles.
        ReadOnlySpan<(float d,float h,float g)> nodes=[
            (0,153,.033f),(660,177,.019f),(1040,181,0),(1660,168,-.018f),(2490,158,-.013f),
            (3010,163,0),(3700,137,-.042f),(4220,117,-.026f),(4690,111,-.02f),
            (5220,83,-.045f),(5640,70,-.027f),(6620,28,-.03f),(7010,18,0),
            (7570,27,0),(8140,14,-.014f),(8480,12,.013f),(9120,32,0),
            (9700,21,-.019f),(10300,14,0),(10920,28,0),(11400,13,-.018f),
            (11800,10,0),(12640,3.8f,0),(15840,3.8f,0),(16620,17,.025f),
            (17200,27,0),(17900,16,-.02f),(18660,11,0),(19400,22,0),
            (20500,22,0),(21200,36,.01f),(21820,31,-.02f),(22570,16,0),
            (23220,24,.02f),(24100,40,0),(24600,31,-.006f),(25200,30,0),
            (25800,23,-.016f),(26440,34,.023f),(27030,42,.014f),(27410,50,.03f),
            (28220,86,.044f),(29200,124,.032f),(30000,153,.033f)];
        for(int i=1;i<nodes.Length;i++){
            var (d1,h1,g1)=nodes[i]; if(s>d1)continue;
            var (d0,h0,g0)=nodes[i-1];
            float l=d1-d0,t=(s-d0)/l;
            return Lerp(h0,h1,t*t*(3-2*t))+l*t*(1-t)*((1-t)*g0-t*g1);
        }
        return 153;
    }
    static double Plan(double s)
    {
        double a=2*Math.PI*s/Len;
        double h=a+.096*Math.Sin(4*a+.24)+.082*Math.Sin(9*a-.62)+.148*Math.Sin(16*a+1.6)+.041*Math.Sin(27*a);
        float d=(float)s;
        h+=Band(d,3630,6800,440)*(.54*Math.Sin(.0082*s+1)+.14*Math.Sin(.0138*s));
        h+=Band(d,7140,12000,500)*(.39*Math.Sin(.007*s+.5)+.195*Math.Sin(.0048*s));
        h+=Band(d,23700,28500,520)*(.31*Math.Sin(.0068*s)+.114*Math.Sin(.0121*s));
        h+=Band(d,1200,2800,470)*(.24*Math.Cos(.0042*(s-1450)));
        return h;
    }
    // Straight start for optical checks, straight test track and dock parallel to water.
    static readonly (int a,int b,int ease)[] Tangents=[(960,1120,220),(2070,2420,240),(8790,9480,480),
        (12920,13950,510),(14450,15470,450),(19450,20450,520),(24950,25290,240)];
    public Route()
    {
        double[] baseAngle=new double[Len],u=new double[Len],v=new double[Len];
        for(int i=0;i<Len;i++){
            float s=i+.5f;
            double a=s*2*Math.PI/Len;
            baseAngle[i]=Plan(s);
            u[i]=Math.Sin(a);
            v[i]=Math.Cos(a);
            foreach(var t in Tangents){
                double w=Band(s,t.a,t.b,t.ease);
                if(w==0)continue;
                double measured=(t.a+t.b)*.5,b=measured*2*Math.PI/Len;
                baseAngle[i]+=w*(Plan(measured)-baseAngle[i]);
                u[i]+=w*(Math.Sin(b)-u[i]);
                v[i]+=w*(Math.Cos(b)-v[i]);
            }
        }
        double ca=0,cb=0;
        for(int pass=0;pass<6;pass++){
            double x=0,z=0,xa=0,xb=0,za=0,zb=0;
            for(int i=0;i<Len;i++){
                double a=baseAngle[i]+ca*u[i]+cb*v[i];
                var (sn,cs)=Math.SinCos(a);
                path[i]=V((float)x,Elevation(i),(float)z);
                x-=sn; z-=cs;
                xa-=cs*u[i];xb-=cs*v[i];za+=sn*u[i];zb+=sn*v[i];
            }
            double det=xa*zb-xb*za;
            if(Math.Abs(x)+Math.Abs(z)<1e-7)break;
            ca+=(xb*z-x*zb)/det;cb+=(x*za-xa*z)/det;
        }
        double mx=0,mz=0;
        for(int i=0;i<Len;i++){mx+=path[i].X;mz+=path[i].Z;}
        var center=V((float)(mx/Len),0,(float)(mz/Len));
        for(int i=0;i<Len;i++){
            path[i]-=center;
            double a=(baseAngle[i]+baseAngle[(i+Len-1)%Len]+ca*(u[i]+u[(i+Len-1)%Len])+cb*(v[i]+v[(i+Len-1)%Len]))*.5;
            if(i==0)a+=Math.PI;
            float grade=(Elevation((i+1)%Len)-Elevation((i+Len-1)%Len))*.5f;
            dir[i]=(Heading((float)a)+Y*grade).Normalized();
        }
        for(int i=0;i<Len;i++){
            float k=Rad(Yaw(dir[(i+4)%Len])-Yaw(dir[(i-4+Len)%Len]))/8;
            curvature[i]=k;
            banks[i]=-Math.Clamp(k*11,-.048f,.048f)*(1-Docks(i))*(1-Band(i,24850,25740,100));
        }
        path[Len]=path[0];dir[Len]=dir[0];banks[Len]=banks[0];curvature[Len]=curvature[0];
    }
    public Vector3 At(float s){s=Mod(s);int i=(int)s;return path[i].Lerp(path[i+1],s-i);}
    public float Curve(float s){s=Mod(s);int i=(int)s;return Lerp(curvature[i],curvature[i+1],s-i);}
    public Section Sample(float s)
    {
        s=Mod(s);int i=(int)s;float t=s-i;
        return new(s,path[i].Lerp(path[i+1],t),dir[i].Lerp(dir[i+1],t).Normalized(),Lerp(banks[i],banks[i+1],t));
    }
    public float Project(Vector3 pos,float guess)
    {
        for(int i=0;i<4;i++){
            var a=Sample(guess);
            float ds=(pos-a.O).Dot(a.F);
            guess+=ds; if(Abs(ds)<.002f)break;
        }
        return Mod(guess);
    }
    public string Verify()
    {
        double length=0;float grade=0,k=0;int worst=0;
        for(int i=0;i<Len;i++){
            length+=path[i].DistanceTo(path[i+1]); grade=Max(grade,Abs(dir[i].Y));
            if(Abs(curvature[i])>k){k=Abs(curvature[i]);worst=i;}
            if(path[i].DistanceTo(path[i+1])>1.02f||!path[i].IsFinite())throw new Exception($"Alignment discontinuity at {i}");
        }
        return $"Road length {length:F2} m  max grade {grade:P1}  min radius {1/k:F1} m near {worst}";
    }
}
