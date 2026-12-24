using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

public static partial class Rasthof
{
    static Model Shop()
    {
        Model kit=new();
        var trim=kit["enamel"];var wood=kit["oak"];var light=kit["room"];
        var table=kit["planks"];var metal=kit["black"];var glass=kit["glass"];
        var stone=kit["form"];
        const uint grey=0x323736;
        stone.Box(V(0,-.479f,-4.43f),V(24.34f,1.63f,19.718f),0xb3ada2,default,1.766f);
        table.Box(V(0,.343f,2.978f),V(23.86f,.093f,4.832f),0xd6ac8b,default,1.98f);
        stone.Box(V(0,2.36f,-12.07f),V(22.84f,4.54f,.269f),0xb7af9c,default,2.313f);
        wood.Box(V(0,2.014f,-11.871f),V(22.85f,3.825f,.124f),0xc4845c,default,1.87f);
        for(int i=-1;i<=1;i+=2){
            wood.Box(V(i*11.229f,2.417f,-6.018f),V(.31f,4.2f,12.524f),0xb48048,default,1.83f);
            metal.Box(V(i*10.91f,2.416f,-6.017f),V(.363f,4.22f,12.316f),0x43332a);
        }
        trim.Box(V(0,4.56f,-5.976f),V(23.34f,1.166f,13.053f),grey);
        trim.Box(V(0,5.19f,-5.976f),V(23.401f,.156f,13.122f),0x181b1c);
        for(int j=0;j<3;j++)
            trim.Box(V(0,4.216f+j*.298f,.549f),V(23.377f,.041f,.062f),0x4f5656);
        Label(kit,2,V(0,4.561f,.624f),X*6.568f,Y*1.775f);
        trim.Box(V(-6.144f,5.379f,-6.06f),V(4.671f,1.016f,2.474f),0x85898a);
        for(int j=-1;j<=1;j++){
            var vent=V(-6.144f+j*1.38f,5.916f,-6.05f);
            metal.Rod(vent,vent+Y*.23f,.549f,0x353934,12);
            trim.Torus(vent+Y*.231f,Y,.541f,.043f,0x8a8a82);
        }
        for(int i=-6;i<=6;i++){
            int n=i+6;
            float x=i*1.69f;
            trim.Box(V(x,2.144f,0),V(.124f,3.81f,.349f),grey);
            if(n%4==0||n==10){
                for(int k=-3;k<=3;k++)wood.Box(V(x+k*.139f,2.103f,.137f),V(.128f,3.801f,.39f),0xd4a785,default,1.64f);
                metal.Box(V(x,2.806f,.385f),V(.308f,.476f,.273f),0x25231f);
                light.Box(V(x,2.569f,.392f),V(.202f,.043f,.241f),0xffcf87);
                light.Box(V(x,3.032f,.392f),V(.226f,.034f,.231f),0xffdfae);
            }
            if(i<6){
                glass.Rect(V(x+.85f,2.171f,.016f),X*1.658f,-Y*3.661f,0x263936,Z);
                trim.Box(V(x+.85f,.448f,0),V(1.728f,.198f,.224f),grey);
                trim.Box(V(x+.85f,3.414f,0),V(1.728f,.143f,.217f),grey);
            }
            if(i==-2){
                for(int j=0;j<2;j++){
                    var a=V(x+.69f+j*.269f,1.695f,.231f);
                    trim.Rod(a-Y*.471f,a+Y*.471f,.028f,0xb6b8af,9);
                    trim.Box(V(x+.515f+j*.685f,1.928f,.086f),V(.045f,3.051f,.069f),0x242526);
                }
            }
        }
        wood.Box(V(0,3.951f,.057f),V(22.73f,.318f,.552f),0xc89268,default,1.833f);
        // Lit interior with counter, menu and pendant lamps visible through recessed glass.
        table.Box(V(.12f,.982f,-5.202f),V(14.035f,1.338f,1.844f),0xaa8063,default,2.294f);
        metal.Box(V(.12f,1.697f,-5.202f),V(14.273f,.149f,1.934f),grey);
        Label(kit,3,V(-.775f,2.574f,-11.681f),X*4.477f,Y*1.907f);
        for(int i=0;i<8;i++){
            float x=(i-3.5f)*2.354f;
            var spot=V(x,2.812f,-2.163f);
            metal.Rod(spot,spot+Y*1.356f,.017f,0x1d1c1c,5);
            trim.Rod(spot,spot+Y*.26f,.247f,0x47372c,13,true,.11f);
            light.Ellipsoid(spot,V(.194f,.096f,.194f),0xffbd63,9,5);
            trim.Box(V(x,1.118f,-8.76f),V(1.117f,1.54f,1.199f),0x564f42);
        }
        return kit;
    }
    static Model Patio()
    {
        Model m=new();
        var iron=m["black"];var top=m["cloth"];
        var wood=m["oak"];var deck=m["planks"];
        const uint grey=0x393834;
        iron.Rod(default,Y*3.113f,.038f,0x93806a,9);
        iron.Rod(default,Y*.131f,.247f,grey,11);
        wood.Rod(Y*.779f,Y*.842f,.683f,0xaf8056,21,true,.683f,1.37f);
        var peak=Y*3.134f;
        for(int j=0;j<10;j++){
            var a=Heading(Tau*j/10)*1.61f+Y*2.569f;
            var b=Heading(Tau*(j+1)/10)*1.61f+Y*2.569f;
            top.FlatTri(a,b,peak,0xefe1c0,Y);top.FlatTri(a,b,peak-Y*.019f,0xd3c09d,-Y);
            top.Quad(a,b,b-Y*.084f,a-Y*.084f,0xd0b896,Flat(a+b).Normalized());
            iron.Rod(peak-Y*.093f,a-Y*.039f,.016f,0x4d483e,5);
            iron.Rod(Y*2.334f,peak.Lerp(a,.47f),.015f,0x5c5142,5);
        }
        for(int j=0;j<4;j++){
            Basis frame=RY(j*PI*.5f+.31f);
            Vector3 foot=frame.Z*1.049f;
            var seat=foot+Y*.45f;
            deck.Box(seat,V(.484f,.05f,.487f),0xa87953,frame,.95f);
            for(int i=0;i<3;i++)
                deck.Box(seat+frame.Z*(.214f+.02f*i)+Y*(.266f+.082f*i),V(.468f,.069f,.043f),0xab855e,frame,1.27f);
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){
                var pos=foot+frame.X*.211f*x+frame.Z*.211f*z;
                iron.Rod(pos,pos+Y*(z>0?.941f:.45f)+frame.Z*(z>0?.036f:0),.023f,grey,6);
            }
        }
        return m;
    }
}
