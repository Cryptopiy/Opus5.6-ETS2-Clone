using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

public sealed partial class Streaming
{
    static void PortalArrows(Piece p,Section q,int sense,float center)
    {
        Vector3 Pos(float x,float h,float z)=>q.P(x,h,-z*sense);
        var m=p.Built;var near=p.Near;
        var origin=Pos(center,8.52f,.41f);
        var front=-sense*q.F;
        m["iron"].Box(origin,V(1.23f,1.21f,.31f),0x282e2d,q.Basis);
        m["black"].Box(origin+.176f*front,V(1.054f,1.051f,.071f),0x101212,q.Basis);
        m["steel"].Box(origin+q.U*.592f+.164f*front,V(1.32f,.048f,.68f),0x777e76,q.Basis);
        for(int k=-1;k<=1;k+=2){
            var v=origin+q.U*.51f+k*q.R*.512f;
            near["iron"].Box(v,V(.049f,1.08f,.116f),0x494843,q.Basis);
            near["steel"].Box(origin+q.U*.56f*k+front*.189f,V(1.19f,.032f,.037f),0x565956,q.Basis);
        }
        var lamp=origin+front*.225f;
        m["tunnel_lamp"].Box(lamp+q.U*.024f,V(.103f,.78f,.036f),0x4effaf,q.Basis);
        for(int k=-1;k<=1;k+=2)
            m["tunnel_lamp"].Beam(lamp-q.U*.343f,lamp+q.R*(k*.323f),.063f,.114f,0x4effaf,q.R);
        var top=Pos(center,9.3f,.334f);
        m["steel"].Rod(top,Pos(center,8.8f,.334f),.043f,0x4c4a49,10);
        float side=center<0?-1:1;
        float dest=center+side*7.31f;
        if(center==0)dest=7.19f;
        m["iron"].Rod(top,Pos(dest,9.3f,.334f),.052f,0x464642,10);
        m["iron"].Rod(Pos(dest,9.3f,.334f),Pos(dest,1.14f,.334f),.052f,0x464642,10);
        for(int i=1;i<8;i++){
            near["steel"].Box(Pos(dest,i+.42f,.287f),V(.23f,.053f,.17f),0x747470,q.Basis);
            near["steel"].Box(Pos(center+side*i,9.3f,.29f),V(.051f,.21f,.16f),0x777775,q.Basis);
        }
    }

    static void Fixtures(Piece p,Section q,int sense,int side,float x)
    {
        var near=p.Near;var m=p.Built;
        Vector3 front=-q.F*sense;
        var right=q.R*side;
        var origin=q.P(x+2.17f*side,1.18f,-.46f*sense);
        m["iron"].Box(origin-q.U*.84f,V(1.23f,1.34f,.74f),0x4b4d48,q.Basis);
        m["galva"].Box(origin,V(1.17f,1.57f,.69f),0x8d948f,q.Basis);
        m["iron"].Box(origin+q.U*.797f+front*.03f,V(1.24f,.064f,.79f),0x656961,q.Basis);
        for(int k=-1;k<=1;k+=2){
            var door=origin+k*right*.286f+front*.352f;
            near["plain"].Box(door,V(.54f,1.46f,.022f),0x868986,q.Basis);
            near["iron"].Box(door-k*right*.203f+front*.038f,V(.031f,.143f,.053f),0x302f2a,q.Basis);
            for(int j=0;j<7;j++)near["steel"].Box(door+q.U*(-.48f+j*.031f)+front*.021f,V(.33f,.011f,.021f),0x555753,q.Basis);
        }
        var sign=origin+right*.29f+q.U*.38f+front*.38f;
        near["plain"].FlatTri(sign+q.U*.094f,sign-q.U*.072f-right*.098f,sign-q.U*.072f+right*.098f,0xf2bc2d,front);
        near["iron"].Box(sign+front*.008f,V(.021f,.086f,.008f),0x2a2923,q.Basis);
        for(int i=0;i<5;i++){
            var start=origin+q.U*(1.12f+.51f*i)-front*.23f;
            near["steel"].Box(start,V(.251f,.056f,.092f),0x75726d,q.Basis);
        }
        var pole=origin-right*.91f;
        m["steel"].Rod(pole-q.U*1.35f,pole+q.U*1.84f,.046f,0x595c5c,10);
        m["reflector"].Rod(pole+q.U*1.57f,pole+q.U*1.71f,.047f,0xe5af40,10);
    }

    void PortalBank(Piece p,Section q,int sense,int side,float foot)
    {
        // A tapering apron of weathered rock wraps the end of each retaining wall.
        Model bank=new();var g=bank["schist"];
        const int W=83,H=73;
        var random=new Dice((int)q.S*16587+side*1718);
        float sea=q.S>9000&&side>0?1:0;
        for(int i=0;i<W;i++){
            float z=-17.5f+.538f*i;
            var section=route.Sample(q.S-sense*z);
            for(int j=0;j<H;j++){
                float d=-2.51f+j*.454f;
                float u=foot+d;
                var bed=Land.Sample(section,u,side).Position;
                float plain=Fbm(bed,15),grain=Fbm(bed,2.4f);
                float pin=Sat(.52f*grain+.62f*plain);
                float start=S(-2.51f,-.46f,d),end=S(28,15,d);
                float layer=S(-16,-7,z)*S(25,11,z);
                float fall=S(4.1f,14.8f,d)*S(16,6,z);
                float fill=Lerp(S(.16f,6.81f,d),1,S(1.75f,-3.3f,z))*S(20,1,z);
                float mark=10+2.86f*pin;
                float y=Min(mark,(3.66f+13.22f*pin)*fill+4.84f*fall);
                y-=(4+17*sea)*S(8.81f,23,d);
                y+=2.8f*(grain-.47f)+2.63f*(plain-.51f);
                float warm=S(10.73f,5.06f,d)*S(-3.21f+d*.42f,1.15f+.42f*d,z);
                y=Lerp(y,Min(y,.62f+2.62f*pin+1.62f*S(3,6.4f,d)),warm);
                float amount=start*end*layer;
                var top=q.P(u*side,y,-z*sense);
                float height=(top-bed).Dot(Y);
                var pos=bed+Y*(amount*(Max(0,height)+.2f+.38f*grain)-(1-amount)*1.58f);
                pos+=section.R*(-.72f+1.48f*grain)*amount;
                int k=g.Vert(pos,Y,new(pos.X,pos.Z),new Color(.24f+.61f*pin,.51f+.45f*pin,.4f*sea,1));
                if(i*j>0)g.Grid(k-H-1,k-H,k,k-1,side*sense>0);
            }
        }
        g.SmoothNormals();
        for(int i=1;i<W-1;i++)for(int j=3;j<H-1;j++){
            int k=i*H+j;
            var pos=g.Points[k];var n=g.Normals[k];
            if(pos.Y<1||n.Y<.29f||!random.Coin(.035f))continue;
            float x=(pos-q.O).Dot(q.R)*side;
            if(x<foot+.43f)continue;
            if(n.Y>.67f&&random.Coin(.074f)){
                float h=random.Range(3.43f,13.43f);
                Specimen(p.Group,random.Pick(4),pos-Y*.51f,h,h*1.17f,random.Next()*Tau,0xd1d4b8);
            }else{
                float w=random.Range(.37f,1.87f);
                p.Group.Place(random.Coin()?"briar":"hedge",pos-.093f*Y,RY(random.Next()*Tau)*Basis.FromScale(V(w*1.14f,w,w)),
                           Blend(0x758559,0xadb696,random.Next()));
            }
        }
        p.Built.Add(bank,Vector3.Zero);
    }
}
