using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    // One return per tension buckle. Wide changes in radius span several bays,
    // small creases meet the plate at the bottom of each belt.
    void Pleats(int sign,float begin,float floor,float length,float h)
    {
        const int bays=23;
        int n=far?1:bays*(close?6:2), m=close?8:far?1:3;
        float z0=begin+.078f,step=(length-.168f)/bays;
        float sag(float t,float v){
            float phi=t*Tau;
            float puff=Sin(v*PI);
            float stripe=Cos(phi*.269f+.12f*v)*.514f+Sin(phi*.536f-.316f*v)*.401f;
            float wrinkle=Cos(phi*(1+.013f*v)-PI)*(.43f+.57f*Cos(v*7.54f));
            float pull=Cos(phi*1.989f+.209f*Sin(t)+v*9.36f)*Exp(-v*5.73f);
            return .034f+.014f*stripe*puff+.012f*wrinkle+.0095f*pull;
        }
        var cloth=Vinyl;
        for(int u=0;u<=n;u++){
            float t=bays*u/(float)n;
            for(int j=0;j<=m;j++){
                float s=j/(float)m,v=s*s*(1.71f-.71f*s);
                float z=z0+t*step;
                float y=floor+.046f+v*(h-.109f);
                float x=W-sag(t,v);
                float dz=(sag(t+.001f,v)-sag(t-.001f,v))/(.002f*step);
                float dy=(sag(t,v+.001f)-sag(t,v-.001f))/(.002f*(h-.109f));
                var normal=far?X*sign:V(sign,dy,dz).Normalized();
                int a=cloth.Vert(V(sign*x,y,z),normal,new(z,v),White);
                if(u>0&&j>0)cloth.SmartGrid(a-m-2,a-m-1,a,a-1);
            }
        }
        if(far)return;
        Gasket.Box(V((W-.029f)*sign,floor+.117f,(begin+E)*.5f),V(.038f,.032f,length-.081f),0x212327);
        Trim.Box(V((W-.022f)*sign,H-.113f,(begin+E)*.5f),V(.033f,.056f,length-.092f),0x535553);
        for(int j=0;j<bays;j++){
            float z=z0+(j+.5f)*step;
            var outer=X*sign;
            var pin=V((W+.012f)*sign,floor+.178f,z);
            Gasket.Box(pin-outer*.028f,V(.049f,.312f,.072f),0x222326);
            var tilt=RZ(-.126f*sign);
            Alloy.Box(pin+outer*.008f,V(.026f,.147f,.079f),0x8c9092,tilt);
            if(close){
                var lower=pin-Y*.139f;
                Gasket.Box(pin+outer*.022f+Y*.006f,V(.015f,.074f,.046f),0x343636,tilt);
                Trim.Rod(pin+Y*.067f-Z*.051f,pin+Y*.067f+Z*.051f,.012f,0x939597,7);
                Alloy.Tube([pin-Y*.064f-Z*.033f,lower-Z*.033f,lower-Y*.018f,
                    lower+Z*.033f,pin-Y*.064f+Z*.033f],.006f,0x8e9193,5);
                Gasket.Box(pin+Y*.171f-outer*.019f,V(.041f,.079f,.111f),0x494442);
                Alloy.Rod(pin+Y*.165f,pin+Y*.165f+outer*.008f,.0095f,0x9e9d92,6);
            }
        }
    }

    void Fluting(int sign,float begin,float floor,float length,float h)
    {
        float z0=begin+.105f;
        const int count=42;
        float step=(length-.249f)/count;
        float last=z0, offset=.059f;
        void Strip(float z,float pressed){
            var a=V(sign*(W-offset),floor+.068f,last);
            var b=V(sign*(W-pressed),floor+.068f,z);
            var n=V(sign*(z-last),0,pressed-offset).Normalized();
            PaintedSteel.Quad(a,b,b+Y*(h-.146f),a+Y*(h-.146f),0x384f66,n);
            if(close){
                var c=V(sign*(W-.018f),a.Y-.023f,last);
                var d=V(sign*(W-.018f),b.Y-.023f,z);
                PaintedSteel.Quad(a,b,d,c,0x414f5d,Y);
                var rise=Y*(h-.146f);
                PaintedSteel.Quad(a+rise,b+rise,d+rise+Y*.049f,c+rise+Y*.049f,0x313e4e,-Y);
            }
            last=z;offset=pressed;
        }
        if(far){Strip(z0+step*count,.059f);return;}
        for(int j=0;j<count;j++){
            Strip(z0+(j+.343f)*step,.059f);
            Strip(z0+(j+.489f)*step,.015f);
            Strip(z0+(j+.854f)*step,.015f);
            Strip(z0+(j+1)*step,.059f);
        }
        for(int i=0;i<2;i++){
            int top=i==1?1:-1;
            var beam=V((W-.047f)*sign,top>0?H-.037f:floor+.027f,(begin+E)*.5f);
            Trim.Box(beam,V(.097f,.094f,length-.147f),0x3e4c59);
        }
        if(close){
            for(int k=0;k<8;k++){
                var site=V((W-.109f)*sign,floor-.067f,begin+.293f+(length-.632f)*k/7);
                Trim.Box(site,V(.184f,.129f,.126f),0x443d39);
                DoorMetal.Rod(site,site+X*.153f*sign,.036f,0x7d4630,8);
            }
        }
    }

    void RoadGuards(int sign,float start,float floor)
    {
        float a=LocalVan?start+.162f:2.616f;
        float b=LocalVan?B-R-.244f:A-R-.196f;
        float x=(W-.121f)*sign;
        float gap=b-a;
        float z=(b+a)*.5f;
        uint tint=Seabox?0x85352au:0xa2a3a2u;
        var rail=Seabox?DoorMetal:Alloy;
        if(!Chilled){
            for(int j=0;j<2;j++){
                var bar=V(x,.464f+j*.296f,z);
                rail.Box(bar,V(.078f,.127f,gap),tint);
                if(far)continue;
                Trim.Box(V(x*.931f,.75f,j==0?a+.27f:b-.237f),V(.089f,.781f,.092f),0x353639);
                if(close)for(int k=-1;k<=1;k+=2){
                    Trim.Box(bar+Z*k*(gap*.5f-.031f),V(.089f,.131f,.074f),0x292c2d);
                    Trim.Box(bar+X*(sign*.041f)+Y*k*.044f,V(.007f,.007f,gap-.102f),Seabox?0x673b35u:0x848786u);
                    for(int l=-1;l<=1;l+=2){
                        var bolt=bar+Z*k*(gap*.5f-.246f)+Y*.022f*l;
                        Trim.Rod(bolt+X*sign*.039f,bolt+X*sign*.048f,.011f,0x5b5e5e,6);
                    }
                }
            }
        }
        if(far)return;
        if(Chilled){
            // Four flush brushed covers, two latches on each.
            var centre=V(sign*(W-.328f),.695f,z);
            Trim.Box(centre,V(.573f,.686f,gap),0x35383b);
            for(int j=0;j<4;j++){
                var corner=centre+V(sign*.286f,.02f,(j-1.5f)*gap*.25f);
                DoorMetal.Round(corner,V(.057f,.601f,gap*.25f-.019f),.021f,0xb7b8b2,Fillet);
                if(close)for(int k=-1;k<=1;k+=2){
                    var lockpt=corner+V(sign*.033f,.133f,gap*.084f*k);
                    Trim.Round(lockpt,V(.024f,.115f,.071f),.009f,0x343839,2);
                    Alloy.Box(lockpt+X*.013f*sign,V(.012f,.056f,.048f),0x919395);
                }
            }
            Shell.Box(centre+V(sign*.318f,-.245f,0),V(.027f,.137f,gap),0xdcded9);
            Shell.Box(centre+V(sign*.316f,.078f,0),V(.024f,.033f,gap),0xcacbc6);
        }else if(!LocalVan){
            Trim.Box(V(x*.733f,.749f,b-.981f),V(.504f,.51f,1.426f),0x343738);
            if(close){
                Gasket.Rod(V(0,.492f,b-2.891f),V(0,.798f,b-2.891f),.485f,0x212327,20);
                Trim.Rod(V(0,.484f,b-2.891f),V(0,.519f,b-2.891f),.237f,0x6c7072,16);
            }
        }
        if(Seabox)return;
        var end=V(sign*(W-.253f),.758f,E-(LocalVan?.804f:.774f));
        Gasket.Round(end,V(.457f,.498f,.858f),.062f,0x212527,Fillet);
        Trim.Round(end+X*sign*.215f,V(.037f,.449f,.781f),.017f,Chilled?0xb5b7b1u:0x404346u,Fillet);
        if(close)for(int j=-1;j<=1;j+=2){
            var handle=end+V(sign*.234f,.082f,j*.236f);
            Gasket.Box(handle,V(.024f,.09f,.071f),0x181c1e);
            Alloy.Box(handle+X*.014f*sign,V(.015f,.038f,.061f),0x93958f);
        }
    }

    void CoolingUnit()
    {
        var mount=V(0,3.257f,F-.21f);
        Trim.Round(mount+Z*.197f,V(1.992f,1.471f,.188f),.092f,0xa0a5a8,Fillet);
        Shell.Round(mount,V(1.968f,1.338f,.462f),.178f,0xdedfdc,close?5:2);
        var grille=mount+V(0,.104f,-.218f);
        Gasket.Round(grille,V(1.574f,.811f,.118f),.051f,0x272c2f,Fillet);
        if(far)return;
        for(int j=-3;j<=3;j++)
            Shell.Box(grille+V(0,j*.109f,-.071f),V(1.579f,.023f,.039f),0xbfc4c1);
        for(int j=-1;j<=1;j++)Alloy.Box(grille+V(j*.448f,0,-.076f),V(.019f,.812f,.047f),0xa3a5a2);
        Consign(14,mount+V(0,-.438f,-.246f),-X*.485f,Y*.085f);
        if(!close)return;
        var pipe=V(.714f,2.669f,F-.121f);
        Trim.Tube([pipe,pipe-Y*.247f,pipe-Y*.291f-X*.063f,pipe-Y*.793f-X*.198f],.029f,0x454749,9);
        for(int j=-1;j<=1;j+=2){
            var vent=mount+X*j*.988f;
            for(int k=-4;k<=4;k++)
                Trim.Box(vent+Y*k*.043f,V(.009f,.018f,.191f),0x64686b);
        }
    }
}
