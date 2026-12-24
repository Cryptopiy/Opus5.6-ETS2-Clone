using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class Port
{
    static void Porch(Model m,Model fine)
    {
        const uint grey=0x938e7d,naval=0x223952,metal=0xa79d89,amber=0xe1aa31;
        var dark=m["gunmetal"];var blue=m["comb"];var slab=m["form"];
        var rail=fine["galva"];var lockset=fine["iron"];var cream=fine["counter"];
        var pad=Z*3.732f;
        slab.Box(pad+Y*.248f,V(2.44f,.499f,1.577f),grey,default,1.431f);
        for(int t=0;t<3;t++){
            float h=.501f-.167f*t;
            var step=pad+Z*(.928f+.339f*t);
            slab.Box(step+Y*(.5f*h),V(2.326f,h,.35f),grey,default,1.081f);
            rail.Box(step+Y*h+Z*.153f,V(2.327f,.013f,.058f),0x897d6d);
        }
        var over=V(0,3.319f,3.938f);
        blue.Box(over,V(3.399f,.212f,2.38f),naval);
        dark.Box(over-Y*.131f,V(3.261f,.083f,2.214f),0x65594b);
        var light=over-Y*.233f;
        m["street_lamp"].Box(light,V(1.126f,.071f,.146f),0xffda90);
        for(int i=-1;i<=1;i+=2){
            var post=V(1.277f*i,.0f,4.646f);
            dark.Rod(post,post+Y*3.323f,.064f,metal,9);
            dark.Box(post+Y*.032f,V(.274f,.057f,.296f),0x796f5d);
            dark.Beam(post+Y*2.675f,post+V(0,3.138f,-.41f),.061f,.081f,metal);
            var heel=V(1.074f*i,0,3.071f);
            for(float dh=.496f;dh<1.126f;dh+=.491f)
                rail.Tube([heel+Y*(dh+.491f),heel+Y*(dh+.491f)+Z*1.537f,heel+Y*(dh+.472f)+Z*1.659f,heel+Y*(dh+.115f)+Z*2.403f,heel+Y*(dh+.071f)+Z*2.473f],.034f,metal,9);
            foreach(float depth in new[]{.161f,1.631f,2.458f}){
                var root=heel+Z*depth;
                rail.Rod(root+Y*(depth<2?.484f:0),root+Y*(depth<2?1.479f:1.074f),.035f,metal,9);
            }
            var stanchion=V(1.962f*i,.0f,5.358f);
            var cover=m["crane_yellow"];
            cover.Rod(stanchion,stanchion+Y*1.148f,.126f,amber,16);
            cover.Rod(stanchion,stanchion+Y*.086f,.225f,amber,12);
            cover.Ellipsoid(stanchion+Y*1.136f,V(.128f,.087f,.128f),amber,12,6);
            lockset.Rod(stanchion+Y*.772f,stanchion+Y*.913f,.13f,0x282620,13);
            var jamb=V(.578f*i,1.641f,2.931f);
            dark.Box(jamb,V(.095f,2.341f,.166f),0x574e44);
            rail.Box(jamb+Z*.082f,V(.034f,2.336f,.045f),0xbcb7a1);
        }
        var door=V(0,.499f,2.928f);
        dark.Box(door+Y*2.267f,V(1.248f,.079f,.187f),0x544e42);
        blue.Box(door+Y*.539f,V(1.066f,1.078f,.121f),naval);
        blue.Box(door+Y*2.051f,V(1.066f,.349f,.121f),naval);
        var eye=door+Y*1.478f;
        for(int i=-1;i<=1;i+=2){
            blue.Box(eye+X*(.361f*i),V(.349f,.803f,.121f),naval);
            lockset.Box(eye+X*(.185f*i)+Z*.048f,V(.032f,.845f,.051f),0x201e1a);
            lockset.Box(eye+Y*(.404f*i)+Z*.048f,V(.383f,.033f,.051f),0x201f1d);
        }
        m["clerestory"].Rect(eye,X*.38f,-Y*.81f,0x9e886f,Z);
        var handle=door+V(-.439f,1.031f,.076f);
        rail.Round(handle,V(.088f,.32f,.043f),.018f,metal,1);
        rail.Tube([handle,handle+Z*.087f,handle+Z*.118f+X*.028f,handle+Z*.118f+X*.167f],.021f,0x9c988b,8);
        var sign=door+V(1.466f,2.063f,.147f);
        dark.Box(sign,V(1.08f,.557f,.084f),0x766955);
        Stamp(m,12,sign+Z*.044f,X*1.052f,Y*.523f);
        var cutout=V(-6.109f,1.791f,3.031f);
        for(int j=-1;j<=1;j++){
            var rect=cutout+X*(j*.367f);
            var conduit=V(rect.X,.389f+j*.124f,3.012f);
            rail.Tube([rect,conduit+Y*.116f,conduit,conduit-X*.069f-Y*.037f,V(-7.321f,conduit.Y-.037f,3.024f)],.021f,metal,7);
            cream.Round(rect,V(.259f,.362f,.21f),.033f,0x858073,1);
            lockset.Box(rect+Z*.109f,V(.132f,.087f,.028f),0x2f2c26);
            if(j<0)continue;
            var plug=rect-Y*.271f+Z*.054f;
            rail.Rod(plug+Y*.128f,plug-Y*.077f,.083f,0xc0ad8e,11);
            fine["flame"].Rod(plug+Z*.066f,plug+V(0,-.077f,.176f),.104f,0xb4371d,13);
            lockset.Tube([plug,plug-Y*.3f,plug+V(0,-.407f,.056f),plug+V(0,-.498f,.087f)],.013f,0x393126,5);
        }
        var fan=V(4.151f,3.228f,3.042f);
        dark.Box(fan,V(.819f,.388f,.169f),0x43403d);
        for(int j=-2;j<=2;j++)rail.Box(fan+V(0,j*.06f,.087f),V(.739f,.037f,.084f),0x8e8879,RX(.361f));
    }
}
