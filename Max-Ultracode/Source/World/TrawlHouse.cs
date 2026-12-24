using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public static partial class Nautical
{
    const uint Canvas=0xf2eedf;
    static void LaunchBridge(SheerPlan s,Model m,Model details)
    {
        float fore=s.Type==3?-1.789f:-1.933f;
        float back=s.Type==3?.115f:.291f;
        float len=back-fore;
        float mid=(back+fore)*.5f;
        float wide=s.Type==1?1.063f:1.027f;
        float y=s.Type==1?2.882f:2.783f;
        float belt=y-.984f;
        var white=m["worn_paint"];var metal=m["ironwork"];
        var trim=details["worn_paint"];
        white.Round(V(0,(belt+.772f)*.5f,mid),V(wide*2,belt-.772f,len),.051f,Canvas,1);
        white.Round(V(0,y-.027f,mid),V(wide*2+.043f,.195f,len+.032f),.055f,Chalk,1);
        white.Round(V(0,y+.142f,mid),V(wide*2+.265f,.21f,len+.302f),.056f,s.Paint,2);
        white.Round(V(0,y+.232f,mid),V(wide*2+.248f,.056f,len+.276f),.026f,Blend(s.Paint,Canvas,.38f),1);
        metal.Box(V(0,y+.058f,mid),V(wide*2+.291f,.038f,len+.334f),0x726658);
        for(int i=-1;i<=1;i+=2){
            for(int j=-1;j<=1;j+=2){
                white.Round(V(i*(wide-.061f),belt+.411f,j<0?fore+.061f:back-.061f),V(.143f,.88f,.143f),.036f,Chalk,1);
            }
            white.Box(V(0,belt+.054f,i==1?back-.037f:fore+.037f),V(wide*2,.124f,.076f),Canvas);
            white.Box(V(i*(wide-.043f),belt+.049f,mid),V(.087f,.114f,len),Canvas);
        }
        // Open panes between the mullions with a dark reveal and rubber seal.
        void Section(Vector3 centre,float yaw,float span,int panes,bool forward,bool door)
        {
            var outwards=RY(yaw);
            var n=outwards.Z;var right=outwards.X;
            float dx=(span-.188f)/panes;
            for(int i=1;i<panes;i++){
                var p=centre+right*(dx*i-(span-.188f)*.5f);
                white.Box(p-n*.037f,V(.091f,.832f,.082f),Canvas,outwards);
                trim.Rod(p-n*.012f-Y*.426f,p-n*.012f-Y*.756f,.008f,0xaea592,6);
            }
            for(int i=0;i<panes;i++){
                var p=centre+right*(dx*(i+.5f)-(span-.188f)*.5f);
                bool isDoor=door&&i==(n.X>0?0:panes-1);
                var w=dx-(isDoor?.122f:.078f);
                var h=.751f;
                m["glass"].Box(p-n*.023f,V(w,h,.009f),0x536869,outwards);
                m["rubber"].Box(p-Y*(h*.5f)-n*.021f,V(w+.012f,.026f,.061f),0x242729,outwards);
                var path=new Vector3[17];
                for(int j=0;j<4;j++)for(int k=0;k<4;k++){
                    float a=PI*.5f*(j+k/3f);
                    path[4*j+k]=p+n*.003f+right*(MathF.CopySign(w*.5f-.059f,j==0||j==3?1:-1)+.059f*Cos(a))
                                      +Y*((h*.5f-.059f)*(j<2?1:-1)+.059f*Sin(a));
                }
                path[16]=path[0];
                m["rubber"].Tube(path,.027f,0x2d3030,6);
                if(forward){
                    var top=p+n*.053f+Y*.403f;
                    var bottom=p+n*.058f-Y*.271f-right*.145f;
                    details["poly"].Box(top,V(.096f,.041f,.057f),0x363334,outwards);
                    details["ironwork"].Beam(top,bottom,.018f,.015f,Iron,n);
                    details["rubber"].Beam(bottom+right*.199f,bottom-right*.074f,.018f,.023f,Black,n);
                    for(int j=0;j<3;j++)
                        details["ironwork"].Rod(p-Y*.417f+right*((j-1)*w*.41f),p-Y*.417f+right*((j-1)*w*.41f)+n*.018f,.0081f,0x605349,6);
                }
                if(isDoor){
                    var baseAt=p-Y*.934f;
                    trim.Box(baseAt+n*.029f,V(w+.099f,1.076f,.056f),0xd9cfb3,outwards);
                    details["rubber"].Box(baseAt+n*.016f,V(w+.119f,1.118f,.024f),0x665442,outwards);
                    for(int k=-1;k<=1;k+=2){
                        trim.Box(p+n*.02f+right*(w+.051f)*.5f*k,V(.046f,.919f,.052f),Canvas,outwards);
                        details["ironwork"].Rod(baseAt+right*(w*.45f)+Y*(k*.316f)+n*.07f,baseAt+right*(w*.45f)+Y*(k*.316f+.095f)+n*.07f,.022f,Mill,8);
                    }
                    var knob=baseAt+n*.069f+Y*.21f-right*(w*.308f);
                    details["ironwork"].Rod(knob,knob+n*.064f,.021f,0x413731,8);
                    details["rubber"].Rod(knob+n*.064f,knob+n*.064f+right*.147f,.017f,0x403531,7);
                }
            }
        }
        Section(V(0,belt+.482f,fore),PI,wide*2,3,true,false);
        Section(V(0,belt+.482f,back),0,wide*2,3,false,false);
        for(int j=-1;j<=1;j+=2)Section(V(j*wide,belt+.482f,mid),.5f*PI*j,len,3,false,true);
        m["poly"].Box(V(0,belt+.016f,mid),V(2*wide-.071f,.054f,len-.146f),0x494237);
        m["rubber"].Box(V(0,y-.107f,mid),V(2*wide-.077f,.044f,len-.156f),0x423e37);
        details["oak"].Box(V(0,belt+.105f,fore+.317f),V(1.751f,.131f,.39f),0x72442b,default,1.1f);
        details["poly"].Round(V(.225f,belt+.239f,fore+.281f),V(.31f,.217f,.164f),.041f,0x2b3130,2,RX(.197f));
        details["rubber"].Torus(V(-.244f,belt+.144f,fore+.594f),V(0,.41f,.936f),.154f,.017f,0x261d17,15,5);
        details["leather"].Round(V(-.221f,belt+.197f,mid+.337f),V(.473f,.41f,.131f),.068f,0x4f3424,1,RX(.094f));
        details["poly"].Box(V(.36f,belt+.69f,fore+.27f),V(.411f,.185f,.221f),0x2d2622);
        Topmast(s,m,details,V(0,y+.251f,mid));
    }
    static void Topmast(SheerPlan shape,Model m,Model fine,Vector3 c)
    {
        var metal=m["ironwork"];var paint=m["worn_paint"];var pin=fine["ironwork"];
        var deck=c+Z*.238f;
        var peak=deck+Y*(shape.Type==3?2.379f:2.739f);
        metal.Rod(deck,peak,.061f,Chalk,10,true,.024f);
        metal.Rod(deck,deck+Y*.093f,.122f,0x645a4b,10);
        var cross=peak-Y*.92f;
        metal.Beam(cross-X*.542f,cross+X*.542f,.066f,.047f,0xcac8bb);
        for(int j=-1;j<=1;j+=2){
            var foot=c+V(j*.966f,-.027f,.44f);
            metal.Rod(foot,cross-Y*.12f,.023f,0xd7d0bc,7);
            pin.Rod(foot-Z*1.218f,cross-Y*.079f,.014f,0x6a665b,6);
            pin.Rod(cross+X*.43f*j,cross-Y*.38f,.016f,Chalk,6);
            var bulb=cross+X*.432f*j+Y*.016f;
            pin.Rod(bulb,bulb+Y*.041f,.076f,0x2d3536,10);
            m["lacquer"].Rod(bulb+Y*.042f,bulb+Y*.216f,.067f,j<0?0xab412du:0x34716bu,9,true,.048f);
            var lamp=c+V(j*.916f,0,-1.053f);
            var centre=lamp+Y*.187f;
            pin.Rod(lamp,centre,.037f,Iron,7);
            m["poly"].Round(centre,V(.227f,.181f,.171f),.032f,0x393e3d,1,RX(-.15f));
            fine["polished"].Box(centre-Z*.079f-Y*.015f,V(.197f,.138f,.023f),0xb8b8b2,RX(-.15f));
            pin.Beam(centre+Y*.091f-Z*.072f,centre+Y*.088f-Z*.13f,.256f,.019f,Iron);
            var shroud=shape.Edge(j<0?.91f:.81f,0,j,-.037f);
            fine["ironwork"].Rod(shroud,cross-Y*.14f,.014f,0x564738,6);
            m["worn_paint"].Rod(shroud,shroud.Lerp(cross,.41f),.036f,0xcbbba1,8);
        }
        pin.Rod(peak,peak+Y*.098f,.065f,0x3f4543,10);
        paint.Rod(peak+V(-.241f,.225f,.014f),peak+V(.257f,.211f,.064f),.045f,0xddd8c9,7);
        metal.Rod(peak+Y*.047f,peak+Y*.237f,.016f,0x5c514e,7);
        var scanner=c+V(-.428f,0,-.725f);
        metal.Rod(scanner,scanner+Y*.338f,.068f,0x8495a0,10,true,.038f);
        paint.Lathe(scanner,Y,[(.319f,0),(.323f,.254f),(.353f,.288f),(.454f,.287f),(.497f,.252f),(.507f,0)],0xe7e4dc,18);
        pin.Torus(scanner+Y*.37f,Y,.285f,.008f,0x403633,18,4);
        var antenna=scanner+V(-.24f,.002f,.864f);
        metal.Rod(antenna,antenna+Y*.29f,.038f,0x3e3a32,7,true,.028f);
        pin.Rod(antenna+Y*.219f,antenna+V(.037f,2.139f,-.123f),.014f,0xe9e6d9,6,true,.006f);
        var stack=c+V(.677f,-.03f,1.016f);
        metal.Rod(stack,stack+Y*.671f,.089f,0x715546,9,true,.081f);
        pin.Rod(stack+Y*.623f,stack+Y*.691f,.116f,0x3e3027,11);
        metal.Rod(stack+Y*.698f,stack+Y*.826f,.078f,0x29241e,10);
        fine["rubber"].Disk(stack+Y*.8267f,Y,.061f,Black,11);
        var radio=c+V(.593f,0,-.649f);
        pin.Rod(radio,radio+Y*.137f,.099f,0x455b60,9);
        m["lacquer"].Rod(radio+Y*.137f,radio+Y*.326f,.087f,0xe17b22,10,true,.061f);
        pin.Rod(radio+Y*.327f,radio+Y*.34f,.068f,0x7d5237,10);
        for(int i=0;i<5;i++){
            var p=deck+Y*(.245f+i*.361f);
            pin.Rod(p,p+Y*.028f,.068f,0x4a4640,10);
        }
    }
}
