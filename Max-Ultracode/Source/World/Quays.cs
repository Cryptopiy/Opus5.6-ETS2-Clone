using Godot;
using System.Collections.Generic;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;
namespace Kammweg;

public sealed partial class Streaming
{
    static bool ApronOpening(float s,int dir)=>
            dir>0 ? Abs((s+4)%180-82)<10 : Abs((s+20)%140-103)<9;
    void Quays(Piece p)
    {
        if(p.First<12600||p.First>=15800)return;
        var road=p.Apron["basin"];var floor=p.Built["form"];var small=p.Near;
        Dice r=new(p.First*87);
        Dice grass=new(p.First*391+1349);
        for(int s=p.First;s<p.First+Block;s+=4){
            var a=route.Sample(s);var b=route.Sample(s+4);
            var q=route.Sample(s+2);
            float edge=Quay(s),end=Quay(s+4),x=Quay(s+2);
            for(int dir=-1;dir<=1;dir+=2){
                int n=dir>0?6:9;
                for(int j=0;j<=1;j++){
                    var t=j==0?a:b;
                    float far=dir>0?(j==0?edge:end):162;
                    float kerb=t.Half-.013f;
                    for(int i=0;i<=n;i++){
                        float side=i==0?kerb:i==1?kerb+.52f:Lerp(kerb+.52f,far,(i-1f)/(n-1));
                        float h=i==0?-.033f:.041f;
                        int k=road.Vert(t.P(dir*side,h),t.U,new(dir*side,t.S),White,new(far-side,side-kerb));
                        if(i>0&&j==1)road.Grid(k-n-2,k-n-1,k,k-1,dir<0);
                    }
                }
                bool entry=ApronOpening(s+2,dir);
                float y=entry?.042f:.102f;
                floor.Beam(a.P((a.Half+.22f)*dir,y),b.P((b.Half+.22f)*dir,y),.553f,.176f,
                    entry?0x99978au:Blend(0x9e9c92,0xe7e2d5,r.Next()),a.U,1.43f);
                if(!entry){
                    float endA=(a.Half-.031f)*dir,endB=(b.Half-.031f)*dir;
                    var chip=p.Near["signal"];
                    if((s/4+(dir>0?0:1))%4!=3){
                        chip.Beam(a.P(endA,.151f),b.P(endB,.151f),.08f,.095f,0xe9aa36,q.U);
                        chip.Beam(a.P(endA+.085f*dir,.19f),b.P(endB+.085f*dir,.19f),.19f,.019f,0xe9aa36,q.U);
                    }
                    for(int j=0;j<2;j++)small["iron"].Box(q.P((q.Half+.229f)*dir,.193f,j*2.0f),V(.473f,.006f,.009f),0x6a6862,q.Basis);
                }
                bool fenced=(dir>0&&(s>=12700&&s<=13220||s>13856&&s<14250||s>=14500&&s<15550))||
                           (dir<0&&(s>12700&&s<12900||s>13956&&s<14466||s>15120));
                if(fenced&&!entry){
                    SeamLife(p,s,dir,ref grass);
                    float lateral=dir*6.19f;
                    var point=a.P(lateral);var away=b.P(lateral);
                    floor.Beam(point+Y*.24f,away+Y*.24f,.27f,.407f,0xa9a693,a.U,1.81f);
                    p.Built["steel"].Box(point+Y*1.262f,V(.087f,2.528f,.083f),0x595f60,q.Basis);
                    p.Built["steel"].Beam(point+Y*2.43f,away+Y*2.43f,.064f,.056f,0x909088);
                    small["palisade"].Quad(point+Y*.43f,away+Y*.43f,away+Y*2.45f,point+Y*2.45f,White,a.R*dir,4,2.02f);
                }
                if(s%20==0&&!entry){
                    var post=a.P(dir*(a.Half+.83f),.04f);
                    small["signal"].Rod(post,post+Y*1.16f,.127f,0xeda320,14,true,.119f);
                    small["signal"].Ellipsoid(post+Y*1.16f,V(.119f,.072f,.12f),0xeba637,12,5);
                    small["black"].Rod(post+Y*.842f,post+Y*.944f,.128f,0x232423,13);
                    small["iron"].Rod(post,post+Y*.102f,.147f,0x414244,9);
                }
                if((s+(dir>0?0:64))%116==0){
                    var post=a.P(dir*6.91f,.02f);
                    p.Group.Place("floodlight",post,a.Basis);
                }
                if(s%40==0&&!entry){
                    var post=a.P(dir*(a.Half+1.414f),.066f);
                    small["black"].Box(post,V(.43f,.076f,1.72f),0x171917,q.Basis);
                    for(int j=0;j<27;j++)p.Close["galva"].Box(post+q.U*.043f+q.F*(j*.062f-.804f),V(.37f,.026f,.035f),0x646360,q.Basis);
                }
            }
            floor.Beam(a.P(edge,-3.92f),b.P(end,-3.92f),.86f,7.99f,0x899490,a.U,2.37f);
            floor.Beam(a.P(edge,-.153f),b.P(end,-.153f),1.32f,.512f,0xccc6b8,a.U,1.86f);
            p.Built["enamel"].Beam(a.P(edge+.62f,-.21f),b.P(end+.62f,-.21f),.174f,.36f,
                    (s/4)%2==0?0xdd9125u:0x1b2122u,q.U);
            if(s%16==0){
                var pos=q.P(x-.19f,.108f);
                p.Built["enamel"].Rod(pos,pos+Y*.56f,.201f,0xec9e16,10);
                p.Built["enamel"].Box(pos+Y*.52f,V(.72f,.121f,.44f),0xd98b11,q.Basis);
                p.Built["rubber"].Box(q.P(x+.56f,-2.14f),V(.77f,3.8f,1.847f),0x302d28,q.Basis);
            }
            if(s>=12800&&s<14000||s>=14500&&s<15560){
                foreach(float d in new[]{3.21f,27.21f}){
                    var near=a.P(edge-d,.051f);var far=b.P(end-d,.051f);
                    p.Built["iron"].Beam(near,far,.37f,.038f,0x413b32,q.U);
                    small["steel"].Beam(near+Y*.047f,far+Y*.047f,.121f,.082f,0x98928b,q.U);
                }
            }
        }
        foreach(var c in units[p.First/Block-63])
            Port.Drop(p.Group,c.pose,c.small,c.tint,c.close);
    }
    readonly List<(Transform3D pose,bool small,uint tint,bool close)>[] units=new List<(Transform3D,bool,uint,bool)>[16];
    void Perimeter(int first)
    {
        units[first/Block-63]=new();
        Dice r=new(first*87);
        // Keep the seed independent of curbstone wear and later surface treatment.
        for(int s=first;s<first+Block;s+=4)for(int side=-1;side<=1;side+=2)
            if(!ApronOpening(s+2,side))r.Next();
        // Perimeter storage. Loading windows left open under the flight of the spreaders.
        for(int s=first;s<first+Block;s+=20){
            bool shafts=s is 12620 or 12840 or 14120 or 14340 or 15320 or 15660;
            bool block=(s>12640&&s<12930)||(s>=13940&&s<14440)||(s>=15180&&s<15700);
            bool near=(s>=12720&&s<13120)||(s>13220&&s<13320)||(s>13420&&s<13540)
                       ||(s>=13620&&s<13680)||(s>=13880&&s<14120)||(s>=14260&&s<14420)
                       ||(s>=14500&&s<15040)||(s>15140&&s<15600);
            if(block&&!shafts&&s is not (12780 or 14460))Rows(first,s,-1,9.45f,r.Pick(5)+3,65,ref r);
            if(near&&!shafts&&s is not (13200 or 13400 or 13720 or 13860 or 15080 or 15120 or 15660)){
                float extent=Quay(s)-30.47f;
                int count=System.Math.Min((int)((extent-8.67f)/2.69f)+1,8);
                if(s>=14000&&s<14450)count=9;
                if(count>0&&!ApronOpening(s+10,1))Rows(first,s,1,8.89f,count,91,ref r);
            }
            if(s>=12960&&s<15600&&!(s>=14000&&s<14440)&&!shafts&&!Shipping.Handling(s+10)&&r.Coin(.74f))
                Rows(first,s,1,Quay(s)-21.1f,3+r.Pick(3),70,ref r);
        }
    }
    void Rows(int sector,float s,int dir,float x,int count,int chance,ref Dice r)
    {
        var q=route.Sample(s+10);
        bool skew=r.Coin(.39f)&&count>=6;
        if(skew)count=System.Math.Min(count,7);
        int layers=1+r.Pick(4);
        for(int j=0;j<count;j++){
            float side=dir*(x+(skew?5.32f:2.739f*j));
            if(!r.Coin(chance*.01f))continue;
            bool small=!skew&&r.Coin(.32f);
            int pairs=small?2:1;
            for(int k=0;k<pairs;k++){
                var basis=q.Basis*RY(skew?-PI*.5f*dir:0);
                float along=skew?(j-(count-1)*.5f)*2.685f:(k-(pairs-1)*.5f)*6.32f;
                int h=System.Math.Max(1,layers+r.Pick(3)-1);
                under.Pad(side,s+10+along,skew?Port.Length:Port.Width,skew?Port.Width:small?6.058f:Port.Length,h*Port.Height);
                for(int l=0;l<h;l++){
                    var p0=q.P(side,.054f+Port.Height*l,along+r.Range(-.041f,.041f));
                    uint paint=Port.Colours[r.Pick(Port.Colours.Length)];
                    units[sector/Block-63].Add((new Transform3D(basis*RY(r.Range(-.0038f,.0038f)),p0),small,paint,x<37));
                }
            }
        }
    }
}
