using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;

public sealed partial class Streaming
{
    const int WallSteps=28;
    const float Spring=3.1f, Crown=4.26f;
    static Vector3 Arch(in Section q,float x,float r,int j,float extra=0,float along=0)
    {
        float a=PI*(j/(float)WallSteps-.5f);
        return q.P(x+Sin(a)*(r+extra),Spring+Cos(a)*(Crown+extra),along);
    }
    void Tunnels(Piece p)
    {
        foreach(var t in Route.Tunnels){
            if(t.B<p.First||t.A>=p.First+Block)continue;
            bool twin=t.Id==0;
            float radius=twin?5.12f:5.09f;
            for(int i=twin?-1:0;i<=(twin?1:0);i+=2){
                float x=twin?5.62f*i:0;
                if(p.Contains(t.A))Portal(p,route.Sample(t.A),x,radius,1);
                if(p.Contains(t.B))Portal(p,route.Sample(t.B),x,radius,-1);
                for(int s=Math.Max(t.A,p.First);s<Math.Min(t.B,p.First+Block);s+=2){
                    var a=route.Sample(s);
                    var b=route.Sample(s+2);
                    var m=p.Built;var roof=m["tunnelform"];var wall=m["tunnelslab"];
                    // Shell wider than the profile to stop low evening sun reaching the tube.
                    p.Occluder["plain"].Box(a.P(x,8.12f,1),V(2*radius+1.48f,1.3f,2.2f),0x111111,a.Basis);
                    for(int dir=-1;dir<=1;dir+=2)
                        p.Occluder["plain"].Box(a.P(x+dir*(radius+.29f),3.73f,1),V(.51f,8.48f,2.22f),0x111111,a.Basis);
                    bool rib=(s-t.A)%8==0;
                    for(int j=0;j<WallSteps;j++){
                        var a0=Arch(a,x,radius,j);var b0=Arch(b,x,radius,j);
                        var a1=Arch(a,x,radius,j+1);var b1=Arch(b,x,radius,j+1);
                        roof.Quad(a0,b0,b1,a1,0xc0b5aa,a.P(x,Spring)-a0,.50f,.17f,new((s-t.A)*.25f,j*.17f));
                        if(rib){
                            var c=Arch(a,x,radius,j,-.026f);var d=Arch(a,x,radius,j+1,-.026f);
                            m["black"].Beam(c,d,.092f,.057f,0x444344,a.F);
                        }
                    }
                    for(int side=-1;side<=1;side+=2){
                        float w=x+side*radius;
                        wall.Quad(a.P(w,Spring),b.P(w,Spring),b.P(w,-.07f),a.P(w,-.07f),0xebe4d9,-a.R*side,.628f,1,new((s-t.A)*.314f,0));
                        m["slab"].Beam(a.P(w-side*.39f,.014f),b.P(w-side*.39f,.014f),.78f,.28f,0x9a958e,a.U,2);
                        m["plain"].Quad(a.P(w-.021f*side,1.71f),b.P(w-.021f*side,1.71f),b.P(w-.021f*side,1.44f),a.P(w-.021f*side,1.44f),0xad5221,-a.R*side);
                        m["plain"].Beam(a.P(w-side*.806f,.131f),b.P(w-side*.806f,.131f),.065f,.082f,0xe2dfd3);
                        if(rib)m["black"].Box(a.P(w-side*.02f,1.63f),V(.063f,3.04f,.039f),0x404141,a.Basis);
                        if(s%8==4){
                            m["black"].Box(a.P(w-side*.045f,.51f),V(.108f,.26f,.49f),0x3c3934,a.Basis);
                            m["tunnel_lamp"].Box(a.P(w-side*.112f,.51f),V(.044f,.137f,.323f),0xffac27,a.Basis);
                            Glare.Sprite(m["glare"],a.P(w-side*.171f,.54f),-a.R*side,.628f,0xff8811,-7);
                        }
                        float rail=x+side*2.35f;
                        p.Near["steel"].Beam(a.P(rail,6.53f),b.P(rail,6.53f),.26f,.105f,0x56595b);
                        if(side==1||i==0){
                            p.Near["steel"].Rod(a.P(w-.16f*side,3.62f),b.P(w-.16f*side,3.62f),.057f,0x707173,6,false);
                            p.Near["steel"].Rod(a.P(w-.16f*side,3.78f),b.P(w-.16f*side,3.78f),.048f,0x888883,6,false);
                        }
                    }
                    if(s%10==0&&s>t.A){
                        float rel=x+(i==0?1:i)*2.35f;
                        m["black"].Box(a.P(rel,6.41f),V(.53f,.16f,2.4f),0x343638,a.Basis);
                        for(int k=-1;k<=1;k+=2)
                            m["tunnel_lamp"].Box(a.P(rel+.125f*k,6.30f),V(.147f,.08f,2.22f),0xffe4bd,a.Basis);
                    }
                    if((s-t.A)%96==46)EmergencyDoor(p,a,x+radius*(i<0?-1:1),i<0?-1:1);
                    if((s-t.A)%130==32)Ventilation(p,a,x);
                }
            }
        }
    }
    static void EmergencyDoor(Piece p,in Section q,float wall,int side)
    {
        var m=p.Built;
        m["steel"].Box(q.P(wall-.081f*side,1.38f),V(.18f,2.62f,1.59f),0x494848,q.Basis);
        m["enamel"].Box(q.P(wall-.19f*side,1.33f),V(.084f,2.38f,1.31f),0x255c46,q.Basis);
        m["steel"].Box(q.P(wall-.232f*side,1.23f),V(.076f,.068f,1.12f),0xd2d5cf,q.Basis);
        m["tunnel_lamp"].Box(q.P(wall-.18f*side,2.82f),V(.19f,.11f,.99f),0xd2ffda,q.Basis);
        m["enamel"].Box(q.P(wall-.15f*side,1.47f,-1.92f),V(.27f,.84f,.72f),0xb0321f,q.Basis);
        Board(m,38,q.P(wall-.31f*side,2.21f,-1.92f),-q.F*side,q.U*.53f,false);
        p.Near["steel"].Box(q.P(wall-.297f*side,1.47f,-1.69f),V(.06f,.38f,.054f),0xe2e1d8,q.Basis);
        for(int j=0;j<4;j++)p.Near["steel"].Rod(q.P(wall-.126f*side,0,.98f+j*.124f),q.P(wall-.126f*side,3.7f,.98f+j*.124f),.04f,0x818082,8);
    }
    static void Ventilation(Piece p,in Section q,float x)
    {
        for(int i=-1;i<=1;i+=2){
            var c=q.P(x+i*.57f,6.36f);
            var fan=p.Near["galva"];var a=c-q.F*1.7f;var b=c+q.F*1.7f;
            p.Built["iron"].Rod(a,b,.505f,0x717270,18,false);
            p.Built["black"].Rod(a+.02f*q.F,b-.02f*q.F,.475f,0x101213,18);
            for(int sign=-1;sign<=1;sign+=2){
                Vector3 edge=c+q.F*(sign*1.7f);
                fan.Disk(edge,sign*q.F,.523f,0x7f7e7d,26,.453f);
                fan.Rod(edge,edge+q.F*sign*.04f,.106f,0xb7b5af,12);
                for(int k=0;k<8;k++){
                    var tip=q.U.Rotated(q.F,Tau*k/8);
                    fan.Beam(edge,edge+tip*.455f,.026f,.034f,0x616362,q.F);
                }
            }
            for(int j=-1;j<=1;j+=2)fan.Box(c+q.F*(1.17f*j)+q.U*.58f,V(.105f,1.04f,.124f),0x747775,q.Basis);
        }
    }
}
