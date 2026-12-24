using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

public static partial class Port
{
    internal static Model LiftTruck()
    {
        Model kit=new();
        var body=kit["signal"];var steel=kit["steel"];var iron=kit["iron"];
        var tyre=kit["rubber"];var rubber=kit["black"];var vent=kit["galva"];
        const uint straw=0xebad2b,gunmetal=0x323838,carbon=0x1e2224;
        iron.Box(V(0,.325f,.005f),V(.877f,.379f,2.387f),gunmetal);
        iron.Round(V(0,.296f,1.076f),V(1.194f,.302f,.562f),.087f,gunmetal);
        body.Round(V(0,.602f,.127f),V(1.141f,.248f,2.436f),.056f,straw);
        body.Round(V(0,.82f,.86f),V(1.186f,.528f,.996f),.105f,straw,3);
        body.Round(V(0,.732f,.362f),V(1.18f,.461f,.58f),.066f,straw);
        body.Round(V(0,.379f,.122f),V(1.124f,.48f,.683f),.048f,straw);
        iron.Round(V(0,.947f,.937f),V(1.112f,.337f,.742f),.107f,0x646560);
        iron.Round(V(0,1.11f,1.02f),V(1.14f,.113f,.582f),.049f,gunmetal);
        vent.Box(V(0,.586f,1.352f),V(.632f,.282f,.029f),carbon);
        for(int i=0;i<8;i++)
            steel.Box(V(0,.461f+i*.035f,1.371f),V(.588f,.012f,.02f),0x6a6b60);
        body.Box(V(0,.872f,1.349f),V(.859f,.188f,.024f),straw);
        iron.Round(V(0,.604f,-.51f),V(1.073f,.093f,.918f),.019f,carbon);
        tyre.Round(V(0,.99f,.062f),V(.604f,.119f,.516f),.038f,0x212429);
        rubber.Round(V(0,1.059f,-.023f),V(.542f,.116f,.491f),.033f,0x252629);
        tyre.Round(V(0,1.341f,.191f),V(.565f,.617f,.157f),.066f,0x242523,3,RX(.166f));
        tyre.Round(V(0,1.68f,.272f),V(.331f,.167f,.154f),.055f,0x202221);
        for(int side=-1;side<=1;side+=2){
            float x=.517f*side;
            var anch=V(x,.071f,.0f);
            var foot=V(x,.854f,-.872f);
            var post=V(x,2.166f,-.593f);
            var pillar=V(x,2.17f,.619f);
            var stump=V(x,1.047f,.626f);
            iron.Beam(foot,post,.074f,.079f,gunmetal);
            iron.Beam(post,pillar,.114f,.136f,gunmetal);
            iron.Beam(pillar,stump,.139f,.096f,gunmetal);
            body.Round(foot+V(0,-.077f,.072f),V(.252f,.198f,.763f),.045f,straw,2);
            iron.Box(V(x,.914f,.807f),V(.173f,.353f,.631f),0x505150);
            for(int j=0;j<7;j++){
                var cover=V(side*.612f,.807f+j*.036f,.774f);
                rubber.Box(cover,V(.008f,.019f,.252f),0x171b1c);
            }
            var hand=V(.597f*side,1.22f,-.761f);
            iron.Tube([hand,hand+V(.086f*side,.019f,0),hand+V(.106f*side,.392f,.078f),hand+V(-.034f*side,.41f,.085f)],.016f,0x51534e,7);
            iron.Beam(anch+Y*.211f,anch+Y*.786f,.14f,.361f,0x383c3b);
            for(int j=0;j<2;j++){
                var step=V(side*.594f,.34f+.212f*j,-.078f);
                steel.Box(step,V(.161f,.036f,.416f),0x6e706d);
                for(int l=-3;l<=3;l++)rubber.Box(step+V(0,.023f,l*.051f),V(.142f,.011f,.027f),0x292b29);
            }
            var lamp=post+V(-.127f*side,-.118f,-.035f);
            iron.Round(lamp,V(.249f,.151f,.134f),.028f,0x242629,1);
            kit["white"].Round(lamp-Z*.061f,V(.197f,.109f,.034f),.014f,0xffe6c6,1);
            kit["red"].Box(pillar+V(-.077f*side,.038f,.073f),V(.156f,.057f,.072f),0xed2f17);
            var glass=post+V(.131f*side,-.215f,.035f);
            iron.Rod(post,glass,.018f,carbon,8);
            iron.Round(glass,V(.119f,.163f,.064f),.029f,carbon,1);
            vent.Round(glass+Z*.032f,V(.101f,.154f,.023f),.011f,0x8e9da8,1,RY(-.149f*side));
        }
        iron.Box(V(0,2.21f,-.602f),V(1.134f,.104f,.176f),gunmetal);
        iron.Box(V(0,2.21f,.631f),V(1.134f,.104f,.166f),gunmetal);
        for(int k=-3;k<=3;k++)iron.Box(V(k*.134f,2.179f,.031f),V(.061f,.063f,1.242f),gunmetal);
        rubber.Rod(V(.412f,2.235f,.62f),V(.412f,2.326f,.62f),.086f,carbon,10);
        kit["marker"].Rod(V(.412f,2.3f,.62f),V(.412f,2.445f,.62f),.079f,0xff8c0f,14,true,.052f);
        Label(kit,10,V(0,.861f,1.373f),X*.684f,Y*.186f);
        var pivot=V(0,1.412f,-.516f);
        steel.Rod(V(0,.79f,-.713f),pivot,.047f,gunmetal,12);
        var top=V(0,.93f,.369f).Normalized();
        iron.Rod(pivot-top*.069f,pivot+top*.031f,.076f,carbon,12);
        rubber.Torus(pivot,top,.185f,.017f,carbon,23,7);
        for(int i=-1;i<=1;i++)rubber.Beam(pivot,pivot+RY(2.0944f*i).X*.185f,.037f,.024f,carbon);
        for(int i=0;i<3;i++){
            var a=V(.241f+i*.058f,.907f,-.39f);
            iron.Rod(a,a+V(0,.309f,-.086f),.009f,0x919896,7);
            rubber.Ellipsoid(a+V(0,.327f,-.087f),V(.023f,.047f,.029f),0x252729,9,6);
        }
        kit["fleetAO"].Rect(V(0,.022f,.04f),X*1.76f,-Z*3.23f,0xbfbfbf,Y);
        return kit;
    }
}
