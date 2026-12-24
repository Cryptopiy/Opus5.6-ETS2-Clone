using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

public static partial class Port
{
    internal static Model LiftTyre()
    {
        Model kit=new();
        var rubber=kit["rubber"];var iron=kit["iron"];var hub=kit["steel"];
        rubber.Lathe(default,X,
          [(-.124f,.162f),(-.137f,.193f),(-.142f,.29f),(-.121f,.335f),(-.094f,.348f),
           (.094f,.348f),(.121f,.335f),(.142f,.29f),(.137f,.193f),(.124f,.162f)],0x232323,32);
        for(int j=0;j<30;j++){
            var b=RX(Tau*j/30);
            for(int i=-1;i<=1;i+=2)
                rubber.Box(b.Y*.347f+X*i*.052f,V(.113f,.018f,.042f),0x212020,b*RY(.167f*i));
        }
        iron.Rod(-X*.132f,X*.132f,.178f,0x535553,18);
        for(int j=-1;j<=1;j+=2){
            var end=X*.132f*j;
            hub.Torus(end,X*j,.175f,.017f,0x929087,19,6);
            hub.Rod(end,end+X*j*.051f,.096f,0x807d70,17,true,.079f);
            for(int k=0;k<8;k++){
                var a=end+RX(k*PI*.25f).Y*.126f;
                hub.Rod(a,a+X*j*.027f,.016f,0x363531,6);
            }
        }
        return kit;
    }
    internal static Model Masts()
    {
        Model kit=new();
        var steel=kit["iron"];var iron=kit["steel"];var chrome=kit["galva"];var hose=kit["rubber"];
        for(int i=-1;i<=1;i+=2){
            var x=i*.434f;
            steel.Box(V(x,1.3f,-1.207f),V(.073f,2.38f,.152f),0x363738);
            for(int j=0;j<2;j++)
                iron.Box(V(x,1.294f,-1.135f-.144f*j),V(.139f,2.366f,.031f),0x242729);
            iron.Box(V(i*.346f,1.362f,-1.251f),V(.064f,2.199f,.075f),0x35312d);
            steel.Rod(V(i*.295f,.32f,-1.137f),V(i*.295f,1.805f,-1.137f),.055f,0x222322,9);
            chrome.Rod(V(i*.295f,1.784f,-1.137f),V(i*.295f,2.395f,-1.137f),.034f,0xa89984,9);
            hose.Rod(V(i*.239f,.439f,-1.333f),V(i*.239f,2.281f,-1.333f),.016f,0x1d1b19,7);
            iron.Rod(V(i*.181f,2.29f,-1.219f),V(i*.301f,2.29f,-1.219f),.124f,0x282b29,12);
            for(int j=0;j<47;j++)
                iron.Box(V(i*.239f,.421f+j*.0399f,-1.333f),V(.045f,.021f,.043f),0x534e49);
            var grip=V(i*.461f,.943f,-1.192f);
            iron.Rod(grip,V(i*.541f,.569f,-.41f),.05f,0x666762,10);
            steel.Rod(grip,V(i*.478f,.763f,-.812f),.073f,0x373534,10);
            chrome.Rod(V(i*.298f,.307f,-.784f),V(i*.474f,.329f,-1.201f),.091f,0x414445,10);
            hose.Tube([grip,V(i*.439f,1.476f,-1.101f),V(i*.457f,1.716f,-.994f),
               V(i*.461f,2.004f,-1.014f),V(i*.415f,2.291f,-1.049f)],.021f,0x211e1c,8);
        }
        iron.Box(V(0,2.411f,-1.204f),V(.888f,.144f,.186f),0x43433e);
        iron.Box(V(0,.222f,-1.196f),V(.939f,.293f,.129f),0x383633);
        return kit;
    }
    internal static Model Carriage()
    {
        var kit=new Model();
        var iron=kit["iron"];var steel=kit["steel"];
        for(int i=-1;i<=1;i+=2){
            // Fork at half-height of a EUR pallet opening.
            iron.Round(V(.242f*i,.057f,-1.955f),V(.127f,.049f,1.154f),.012f,0x373633,1);
            iron.Box(V(.242f*i,.33f,-1.382f),V(.131f,.592f,.083f),0x312f2e);
            steel.Box(V(.516f*i,.686f,-1.35f),V(.041f,1.082f,.05f),0x313533);
            steel.Box(V(0,.38f+i*.192f,-1.374f),V(1.122f,.105f,.068f),0x262727);
            for(int j=0;j<2;j++)
                iron.Rod(V(.378f*i,.171f+j*.416f,-1.322f),V(.47f*i,.171f+j*.416f,-1.322f),.078f,0x303131,9);
        }
        for(int i=-3;i<=3;i++)
            steel.Box(V(i*.129f,.924f,-1.349f),V(.029f,.681f,.047f),0x222627);
        iron.Box(V(0,1.26f,-1.35f),V(1.079f,.055f,.051f),0x282829);
        return kit;
    }
}
