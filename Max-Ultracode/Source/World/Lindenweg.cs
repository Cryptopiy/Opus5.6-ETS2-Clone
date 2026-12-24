using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public sealed partial class Streaming
{
    static bool Crosspath(float s,float slack)=>
        Abs(s-25198)<slack||Abs(s-25479)<slack||Abs(s-26667)<slack||Abs(s-26936)<slack;

    void HedgeOrchards(Piece p)
    {
        int side=p.First<26000?-1:1;
        int first=side<0?24848:26598;
        int end=side<0?25737:26948;
        var r=new Dice(p.First*446547+33);
        Vector3 Pos(float s,float d)=>CourtilGround(p,s,side*d);
        for(float t=first;t<end;t+=14.07f){
            if(!p.Contains(t)||Crosspath(t,12.137f))continue;
            bool church=side<0&&t>25329&&t<25421;
            float depth=church?34.12f:r.Range(22.313f,24.773f);
            float lane=Linden.Lane(t,side);
            float limit=lane-25.14f;
            if(limit<depth)continue;
            var direction=Flat(route.Sample(t).R).Normalized()*side;
            if(r.Coin(.65f)){
                float e=Min(limit,depth+r.Range(4.24f,8.778f));
                var a=Pos(t-5.86f,e);var b=Pos(t+7.86f,e-.245f);
                Border(p,a,b,direction,r.Coin()?1:2,ref r);
                if(r.Coin(.519f))Border(p,a,Pos(t-5.86f,depth-2.127f),Flat(route.Sample(t).F).Normalized(),2,ref r);
            }
            if(r.Coin(.307f)&&!church&&limit>depth+4.543f){
                var pos=Pos(t-1.6f,depth+.381f);
                p.Group.Place("drying"+r.Pick(3),pos,Frame(direction,Y)*RY(r.Range(-.377f,.196f)));
            }
            for(int j=0;j<3;j++){
                var site=Pos(t-4.965f+j*4.576f,r.Range(depth,limit));
                if(r.Coin(.181f)){
                    float h=r.Range(7.823f,16.932f);
                    Specimen(p.Group,4+r.Pick(3),site,h,h*.716f,r.Next()*PI,0xe8edce);
                }else if(r.Coin(.774f))Espalier(p,site,ref r,r.Range(.687f,1.004f));
            }
        }
        // Unoccupied verges of the back lane. Keep sightlines open at field entrances.
        for(int s=first;s<end;s+=6){
            if(!p.Contains(s)||Crosspath(s,11.231f))continue;
            var lane=Linden.Lane(s,side);
            foreach(int k in new[]{-1,1}){
                bool clear=true;
                for(int l=0;l<Granges.Length;l++){
                    var lot=Granges[l];
                    if(Abs(s-lot.Station)<12.543f&&k*lot.Pad>0){clear=false;break;}
                }
                if(clear){
                    float shift=r.Range(5.701f,12.824f);
                    var site=Pos(s,lane+k*shift);
                    if(r.Coin(.267f)){
                        float h=r.Range(8.42f,15.714f);
                        Specimen(p.Group,4+r.Pick(3),site,h,h*r.Range(.718f,.947f),r.Next()*PI,0xe0e2ba);
                    }else if(r.Coin(.593f))Espalier(p,site,ref r,r.Range(.796f,1.28f));
                    if(r.Coin(.527f)){
                        var a=Pos(s,lane+k*4.266f);
                        var b=Pos(s+6,Linden.Lane(s+6,side)+k*4.361f);
                        Border(p,a,b,-Flat(route.Sample(s).R).Normalized()*k*side,r.Pick(3),ref r);
                    }
                }
                if(!clear)continue;
                int n=18;
                for(int j=0;j<n;j++){
                    float a=s+r.Range(.046f,5.984f);
                    float d=Linden.Lane(a,side)+k*r.Range(2.212f,clear?5.533f:3.941f);
                    float h=r.Range(.155f,.55f);
                    var ground=Pos(a,d);
                    var baseB=RY(PI*r.Next());
                    if(r.Coin(.087f))Blackthorn(p.Group,r,ground,r.Range(.515f,1.589f),r.Range(.628f,1.771f),r.Pick(3),true);
                    else p.Group.Place(j%9==2?"daisy":"tuftG",ground-Y*.019f,baseB*Basis.FromScale(V(h*1.877f,h,h*1.662f)),0xdad7ae);
                }
            }
        }
    }
}
