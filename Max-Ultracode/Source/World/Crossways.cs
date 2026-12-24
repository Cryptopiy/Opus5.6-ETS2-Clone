using Godot;
using System;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

/// <summary>Survey shared by the cross roads, the banks of the railway cutting,
/// the terrain triangulator and the vegetation. x runs from left to right across
/// the highway. Both vehicles and embankments follow the same vertical curves.</summary>
public sealed class Crossways
{
    public sealed class Link
    {
        public readonly int S;
        public readonly bool Rail;
        public readonly Vector3 Centre,Along,Normal;
        public readonly int Span;
        public readonly float Run,Half,Factor;
        readonly float left,right;
        readonly float[] minus,plus;
        public const int Limit=944;
        public const int West=784,East=296;
        public Link(Route route,int station,float skew,int halfSpan,float halfWidth,float a,float b,float[] heightsA,float[] heightsB)
        {
            var q=route.Sample(station);
            S=station;Rail=S==17220;
            Centre=q.O;
            Span=halfSpan;Half=halfWidth;
            Along=Flat(q.R+q.F*skew);
            if(Rail)Along=Along.Normalized();
            Normal=Along.Cross(Y).Normalized();
            Factor=1/Along.LengthSquared();
            Run=Along.Length();
            left=a;right=b;minus=heightsA;plus=heightsB;
        }
        public float Bend(float x)=>M.S(160,666,Abs(x))*(x<0?left:right);
        // Keep the first grade tangent through the central piers. The longer
        // approaches are cubic through measured elevations in the valley.
        public float Altitude(float x)
        {
            if(Rail)return 10.42f;
            float d=Min(1010,Abs(x));
            ReadOnlySpan<float> knot=[0,108,224,381,554,725,880,1012];
            var h=x<0?minus:plus;
            int k=0;
            while(k<6&&d>knot[k+1])k++;
            float l=knot[k+1]-knot[k],t=(d-knot[k])/l;
            float before=k==0?(S==18736?CopySign(.048f,x):0):(h[k+1]-h[k-1])/(knot[k+1]-knot[k-1]);
            float after=k==6?0:(h[k+2]-h[k])/(knot[k+2]-knot[k]);
            return Lerp(h[k],h[k+1],t*t*(3-2*t))+l*t*(1-t)*(before*(1-t)-after*t);
        }
        public Vector3 Point(float x,float w=0,float rise=0)=>Centre+Along*x+Normal*(Bend(x)+w)+Y*(Altitude(x)+rise);
        public Vector3 Forward(float x)=>(Point(x+.93f)-Point(x-.93f)).Normalized();
        public float Width(float x)=>Rail?Half:Lerp(Half,5.24f,M.S(Span,Span+52,Abs(x)));
        public float Plane(Vector3 p,out float x)
        {
            var dp=p-Centre;
            x=dp.Dot(Along)*Factor;
            return Abs(dp.Dot(Normal)-Bend(x));
        }
        public bool End(float x)=>Rail?(x>East||x< -West):Abs(x)>Limit;
        public float Covered(float x)=>x<0?-West-x:x-East;
        public void Shape(Vector3 p,ref float y,ref float trees,ref float dry,ref float cutSlope)
        {
            var dp=p-Centre;
            float x=dp.Dot(Along)*Factor;
            float d=Abs(x);
            if(d<Span-37||d>(Rail?1096:Limit+132))return;
            float bank=Abs(dp.Dot(Normal)-Bend(x));
            if(bank>145)return;
            float top=Centre.Y+Altitude(x);
            float run=Max(0,bank-(Half+5.94f+M.S(150,765,d)*6.72f));
            float depth=Rail?Covered(x):-1000;
            float cut=top-(Rail?1.26f:.729f);
            float blended=Math.Clamp(y,cut-run*.41f,cut+run*.31f);
            float lift=(blended<y?M.S(Span-36,Span-13,d):M.S(Span-10,Span+12,d))*M.S(123,46,bank);
            if(Rail){
                float entrance=M.S(12,36,depth);
                float rise=top+13.2f+.58f*Min(20,depth)+4.8f*Sin(.047f*bank+.017f*x);
                float slide=Max(0,run-2)*.34f;
                float back=M.S(268,71,depth);
                float flank=Max(blended,rise-slide);
                blended=Lerp(blended,flank,entrance);
                blended=Lerp(blended,y,M.S(21,101,depth));
                blended=Lerp(blended,Max(blended,Max(y,rise-slide)),entrance*back);
                lift*=back;
                if(depth>-117)trees=Lerp(trees,.9f,M.S(-55,79,depth)*back);
            }else{
                lift*=M.S(Limit+123,Limit+4,d);
                if(d>688)trees=Max(trees,.91f*M.S(688,903,d)*M.S(118,58,bank));
            }
            y=Lerp(y,blended,lift);
            float margin=M.S(53,15,bank)*M.S(Span-17,Span+1,d);
            if(depth<42)cutSlope=Max(cutSlope,margin);
            if(Rail&&depth>3)cutSlope=Max(cutSlope,M.S(4,17,depth)*M.S(168,72,depth)*M.S(116,73,bank));
            if(depth<6&&d<Limit){
                trees*=1-margin*.88f;
                dry=Lerp(dry,.46f,margin);
            }
        }
    }

    public readonly Link[] All;
    public Crossways(Route road)
    {
        All=[
            new(road,16522,.188f,80,5.83f,-93,88,[9.56f,11,17,20,25,30,22,25],[9.56f,7,1,-5,-9,-10,-11,-7]),
            new(road,17220,.19f/.976f,56,4.35f,0,0,[],[]),
            new(road,17368,.188f,84,5.72f,-112,-31,[9.56f,7,1,-5,-7,-5,1,7],[9.56f,10,14,24,34,34,32,31]),
            new(road,18736,-.258f,136,7.36f,-74,-37,[12.42f,14,21,34,45,41,38,38],[12.42f,18,24,24,16,6,-3,-5]),
            new(road,19575,.44f,92,5.94f,-81,131,[9.56f,11,19,27,27,20,22,34],[9.56f,11,20,32,39,44,45,43]),
            new(road,20526,-.34f,84,6.54f,154,-125,[9.56f,12,22,36,49,58,51,44],[9.56f,11,20,31,34,24,22,25]),
            new(road,21688,.198f,128,5.98f,74,-103,[9.56f,12,19,29,36,41,37,48],[9.56f,12,20,25,18,12,9,7]),
            new(road,22814,.188f,84,5.69f,-74,-37,[9.56f,7,1,6,16,16,15,15],[9.56f,6,-1,-10,-12,-12,-8,-6])
        ];
    }
    public Link At(int station)
    {
        foreach(var way in All)if(way.S==station)return way;
        throw new ArgumentOutOfRangeException(nameof(station));
    }
    public void Grade(float s,Vector3 point,ref float height,ref float trees,ref float dry,ref float cutSlope)
    {
        if(s<15530||s>23798)return;
        foreach(var route in All)if(Abs(s-route.S)<880)route.Shape(point,ref height,ref trees,ref dry,ref cutSlope);
    }
    public bool Clear(float s,Vector3 point,float room)
    {
        if(s<15530||s>23798)return true;
        foreach(var link in All){
            if(Abs(s-link.S)>883)continue;
            float w=link.Plane(point,out float x);
            if(w>link.Width(x)+room||link.End(x))continue;
            return false;
        }
        return true;
    }
}
