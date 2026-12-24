using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
namespace Kammweg;

public sealed partial class Streaming
{
    // Acoustic wall segments. 0 mineral panel, 1 larch, 2 solar.
    static readonly (int a,int b,int side,int type)[] Screens=[
        (16472,16816,-1,1),(16888,17124,1,0),(17224,17500,-1,2),(17636,17892,1,1),
        (18444,18604,-1,0),(19472,19772,1,2),(20016,20344,-1,1),(20640,20852,1,0),
        (21324,21656,-1,2),(22008,22244,-1,1),(22532,22776,1,0),(22712,22928,-1,0)];
    void Motorway(Piece p)
    {
        if(p.First<16000||p.First>23400)return;
        Forecourt(p);
        foreach(var (a,b,side,type) in Screens){
            if(p.First>b||p.First+Block<a)continue;
            var metal=p.Built["galva"];var panel=p.Built[type==1?"siding":"slab"];
            for(int s=a;s<=b;s+=4)if(p.Contains(s)){
                var q=route.Sample(s);
                Vector3 point=q.P((q.Half+2.013f)*side);
                float rise=type==1?4.16f:3.71f;
                rise-=ClampStair(System.Math.Min(s-a,b-s));
                static float ClampStair(int d)=>d<4?1.26f:d<8?.81f:d<12?.39f:0;
                metal.Box(point+Y*(rise*.5f-.36f),V(.204f,rise+.968f,.167f),0x959b9c,q.Basis);
                for(int sign=-1;sign<=1;sign+=2){
                    metal.Box(point+Y*(rise*.5f-.36f)+q.R*.12f*sign,V(.064f,rise+1.013f,.234f),0x899190,q.Basis);
                }
                if(s==b)continue;
                var r=route.Sample(s+4);
                Vector3 next=r.P((r.Half+2.013f)*side);
                var axis=Frame((next-point).Normalized(),Y);
                var pale=p.Built["form"];
                pale.Beam(point-Y*.342f,next-Y*.342f,.247f,2.77f,0xb7b6ac,Y,2.295f);
                uint tone=type==1?0xb19478u:type==2?0x827c6fu:0x829088u;
                panel.Beam(point+Y*((rise+1)*.5f),next+Y*((rise+1)*.5f),.177f,rise-1,Tint(tone,.92f+.12f*Hash(s)),Y,1.932f);
                for(int i=0;i<5;i++){
                    var dy=Y*(1+(rise-1)*i*.25f)-q.R*(side*.089f);
                    metal.Beam(point+dy,next+dy,.067f,.054f,0x73736e,Y);
                }
                if(type==2&&s>a+8&&s<b-12){
                    var top=(point+next)*.5f+Y*(rise+.731f);
                    var tilt=axis*RZ(.576f*side);
                    var glass=p.Built["window"];
                    for(int i=-1;i<=1;i+=2){
                        var c=top+axis.Z*i*.985f;
                        metal.Box(c,V(.128f,1.806f,1.941f),0xbfc6bf,tilt);
                        glass.Box(c-tilt.X*side*.043f,V(.081f,1.715f,1.846f),0x354960,tilt);
                        for(int j=-2;j<=2;j++){
                            var loc=c-tilt.X*side*.095f;
                            p.Near["iron"].Box(loc+tilt.Y*(j*.288f),V(.013f,.019f,1.863f),0x8390a3,tilt);
                            p.Near["iron"].Box(loc+tilt.Z*(j*.299f),V(.013f,1.713f,.017f),0x8390a3,tilt);
                        }
                    }
                }
                if(s%80==0){
                    var x=point-q.R*side*.155f;
                    p.Near["reflector"].Box(x+Y*1.713f,V(.052f,.374f,.18f),0xf3b731,q.Basis);
                }
            }
        }
        foreach(var s in new[]{16522,17368,18736,19575,20526,21688,22814})
            if(p.Contains(s))Overpass(p,s);
        if(p.First>=21400&&p.First<22400)Services(p);
        TallLights(p);
    }
    void Forecourt(Piece p)
    {
        if(Route.Depth(Route.Interchanges,p.First+100)<-245)return;
        var r=new Dice(p.First*123+83);
        for(int side=-1;side<=1;side+=2){
            for(int i=0;i<2230;i++){
                float s=p.First+r.Range(.02f,199.996f);
                if(Route.Depth(Route.Interchanges,s)<-135)continue;
                var q=route.Sample(s);
                var link=Spur.At(q);
                bool shrub=i>=264;
                float d=shrub?2.16f+Pow(r.Next(),1.77f)*37:r.Range(7.81f,side==1?133.15f:54.3f);
                float road=d+q.Half;
                if(side>0&&link.Active){
                    if(RestOpen(s,1)&&road>link.Center-8.3f&&road<119)continue;
                    float dist=Abs(road-link.Center);
                    if(!link.Separate&&road<link.Outer+1.616f)continue;
                    if(dist<Spur.Width+(shrub?1.351f:5.49f))continue;
                }
                float above=Abs(s-(s<20700?18736:21688)-side*road*(s<20700?-.258f:.198f));
                if(s>21700&&s<22180&&side>0&&road>70&&road<119)continue;
                if(above<16)continue;
                var v=Plot(p,s,d,side);
                if(!Land.Links.Clear(s,v.Position,shrub?2:8))continue;
                float f=Noise(s*.032f,d*.063f)+Noise(s*.094f,d*.215f)*.38f;
                if(!r.Coin(S(.23f,1.124f,f)*.773f))continue;
                if(shrub){
                    float grove=Copse(s,d,side);
                    if(r.Coin(.39f+.32f*grove)){
                        float size=r.Range(.51f,1.261f);
                        int k=f<.38f?2:f<.62f?0:f<.814f?1:3;
                        float h=Min(size*(.634f+.521f*grove),d*.319f);
                        Blackthorn(p.Group,r,v.Position,h,size*r.Range(.78f,1.32f),k,true);
                    }else {
                        float size=r.Range(.32f,.92f);
                        var b=RY(r.Next()*PI)*Basis.FromScale(V(size,size*.71f,size));
                        int t=r.Coin(.24f)?r.Pick(4)+4:r.Pick(4);
                        p.Group.Place(Botany.Tufts[t],v.Position,b,0xe8e5cd);
                    }
                }else {
                    float h=r.Range(6.57f,18.86f);
                    int type=r.Coin(.19f)?0:r.Coin(.62f)?4:r.Coin(.67f)?6:5;
                    if(road<link.Center&&side>0)h*=.719f;
                    Specimen(p.Group,type,v.Position,h,h*r.Range(.874f,1.287f),r.Next()*Tau,Blend(0x96a788,0xfff6d5,r.Next()));
                }
            }
        }
    }
}
