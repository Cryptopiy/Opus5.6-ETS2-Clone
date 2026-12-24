using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;

namespace Kammweg;

public sealed partial class Streaming
{
    static bool Paved(float s,int side)=>!Field(s,side);
    static bool FenceTimber(int s,int side,Passage strip)
        =>s>=strip.A&&s<strip.B&&!Paved(s,side)&&Abs(s-25336)>=4&&
          (s%123<91||Abs(s-25059)<43||Abs(s-25513)<43||Abs(s-26931)<43);
    void Pavement(Piece p,Passage strip)
    {
        int start=System.Math.Max(p.First,strip.A);
        Dice r=new(p.First*77);
        for(int s=start;s<strip.B&&p.Contains(s);s+=2){
            var q=route.Sample(s);
            var b=route.Sample(s+2);
            for(int side=-1;side<=1;side+=2){
                Vector3 edge=q.P(q.Half*side),far=b.P(b.Half*side);
                var axis=Flat(q.R).Normalized()*side;var remote=Flat(b.R).Normalized()*side;
                bool paved=Paved(s,side);
                if(paved){
                    var slab=p.Built["pavement"];var kerb=p.Built["form"];
                    float grade=s==strip.A?.036f:.146f,high=s+2==strip.B?.036f:.146f;
                    Vector3 a1=edge+axis*.162f+Y*grade,b1=far+remote*.162f+Y*high;
                    slab.Quad(a1,b1,b1+remote*1.791f,a1+axis*1.791f,0xcdc0ae,Y,1.37f,1.235f);
                    kerb.Quad(a1,b1,b1-remote*.182f+Y*.006f,a1-axis*.182f+Y*.006f,0xc0b5a5,Y,1.636f,.155f);
                    kerb.Quad(a1-axis*.182f+Y*.006f,b1-remote*.182f+Y*.006f,far-remote*.021f-Y*.129f,edge-axis*.021f-Y*.129f,0x948b82,-axis,1.372f,.2f);
                    kerb.Quad(a1+axis*1.791f,b1+remote*1.791f,b1+remote*1.791f-Y*.221f,a1+axis*1.791f-Y*.221f,0x9a8b7b,axis,1.56f,.2f);
                    p.Close["plain"].Beam(a1-axis*.18f+Y*.008f,a1,.011f,.006f,0x5d5547);
                    if(s%34==4){
                        var t=route.Sample(s+.763f);
                        var origin=t.P(side*(t.Half-.191f),.018f);
                        p.Near["black"].Box(origin,V(.306f,.024f,.594f),0x241e1b,t.Basis);
                        for(int k=-5;k<=5;k++)
                            p.Close["iron"].Box(origin+t.F*k*.051f+t.U*.013f,V(.29f,.015f,.023f),0x565044,t.Basis);
                        p.Close["steel"].Box(origin+t.U*.009f,V(.024f,.019f,.585f),0x544d46,t.Basis);
                    }
                }else {
                    var yard=p.Built["oak"];float x=2.874f;
                    var post=Plot(p,s,x,side).Position;
                    var next=Plot(p,s+2,x,side).Position;
                    if(Abs(s-25336)<4)continue;
                    if(GateRun(s,side)){
                        if(!GateRun(s-2,side))StockGate(p,s+3,side);
                        continue;
                    }
                    if(FenceTimber(s,side,strip)){
                        bool old=s>23500;
                        if(old){
                            if(!GateRun(s-2,side))Stake(p.Built["spalt"],post-Y*.241f,post+Y*(1.119f+.114f*Hash(s))-axis*.034f,axis,.073f,s);
                            if(!FenceTimber(s+2,side,strip))
                                Stake(p.Built["spalt"],next-Y*.251f,next+Y*1.249f,remote,.071f,s+2);
                        }else yard.Box(post+Y*.433f,V(.133f,1.438f,.153f),0x957e63,q.Basis,1.051f);
                        for(int k=0;k<2;k++){
                            float y=.499f+k*.45f;
                            if(old){
                                float a=.091f*(Hash(s+733*k)-.5f),rise=.091f*(Hash(s+2+733*k)-.5f);
                                Stave(p.Built["spalt"],post+Y*(y+a)-axis*.093f,next+Y*(y+rise)-remote*.093f,.071f,.121f,s+18*k);
                            }else yard.Beam(post+Y*y-axis*.093f,next+Y*y-remote*.093f,.083f,.147f,0x97795d,Y,.917f);
                            float pegged=y+(old?.091f*(Hash(s+733*k)-.5f):0);
                            p.Close["iron"].Rod(post+Y*pegged-axis*.118f,post+Y*pegged-axis*.133f,.018f,0x524c41,8);
                        }
                    }
                    if(s%84==46||s%146==24||s==25198||s==25202){
                        float h=r.Range(11.247f,17.716f);if(s==25198)h=17.87f;
                        float d=r.Range(3.35f,4.81f);
                        // Beyond the telephone crossarm, with room for an asymmetric crown.
                        int kind=s%3==0?4:5;
                        bool wire=side>0?s<25803:s>=26480;
                        float width=h*r.Range(.89f,1.19f);
                        if(wire){
                            width*=kind==4?.731f:.823f;
                            float safe=3.328f+width*(kind==4?.459f:.372f);
                            d=Max(d,safe+.672f*Hash(s));
                            if(side>0)d=Min(d,Linden.Creek(s).At(-Linden.Creek(s).Radius-1.955f)-q.Half);
                        }
                        var at=Plot(p,s,d,side).Position;
                        Specimen(p.Group,kind,at,h,width,r.Next()*PI,0xf4ecd5);
                    }
                    for(int i=0;i<34;i++){
                        float d=r.Range(.18f,4.87f),offset=r.Next();
                        var site=Plot(p,s+2*offset,d,side).Position-Y*.021f;
                        float size=r.Range(.11f,.66f);
                        float h=size*S(.13f,.61f,d)*r.Range(.49f,1.061f);
                        if(h<.05f)continue;
                        var name=Botany.Grass[r.Coin(.65f)?r.Pick(2):r.Pick(6)];
                        if(r.Coin(.083f))name="daisy";
                        p.Group.Place(name,site,RY(r.Next()*PI)*Basis.FromScale(V(size,h,size)),Blend(0xc0bc81,0xfffcdf,r.Next()));
                    }
                }
            }
        }
    }
    void Square(Piece p)
    {
        var q=route.Sample(25369);
        var frame=Frame(-Flat(q.R).Normalized(),Y);
        var center=q.P(-q.Half-12.951f,.26f);
        p.Group.Place("belfry",center,frame);
        p.Built["stones"].Box(center+frame.X*11-Y*1.312f,V(39.1f,2.38f,16.06f),0xf0dfc8,frame,1.872f);
        p.Built["pavement"].Box(center+frame.X*11-Y*.251f,V(39.28f,.48f,16.19f),0xd6c6ad,frame,1.706f);
        p.Built["pavement"].Box(center+frame.Z*8.331f-Y*.251f,V(4.012f,.51f,5.63f),0xd6c6ad,frame,1.706f);
        for(int i=25341;i<25414;i++){
            var a=route.Sample(i);var b=route.Sample(i+1);
            Vector3 old=a.P(-a.Half-2.42f),next=b.P(-b.Half-2.42f);
            if(i%4==0){
                p.Built["stones"].Box(old+Y*.413f,V(.492f,2.141f,.492f),0xeedbc0,a.Basis,1.32f);
                p.Built["form"].Box(old+Y*1.43f,V(.586f,.163f,.587f),0xb2a490,a.Basis,1.271f);
            }
            if(i>=25366&&i<25372)continue;
            p.Built["stones"].Beam(old+Y*.392f,next+Y*.392f,.49f,1.288f,0xdecbb2,Y,1.86f);
            p.Built["slab"].Beam(old+Y*1.062f,next+Y*1.062f,.516f,.141f,0xa69e8c,Y,1.35f);
            if(i%10==0){
                var pos=old+Y*.041f-a.R*.833f;
                p.Group.Place("rose",pos,Basis.FromScale(Vector3.One*1.56f));
            }
        }
        foreach(var (s,d,h) in new (int,float,float)[]{(25343,8,13.4f),(25354,12,16),(25357,5,8.314f),(25406,12,15),(25416,7,9)}){
            var a=route.Sample(s);
            Specimen(p.Group,4,a.P(-a.Half-d),h,h*.97f,s,0xe9dda8);
        }
        var mat=p.Built["iron"];
        foreach(int s in new[]{25364,25411}){
            var a=route.Sample(s);
            var pos=a.P(-a.Half-1.752f);
            mat.Rod(pos-Y*.18f,pos+Y*2.88f,.037f,0x525454,7);
            Town.Label(p.Built,s==25364?8:9,pos+Y*2.682f-a.F*.043f,a.R*1.422f,Y*.299f);
        }
    }
    static readonly (int first,int last,int spacing,int side)[] Feeds=[(24389,25803,43,1),(26480,27081,39,-1),(3902,4182,41,1)];
    Vector3 Pole(float s,int side)
    {
        if(Abs(s-25336)<4)s=25330;
        var q=route.Sample(s);
        if(Route.Depth(Route.Streets,s)<0)return Land.Sample(q,q.Half+2.01f,side).Position;
        return q.P(side*(q.Half+(Paved(s,side)?1.632f:1.923f)));
    }
    void Streetlamps()
    {
        foreach(var (a,b,spacing,side) in Feeds)for(int s=a;s<=b;s+=spacing){
            if(Route.Depth(Route.Streets,s)<-12)continue;
            var at=Pole(s,side);
            Lights.Add(s,at+Y*5.594f-route.Sample(s).R*side*1.821f,0xffdfb8,4.263f,21.46f);
        }
        var q=route.Sample(25369);
        Lights.Add(25369,q.P(-10.56f,4.128f),0xffd098,3.319f,17.41f);
        var tower=q.P(-q.Half-12.951f,.26f)+Flat(q.R).Normalized()*1.271f;
        var axis=Frame(-Flat(q.R).Normalized(),Y);
        for(int i=-1;i<=1;i+=2){
            Lights.Add(25369,tower+axis.X*(i*6.582f)+Y*10.133f+axis.Z*1.613f,0xffcb8d,4.31f,16.32f);
        }
        Lights.Add(25369,tower+axis.Z*6.435f+Y*15.337f,0xffd6a1,3.847f,13.486f);
    }
    void ServiceLines(Piece p)
    {
        foreach(var (from,end,spacing,side) in Feeds)for(int s=from;s<=end;s+=spacing){
            if(!p.Contains(s))continue;
            var a=route.Sample(s);var b=route.Sample(s+spacing);
            var left=Pole(s,side);var right=Pole(s+spacing,side);
            Vector3 x=Flat(a.R).Normalized(),x2=Flat(b.R).Normalized();
            var wood=p.Built["pine"];var iron=p.Built["iron"];var posts=p.Near["steel"];
            var head=left+Y*8.462f;var head2=right+Y*8.462f;
            wood.Rod(left-Y*.719f,head+Y*.226f,.178f,0xe1b78c,10,true,.114f,1.219f);
            var top=left+Y*7.86f;
            p.Built["oak"].Box(top,V(2.327f,.159f,.165f),0x917455,a.Basis,1.13f);
            for(int i=-1;i<=1;i+=2){
                iron.Rod(top-Y*.908f,top+x*(i*.817f),.025f,0x5d584f,7);
                posts.Box(left+Y*1.068f,V(.313f,.616f,.323f),0x6a6b63,a.Basis);
                for(float h=5.81f;h<8.36f;h+=1.17f)
                    posts.Rod(left+Y*h,left+Y*(h+.066f),.155f,0x57534d,9);
            }
            if(Route.Depth(Route.Streets,s)>=-12){
                var rightDir=-x*side;var pivot=left+Y*5.44f;
                var lamp=pivot+rightDir*1.83f+Y*.34f;
                iron.Rod(pivot,lamp,.054f,0x4e5053,8);
                iron.Rod(pivot-Y*.856f,pivot+rightDir*1.267f+Y*.239f,.031f,0x48494c,7);
                p.Built["galva"].Round(lamp,V(.811f,.177f,.338f),.068f,0x858985,2,a.Basis);
                p.Built["street_lamp"].Round(lamp-Y*.1f,V(.591f,.113f,.286f),.051f,0xffdda1,2,a.Basis);
                Glare.Sprite(p.Built["glare"],lamp-Y*.178f,-Y,2.178f,0xffd999,-6);
                posts.Box(left+Y*2.173f,V(.423f,.191f,.338f),0x888778,a.Basis);
            }
            if(s+spacing>end)continue;
            for(int j=0;j<4;j++){
                float h=j==2?.18f:-.374f,px=(j-1)*.92f;
                if(j==3){px=-.205f;h=-1.52f;}
                if(j==2)px=0;
                else if(j==1)px=.91f;
                var t=head+Y*h+x*px;var u=head2+Y*h+x2*px;
                posts.Rod(t-Y*.211f,t+Y*.09f,.051f,0x798e87,8);
                for(int l=0;l<=2;l++)p.Close["plain"].Rod(t-Y*(.014f+.044f*l),t-Y*(.037f+.044f*l),.087f,0x596d62,8);
                Vector3 last=t;
                for(int k=1;k<=15;k++){
                    float f=k/15f;
                    var point=t.Lerp(u,f)-Y*(f*(1-f)*(j==3?3.163f:4.026f));
                    p.Built["black"].Rod(last,point,j==3?.025f:.0145f,0x302d28,4,false);
                    last=point;
                }
            }
        }
    }
}
