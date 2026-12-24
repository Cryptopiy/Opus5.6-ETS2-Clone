using System;
using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;

namespace Kammweg;
public sealed partial class Streaming
{
    static float Headland(float x)=>12.52f+1.482f*Sin(.0234f*x)+.479f*Sin(.048f*x+.4f)+.113f*Sin(.113f*x);
    static float Harrow(float x)=>11.315f+1.42f*Sin(x*.0234f)+.198f*Sin(x*.115f)+.063f*Sin(.337f*x);
    static float Swerving(float x)=>1.24f*Sin(.0254f*x)+.39f*Sin(.0425f*x+.831f)+.085f*Sin(.099f*x);

    // Smoothed contour lines are registered to the same part of the blade in every
    // sector. Separate faster sampling represents the broad rubber chevrons where
    // the machine has turned, without tessellating the whole field at centimetre scale.
    void Mouldboard(Piece p)
    {
        if(p.First is not (26000 or 26200 or 26400))return;
        for(int side=-1;side<=1;side+=2){
            int start=side==1?26149:26316;
            int stop=side==1?26288:26410;
            if(start>=p.First+Block||stop<=p.First)continue;
            int a=Math.Max(start,p.First),b=Math.Min(stop,p.First+Block);
            ScatterLoam(p,side,a,b);
            var ridge=p.Built["mould"];
            const float stride=.469f;
            void Strip(int nStart,int nEnd,int per,float rate,bool turns){
                var count=nEnd-nStart+1;
                int[] last=new int[count],live=new int[count];
                Array.Fill(last,-1);
                int rows=(int)Round((b-a)*rate);
                for(int line=0;line<=rows;line++){
                    float s=a+line/rate;
                    float x=s-26000;
                    var q=route.Sample(s);
                    float wave=Headland(x),pass=Harrow(x);
                    Array.Fill(live,-1);
                    for(int j=0;j<count;j++){
                        int sample=j+nStart;
                        float u=(float)sample/per;
                        float cross=turns?u:stride*u;
                        float d=wave+cross;
                        if(d<q.Half+2.7f||Linden.Field(s,d*side)!=7)continue;
                        float edge=Linden.Edge(s,d*side);
                        float fringe=Noise(s*.421f,d*.761f);
                        float weight=S(.558f,2.517f,edge+(fringe-.47f)*1.084f)*S(68,45,d);
                        if(weight<.003f)continue;
                        float beat=turns?Math.Clamp(cross+.95f,0f,1f):.5f-.5f*Cos(Tau*u);
                        float group=Noise(1.917f*x-2.16f*d,x*.474f+d*4.29f);
                        float grit=Hash((int)Round(x*80)*551+sample*217);
                        float shift=(group-.45f)*.082f+(grit-.5f)*.039f;
                        if(turns)shift*=.31f;
                        d+=shift;
                        float height=turns?.028f*grit+.015f*group:
                            .023f+.017f*grit+S(.75f,1.9f,cross)*(.021f+.106f*beat)*(.296f+.699f*group+.626f*grit);
                        float tread=0;
                        if(turns){
                            float radius=Abs(Abs(d-pass)-1.026f);
                            tread=S(.328f,.223f,radius)*S(.083f,.214f,Abs(Wrap(x*3.79f+radius*.917f,1)-.5f));
                            if(radius<.34f)height*=.34f;
                            height+=.041f*tread;
                            height*=S(-4.75f,-3.48f,cross);
                        }
                        float tone=turns?.777f+.12f*tread:.582f+.332f*beat;
                        tone=Sat(tone+.14f*(group-.4f)+.19f*(grit-.5f));
                        var tint=new Color(tone,tone,tone);
                        float advance=turns?0:(grit-.5f)*.174f;
                        float t=System.Math.Clamp(s+advance,a,b);
                        float fade=weight;
                        if(!turns)fade*=S(.0f,.3f,cross);
                        else fade*=S(.0f,-.21f,cross);
                        var foot=Plot(p,t,d-route.Sample(t).Half,side).Position;
                        float y=Lerp(-.052f,height,fade);
                        var pos=foot+Y*y;
                        var k=ridge.Vert(pos,Vector3.Zero,new(t-26000,d),tint,new(y,0));
                        live[j]=k;
                        if(j==0||live[j-1]<0||last[j]<0||last[j-1]<0)continue;
                        int k0=last[j-1],k1=last[j],k2=live[j-1];
                        var n=(ridge.Points[k1]-ridge.Points[k2]).Cross(pos-ridge.Points[k0]);
                        if(n.Y<0)n=-n;
                        n=n.Normalized();
                        ridge.Normals[k0]+=n;ridge.Normals[k1]+=n;
                        ridge.Normals[k2]+=n;ridge.Normals[k]+=n;
                        ridge.Grid(k0,k1,k,k2,side<0);
                    }
                    (last,live)=(live,last);
                }
            }
            int first=ridge.Count;
            Strip(-72,0,15,16,true);
            Strip(0,5*125,5,3.8f,false);
            for(int i=first;i<ridge.Count;i++)
                ridge.Normals[i]=(ridge.Normals[i]+Y*.172f).Normalized();
        }
    }
}
