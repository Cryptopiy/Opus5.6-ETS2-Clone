using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    static float StreamFence(float s)
    {
        var ch=Linden.Creek(s);
        return ch.At(ch.Radius+3.26f+1.12f*Sin(.041f*s));
    }
    static float LongFence(float s)
        =>20.01f+7.13f*Cos((s-27148)*.054f)+.173f*Max(0,s-27197)+.496f*Sin(s*.1563f);

    // Every run is bounded by the sector edges. Pins along the stream carry
    // rough split rails; on the far hill a lightly tensioned wire follows the fold.
    void ValleyPasture(Piece p)
    {
        PastureFence(p,27077,27200,32,false);
        PastureFence(p,27200,27297,26,false);
        PastureFence(p,39,176,35,false,true);
        if(p.First!=27200)return;
        // A few groups grazing above the edge of the combe.
        ReadOnlySpan<(float s,float d,float yaw,float size)> next=[
            (27218,46,.731f,.974f),(27223,49.3f,-1.785f,.848f),(27231,45.7f,.941f,1.053f),
            (27242,65.2f,2.411f,.932f),(27253.8f,52.3f,.588f,1.071f),(27261.4f,50.4f,.324f,1.04f),
            (27265.2f,42.6f,-.673f,.913f),(27264,61.2f,.128f,.926f),
            (27251.4f,91.7f,-3.117f,.943f),(27254.7f,87.6f,-.881f,1.013f)];
        foreach(var (s,d,yaw,size) in next)
            Bovine(p,s,d-route.Sample(s).Half,-1,yaw,size,true);
    }
    void PastureFence(Piece p,int start,int stop,int spans,bool brook,bool traverse=false)
    {
        if(p.First!=(traverse?27200:start/200*200))return;
        int side=brook?1:-1;
        var seed=start*9182+1480071;
        var timber=p.Built["spalt"];
        var wire=p.Near["iron"];
        var metal=p.Close["hurdle"];
        var oak=p.Close["spalt"];
        const float u=1.242f;
        const float turn=27200+97*19f/26;
        Vector2 Location(float t){
            if(traverse&&t==start)return new(turn,LongFence(turn));
            if(traverse)return new(27271.5f+.129f*(t-39)+5.42f*Sin((t-39)*.047f)+.395f*Cos(.102f*t),t);
            return new(t,brook?StreamFence(t):LongFence(t));
        }
        Vector3 Foot(Vector2 at)=>Plot(p,at.X,at.Y-route.Sample(at.X).Half,side).Position;
        Vector3 old=default,oldHead=default;
        float oldHeight=0,oldWidth=0,delta=0;
        var weed=new Dice(seed+107);
        float previous=0;
        for(int i=0;i<=spans;i++){
            int id=seed+571*i;
            Dice r=new(id);
            bool tee=start==27200&&i==19;
            float shift=i==0||i==spans||tee?0:r.Range(-.089f,.089f);
            float t=Lerp(start,stop,(i+shift)/spans);
            var mid=Location(t);
            var foot=Foot(mid);
            var path=traverse?-route.Sample(mid.X).R:route.Sample(mid.X).F;
            var across=Flat(path).Normalized().Cross(Y);
            float height=(brook?1.162f:1.291f)*r.Range(.933f,1.076f);
            float rad=(brook?.083f:.064f)*r.Range(.917f,1.113f);
            var cant=across*r.Range(-.092f,.064f)+Flat(path)*r.Range(-.083f,.076f);
            if(tee||traverse&&i==0||!traverse&&(i==0||i==spans)){height=brook?1.187f:1.319f;rad=.073f;cant=default;}
            var head=foot+height*Y+cant;
            if(i!=0||!traverse&&start!=25200&&start!=25400&&start!=27200)
                Stake(timber,foot-.217f*Y,head,across,rad,id);
            float high=.97f*(height/u-1);
            if(i>0){
                var direction=Flat(foot-old).Normalized();
                var face=direction.Cross(Y).Normalized()*(brook?-1:1);
                int rows=brook?2:3;
                for(int l=0;l<rows;l++){
                    float y=brook?.465f+.473f*l:.375f+.34f*l;
                    float a=y+delta*.627f,b=y+high*.627f;
                    Vector3 pin=old.Lerp(oldHead,a/oldHeight);
                    Vector3 end=foot.Lerp(head,b/height);
                    if(brook){
                        var begin=pin+face*(oldWidth+.025f);
                        var finish=end+face*(rad+.025f);
                        Stave(timber,begin,finish,.062f,l==0?.113f:.141f,id+777*l);
                        foreach(var point in new[]{begin+direction*.037f,finish-direction*.037f}){
                            var hole=point+face*.032f;
                            metal.Rod(hole-face*.006f,hole+face*.011f,.013f,0x76513a,9);
                            wire.Rod(hole+face*.004f,hole+face*.015f,.008f,0x84614a,6);
                            Stave(oak,point+Y*.037f+face*.029f,point+direction*.092f+Y*.021f+face*.029f,
                                .007f,.009f,id+19);
                        }
                    }else{
                        var from=pin+face*oldWidth;
                        var to=end+face*rad;
                        float fall=r.Range(.036f,.105f);
                        var prev=from;
                        var shade=Blend(0x5c4436,0xbfb8ab,r.Next());
                        for(int k=1;k<=8;k++){
                            float v=k*.125f;
                            var pos=from.Lerp(to,v)-Y*(4*fall*v*(1-v));
                            wire.Rod(prev,pos,.0057f,shade,5,false);
                            prev=pos;
                        }
                        metal.Torus(to,face,.027f,.0057f,0x87644b,13,5);
                        wire.Rod(to-direction*.025f,to+direction*.025f,.0123f,0x6a4a39,8);
                    }
                }
                // A few diagonal braces beside the corner posts.
                if(!brook&&i%13==2)
                    Stave(timber,foot.Lerp(head,.87f),old.Lerp(foot,.632f)-Y*.046f,.097f,.095f,id);
                int count=traverse&&t>108?16:brook?73:104;
                for(int w=0;w<count;w++){
                    float x=weed.Range(previous,t);
                    float spread=Noise(.21f*x+side,.812f);
                    float band=weed.Range(-1,1)*(.268f+spread*1.381f);
                    var sample=Location(x);
                    if(traverse)sample.X+=band;else sample.Y+=band;
                    if(!p.Contains(sample.X))continue;
                    float beyond=sample.Y-route.Sample(sample.X).Half;
                    var point=Plot(p,sample.X,beyond,side).Position;
                    float h=weed.Range(.201f,.757f)*(.412f+.91f*spread)*(1-.371f*Abs(band));
                    if(brook&&Linden.CattleTrail(sample.X,sample.Y)>.49f)continue;
                    var frame=RootPlane(p,sample.X,beyond,side,point)*RY(weed.Next()*Tau);
                    int n=weed.Pick(100);
                    string name=n<16?Botany.Flowers[1+weed.Pick(3)]:n<48?Botany.Tufts[weed.Pick(8)]:
                        n<64?"oat":n<87?"filament":"fescue";
                    float width=n>=48?weed.Range(.673f,1.343f):h*weed.Range(1.076f,1.846f);
                    var tint=Blend(0xabab77,0xfff3d9,weed.Range(.171f,.923f));
                    if(n<17)tint=Blend(tint,0xfff5ec,.361f);
                    if(w%14==5){
                        name=Botany.FlowersWild[4+weed.Pick(4)];
                        width=weed.Range(1.041f,1.483f);
                        h=width;
                    }
                    p.Group.Place(name,point,frame*Basis.FromScale(V(width,h,width)),tint);
                }
            }
            previous=t;
            old=foot;oldHead=head;
            delta=high;oldHeight=height;oldWidth=rad;
        }
    }
}
