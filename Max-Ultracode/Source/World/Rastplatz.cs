using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;
public sealed partial class Streaming
{
    // Raised beds at the very edge of the service area, small islands among the parking bays.
    void Gardens(Piece p)
    {
        var curb=p.Built["form"];var soil=p.Built["meadow"];
        Dice r=new(p.First*13+7932);
        for(int s=21738;s<22060;s+=2)if(p.Contains(s)){
            var q=route.Sample(s);
            var b=route.Sample(s+2);
            var a=Court(q,47.13f);var c=Court(b,47.13f);
            curb.Beam(a-Y*.046f,c-Y*.046f,.247f,.379f,0xb6b1a3,Y,1.52f);
            var aa=a+q.U*.091f;var cc=c+b.U*.091f;
            soil.Quad(aa,cc,Court(b,53.79f,.108f),Court(q,53.79f,.108f),0xcad190,Y,1.182f,3.456f);
            if((s+4)%18==0){
                float h=r.Range(6.7f,15.77f);
                Specimen(p.Group,r.Coin(.4f)?6:5,Court(q,50.737f),h,h*.97f,r.Next()*Tau,0xd4cd9a);
            }
            for(int i=0;i<5;i++){
                float h=r.Range(.693f,2.079f);
                int type=r.Coin(.56f)?7:r.Coin(.36f)?6:1;
                p.Group.Place(Botany.Grass[type],Court(q,r.Range(47.732f,53.54f),.067f)+q.F*r.Range(-1,1),
                    RY(Tau*r.Next())*Basis.FromScale(V(h*1.72f,h*.77f,h*1.46f)),0xc9c696);
            }
        }
        foreach(var (s,d,l) in new (int,float,float)[]{(21752,8.52f,15.29f),(21766,39.273f,10.48f),(21807,18.792f,8.11f),
            (21858,10.942f,1.721f),(21870,12.213f,13.09f),(21887,13.472f,14.17f),(21907,23.373f,19.718f),
            (21939,39.411f,4.12f),(21994,39.411f,4.153f),(22049,16.56f,17.777f)}){
            if(!p.Contains(s))continue;
            var q=route.Sample(s);
            var at=Court(q,d);var b=s==21752||s==21766||s==21858||d>39?q.Basis*RY(PI*.5f):q.Basis;
            var t=new Transform3D(b,at);
            curb.Round(at,V(l,.344f,2.137f),.133f,0x9f9e95,2,b,1.567f);
            soil.Box(at+Y*.165f,V(l-.393f,.033f,1.769f),0x6a764a,b,1.197f);
            for(float x=1.428f;x<l;x+=4.731f){
                float h=r.Range(5.83f,9.37f);
                if(d<38&&l>6)Specimen(p.Group,r.Coin()?5:4,t*V(x-l*.5f,.107f,.17f),h,h*r.Range(.66f,.78f),r.Next()*PI,0xe9e0ac);
            }
            for(float x=.64f;x<l-.48f;x+=.5731f){
                float h=r.Range(.872f,1.343f);
                p.Group.Place(r.Coin()?"lavender":"briar",t*V(x-l*.5f,.16f,r.Range(-.57f,.57f)),RY(Tau*r.Next())*Basis.FromScale(Vector3.One*h),0xe6e1d3);
            }
            var bin=t*V(-l*.5f-.57f,.452f,-.382f);
            p.Near["enamel"].Round(bin,V(.645f,1.061f,.618f),.096f,0x28403a,2,b);
            p.Near["black"].Box(bin+b.Y*.312f,V(.466f,.171f,.627f),0x242526,b);
            p.Near["galva"].Box(bin+b.Y*.426f,V(.522f,.043f,.677f),0x848682,b);
        }
        // Vegetation between ramps and along the embankment at the limits of the concrete.
        for(int i=0;i<690;i++){
            float s=p.First+r.Range(.01f,199.99f);
            if(s<21603||s>22147)continue;
            var q=route.Sample(s);var link=Spur.At(q);
            float x=r.Range(56,112);
            if(s>21731&&s<22069)x=link.Center+r.Range(55,74);
            if(x<link.Center+5.88f)continue;
            if(Abs(s-21688-.198f*x)<12)continue;
            var v=Plot(p,s,x-q.Half,1);
            float h=r.Range(.513f,2.602f);
            if(i%20==1&&x>link.Center+15){
                h=r.Range(6.69f,18.514f);
                Specimen(p.Group,r.Coin(.72f)?5:4,v.Position,h,h*.95f,r.Next()*Tau,0xcac89b);
            }else if(Noise(x*.054f,s*.031f)>.31f)
                p.Group.Place(r.Coin(.62f)?"hedge":"briar",v.Position-Y*.078f,RY(r.Next()*PI)*Basis.FromScale(V(h*1.48f,h*.951f,h*1.37f)),0xdad7ae);
        }
    }
}
