using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class Port
{
    static void FieldOffice(out Model coarse,out Model detail)
    {
        Model main=new(),fine=new();
        coarse=main;detail=fine;
        var white=main["counter"];var blue=main["comb"];var dark=main["lead"];
        var glass=main["clerestory"];var wall=main["form"];var room=main["workroom"];
        var zinc=fine["galva"];var cap=fine["gunmetal"];var lamp=main["street_lamp"];
        var seal=fine["iron"];var sea=fine["comb"];var guard=main["crane_yellow"];
        const uint frost=0xe0d5bf,naval=0x203e68,md=0x6a6561,stone=0x969185;
        const float h=3.575f,z=2.92f,baseHeight=.503f,width=7.36f;
        const float a=1.521f,b=2.905f;
        // Precast base and contrast siding. Window and door cut-outs are genuine.
        wall.Box(Y*.234f,V(14.55f,.472f,5.755f),stone,default,1.81f);
        room.Box(Y*.466f,V(14.617f,.074f,5.79f),0x6f6758);
        dark.Box(Y*h,V(14.925f,.195f,6.021f),0x827969);
        room.Box(Y*3.426f,V(14.534f,.071f,5.722f),0xb7af97);
        void Wall(float left,float right,float lo,float high){
            float w=right-left;
            if(lo<1.347f){
                float tall=Min(1.347f,high)-lo;
                blue.Box(V(left+w*.5f,lo+tall*.5f,z-.082f),V(w,tall,.164f),naval);
            }
            if(high>1.347f){
                float y=Max(1.347f,lo),tall=high-y;
                white.Box(V(left+w*.5f,y+tall*.5f,z-.082f),V(w,tall,.164f),frost);
            }
        }
        Wall(-.593f,.593f,2.77f,3.519f);
        for(int i=-1;i<=1;i+=2){
            float Sign(float p)=>i*p;
            void Panel(float x,float w,float y=baseHeight,float high=3.519f){
                var l=Sign(x);var r=Sign(x+w);Wall(Min(l,r),Max(l,r),y,high);
            }
            Panel(.593f,1.91f);Panel(2.503f,2.862f,baseHeight,a);Panel(2.503f,2.862f,b,3.519f);
            Panel(5.365f,1.995f);
            white.Box(V(i*7.276f,2.417f,-.076f),V(.168f,2.14f,5.657f),frost);
            blue.Box(V(i*7.276f,.914f,-.076f),V(.168f,.866f,5.657f),naval);
            white.Box(V(Sign(3.663f),2.421f,-2.841f),V(7.368f,2.148f,.158f),frost);
            blue.Box(V(Sign(3.663f),.918f,-2.841f),V(7.368f,.858f,.158f),naval);
            for(int j=-1;j<=1;j+=2){
                dark.Box(V(Sign(7.317f),1.984f,z*j),V(.152f,3.162f,.102f),md);
            }
            blue.Box(V(Sign(width),h-.022f,.0f),V(.16f,.229f,5.99f),naval);
            blue.Box(V(.02f,h-.047f,(z+.037f)*i),V(14.742f,.248f,.162f),naval);
            for(int l=1;l<39;l++){
                float x=.019f+.191f*l;
                bool window=x>2.519f&&x<5.341f;
                bool door=x<.627f;
                if(!door)sea.Box(V(Sign(x),.923f,z+.003f),V(.046f,.854f,.038f),naval);
                void Crease(float lo,float hi)=>fine["counter"].Box(V(Sign(x),(lo+hi)*.5f,z+.003f),V(.046f,hi-lo,.039f),0xccc6b8);
                if(window)Crease(1.35f,a);
                Crease(door?2.77f:window?b:1.35f,3.457f);
            }
            var lower=V(Sign(3.934f),a,z);
            var mid=lower+Y*(b-a)*.5f;
            for(int j=-1;j<=1;j+=2){
                var pane=mid+X*(j*.7155f);
                glass.Rect(pane,X*1.429f,-Y*(b-a),0x9ca7a1,Z);
                var edge=mid+X*(j*1.431f);
                dark.Box(edge,V(.102f,b-a+.11f,.141f),0x555857);
                zinc.Box(edge+Z*.072f,V(.061f,b-a+.14f,.02f),0x797970);
                var casing=mid+Y*((b-a)*.5f*j);
                dark.Box(casing,V(2.948f,.089f,.108f),md);
                zinc.Box(casing+Z*.053f,V(2.959f,.054f,.031f),0x867c6c);
                var foot=mid+Z*.063f+X*(.096f*j);
                seal.Rod(foot,foot+Y*.133f,.019f,0x353330,7);
            }
            dark.Box(mid,V(.081f,b-a,.123f),0x5e6060);
            zinc.Box(lower+Z*.092f,V(3.082f,.063f,.195f),0xaba8a1,RX(.142f));
            // Venetian blinds, beaded cord, desk, monitor and row of job files.
            int slots=i==1?4:19;
            for(int j=0;j<slots;j++)
                zinc.Box(mid+V(0,.633f-.065f*j,-.141f),V(2.763f,.013f,.073f),0xb1a78f,RX(i*.363f));
            for(int j=-1;j<=1;j+=2){
                var curtain=mid+V(1.244f*j,.678f,-.16f);
                seal.Rod(curtain,curtain-Y*(.064f*slots),.009f,0x4c4941,5);
            }
            var table=V(Sign(3.83f),1.318f,1.741f);
            room.Box(table,V(3.746f,.094f,.987f),0x705038);
            var screen=table+V(Sign(.643f),.462f,0);
            dark.Rod(screen-Y*.443f,screen,.045f,0x444342,9);
            dark.Box(screen,V(.678f,.407f,.067f),0x272b2c,RY(i*.349f));
            seal.Box(screen+RY(i*.349f)*V(0,0,.052f),V(.211f,.141f,.062f),0x353634,RY(i*.349f));
            var hutch=V(Sign(3.918f),1.634f,-2.344f);
            room.Box(hutch,V(2.991f,2.208f,.46f),0x615748);
            for(int l=0;l<=4;l++){
                var shelf=hutch+V(0,.912f-.383f*l,.282f);
                dark.Box(shelf,V(3.031f,.058f,.314f),0x433e37);
                for(int s=0;s<19;s++){
                    float power=Hash(409*i+l*32+s*13);
                    if(power<.173f)continue;
                    var book=shelf+V(-1.274f+.141f*s,.182f,.046f);
                    uint color=power>.68f?0xb5b0a1u:power>.386f?0x405b75u:0x9a4930u;
                    room.Box(book,V(.125f,.271f+.047f*power,.267f),color,RZ(.068f*power));
                    room.Box(book+V(0,.016f,.139f),V(.061f,.081f,.024f),0xbdb6a0);
                }
            }
            var light=V(Sign(3.792f),3.29f,.373f);
            dark.Box(light+Y*.065f,V(1.53f,.147f,.379f),0x64635a);
            room.Box(light-Y*.052f,V(1.381f,.063f,.248f),0xfff4dd);
            var outer=V(Sign(5.993f),3.1f,3.053f);
            cap.Box(outer,V(.298f,.307f,.249f),0x574e44);
            lamp.Ellipsoid(outer+Z*.151f,V(.115f,.115f,.085f),0xffdea6,11,6);
            Glare.Sprite(main["glare"],outer+Z*.211f,Z,.926f,0xffcb74,-12);
            for(int l=-1;l<=1;l++)zinc.Rod(outer+V(.058f*l,-.116f,.227f),outer+V(.058f*l,.117f,.227f),.006f,0x6e665d,6);
            var drain=V(Sign(7.041f),.324f,3.069f);
            zinc.Tube([drain+Z*.143f,drain+Y*.092f,drain+Y*2.844f,drain+Y*3.118f-Z*.147f],.074f,0x737067,9);
            for(int l=0;l<4;l++)cap.Rod(drain+Y*(.419f+l*.841f),drain+Y*(.452f+l*.841f),.083f,0x5b4835,9);
        }
        Porch(main,fine);
    }
}
