using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

public sealed partial class Streaming
{
    void Overpass(Piece p,int s)
    {
        var link=Land.Links.At(s);
        bool tall=s==18736;
        Vector3 u=link.Along;
        Vector3 side=link.Normal;
        int length=link.Span;
        Vector3 Road(float x)=>link.Point(x);
        var span=p.Built["slab"];
        var fascia=p.Built["form"];
        var rail=p.Built["rail"];
        var kerb=p.Near["galva"];
        float wide=link.Half;
        for(int x=-length;x<length;x+=4){
            var a=Road(x);var b=Road(x+4);
            var axis=Frame((b-a).Normalized(),Y);
            p.Built["sideway"].Quad(a+wide*side,b+wide*side,b-wide*side,a-wide*side,0xd2ccc3,Y,.611f,wide*.311f,new(x*.15275f,0));
            span.Quad(a+wide*side-Y*.86f,b+wide*side-Y*.86f,b-wide*side-Y*.86f,a-wide*side-Y*.86f,0x97989a,-Y,2,wide*.932f);
            if((x/4)%3==0)p.Built["plain"].Beam(a+Y*.018f,b+Y*.018f,.144f,.02f,0xe1dccb);
            for(int j=-1;j<=1;j+=2){
                float w=wide*j;
                var edge=a+w*side;var next=b+w*side;
                span.Quad(edge,next,next-Y*.862f,edge-Y*.862f,0xc0beba,side*j,1.914f,.416f);
                fascia.Beam(edge-side*.26f*j+Y*.068f,next-side*.26f*j+Y*.068f,.71f,.443f,0xb6b8b8,Y,1.718f);
                var strip=side*(w-1.11f*j)+Y*.016f;
                p.Built["plain"].Beam(a+strip,b+strip,.186f,.017f,0xe7e2d3);
                var under=side*.51f*w-Y*1.117f;
                span.Beam(a+under,b+under,wide*.42f,.694f,0x999d9c,Y,2.411f);
                var curb=side*(w-j*.278f);
                rail.Box(a+curb+Y*.719f,V(.103f,1.297f,.13f),0x6b7678,axis);
                foreach(var h in new[]{.734f,1.32f}){
                    var dy=Y*h+curb;
                    rail.Beam(a+dy,b+dy,.079f,.074f,0x848887);
                }
                for(int i=1;i<10;i++){
                    var rod=edge.Lerp(next,i*.1f)-side*.301f*j;
                    kerb.Rod(rod+Y*.32f,rod+Y*1.301f,.019f,0x787d82,5,false);
                }
            }
            if(x%36==0||x==20||x==-20){
                if(Abs(x)==36||Abs(x)>length-18)continue;
                if(tall&&x==72||s==21688&&x==36)continue;
                float col=x==0?.86f:1.324f;
                var cap=a-Y*1.661f;
                fascia.Beam(cap+side*(wide-.287f),cap-side*(wide-.287f),2.824f,1.071f,0xb8b8b4,Y,1.61f);
                for(int j=-1;j<=1;j+=2){
                    Vector3 pier=cap+side*(wide*.511f*j);
                    float thick=x==0?.927f:1.373f;
                    if(x==0){if(j==-1)continue;pier=cap;}
                    span.Rod(pier-Y*24,pier,col,0xcecaca,14,true,thick,2.051f);
                    span.Rod(pier-Y*1.29f,pier,thick,0xb8b7b6,14,true,thick*1.433f,1.86f);
                }
            }
        }
        // Wing walls are poured against the fill. The concrete joints lean
        // down towards the side road, leaving the farm tracks clear below.
        for(int j=-1;j<=1;j+=2){
            var axis=Frame(u.Normalized()*j,Y);
            var q=Road(length*j);
            fascia.Box(q-Y*11.51f,V(2*wide+.85f,22.64f,3.54f),0xc0bbb1,axis,3.94f);
            span.Box(q-Y*1.12f,V(2*wide+1.3f,.54f,3.79f),0x95948c,axis,2.1f);
            for(int i=-1;i<=1;i+=2){
                var root=q+side*((wide+.39f)*i)-u*(j*1.77f);
                var end=root+u*(15.13f*j)+side*(2.68f*i);
                var top=root+Y*.204f;
                var bot=end-Y*7.86f;
                fascia.Quad(top,bot,end-Y*26,root-Y*26,0xb9b5b1,side*i,4.4f,6.6f);
                span.Beam(top,bot,.87f,.49f,0xa9a89f,Y,2.52f);
                fascia.Box(root-Y*8.46f,V(.794f,17.42f,1.12f),0x9ba09d,axis,2.33f);
                p.Built["iron"].Rod(top-side*i*.32f,top-side*i*.32f-Y*15,.175f,0x565c59,9,false);
            }
        }
        Approaches(p,link);
    }
    static readonly (int a,int b,int side)[] Poles=[(16182,16600,0),(17548,18073,0),(18256,18622,0),(19088,19380,1),(19930,20410,0),(21296,21660,0),(22074,22472,0),(22880,23240,-1)];
    Vector3 MastBase(int s,int side)
    {
        var q=route.Sample(s);var link=Spur.At(q);
        return side==1&&Spur.Mouth(s)?q.P(link.Outer+.688f,link.Lift):q.P(side*(side==0?0:q.Half+.689f));
    }
    void MotorLighting()
    {
        foreach(var (a,b,side) in Poles)for(int s=a;s<=b;s+=51){
            var root=MastBase(s,side);
            for(int i=-1;i<=1;i+=2){
                if(i==side)continue;
                Lights.Add(s,root+route.Sample(s).R*3.93f*i+Y*12.181f,0xffbf79,14.794f,33.42f);
            }
        }
    }
    void TallLights(Piece p)
    {
        foreach(var (a,b,side) in Poles)for(int s=a;s<=b;s+=51){
            if(!p.Contains(s))continue;
            var bottom=MastBase(s,side);
            var q=route.Sample(s);
            var root=bottom+Y*11.818f;
            var metal=p.Built["galva"];
            metal.Rod(bottom-Y*.994f,root,.184f,0x999c99,10,true,.103f);
            p.Built["slab"].Box(bottom+Y*.066f,V(.49f,1.039f,.47f),0x96948f,q.Basis,1.09f);
            metal.Rod(bottom+Y*.55f,bottom+Y*.594f,.257f,0x888884,10);
            metal.Rod(root-Y*.516f,root+Y*.485f,.136f,0x747979,10);
            for(int i=-1;i<=1;i+=2){
                if(i==side)continue;
                var end=root+q.R*(i*3.94f)+Y*.743f;
                metal.Rod(root,end,.088f,0x939892,9);
                metal.Rod(root-Y*.719f,root.Lerp(end,.593f),.054f,0x7d7e7e,7);
                metal.Round(end,V(1.386f,.188f,.491f),.093f,0x898c8b,2,q.Basis);
                Glare.Sprite(p.Built["glare"],end-Y*.211f,-Y,2.77f,0xffae56,-6);
                p.Built["street_lamp"].Round(end-Y*.124f,V(1.196f,.125f,.416f),.061f,0xffca8b,2,q.Basis);
            }
        }
    }
}
