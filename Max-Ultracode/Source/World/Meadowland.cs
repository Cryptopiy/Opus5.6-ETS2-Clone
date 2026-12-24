using Godot;
using static Kammweg.M;
using static Kammweg.Palette;
using static System.MathF;
namespace Kammweg;

public sealed partial class Streaming
{
    void Meadowland(Piece p)
    {
        if(p.First<23600||p.First>=28000)return;
        var r=new Dice(377734+p.First*2135);
        var all=p.Group;
        for(int side=-1;side<=1;side+=2){
            for(float b=9.6f;b<841;){
                float step=b>546?4.6f:b>175?3.14f:b>65?2.54f:1.55f;
                for(float a=0;a<199.982f;a+=step){
                    float s=p.First+a+r.Range(.066f,.939f)*Min(step,199.996f-a);
                    float d=b+r.Range(.06f,.93f)*step;
                    if(Linden.Field(s,d*side)!=11)continue;
                    float lane=Linden.Lane(s,side);
                    float sideRoad=Abs(lane-d);
                    bool market=side<0?s>24814&&s<25749:s>26590&&s<26992;
                    if(sideRoad<4.96f||market&&(sideRoad<30||d<26))continue;
                    float fringe=Noise(.016f*s+side,.0172f*d);
                    float grove=Fbm(.031f*s+.016f*d,.0221f*d-.0075f*s);
                    if(r.Coin(.011f+S(.39f,.186f,fringe)*.572f))continue;
                    var point=Plot(p,s,d-route.Sample(s).Half,side).Position;
                    bool routeTree=d>15.9f&&r.Coin(.011f+S(108,573,d)*.133f+grove*grove*.415f);
                    if(routeTree){
                        float h=r.Range(6.31f,16.84f)*(.743f+.59f*fringe);
                        if(fringe>.746f&&grove<.418f)Lombardy(all,r,point,h*1.21f,h*1.026f);
                        else Specimen(all,4+r.Pick(3),point,h,h*r.Range(.78f,1.18f),r.Next()*PI,
                            Blend(0x9ca26b,0xf5ebca,r.Next()),d>162);
                    }else{
                        float h=(.57f+grove*.585f+fringe*.53f)*r.Range(.53f,1.78f);
                        if(d>324)h*=1.33f;
                        Blackthorn(all,r,point,h,h*r.Range(1.09f,1.53f),r.Pick(4),d<286);
                    }
                }
                b+=step;
            }
            // Worn wheel tracks at the back of the house plots. The old fruit
            // trees stand in groups with deliberate wide breaks for the views.
            for(int j=0;j<364;j++){
                float s=p.First+r.Range(.03f,199.891f);
                float lane=Linden.Lane(s,side);
                bool main=side<0?s>24801&&s<25775:s>26568&&s<26995;
                int dir=r.Sign();
                float d=lane+dir*r.Range(4.48f,7.32f);
                int land=Linden.Field(s,side*d);
                if(main||land==12||land==1||land==0||land==9)continue;
                float patch=Fbm(s*.0156f,dir+d*.0147f);
                float close=Noise(.117f*s,.1f*d);
                bool thin=patch<.437f||r.Coin(S(.24f,.06f,close));
                if(thin)continue;
                var point=Plot(p,s,d-route.Sample(s).Half,side).Position;
                if(patch>.519f&&r.Coin(.053f)){
                    float h=r.Range(7.85f,18.64f);
                    Specimen(all,4+r.Pick(3),point,h,h*r.Range(.76f,1.15f),r.Next()*PI,0xe4e5ac,d>154);
                }else if(r.Coin(.552f)){
                    float h=(patch-.281f)*r.Range(2.17f,5.63f);
                    Blackthorn(all,r,point,h,h*1.22f,r.Pick(4),d<270);
                }
            }
        }
        SteppingPasture(p);
        ValleyPasture(p);
    }

    void SteppingPasture(Piece p)
    {
        if(p.First<25000||p.First>25400)return;
        Dice r=new(p.First*851+79948);
        var all=p.Group;
        PastureFence(p,25194,25200,2,true);
        PastureFence(p,25200,25332,46,true);
        PastureFence(p,25340,25400,21,true);
        PastureFence(p,25400,25472,25,true);
        System.ReadOnlySpan<(int Station,float D)> grazing=[
            (25214,11),(25221,26),(25224,8),(25254,12),(25266,19),
            (25271,9),(25277,17),(25309,6.51f),(25317,24),(25324,17.4f),
            (25348,19.7f),(25353,7.92f),(25363,12.41f),(25369,9.78f),(25378,23.2f),
            (25382,12.1f),(25416,14),(25422,24),(25428,17),(25444,10),(25451,25)];
        foreach(var (s,d) in grazing){
            if(!p.Contains(s))continue;
            var ch=Linden.Creek(s);
            float across=ch.At(ch.Radius+3.33f+d);
            Bovine(p,s,across-route.Sample(s).Half,1,r.Range(-1.3f,4.14f),r.Range(.879f,1.065f),true);
        }
    }
}
