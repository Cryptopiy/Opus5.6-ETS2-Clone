using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    static void SideRail(Model m,float z,int i,uint tint)
    {
        float leading=2.803f,trailing=z-2.161f,length=trailing-leading;
        var axis=X*i;
        var deck=m["deck"];var iron=m["tow_iron"];var zinc=m["brushed"];
        var rubber=m["enclosure"];
        float s=(leading+trailing)*.5f;
        float y=.817f;
        // Folding side rails with aluminium channels and galvanised clamps.
        for(int k=0;k<3;k++){
            float a=Lerp(leading+.113f,trailing-.115f,k*.5f);
            var p=V(1.089f*i,y,a);
            deck.Box(p+Y*.037f,V(.061f,.727f,.108f),tint);
            iron.Round(p+Y*.307f,V(.103f,.137f,.178f),.009f,0x535553,2);
            iron.Round(p+Y*.258f,V(.093f,.043f,.114f),.009f,0x424443,2);
            for(int j=-1;j<=1;j+=2){
                var pin=p+Z*(.062f*j)+Y*.321f;
                Rivet(m,pin+axis*.052f,axis,.013f);
                iron.Rod(pin-Z*.052f,pin+Z*.052f,.024f,0x545754,10);
            }
            iron.Beam(p-Y*.239f,p-axis*.449f+Y*.251f,.069f,.043f,0x515352,Z);
            var connection=p-axis*.46f+Y*.258f;
            deck.Box(connection,V(.143f,.111f,.107f),0x333938);
            for(int j=0;j<2;j++){
                var foot=p-Y*(j*.258f);
                iron.Round(foot+axis*.031f,V(.039f,.142f,.134f),.008f,0x4a4b49,2);
                for(int t=-1;t<=1;t+=2)
                    Rivet(m,foot+axis*.107f+Y*(.033f*t),axis,.012f,0x848279);
            }
        }
        for(int j=0;j<2;j++){
            var mid=V(1.166f*i,y-.258f*j,s);
            zinc.Round(mid,V(.057f,.117f,length),.0094f,0x777975,2);
            for(int t=-1;t<=1;t+=2){
                zinc.Round(mid+axis*.028f+Y*(.045f*t),V(.005f,.015f,length-.012f),.002f,0x81817d,1);
                var edge=mid+Z*(length*.5f-.023f)*t;
                rubber.Round(edge,V(.059f,.121f,.056f),.009f,0x303335,3);
                rubber.Round(edge+Z*(.027f*t),V(.046f,.108f,.012f),.004f,0x242623,2);
                if(j==0)Marker(m,edge+axis*.041f-Z*(t*.298f),i);
            }
        }
        // Run brake and indicator looms under the outboard flange.
        for(int q=0;q<2;q++){
            float x=i*(.925f+.06f*q);
            var cord=new Vector3[27];
            for(int k=0;k<cord.Length;k++){
                float u=k/(float)(cord.Length-1);
                float t=Sin(u*PI*4);
                cord[k]=V(x+.016f*Sin(u*Tau*3),1.142f-.015f*q-.044f*t*t,Lerp(2.61f,trailing+.307f,u));
            }
            rubber.Tube(cord,.014f,0x1d1d1d,8);
            for(int k=0;k<5;k++){
                var p=cord[Convert.ToInt32(k*6.5f)];
                zinc.Rod(p-Z*.014f,p+Z*.014f,.02f,0x77756b,12);
                iron.Beam(p,p+Y*.054f,.022f,.023f,0x61635d);
            }
        }
        if(i>0){
            var p=V(1.136f,1.036f,s+.241f);
            deck.Box(p-axis*.046f+Y*.101f,V(.108f,.038f,.342f),tint);
            iron.Rod(p-Z*.179f,p+Z*.179f,.031f,0x515451,13);
            for(int t=-1;t<=1;t+=2){
                var rim=p+Z*(.119f*t);
                zinc.Rod(rim-Z*.006f,rim+Z*.006f,.079f,0x747673,19);
                iron.Round(rim+Y*.026f+Z*(t*.024f),V(.091f,.147f,.021f),.008f,0x515152,2);
                Rivet(m,rim+Z*(t*.053f),t*Z,.021f);
                iron.Round(rim+Z*(t*.022f)+axis*.043f-Y*.039f,V(.098f,.033f,.021f),.008f,0x484742,2);
            }
            for(int t=-12;t<=12;t++)
                zinc.Torus(p+Z*(t*.0088f),Z,.054f,.0051f,0x888680,17,5);
            zinc.Rod(p-Z*.139f-Y*.046f+axis*.084f,p+Z*.139f-Y*.046f+axis*.084f,.007f,0x9c9b8e,10);
        }
    }

    static void Spare(Model m)
    {
        var rubber=m["enclosure"];var steel=m["tow_iron"];var zinc=m["brushed"];
        var hub=V(0,.691f,3.719f);
        rubber.Lathe(hub,Y,[(-.126f,.277f),(-.157f,.326f),(-.164f,.415f),(-.142f,.488f),
            (-.123f,.507f),(-.107f,.511f),(.114f,.511f),(.139f,.505f),(.163f,.456f),(.16f,.302f),
            (.116f,.281f),(-.126f,.277f)],0x292a2b,54);
        const int steps=48;
        for(int i=0;i<steps;i++){
            float t=Tau*i/steps;
            for(int j=-2;j<=2;j++){
                var b=RY(t+(j%2)*.034f);
                rubber.Box(hub+b.Z*.51f+Y*(.054f*j),V(.061f,.047f,.012f),0x2d2e2f,b);
            }
        }
        zinc.Lathe(hub,Y,[(-.162f,.28f),(-.164f,.293f),(-.151f,.302f),(.128f,.301f),
            (.158f,.293f),(.159f,.279f),(.132f,.269f),(-.021f,.259f),(-.033f,.212f),(-.022f,.114f),
            (-.003f,.105f),(.036f,.105f)],0x8e8d85,39);
        foreach(int i in new[]{-1,1}){
            var rail=V(.25f*i,.505f,hub.Z);
            steel.Round(rail,V(.055f,.044f,.985f),.007f,0x414341,2);
            for(int j=-1;j<=1;j+=2){
                var end=rail+Z*(.492f*j);
                var hanger=end+V(.327f*i,.471f,.019f*j);
                steel.Beam(end,hanger,.051f,.042f,0x424542,Z);
                steel.Round(hanger,V(.121f,.086f,.093f),.01f,0x353933,2);
                Rivet(m,end+Z*(.024f*j),Z*j,.016f);
                Rivet(m,hanger+X*(.06f*i),X*i,.013f);
            }
        }
    }
}
