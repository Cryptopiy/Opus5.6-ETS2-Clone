using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;
public sealed partial class Shipping
{
    const uint Teal=0x517f90, Petrol=0x2d6171, Safety=0xe3aa38, Wire=0x303636;
    const float RailZ=9.441f,KneeZ=8.97f,HeadZ=8.139f;
    static Model Gantry(bool close)
    {
        Model kit=new();
        var leg=kit["comb"];var girder=kit["span"];var rail=kit["crane_yellow"];var steel=kit["galva"];var dark=kit["black"];
        const float landside=-27.21f,seaside=-3.21f;
        void SafetyRail(Vector3 a,Vector3 b){
            rail.Beam(a+Y*1.14f,b+Y*1.14f,.065f,.061f,Safety);
            rail.Beam(a+Y*.59f,b+Y*.59f,.052f,.058f,Safety);
            int steps=(int)Ceiling(a.DistanceTo(b)/1.7f);
            for(int j=0;j<=steps;j++)
                rail.Box(a.Lerp(b,j/(float)steps)+Y*.552f,V(.061f,1.091f,.059f),Safety);
        }
        foreach(float x in new[]{landside,seaside}){
            float sign=x==landside?1:-1;
            if(!close){
                girder.Box(V(x,2.426f,0),V(1.318f,1.316f,23.33f),Teal);
                girder.Box(V(x,12.11f,0),V(1.75f,1.647f,19.34f),Petrol);
                girder.Box(V(x,32.197f,0),V(2.88f,2.398f,18.022f),Teal);
            }
            for(int i=-1;i<=1;i+=2){
                float p=RailZ*i;
                var bottom=V(x,.14f,p);var knee=V(x,12.26f,KneeZ*i);
                var heel=V(x,2.26f,p);var head=V(x,32,HeadZ*i);
                if(close){
                    for(int k=0;k<8;k++){
                        var baseP=heel.Lerp(head,.086f+k*.117f);
                        steel.Box(baseP,V(1.977f,.091f,1.881f),0x3c656a);
                        for(int l=-1;l<=1;l+=2)steel.Box(baseP+X*.975f+Z*l*.67f,V(.17f,.18f,.18f),0x7d8480);
                    }
                    var ramp=V(x+sign*2.61f,3.98f,p);
                    leg.Box(ramp,V(3.21f,.226f,2.85f),Petrol);
                    SafetyRail(ramp+X*sign*1.51f-Z*1.32f,ramp+X*sign*1.51f+Z*1.32f);
                    SafetyRail(ramp-X*sign*1.55f+Z*1.31f*i,ramp+X*sign*1.53f+Z*1.31f*i);
                    Port.Label(kit,10,heel+V(-.974f,.731f,0),Z*1.832f,Y*.493f);
                    Port.Label(kit,13,knee+V(-1.166f,1.736f,0),Z*3.51f,Y*1.92f);
                }else{
                    girder.Beam(heel,head,1.78f,1.841f,Teal,X);
                    Traverse(kit,x,p,i);
                    girder.Box(knee,V(2.31f,2.025f,2.04f),Petrol);
                    girder.Beam(knee,head+X*sign*9.65f,.91f,.86f,Teal,Z);
                    girder.Box(heel+Y*.68f,V(1.91f,2.02f,2.402f),Petrol);
                    var source=heel+Y*8.15f+X*sign;
                    kit["street_lamp"].Box(source,V(.74f,.26f,.49f),0xffebc6);
                    Glare.Sprite(kit["glare"],source-Y*.18f,Y,1.81f,0xffdaae,-12);
                    var upper=knee+X*(sign*1.51f)+Z*(i*.574f)+Y*2.83f;
                    girder.Rod(upper-Y*1.98f,upper+Y*.116f,.079f,0x65746d,6);
                    dark.Box(upper+Y*.069f,V(.364f,.287f,.31f),0x6a6d66);
                    kit["street_lamp"].Box(upper-Y*.156f,V(.298f,.24f,.295f),0xffc78d);
                    Glare.Sprite(kit["glare"],upper-Y*.3f,Y,1.59f,0xffac56,-12);
                }
            }
        }
        for(int i=-1;i<=1;i+=2){
            float z=i*4.86f;
            Vector3 a=V(-40.8f,32.13f,z),b=V(44.6f,32.13f,z);
            Vector3 summit=V(-5.79f,55.25f,3.974f*i);
            if(!close){
                girder.Beam(a,b,1.42f,2.98f,Teal);
                leg.Beam(a-Y*1.49f,b-Y*1.49f,1.819f,.191f,Petrol);
                girder.Beam(a+Y*1.46f,b+Y*1.46f,1.73f,.275f,Petrol);
                girder.Beam(V(-3.17f,32.84f,z),summit,1.51f,1.44f,Teal,Z);
                girder.Beam(V(-14.97f,32.36f,z),summit,1.42f,1.18f,Petrol,Z);
                girder.Beam(V(landside,12.16f,KneeZ*i),V(seaside,12.16f,KneeZ*i),1.124f,1.773f,Teal);
                girder.Beam(V(-38.47f,33.64f,z),summit,.721f,.687f,Petrol,Z);
                girder.Beam(V(42.97f,33.65f,z),summit,.75f,.63f,Teal,Z);
                girder.Beam(V(18.52f,33.65f,z),summit,.481f,.492f,Petrol,Z);
                for(float x=-39;x<45;x+=4.5f)
                    girder.Box(V(x,33.28f,0),V(.52f,.37f,9.192f),Petrol);
                leg.Box(summit,V(2.68f,1.64f,1.94f),Teal);
                kit["red"].Box(summit+Y*1.01f,V(.36f,.601f,.461f),0xff3d16);
                Glare.Quay(kit,summit+Y*1.36f,2.38f,0xff2310,-13,.036f);
                for(int l=0;l<=6;l++){
                    var bracket=V(-39.51f+l*13.85f,33.46f,5.51f*i);
                    leg.Rod(bracket,bracket+Y*2.76f,.069f,Petrol,6,true,.049f);
                    var shade=bracket+Y*2.88f+Z*(.617f*i);
                    leg.Rod(bracket+Y*2.57f,shade,.064f,Petrol,6);
                    girder.Box(shade,V(.612f,.24f,.58f),0x3c4651);
                    kit["street_lamp"].Box(shade-Y*.154f,V(.551f,.1f,.493f),0xffcb86);
                    Glare.Quay(kit,shade-Y*.22f,1.629f,0xffad4d,-12,l<3?0:.092f);
                    if(l%2==0){
                        var mount=bracket-Y*3.23f+Z*(i*1.092f);
                        girder.Beam(mount+Y*.114f,mount+Y*.982f,.104f,.109f,0x697077);
                        girder.Beam(mount+Y*.982f,mount+Y*.982f-Z*(1.343f*i),.145f,.139f,0x5c6e75);
                        dark.Box(mount,V(1.364f,.291f,.68f),0x333434);
                        kit["street_lamp"].Box(mount-Y*.159f,V(1.138f,.091f,.612f),0xffe6be);
                        Glare.Sprite(kit["glare"],mount-Y*.23f,Y,2.041f,0xffc167,-12);
                    }
                }
                var tip=b+X*.477f;
                kit["red"].Box(tip,V(.26f,.49f,.342f),0xef4325);
                Glare.Quay(kit,tip+X*.168f,1.31f,0xff3419,-13,.047f);
                continue;
            }
            SafetyRail(a+Y*1.58f+Z*i*.79f,b+Y*1.58f+Z*i*.79f);
            for(int j=0;j<10;j++){
                float s=-39.44f+j*1.691f;
                Vector3 A(float u)=>V(s+u*1.691f,30.734f-Sin(u*PI)*2.114f,z*.84f);
                for(int l=0;l<6;l++)dark.Rod(A(l/6f),A((l+1)/6f),.059f,Wire,6,false);
            }
            for(float x=-40.55f;x<=44.28f;x+=2.04f)
                girder.Box(V(x,32.08f,z),V(.17f,2.905f,1.58f),Teal);
        }
        if(!close){
            girder.Box(V(-5.79f,55.06f,0),V(2.4f,1.17f,8.48f),Petrol);
            leg.Box(V(-38.1f,30.8f,0),V(4.05f,4.34f,9.2f),Teal);
            leg.Box(V(44.17f,32.1f,0),V(.93f,2.89f,10.22f),Teal);
            kit["hallwall"].Box(V(-28.5f,35.81f,0),V(9.835f,4.54f,8.28f),0xe0dbcd);
            girder.Box(V(-28.5f,38.17f,0),V(10.47f,.22f,8.53f),0x687372);
            for(int i=-1;i<=1;i+=2)for(int j=0;j<3;j++)
                kit[j==2?"window":"inlet_window"].Box(V(-26.22f+j*1.027f,36.64f,4.18f*i),V(.911f,.971f,.152f),j==2?0x374652u:0xfbb969u);
            for(int i=-1;i<=1;i+=2){
                Glare.Sprite(kit["glare"],V(-25.73f,36.64f,i*4.29f),Z*i,1.86f,0xffb46a,-14);
                var light=V(-33.71f,36.29f,i*2.72f);
                girder.Box(light,V(.633f,.662f,.725f),0x3a434d);
                kit["street_lamp"].Box(light-X*.327f,V(.135f,.46f,.652f),0xffdfa4);
                Glare.Sprite(kit["glare"],light-X*.47f,-X,2.74f,0xffc17b,-12);
            }
        }else{
            for(int k=0;k<10;k++){
                float height=3.148f+k*3.053f;
                int side=k%2==0?1:-1;
                Vector3 foot=V(landside-1.265f,height,3.78f*side),top=V(landside-1.265f,height+3.053f,-3.78f*side);
                leg.Box(foot,V(2.37f,.145f,2.38f),Teal);
                if(k==9)leg.Box(top,V(2.37f,.145f,2.38f),Teal);
                for(int n=-1;n<=1;n+=2){
                    Vector3 a=foot+X*.768f*n,b=top+X*.768f*n;
                    steel.Beam(a,b,.113f,.229f,Petrol);
                    SafetyRail(a,b);
                }
                for(int n=0;n<16;n++)steel.Box(foot.Lerp(top,n/16f),V(1.59f,.097f,.504f),0x7a8181);
            }
            for(float x=-8.66f;x<=-3.1f;x+=.57f)
                leg.Beam(V(x,56.11f,-4),V(x,56.11f,4),.28f,.23f,Teal);
            FootBridge(kit);
            SafetyRail(V(-8.66f,56.25f,-4.18f),V(-8.66f,56.25f,4.18f));
        }
        return kit;
    }
}
