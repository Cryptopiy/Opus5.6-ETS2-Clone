using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;
public sealed partial class Streaming
{
    void Oberwald(Piece p)
    {
        ReadOnlySpan<(int station,int id,int frontage)> right=[
            (3914,14,21),(3938,15,24),(3963,-1,21),(3986,11,23),(4010,15,22),
            (4031,16,19),(4051,17,18),(4070,-2,18),(4089,12,17),(4107,14,18),
            (4128,10,21),(4152,15,22),(4170,16,13)];
        ReadOnlySpan<(int station,int id,int frontage)> left=[
            (3982,16,19),(4004,13,23),(4024,12,16),(4044,14,19),(4065,10,20),
            (4088,-3,21),(4108,17,18),(4128,11,20),(4147,14,17),(4167,15,20)];
        for(int side=-1;side<=1;side+=2){
            foreach(var (s,id,width) in side<0?left:right){
                if(!p.Contains(s))continue;
                if(id>=0){Courtyard(p,side,s,width,id);continue;}
                var q=route.Sample(s);
                var b=Frame(Flat(q.R).Normalized()*side,Y);
                var pos=q.P((q.Half+10.94f)*side,.029f);
                pos.Y=Plot(p,s,5.98f,side).Position.Y+.01f;
                int kind=-id;
                var g=p.Group;
                g.Place("loft"+kind,pos,b,0xe3d6c1);
                g.Place("stable"+kind,pos,b);
                g.Place("timber",pos+b*V(-4,.103f,kind==1?6.23f:5.067f),b);
                if(kind!=2){
                    for(int i=0;i<2;i++)for(int k=0;k<3-i;k++){
                        var bale=pos+b*V(5.246f+i*.732f+k*1.442f,i*1.276f+.094f,5.92f);
                        g.Place("roll",bale,b*RY(.124f));
                        g.Place("chaff",bale,b*RY(.124f));
                    }
                }
                Flagstones(p,s,side,0,9.34f,7.014f,new(b,pos+b.Z*4.63f),true);
                var ladder=p.Near["oak"];
                var lean=b*RY(-.122f)*RX(kind==1?-.224f:-.323f);
                var foot=pos+b*V(-1.743f,.167f,kind==1?6.772f:6.11f);
                for(int sign=-1;sign<=1;sign+=2)
                    ladder.Box(foot+lean*V(.286f*sign,2.679f,0),V(.059f,5.44f,.083f),0xb2a58e,lean,1.72f);
                for(int j=0;j<16;j++)
                    ladder.Box(foot+lean*V(0,.226f+j*.323f,0),V(.661f,.05f,.091f),0x897969,lean,1.45f);
                for(int i=0;i<8;i++){
                    var peat=Plot(p,s+width*.425f,3.18f+i*.997f,side).Position;
                    g.Place(Botany.Grass[7],peat,RY(i*.759f)*Basis.FromScale(V(2.42f,2.1f,2.37f)),0xb1b995);
                }
            }
        }
        foreach(var (s,d,h,side) in new (int,float,float,int)[]{(3904,10,12,1),(3971,5,11,1),(3971,8.7f,9,-1),
            (3996,4.7f,9,-1),(4019,6.4f,11.3f,1),(4055,6.332f,8.41f,-1),(4078,6.2f,14,-1),
            (4141,4.5f,11,1),(4179,6,11.25f,1)}){
            if(!p.Contains(s))continue;
            var point=Plot(p,s,d,side).Position;
            Specimen(p.Group,s%3+4,point,h,h*.91f,s*.463f,0xd1ddb6);
        }
    }

    static void InnDoor(Model lot,Model trim,float w,int id)
    {
        var plank=lot["oak"];var iron=trim["iron"];var brace=trim["galva"];
        for(int s=-1;s<=1;s+=2){
            var origin=V(w*.294f*s,.067f,.89f);
            for(int j=0;j<4;j++){
                plank.Box(origin+V(0,.45f,.13f*j-.195f),V(2.04f,.074f,.113f),0xa48d74,default,1.21f);
                plank.Box(origin+V(0,.59f+.11f*j,-.199f-j*.024f),V(2.04f,.088f,.061f),0x936e59,RX(-.118f),1.37f);
            }
            for(int k=-1;k<=1;k+=2){
                for(int i=-1;i<=1;i+=2){
                    iron.Box(origin+V(k*.71f,.221f,.175f*i),V(.073f,.67f,.073f),0x54483a);
                }
                iron.Box(origin+V(k*.71f,.41f,0),V(.071f,.066f,.582f),0x504438);
                iron.Box(origin+V(k*.71f,.752f,-.265f),V(.065f,.597f,.071f),0x514538,RX(-.189f));
            }
        }
        if(id!=13)return;
        // White-enamel churns and metal handles on a loading step.
        var step=V(-5.029f,.19f,1.05f);
        lot["slab"].Box(step-Y*.211f,V(1.812f,.44f,.794f),0xb9a797,default,1.246f);
        for(int j=0;j<3;j++){
            var c=step+X*(j-1)*.52f;
            var body=lot["alloy"];
            body.Lathe(c,Y,[(0,.207f),(.051f,.211f),(.095f,.188f),(.465f,.19f),(.597f,.116f),(.666f,.117f),(.691f,.149f),(.719f,.11f),(.724f,.015f)],0xbaafa0,13);
            brace.Torus(c+Y*.464f,Y,.184f,.014f,0x848582,14,6);
            brace.Torus(c+Y*.65f,Y,.122f,.012f,0x85887e,14,6);
            iron.Box(c+Y*.744f,V(.143f,.053f,.023f),0x625e55);
            for(int sign=-1;sign<=1;sign+=2)
                iron.Torus(c+V(.183f*sign,.533f,0),Z,.057f,.01f,0x918a7f,9,4);
        }
    }
}
