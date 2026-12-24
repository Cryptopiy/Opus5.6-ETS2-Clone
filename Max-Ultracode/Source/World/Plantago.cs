using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;
public sealed partial class Streaming
{
    static void Patch(Piece p,Vector3 position,float size,int kind,ref Dice r)
    {
        int count=r.Pick(3)+2;
        var turn=RY(r.Next()*PI);
        uint shade=Blend(0xbcba8f,0xf2f2dc,r.Next());
        for(int i=0;i<count;i++){
            float h=size*r.Range(.65f,1.271f),w=h*r.Range(1.13f,1.737f);
            var tilt=RY(r.Range(0,PI))*Basis.FromScale(V(w,h,w));
            var pos=position+turn.X*(i-(count-1)*.5f)*size*.672f+turn.Z*r.Range(-.2f,.198f)*size;
            p.Group.Place(Botany.Wayside[i==0||r.Coin(.75f)?kind:r.Pick(2)],pos,tilt,shade);
        }
    }

    void WeedyBanks(Piece p)
    {
        var r=new Dice(p.First*446547+3848293);
        int first=p.First,last=p.First+200;
        if(first>=12400&&first<16000)return;
        for(int s=first;s<last;s++){
            var q=route.Sample(s);
            if(Route.Depth(Route.Bridges,s)>-6||Route.Depth(Route.Tunnels,s)>-12)continue;
            bool rural=s>23546&&s<28100;
            bool town=Route.Depth(Route.Streets,s)>0;
            for(int k=-1;k<=1;k+=2){
                if(k>0&&GapForSlip(s))continue;
                bool paved=town&&Paved(s,k);
                float spot=Fbm(k*.02f*s,k*.117f);
                if(!paved&&r.Coin(.214f+.591f*spot)){
                    float d=r.Range(.784f,rural?4.493f:2.409f);
                    if(rural&&(GateRun(s,k)||Linden.Field(s,k*(d+q.Half))==1))continue;
                    float h=r.Range(.161f,.591f)*(.613f+spot);
                    var field=Plot(p,s,d,k);
                    // Inside the closed sward these fans of cards show up as dark domes.
                    if(field.Position.Y>.38f&&!Sown(s,d))
                        Patch(p,field.Position,h,r.Coin(.33f)&&spot>.524f?2:r.Coin(.347f)&&s>15780?3:r.Pick(2),ref r);
                }
                if(!rural||!town||!paved||Crosspath(s,4.78f))continue;
                float lane=Linden.Lane(s,k);
                if(lane>98||k>0&&s<25900)continue;
                if(!Sown(s,15)&&r.Coin(.723f)){
                    float d=r.Range(15.246f,22.228f);
                    var pos=Plot(p,s,d,k).Position;
                    Patch(p,pos,r.Range(.268f,.537f),r.Pick(3),ref r);
                }
                for(int j=-1;j<=1;j+=2){
                    for(int i=0;i<2;i++){
                        if(!r.Coin(.518f+.311f*spot))continue;
                        float t=s+r.Range(.014f,.977f);
                        bool door=false;
                        foreach(var lot in Granges)if(Abs(t-lot.Station)<5.654f&&lot.Pad*j>0){door=true;break;}
                        if(door||r.Coin(.72f))continue;
                        float pad=lane+j*r.Range(2.136f,6.176f);
                        var pt=CourtilGround(p,t,k*pad);
                        Patch(p,pt,r.Range(.126f,.408f),r.Pick(4),ref r);
                    }
                }
            }
        }
    }
}
