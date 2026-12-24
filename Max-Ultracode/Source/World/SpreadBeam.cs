using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class Port
{
    static void ContainerHead(Model m,Model fine)
    {
        const uint fire=0xd3561f;
        var body=m["foundry"];var pivot=m["lead"];var brass=fine["gunmetal"];
        var rail=fine["iron"];var hoist=fine["foundry"];var hose=fine["rubber"];
        var box=V(0,2.519f+Height,-6.81f);
        var pin=box+Y*1.958f;
        body.Rod(pin-X*.712f,pin+X*.711f,.332f,Graphite,18);
        var lockset=box+Y*.989f;
        body.Rod(lockset-Y*.13f,lockset+Y*.347f,.536f,0x444948,17);
        body.Rod(lockset+Y*.282f,lockset+Y*.414f,.628f,Ochre,23);
        pivot.Rod(lockset+Y*.403f,lockset+Y*.593f,.516f,0x312c29,17);
        body.Round(box+Y*.674f,V(1.953f,.414f,1.743f),.047f,0x504d4b,1);
        for(int i=-1;i<=1;i+=2){
            var n=X*i;
            body.Rod(pin+n*.635f,pin+n*.779f,.221f,0x686154,18);
            pivot.Rod(pin+n*.771f,pin+n*.811f,.166f,Graphite,12);
            var collar=pin+n*.391f;
            body.Beam(collar,collar-Y*.581f,.32f,.433f,0x4c4943,Z);
            var landing=box+n*.999f+Y*.583f;
            body.Box(landing,V(.296f,.434f,1.822f),Graphite);
            var end=box+n*2.941f+Y*.339f;
            body.Round(end,V(.347f,.473f,2.494f),.048f,fire,1);
            body.Box(end+n*.179f,V(.051f,.392f,1.661f),Ash);
            foreach(float sign in new[]{-1f,1f}){
                var edge=Z*sign;
                var lug=box+n*2.949f+edge*1.149f;
                body.Round(lug+Y*.228f,V(.396f,.294f,.241f),.046f,fire,1);
                pivot.Rod(lug-Y*.051f,lug+Y*.117f,.113f,0x36322b,10);
                body.Box(lug+Y*.477f,V(.299f,.581f,.179f),fire);
                Stamp(fine,23,lug+Y*.471f+edge*.107f,n*(.283f*i*sign),Y*.231f);
                var cheek=box+Y*.349f+edge*.88f+n*1.429f;
                body.Box(cheek,V(2.883f,.437f,.362f),fire);
                pivot.Box(cheek+Y*.218f,V(2.811f,.062f,.383f),0x36322e);
                for(float x=.162f;x<2.88f;x+=.481f){
                    var pinBase=box+edge*1.067f+n*x+Y*.366f;
                    brass.Rod(pinBase-edge*.031f,pinBase+edge*.036f,.039f,0x57432e,6);
                }
                var head=box+Y*.852f+edge*.428f+n*2.647f;
                var cap=box+Y*.584f+edge*.428f+n*2.916f;
                brass.Box(head,V(.309f,.173f,.189f),0x373433);
                rail.Rod(head,cap,.039f,0x3c3934,8);
                m["street_lamp"].Box(head+n*.158f,V(.029f,.113f,.124f),0xffd691);
                Vector3[] curve=[lockset+V(.37f*i,.177f,sign*.275f),box+V(.879f*i,1.213f,sign*.641f),
                                  box+V(1.252f*i,.831f,sign*.72f),box+V(1.41f*i,.673f,sign*.72f),
                                  box+V(2.33f*i,.679f,sign*.69f),cap];
                hose.Tube(curve,.046f,0x262625,8);
                hoist.Beam(landing+edge*.91f,box+n*1.278f+Y*.417f+edge*.912f,.063f,.159f,Ochre,Y);
            }
        }
        Stamp(m,20,box+V(0,.353f,1.073f),X*1.301f,Y*.336f);
        for(int i=0;i<14;i++){
            var lug=lockset+Heading(Tau*i/14)*.568f;
            brass.Rod(lug+Y*.386f,lug+Y*.462f,.038f,0x807056,6);
        }
    }
}
