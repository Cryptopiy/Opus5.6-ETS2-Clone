using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Landscape;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

// Cattle keep to worn paths between the pasture gates and the watering place.
// This survey is also the source of the path traced in the ground material.
public static partial class Linden
{
    internal static Vector2 DroveRoad(float s)
    {
        float t=s-25300;
        var ch=Creek(s);
        float near=ch.At(-ch.Radius-6.731f);
        float gate=13.541f+7.13f*S(25132,25160,s)+.613f*Sin(t*.19f)+.235f*Sin(t*.38f+.67f);
        float bend=S(25160,25190,s);
        float local=Min(gate,near);
        float first=Lerp(local,near+1.714f*Sin(t*.093f)+.346f*Sin(t*.227f),bend);
        float far=ch.At(ch.Radius+8.29f)+3.544f*Sin(.0835f*t+.932f)+.616f*Sin(t*.192f);
        return new(first,far);
    }
    internal static float CattleTrail(float s,float d)
    {
        if(s<25126||s>25483||d>94)return 0;
        var t=DroveRoad(s);
        float a=Abs(Abs(d-t.X)-.843f);
        float b=Abs(d-t.Y);
        float track=Band(s,25148,25187,19)*S(.69f,.223f,a);
        float path=Band(s,25204,25459,24)*S(1.31f,.324f,b);
        return Max(track,path);
    }
    // The points used to lay out the field accesses in Tools/obsttal.py.
    internal static readonly int[] WestRoads=[23755,24081,24369,24784,25198,25479,25792,26322,26550,26932,27451,27676];
    internal static readonly int[] EastRoads=[23710,23976,24168,24422,24692,24803,25059,25336,25513,25818,26153,26465,26667,26936,27426];
    internal static float Approach(int stop,float d)
    {
        if(stop==26932){
            float way=stop-.085f*d*Cos(.024f*d+stop)-S(0,51,d)*1.32f*Sin(d*.111f);
            return Lerp(stop-1,way,S(7,15,d));
        }
        if(stop is 25198 or 25479 or 26667 or 26936)
            return stop-(1.112f*Sin(.129f*d+stop)+.056f*d*Cos(.046f*d+stop))*S(15,48,d);
        if(stop==25336)return stop+.112f*(d-18)*S(21,51,d);
        return stop-.085f*d*Cos(.024f*d+stop)-S(0,51,d)*1.32f*Sin(d*.111f);
    }
    internal static ImageTexture TrailMap()
    {
        var data=new Vector4[Width*2];
        for(int side=-1;side<=1;side+=2){
            var road=side<0?WestRoads:EastRoads;
            int k=0;
            for(int i=0;i<Width;i++){
                float s=Origin+i+.5f;
                if(k+1<road.Length&&s-.5f>(road[k+1]+road[k])*.5f)k++;
                var t=DroveRoad(s);
                data[i+(side<0?0:Width)]=new(Lane(s,side),road[k],t.X,t.Y);
            }
        }
        using var img=Image.CreateFromData(Width,2,false,Image.Format.Rgbaf,
            System.Runtime.InteropServices.MemoryMarshal.AsBytes(data.AsSpan()).ToArray());
        return ImageTexture.CreateFromImage(img);
    }
}

public static partial class Botany
{
    internal static readonly string[] Blades=["edgegrass","crownshaft","stagwillow","grasslet"];

    static Model LeafSet(int kind)
    {
        Model kit=new();
        var blade=kit["culms"];
        Dice r=new(91374+kind*3037);
        // Keep 3D blades for a traveller photographing the verge. The tuft height
        // changes over a couple of metres, following small hummocks in the sod.
        for(int i=0;i<81;i++){
            Vector3 at=V(r.Range(-1.17f,1.16f),-.022f,r.Range(-1.16f,1.21f));
            float life=Noise(at.X*1.52f+kind,at.Z*.862f+16*kind);
            float peak=r.Range(.119f,.246f)*(.583f+.714f*life)*(kind==3?.48f:1);
            uint tone=Blend(0x5c6824,0xab9f55,life*.69f+kind*.106f);
            int count=r.Pick(7)+6;
            for(int j=0;j<count;j++){
                float angle=j*2.39f+i;
                Vector3 outwards=Heading(angle);
                Vector3 flat=outwards.Cross(Y).Normalized();
                float d=r.Range(.003f,.157f);
                var foot=at+outwards*d;
                float high=r.Range(.536f,1.137f)*peak+.018f;
                float w=r.Range(.0019f,.0049f);
                var tip=foot+outwards*(high*r.Range(.146f,1.21f))+Y*high;
                var mid=foot.Lerp(tip,.53f)-outwards*(.117f*high)+Y*(.171f*d);
                var u=(flat+Y*.213f)*w;
                var v=(flat-outwards*.414f+Y*.316f)*(w*.849f);
                var n=(Y+outwards*.644f).Normalized();
                uint c=Blend(tone,0xdacc86,r.Range(.035f,kind==1?.68f:.341f));
                uint dark=Tint(c,.761f);
                int k=blade.Vert(foot-u,n,Vector2.Zero,dark);
                blade.Vert(foot+u,n,Vector2.Right,dark);
                blade.Vert(mid+v,n,new(1,.57f),c);
                blade.Vert(mid-v,n,new(0,.57f),c);
                blade.Vert(tip,n,new(.5f,1),Blend(c,0xf5dfb1,.123f));
                blade.Grid(k,k+1,k+2,k+3);
                blade.Tri(k+2,k+3,k+4);
            }
        }
        for(int i=0;i<blade.Count;i++)blade.Data[i]=Vector2.One;
        return kit;
    }
    internal static readonly string[] Leys=["roughgreen","cocksfoot","milkvetch","trampled"];
    internal static void PlantGrazing(Materials mats,Instances items)
    {
        var mat=mats.Custom("pasture","pasture");
        mat.SetShaderParameter("clump",mats.Tex("wiese.png"));
        mat.SetShaderParameter("strands",mats.Tex("fescue.png"));
        for(int i=0;i<4;i++){
            // Pairs of bent fans, a little over two metres across in all.
            Model turf=new();
            var blades=turf["pasture"];
            var r=new Dice(147327+i*719);
            int count=i==3?41:73;
            for(int j=0;j<count;j++){
                float h=r.Range(.078f,.211f)*(i==3?.63f:i==1?1.097f:1);
                var pos=V(r.Range(-1.22f,1.22f),-.021f,r.Range(-1.211f,1.222f));
                float a=r.Range(0,PI);
                int crop=r.Coin(i==1?.393f:.146f)?2:0;
                if(r.Coin(i==2?.61f:.081f))crop=r.Coin(.66f)?3:1;
                float season=r.Next();
                var shade=Blend(0xc5c485,0xfffcfa,season);
                float y=h+.055f;
                bool shoot=crop==1||crop==3;
                if(shoot&&j%3!=0)shoot=false;
                for(int l=0;l<(j%5==1?1:2);l++){
                    int cell=l==0?crop:r.Coin(.86f)?0:2;
                    var angle=RY(a+l*r.Range(1.056f,1.943f));
                    float x=cell*.25f;
                    var face=(Y+angle.Z*r.Range(.38f,.76f)).Normalized();
                    var up=Y*y*r.Range(.839f,1.17f)+angle.Z*r.Range(.057f,.174f);
                    if(l!=0||!shoot){
                        float lo=r.Range(.009f,.459f);
                        float hi=Min(.995f,lo+r.Range(.29f,.756f));
                        float len=(hi-lo)*r.Range(.774f,1.827f);
                        float lean=r.Range(.021f,.081f);
                        var rise=Y*(y*r.Range(.76f,1.16f))+angle.Z*lean;
                        Card(blades,pos,rise,angle.X*len,face,shade,1+lo,.234f,1+hi,.82f,
                             r.Range(.398f,.591f),r.Range(.874f,1.191f),h*1.193f);
                        continue;
                    }
                    var width=angle.X*r.Range(.185f,.39f);
                    Card(blades,pos,up*.847f,width,face,shade,x+.006f,.295f,x+.244f,.676f,
                        r.Range(.398f,.591f),r.Range(.839f,1.222f),h*1.46f);
                }
            }
            items.Add(Leys[i],turf,144,0,Shadow.Off,VehicleArt.Fine,.32f);
            items.Add(Blades[i],LeafSet(i),64,0,Shadow.Off,VehicleArt.Fine,.28f);
        }
    }
}

public sealed partial class Streaming
{
    static bool IsGlen(float s,float d)
        =>s>27046&&s<27312&&d>=11&&d<186;

    void Drove(Piece p)
    {
        if(p.First<23400||p.First>=28000)return;
        FarmPaths(p);
        var r=new Dice(p.First*3835+13867);
        for(int side=-1;side<=1;side+=2){
            for(float b=7.51f;b<111;b+=2.32f){
                for(int j=0;j<85;j++){
                    float s=p.First+(j+r.Range(.304f,.651f))*200/85;
                    float d=b+r.Range(-.227f,.212f);
                    bool glen=IsGlen(s,d);
                    int kind=Linden.Field(s,d*side);
                    if(kind is not(1 or 5 or 8 or 11 or 12)&&!glen)continue;
                    float half=route.Sample(s).Half;
                    float strip=d-half;
                    if(strip<2.841f)continue;
                    bool river=kind==12;
                    if(river){
                        var ch=Linden.Creek(s);
                        if(-ch.Depth(d)<2.178f)continue;
                    }
                    if(kind==1){
                        if(d<10.436f||Linden.Edge(s,d*side)<2.586f||Abs(s-25336)<4.61f)continue;
                    }
                    float hoof=side<0?0:Linden.CattleTrail(s,d);
                    float mass=Noise(.133f*s+side,.243f*d);
                    float wild=Noise(.0433f*s,.0782f*d+side*12);
                    float stand=mass*.61f+wild*.488f;
                    float wisp=S(.39f,.845f,stand);
                    int variety=kind==1||hoof>.37f||stand<.247f?3:wild>.68f?1:stand>.593f?2:0;
                    var point=Plot(p,s,strip,side);
                    var along=Plot(p,s+.77f,strip,side).Position-Plot(p,s-.77f,strip,side).Position;
                    var across=Plot(p,s,strip+.77f,side).Position-Plot(p,s,strip-.77f,side).Position;
                    var up=(across*side).Cross(along).Normalized();
                    if(up.Y<.743f)continue;
                    var frame=Frame(along.Normalized(),up);
                    float scale=(.517f+.548f*stand+.121f*wisp)*(glen?1.153f:kind==5?1.102f:1);
                    if(glen){
                        float layer=S(10.73f,17.42f,d+6.85f*(mass-.5f))*S(105,65,d);
                        scale*=.457f+.581f*layer;
                    }
                    float height=scale*r.Range(.731f,1.293f)*(1-.739f*hoof);
                    float yaw=r.Next()*PI;
                    uint shade=Blend(0xbbbb9e,0xfffad6,r.Range(.233f,1));
                    if(variety==1)shade=Blend(0xe4c993,0xfffeea,r.Range(.113f,.901f));
                    var shape=frame*RY(yaw)*Basis.FromScale(V(1.012f,height,1.032f));
                    p.Group.Place(Botany.Leys[variety],point.Position,shape,shade);
                    p.Group.Place(Botany.Blades[variety],point.Position,shape,shade);
                    int tufts=r.Pick(5)+(int)(wisp*3.86f);
                    if(hoof>.227f||kind==1)tufts=0;
                    if(strip>61)tufts/=3;
                    for(int i=0;i<tufts;i++){
                        float x=s+r.Range(-1.346f,1.286f);
                        if(!p.Contains(x))continue;
                        float b1=strip+r.Range(-1.275f,1.175f);
                        var foot=Plot(p,x,b1,side).Position;
                        float h=r.Range(.151f,.433f)*scale;
                        float width=r.Range(.386f,.811f);
                        string key;
                        float t=r.Next();
                        if(t<.095f){
                            int n=r.Coin(.564f)?1:3;
                            key=Botany.Flowers[n];width=h*1.69f;
                        }else if(t<.285f){
                            key=Botany.Tufts[wisp>.53f?r.Pick(8):r.Pick(4)];
                            width=r.Range(.959f,1.841f)*h;
                        }else{
                            key=t>.917f?"oat":r.Coin(.66f)?"filament":"fescue";
                            width*=2.38f;
                        }
                        var tuft=RY(r.Next()*PI)*Basis.FromScale(V(width,h,width));
                        var tint=Blend(0xacba7c,0xffedc1,r.Range(.31f,.976f));
                        p.Group.Place(key,foot,tuft,tint);
                    }
                }
            }
        }
    }
}
