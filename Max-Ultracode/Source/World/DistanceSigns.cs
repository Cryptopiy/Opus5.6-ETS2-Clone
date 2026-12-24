using Godot;
using static Kammweg.M;
using static Kammweg.Palette;
using static System.MathF;
namespace Kammweg;
public sealed partial class Streaming
{
    static void RegisterDistance(Materials mats)
    {
        var mark=mats.Custom("distance","sign");
        mark.SetShaderParameter("artwork",mats.Tex("miles.png"));
        mark.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
    }
    void DistanceSigns(Piece p)
    {
        for(int s=p.First;s<p.First+200;s+=100){
            var q=route.Sample(s);
            if(q.Split<.86f||s%200!=0||Route.Depth(Route.Tunnels,s)>-11||Route.Depth(Route.Bridges,s)>-3)continue;
            int id=s<3400?s/200:s<24000?(s-16200)/200+17:(s-28800)/100+52;
            if(id<0||id>=64)continue;
            for(int i=-1;i<2;i+=2){
                if(i==1&&Spur.Mouth(s))continue;
                var point=q.P((q.Half+.564f)*i,1.489f);
                p.Built["galva"].Box(point,V(.739f,.382f,.056f),0x6b706c,q.Basis);
                p.Built["steel"].Rod(point-Y*2.881f,point,.038f,0x808287,7);
                p.Near["distance"].Rect(point-q.F*(i*.036f),q.R*(i*.769f),-q.U*.392f,White,
                    -q.F*i,.1248f,.1248f,new(id%8*.125f+.0001f,id/8*.125f+.0001f));
            }
        }
        foreach(var (s,panel) in new (int,int)[]{(17184,15),(19966,15),(21168,14)}){
            if(!p.Contains(s))continue;
            var q=route.Sample(s);
            var at=q.P(q.Half+.874f);
            var beam=p.Built["galva"];var trim=p.Near["iron"];
            beam.Box(at+Y*3.34f,V(.56f,8.31f,.625f),0x878b8d,q.Basis);
            beam.Box(at+Y*7.24f-q.R*5.31f,V(11.25f,.645f,.625f),0x858a8d,q.Basis);
            beam.Beam(at+Y*5.38f,at+Y*7.21f-q.R*3.25f,.366f,.44f,0x999e9d,Y);
            var face=at+Y*7.277f-q.R*7.02f-q.F*.728f;
            p.Built["black"].Box(face,V(7.21f,3.396f,.634f),0x252928,q.Basis);
            Rasthof.Label(p.Built,panel,face-q.F*.326f,q.R*6.87f,Y*3.095f);
            for(int i=-4;i<=4;i++)trim.Box(face+q.R*(i*.77f)+q.F*.369f,V(.073f,3.171f,.125f),0x767a7b,q.Basis);
            for(int j=0;j<3;j++)
                trim.Box(at+Y*(7.88f+.364f*j)-q.R*5.31f,V(11.25f,.068f,.063f),0x757675,q.Basis);
            for(int k=0;k<8;k++)beam.Box(at+Y*8.01f-q.R*(k*1.52f),V(.07f,1.31f,.064f),0x838484,q.Basis);
        }
    }
}
