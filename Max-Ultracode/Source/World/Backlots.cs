using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Bulk terminal and pipe service. The access road remains open through the gatehouses.</summary>
public static partial class Port
{
    static Model BulkStore()
    {
        Model kit=new();
        var steel=kit["galva"];var paint=kit["enamel"];
        const uint grey=0xbec2bf, amber=0xe6a638;
        kit["form"].Rod(-Y*2.75f,Y*.74f,6.53f,0x939287,28,true,6.52f,4.84f);
        paint.Rod(Y*.691f,Y*18.62f,5.86f,grey,32,false);
        steel.Rod(Y*18.49f,Y*20.17f,5.964f,0xb5b3ad,32,true,.74f);
        steel.Rod(Y*20.13f,Y*20.98f,.56f,0xb8b8b2,8);
        for(int i=1;i<=9;i++)steel.Rod(Y*(i*2),Y*(i*2+.081f),5.901f,0x777d7c,32,false);
        for(int i=0;i<32;i++){
            Vector3 a=Heading(i*Tau/32),b=Heading((i+1)*Tau/32);
            var low=a*5.87f+Y*18.63f;var high=a*5.87f+Y*19.86f;
            paint.Rod(low,high,.043f,amber,5,false);
            paint.Rod(high,b*5.87f+Y*19.86f,.046f,amber,5,false);
            steel.Box(a*5.87f+Y*1.243f,V(.143f,.88f,.12f),0x6a6e6d,RY(i*Tau/32));
        }
        paint.Rod(Y*13.39f,Y*15.22f,5.932f,0x2d6171,32,false);
        for(int i=-1;i<=1;i+=2){
            paint.Box(V(.38f*i,10,6.065f),V(.093f,19.83f,.113f),amber);
            var pipe=V(5.899f*i,1.31f,-1.254f);
            steel.Rod(pipe,pipe+Y*17.163f,.199f,0x797e82,8);
            steel.Rod(pipe,pipe+X*i*1.941f,.19f,0x878a85,8);
        }
        for(int j=0;j<52;j++)
            steel.Box(V(0,1.38f+j*.347f,6.11f),V(.772f,.056f,.062f),0x747c7e);
        kit["red"].Box(Y*21.241f,V(.21f,.31f,.216f),0xff361b);
        return kit;
    }
}

public sealed partial class Streaming
{
    internal static readonly (int station,float distance,float angle)[] HandlingSites={(12795,-28,.24f),(13214,11.638f,.206f),(13410,11.96f,2.918f),
                (13735,12.12f,2.864f),(13874,11.674f,2.993f),(14461,-19,-1.03f),(15083,16,.91f),(15128,38,.22f),(15662,16.413f,2.04f)};
    void Backlots(Piece p)
    {
        if(p.First<12400||p.First>=16000)return;
        Dice r=new(p.First*8294);
        foreach(var (s,d,angle) in HandlingSites){
            if(!p.Contains(s))continue;
            var q=route.Sample(s);
            var at=q.T(d,.044f,angle);
            var load=at*new Transform3D(RY(PI*.5f),V(0,2.519f,-6.81f));
            var brand=s switch{12795=>0,13214=>10,13410=>8,13735=>4,13874=>1,14461=>5,15083=>12,15128=>7,_=>14};
            p.Group.Place("liftload",load,C(Port.Colours[brand]));
            p.Group.Place("stacker",q.P(d,.044f),q.Basis*RY(angle));
            p.Group.Place("machineRoom",q.P(d,.044f),q.Basis*RY(angle));
        }
        for(int s=p.First+15;s<p.First+200;s+=29){
            bool row=s<12910||s>14000&&s<14400||s>15250;
            var q=route.Sample(s);
            if(row){
                for(int l=0;l<(s<12600?1:3);l++){
                    float d=48+l*16.4f;
                    var ground=Plot(p,s,d-q.Half,-1).Position;
                    if(s<12580&&l==0)continue;
                    float h=r.Range(.72f,1.53f);
                    p.Group.Place("silo",ground-Y*(s<12600?.74f:0),RY(Yaw(q.F)+PI*.5f)*Basis.FromScale(V(1,h,1)));
                }
            }
            if(s<12600||s>15800)continue;
            var c=q.P(-132.6f);
            float top=12+8*Hash(s);
            if(s%3==0){
                p.Built["hallwall"].Box(c+Y*(top*.5f-3),V(24,top+6,25),0xbbc5c6,q.Basis,4.25f);
                p.Built["steel"].Box(c+Y*top,V(25.71f,.49f,26.64f),0x5a686f,q.Basis);
                for(int j=0;j<6;j++){
                    var t=c+Y*(top-2.23f)+q.F*(j*3.47f-9.17f);
                    p.Built["window"].Box(t+q.R*11.973f,V(.235f,1.5f,2.86f),0x385065,q.Basis);
                }
            }else if(s%7==0){
                for(int j=0;j<2;j++){
                    var baseP=c+q.F*(j*9.67f);
                    for(int i=-1;i<7;i++)
                        p.Built["form"].Rod(baseP+Y*i*5.67f,baseP+Y*(i+1)*5.67f,2.187f-i*.145f,
                            i>2&&i%2==0?0xc94123u:0xbdb6a9u,14,false,2.187f-(i+1)*.145f,3.8f);
                    p.Built["red"].Box(baseP+Y*39.742f,V(.387f,.36f,.371f),0xe93924);
                }
            }
        }
        foreach(int s in new[]{12636,12842,14132,14342,15328,15662}){
            if(!p.Contains(s))continue;
            var q=route.Sample(s);
            var pipes=p.Built["galva"];var support=p.Built["steel"];
            var a=q.P(-48,8.48f);var b=q.P(28,8.48f);
            pipes.Beam(a-Y*.67f,b-Y*.67f,3.33f,.277f,0x576a6d,q.U);
            for(int j=-1;j<=1;j++){
                var p0=a+q.F*j;var p1=b+q.F*j;
                uint tone=j<0?0x9d6f34u:j==0?0x989d9au:0x9ba6aau;
                pipes.Rod(p0,p1,.41f,tone,10);pipes.Rod(p1,p1-Y*8.46f,.41f,tone,10);
                for(int l=0;l<=17;l++){
                    var t=p0.Lerp(p1,l/17f);
                    pipes.Rod(t,t+q.R*.12f,.474f,0x626664,10);
                }
            }
            for(int i=-1;i<=1;i+=2){
                for(int j=-1;j<=1;j+=2){
                    var baseP=q.P(8.06f*i,.026f,1.319f*j);
                    support.Box(baseP+Y*3.97f,V(.24f,7.99f,.268f),0x6b7576,q.Basis);
                    p.Built["form"].Box(baseP+Y*.24f,V(.61f,.58f,.571f),0xa4a79a,q.Basis,1.2f);
                    for(int k=0;k<4;k++)support.Beam(baseP+Y*k*1.906f,baseP+Y*(k+1)*1.906f-q.F*j*2.638f,.105f,.126f,0x586365,q.R);
                }
            }
            Port.Label(p.Built,11,q.P(0,8.5f,-1.86f),q.R*6.2f,q.U*2.39f);
            support.Box(q.P(0,8.5f,-1.8f),V(6.14f,2.33f,.095f),0x495a5d,q.Basis);
        }
    }
}
