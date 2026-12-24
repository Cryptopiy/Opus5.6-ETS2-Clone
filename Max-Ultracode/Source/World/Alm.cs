using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;

namespace Kammweg;
public sealed partial class Streaming
{
    void Homesteads(Piece p)
    {
        if(p.First<600||p.First>=2800)return;
        foreach(var site in Alp.Homesteads){
            if(!p.Contains(site.Chain))continue;
            var q=route.Sample(site.Chain);
            var ground=Plot(p,site.Chain,site.D-q.Half,-1).Position;
            var along=Flat(Land.Sample(site.Chain+6,-site.D).Position-Land.Sample(site.Chain-6,-site.D).Position).Normalized();
            var b=new Basis(along,Y,along.Cross(Y));
            Farmyard(p,ground,b,site);
        }
        FenceLines(p);
        Hayfield(p);
    }

    static void Farmyard(Piece p,Vector3 centre,Basis slope,Alp.Farm lot)
    {
        int layout=lot.Arrangement;
        Dice r=new(lot.Chain*87283);
        int flip=r.Sign();
        int plan=lot.Chain%3==0?14:lot.Chain%4==0?15:lot.Chain%5==0?17:10+r.Pick(3);
        var col=Blend(0xe4cbae,0xfffcf6,r.Next());
        bool paired=layout is 0 or 3;
        float back=layout==3?1.36f:-2.35f;
        Vector3 Pos(float x,float z,float y=0)=>centre+slope*V(x,y,z);
        var group=p.Group;
        if(layout!=1){
            float x=paired?-9.41f*flip:r.Range(-4,6);
            var b=slope*RY(r.Range(-.15f,.155f)+(layout==2&&r.Coin(.56f)?PI*.5f*flip:0))*Basis.FromScale(Vector3.One*r.Range(1.02f,1.21f));
            var pad=Pos(x,-2.16f);
            var porch=pad+b.Z*(Town.Plans[plan].Length*.5f)-Y*.14f;
            group.Place("cottage"+plan,porch,b,col);
            group.Place("woodwork"+plan,porch,b);
            var stack=porch+b*Town.Chimney(Town.Plans[plan],1);
            if(r.Coin(.65f))group.Place("chimneys",stack);
            p.Built["contact_foot"].Rect(pad+.124f*Y,b.X*29,b.Z*22,White,Y);
            if(r.Coin(.76f))group.Place("timber",porch+b*V(-3.9f,.11f,.88f),b);
            group.Place("planter",porch+b*V(2.2f,.25f,.53f),b);
            group.Place("geranium",porch+b*V(2.2f,.54f,.53f),b);
            group.Place("roadster",porch+b*V(4.5f,.14f,1.05f),b*RY(.18f));
        }
        if(layout!=2){
            float x=paired?9.31f*flip:r.Range(-5,4);
            var b=slope*RY(r.Range(-.195f,.23f));
            int kind=layout==1?r.Pick(4):r.Pick(3);
            var pad=Pos(x,back,-.16f);
            group.Place("loft"+kind,pad,b,col);
            group.Place("stable"+kind,pad,b);
            p.Built["contact_foot"].Rect(pad+Y*.29f,b.X*28,b.Z*20,White,Y);
            if(kind==1||kind==3){
                var edge=pad+b*V(-4.46f,.23f,kind==1?6.72f:5.72f);
                for(int i=0;i<2;i++)for(int j=0;j<2-i;j++)
                    group.Place("squareBale",edge+b*V(j*1.93f+i*.91f,i*1.22f,0),b);
            }else group.Place("timber",pad+b*V(-3.95f,.265f,5.2f),b);
            if(!paired){
                float hx=flip*12.83f;
                for(int i=0;i<2;i++)for(int j=0;j<4-i;j++){
                    var pos=Pos(hx+i*.73f+j*1.63f,-1.34f,.04f+i*1.45f);
                    group.Place("roll",pos,slope);
                }
            }
        }
        for(int j=0;j<9;j++){
            float x=r.Range(-19,19);
            var v=Pos(x,-r.Range(9,12),-.39f);
            float h=r.Range(4.65f,10.96f);
            if(j<3)Specimen(group,r.Pick(3)+4,v,h,h*r.Range(.9f,1.49f),r.Next()*PI,Blend(0xb1bf85,0xf7ecc9,r.Next()));
            else group.Place(Botany.Grass[7],v,slope*Basis.FromScale(V(4.61f,2.38f,4.7f)),0xc3ca84);
        }
    }

    void FenceLines(Piece p)
    {
        for(int lane=0;lane<2;lane++){
            int first=lane==0?871:1366;
            int last=lane==0?2580:2156;
            for(int i=0;;i++){
                float s=first+i*3.13f;
                if(s>=last||s>=p.First+Block)break;
                if(s<p.First)continue;
                int side=Sin(.0086f*s+.43f)>.49f?1:-1;
                float v=Alp.Lane(s,lane);
                float beyond=v+4.25f*side-route.Sample(s).Half;
                float gap=0;
                foreach(var site in Alp.Homesteads){
                    if((site.D-v)*side<=0)continue;
                    gap=Max(gap,S(14,8,Abs(site.Chain-s))*S(76,51,Abs(site.D-v)));
                }
                if(gap>.33f||Noise(s*.00856f,lane*1.2f)<.22f)continue;
                var point=Plot(p,s,beyond,-1).Position;
                float t=s+3.13f;
                float off=Alp.Lane(t,lane)+4.25f*side;
                var end=p.Contains(t)?Plot(p,t,off-route.Sample(t).Half,-1).Position:Land.Sample(t,-off).Position;
                var b=Frame(end-point,Y);
                p.Group.Place("almPost",point,RY(Yaw(end-point)),Blend(0xc9a887,0xfffbec,Hash(i*16)));
                for(int j=0;j<2;j++){
                    var beam=Y*(.48f+j*.52f);
                    p.Built["planks"].Beam(point+beam,end+beam,.088f,.148f,0x897158,Y,1.69f);
                }
                if(i%14==3){
                    var h=3+Hash(i*761)*7;
                    var bush=Plot(p,s,beyond+side*2.7f,-1).Position;
                    Specimen(p.Group,i%3+4,bush,h,h*.91f,Hash(i*623)*Tau,0xd4e7a1);
                }
            }
        }
    }

    void Hayfield(Piece p)
    {
        Dice r=new(p.First*81+357);
        for(int j=0;j<1854;j++){
            float s=p.First+r.Range(.01f,199.996f);
            float d=r.Range(337,820);
            var f=Alp.Layer(s,d);
            if(f.X<.13f||f.Z>.04f)continue;
            bool lawn=false;
            foreach(var site in Alp.Homesteads){
                if(Abs(s-site.Chain)<26&&Abs(d-site.D)<16)lawn=true;
            }
            if(lawn)continue;
            float lateral=d-route.Sample(s).Half;
            var g=Plot(p,s,lateral,-1);
            if(f.X<.68f&&r.Coin(.43f)){
                float h=r.Range(2.2f,9.81f);
                var b=RY(r.Range(0,PI))*Basis.FromScale(V(1.39f,1,1.29f)*h);
                if(h<6.2f)p.Group.Place(Botany.Grass[7],g.Position-Y*.66f,b,0xcac883);
                else Specimen(p.Group,r.Pick(3)+4,g.Position,h*1.23f,h*1.48f,r.Next()*PI,0xc9cd94);
            }
            if(f.X>.72f&&f.Y>.58f&&r.Coin(.111f)){
                float k=r.Range(.87f,1.29f);
                float tilt=r.Range(-.6f,.63f);
                var uphill=Plot(p,s,lateral+1.5f,-1).Position-Plot(p,s,lateral-1.5f,-1).Position;
                var fore=route.Sample(s).F;
                var normal=uphill.Cross(fore).Normalized();
                if(normal.Y<0)normal=-normal;
                var b=Frame(fore,normal)*RY(tilt)*Basis.FromScale(k*Vector3.One);
                var pos=g.Position+normal*.037f;
                p.Group.Place("roll",pos,b,Blend(0xffecc8,0xfcfaff,r.Next()));
                p.Group.Place("chaff",pos,b);
                p.Near["contact_foot"].Rect(pos,b.X*4.11f,b.Z*3.15f,White,normal);
            }
        }
    }
}
