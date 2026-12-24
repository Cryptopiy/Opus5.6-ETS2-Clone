using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;
public sealed partial class Backlot
{
    static void Column(Model m,Vector3 start)
    {
        var coat=m["powdercoat"];var strip=m["steel"];var casting=m["machine"];
        strip.Box(start+Y*.037f,V(.668f,.083f,.704f),0x6a6e6a);
        foreach(int s in new[]{-1,1})foreach(int t in new[]{-1,1}){
            var foot=start+V(.281f*s,.083f,.302f*t);
            casting.Rod(foot,foot+.048f*Y,.034f,0x93918a,6);
        }
        for(int i=0;i<2;i++){
            float y=i==0?.89f:6.23f;
            float size=i==0?1.78f:8.9f;
            uint c=i==0?Deep:Wash;
            coat.Box(start+Y*y,V(.057f,size,.404f),c);
            foreach(int s in new[]{-1,1})coat.Box(start+V(0,y,.196f*s),V(.402f,size,.059f),c);
            for(float b=y-size*.5f+.685f;b<y+size*.5f;b+=1.36f)
                coat.Box(start+Y*b,V(.369f,.034f,.381f),c);
        }
        coat.Box(start+Y*8.789f,V(.518f,.184f,.562f),Wash);
        coat.Box(start+Y*9.953f,V(.518f,.134f,.562f),Wash);
        if(Abs(start.X)>9)return;
        foreach(int sign in new[]{-1,1}){
            var p=start+V(.019f*sign,6.85f,0);
            coat.Beam(p,p+V(2.42f*sign,2.184f,0),.238f,.169f,Wash,Z);
        }
        float t1=Sign(start.X)*.214f;
        var wire=m["rubber"];
        for(int i=0;i<3;i++){
            var p=start+V(t1,.162f,-.076f+i*.052f);
            wire.Rod(p,p+Y*8.632f,.019f,i==0?0x84584bu:0x393d3cu,9);
        }
        for(int j=0;j<7;j++)strip.Box(start+V(t1,1.055f+j*1.133f,0),V(.084f,.028f,.312f),Chrome);
        coat.Round(start+V(0,1.36f,-.302f),V(.36f,.56f,.187f),.021f,0xb7b8ae);
        strip.Box(start+V(0,1.35f,-.399f),V(.301f,.503f,.021f),0xa2a397);
        for(int j=-1;j<2;j++){
            var p=start+V(.079f*j,1.43f,-.412f);
            casting.Rod(p,p-Z*.018f,.031f,0x292a28,12);
            casting.Rod(p,p-Z*.039f,.021f,j<0?Carmine:j>0?0x65943du:Ochre);
        }
        Label(m,7,start+V(0,1.259f,-.413f),-X*.211f);
        Label(m,6,start+V(0,.224f,-.228f),-X*.397f);
    }
    static void Truss(Model m,float z)
    {
        var coat=m["powdercoat"];var steel=m["steel"];var light=m["phosphor"];
        foreach(float y in new[]{8.923f,10.451f}){
            coat.Box(V(0,y,z),V(36.28f,.159f,.099f),Wash);
            for(int s=-1;s<=1;s+=2)coat.Box(V(0,y+.086f*s,z),V(36.31f,.033f,.328f),Wash);
        }
        for(int j=0;j<24;j++){
            float x=-18+j*1.5f;
            var p=V(x,j%2==0?8.923f:10.451f,z);
            var q=V(x+1.5f,j%2!=0?8.923f:10.451f,z);
            coat.Beam(p,q,.123f,.109f,0xd5d6d1,Z);
            coat.Box(p,V(.49f,.335f,.178f),Wash);
            foreach(int i in new[]{-1,1})
                for(int s=-1;s<=1;s+=2){
                    var at=p+X*(.143f*i)+Y*(.115f*s);
                    steel.Rod(at-Z*.121f,at+Z*.121f,.029f,Chrome,6);
                }
        }
        if(z>26)return;
        for(int i=-4;i<=4;i++){
            float x=i*4;
            foreach(int s in new[]{-1,1}){
                float shift=1.42f*s;
                steel.Rod(V(x,8.969f,z+3+shift),V(x,10.66f,z+3+shift),.015f,Anvil,6);
            }
            steel.Box(V(x,8.96f,z+3),V(.39f,.128f,3.98f),0x999890);
            for(int j=-1;j<=1;j++){
                var a=V(x+.113f*j,8.887f,z+3);
                light.Rod(a-Z*1.871f,a+Z*1.871f,.04f,Glare,9);
            }
        }
    }
    partial void BridgeCrane(Model m)
    {
        var coat=m["machine"];var steel=m["steel"];var bare=m["poly"];var chain=m["iron"];
        const float z=10.4f;
        for(int t=-1;t<=1;t+=2){
            var p=V(5.714f*t,7.26f,4.441f);
            coat.Box(p,V(.15f,.386f,47.763f),Anvil);
            for(int k=-1;k<=1;k+=2)
                coat.Box(p+Y*(.196f*k),V(.356f,.048f,47.81f),Anvil);
            coat.Round(V(5.716f*t,7.597f,z),V(.484f,.284f,2.642f),.045f,Ochre);
            coat.Box(V(0,7.644f,z+t*.743f),V(11.367f,.589f,.34f),Ochre);
            for(int j=0;j<11;j++){
                var a=V(j-5,7.641f,z+t*.743f);
                steel.Box(a,V(.047f,.59f,.396f),0x9a6d25);
                if(t<0)coat.Rod(a+Y*.31f,a+Y*1.062f,.022f,Ochre,7);
            }
            for(int j=0;j<2;j++)
                coat.Rod(V(-5.52f,8.238f+.45f*j,z-.743f),V(5.48f,8.238f+.45f*j,z-.743f),.029f,Ochre,8);
        }
        Label(m,5,V(0,7.641f,z-.924f),-X*1.119f);
        var lift=V(3.616f,7.19f,z);
        steel.Round(lift,V(1.569f,.461f,1.619f),.039f,0x414442);
        coat.Round(lift-Y*.274f,V(1.406f,.399f,.989f),.066f,Ochre);
        for(int k=-1;k<=1;k+=2){
            for(int v=-1;v<=1;v+=2){
                var p=lift+V(.235f*k,0,.142f*v);
                bare.Rod(p,p-Y*2.661f,.019f,0x282624,8);
            }
            var wheel=lift+Y*.379f+Z*(.62f*k);
            bare.Rod(wheel-Z*.23f,wheel+Z*.239f,.189f,0x414241,14);
        }
        var hook=lift-2.67f*Y;
        coat.Round(hook,V(.693f,.47f,.4f),.083f,Ochre);
        Label(m,6,hook-Z*.204f,-X*.494f);
        chain.Tube([hook,hook-Y*.28f,hook-Y*.432f,hook+V(.16f,-.572f,0),hook+V(.157f,-.734f,0),hook+V(.077f,-.821f,0),hook+V(-.079f,-.837f,0),hook+V(-.164f,-.767f,0),hook+V(-.213f,-.566f,0)],.048f,Anvil,12,true);
    }
}
