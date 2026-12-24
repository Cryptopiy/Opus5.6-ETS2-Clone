using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;

public sealed partial class Streaming
{
    void Bridges(Piece p)
    {
        foreach(var bridge in Route.Bridges){
            if(bridge.B<p.First||bridge.A>=p.First+Block)continue;
            bool stayed=bridge.Id==2;
            int first=Math.Max(p.First,bridge.A),end=Math.Min(p.First+Block,bridge.B);
            // The separate terrain layer is below the water film. From the
            // virtual camera under the overpass it must not occlude the road.
            var m=p.Built;var body=p.Soil[bridge.Id<2?"boardcast":"form"];
            for(int s=first;s<end;s+=2){
                var a=route.Sample(s);
                var b=route.Sample(s+2);
                float w=a.Half+.83f;
                body.Beam(a.P(0,-.466f),b.P(0,-.466f),w*2,.81f,0xb8b3a5,a.U,3.8f);
                for(int sign=-1;sign<=1;sign+=2){
                    float x=sign*(w-.335f);
                    body.Beam(a.P(x+.29f*sign,-.472f),b.P(x+.29f*sign,-.472f),.31f,.86f,0xd7d1bf,a.U,2.8f);
                    Parapet(p,a,b,sign,bridge.Id,s==bridge.A,s+2==bridge.B);
                    if(s%20==0){
                        var top=a.P(x,-.96f);
                        p.Soil["iron"].Rod(top,top-Y*.84f,.116f,0x595b59,9);
                    }
                    if(a.Split>.64f||sign>0){
                        float mid=a.Split>.64f?sign*a.Half*.5f:0;
                        body.Beam(a.P(mid,-1.34f),b.P(mid,-1.34f),4.3f,1.61f,0xa8a496,a.U,4);
                    }
                }
                if(stayed&&(s-8796)%42==0)Guidepost(m,a,((s-8796)/42)%2==0?1:-1);
                if(Route.Expansion(s)<.1f)FingerPlate(p,a,s);
                if(s+2==bridge.B)FingerPlate(p,b,s+2);
                if((s-bridge.A)%50==24&&s<bridge.B-16){
                    if(!stayed||s<8890||s>9380){
                        if(bridge.Id==0){
                            ArchPier(p,a,-a.Half*.5f);
                            ArchPier(p,a,a.Half*.5f);
                        }else if(bridge.Id==1)ArchPier(p,a,0);
                        else if(a.Split>.6f)for(int sign=-1;sign<=1;sign+=2)Pier(p.Soil,a,sign*a.Half*.5f,54);
                        else Pier(p.Soil,a,0,43);
                    }
                }
            }
        }
    }
    static void Pier(Model m,in Section q,float x,float depth)
    {
        var slab=m["form"];
        var b=RY(Yaw(q.F));
        var top=q.P(x,-2.16f);
        slab.Box(top-Y*.21f,V(5.38f,.58f,2.39f),0xb2b1ab,b,3.8f);
        m["iron"].Box(top+Y*.037f,V(4.23f,.27f,1.86f),0x323532,b);
        for(int i=-1;i<=1;i+=2){
            var foot=top+b.X*i*.85f;
            slab.Box(foot-Y*(depth*.5f+2.6f),V(1.34f,depth,1.63f),0xa4a296,b,4.24f);
            slab.Beam(foot-Y*3.48f,top+b.X*i*1.94f-Y*.34f,1.33f,1.67f,0xa4a296,b.Z,3.5f);
        }
        slab.Box(top-Y*9.12f,V(2.44f,16.9f,1.25f),0x929285,b,3.97f);
    }
    static void Guidepost(Model m,in Section q,int sign)
    {
        var baseP=q.P((q.Half+.288f)*sign,.123f);
        var anchor=baseP+Y*7.893f;
        var axis=RY(Yaw(q.F));
        var mast=m["galva"];var cap=m["steel"];
        mast.Round(baseP+Y*.158f,V(.237f,.346f,.209f),.039f,0x93908d,1,axis);
        mast.Rod(baseP+Y*.31f,anchor,.084f,0x93999a,8,true,.047f);
        var end=anchor-axis.X*(1.373f*sign)+Y*.324f;
        mast.Rod(anchor-Y*.096f,end,.059f,0xc0c2ba,8);
        mast.Rod(anchor-Y*.883f,anchor.Lerp(end,.52f),.023f,0x808485,6);
        cap.Round(end,V(.836f,.132f,.297f),.045f,0x635e51,2,axis);
        m["street_lamp"].Round(end-Y*.091f,V(.533f,.069f,.243f),.028f,0xffcf84,2,axis);
        Glare.Quay(m,end-Y*.14f,2.24f,0xffbb67,-12,.322f);
        for(int i=-1;i<=1;i+=2)
            cap.Rod(baseP+axis.Z*(i*.076f),baseP+axis.Z*(i*.076f)+Y*.043f,.022f,0x777777,6);
    }
    // A wide photo can reveal more of a bridge than the near road grid.
    // The permanent terrain copy already includes the running surface.
    // Retain a light deck and its abutments until the sector replaces both.
    void BeyondBridge(Node3D owner,int block)
    {
        Model shell=null;
        foreach(var bridge in Route.Bridges){
            int start=Math.Max(block*Block,bridge.A),end=Math.Min((block+1)*Block,bridge.B);
            if(start>=end)continue;
            shell??=new();
            var concrete=shell["form"];
            for(int s=start;s<end;s+=8){
                var a=route.Sample(s);
                var b=route.Sample(Math.Min(s+8,end));
                float w=a.Half+.83f;
                concrete.Beam(a.P(0,-.469f),b.P(0,-.469f),w*2,.818f,0xc0baae,a.U,3.8f);
                for(int sign=-1;sign<=1;sign+=2){
                    float x=sign*(w-.315f);
                    concrete.Beam(a.P(x,-.307f),b.P(x,-.307f),.566f,.874f,0xc7c5bd,a.U,3.3f);
                    if(a.Split>.64f||sign>0){
                        float mid=a.Split>.64f?sign*a.Half*.5f:0;
                        concrete.Beam(a.P(mid,-1.34f),b.P(mid,-1.34f),4.3f,1.61f,0xa8a496,a.U,4);
                    }
                }
            }
            for(int s=bridge.A+24;s<bridge.B-16;s+=50){
                if(s<start||s>=end)continue;
                if(bridge.Id==2&&s>=8890&&s<=9380)continue;
                var q=route.Sample(s);
                var b=RY(Yaw(q.F));
                for(int i=-1;i<=1;i+=2){
                    if(i<0&&q.Split<=.64f)continue;
                    float x=q.Split>.64f?i*q.Half*.5f:0;
                    var pt=q.P(x,-1.59f);
                    float w=bridge.Id<2?3.46f:2.661f;
                    concrete.Box(pt-Y*48,V(w,96,2.079f),0xb9b7ac,b,3.19f);
                    concrete.Box(pt-Y*1.52f,V(5.5f,2.63f,2.361f),0xa9a397,b,3.94f);
                }
            }
        }
        if(shell!=null)shell.Put(owner,mats,"Distant deck",default,16).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
    }
}
