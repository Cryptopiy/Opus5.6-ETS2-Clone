using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

public static partial class Rasthof
{
    const uint Navy=0x26343e,Gold=0xffac20,Trim=0xdedbc8;
    public static void Register(Materials mats,Instances items)
    {
        var sign=mats.Custom("weg","shop");
        sign.SetShaderParameter("ink",mats.Tex("restarea.png"));
        sign.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        items.Add("canopy",Canopy(),1094);items.Add("pump",Dispenser(),527);
        items.Add("windeck",Shop(),1100);
        items.Add("patio",Patio(),355);items.Add("rates",Rates(),1348);
        items.Add("slabLamp",CarPark(),700);
    }
    public static void Label(Model m,int index,Vector3 p,Vector3 right,Vector3 up)
    {
        var n=right.Cross(up).Normalized();
        m["weg"].Rect(p,right,-up,White,n,.249f,.248f,new(index%4*.25f+.0005f,index/4*.25f+.001f));
    }
    static Model Rates()
    {
        Model kit=new();
        kit["form"].Box(Y*.62f,V(3.043f,3.719f,1.48f),0xc7c0b9,default,1.42f);
        kit["enamel"].Round(Y*7.61f,V(3.1f,11.02f,.989f),.15f,Navy,3);
        kit["plain"].Box(Y*10.91f,V(3.119f,.239f,1.002f),Gold);
        for(int s=-1;s<=1;s+=2){
            Label(kit,1,V(0,12.01f,.502f*s),X*3*s,Y*1.834f);
            for(int j=0;j<3;j++)Label(kit,4+j,V(0,9.779f-1.42f*j,.502f*s),X*2.868f*s,Y*1.426f);
            Label(kit,9,V(0,5.133f,.502f*s),X*2.682f*s,Y*1.481f);
            Label(kit,11,V(0,3.41f,.502f*s),X*2.682f*s,Y*1.42f);
        }
        return kit;
    }
    static Model CarPark()
    {
        Model kit=new();
        var pole=kit["galva"];var lamp=kit["street_lamp"];
        pole.Rod(-Y*.51f,Y*8.46f,.107f,0x737578,9,true,.066f);
        pole.Rod(X*.832f+Y*8.462f,-X*.832f+Y*8.462f,.063f,0x6a6e71,9);
        for(int j=-1;j<=1;j+=2){
            pole.Round(V(.758f*j,8.36f,0),V(.792f,.203f,.493f),.093f,0x626568,2);
            lamp.Box(V(.758f*j,8.227f,0),V(.631f,.096f,.378f),0xffe6c6);
        }
        return kit;
    }
    static Model Canopy()
    {
        Model kit=new();
        var cladding=kit["enamel"];var girder=kit["galva"];var wood=kit["planks"];
        var lights=kit["street_lamp"];
        var eave=Y*6.834f;
        cladding.Round(eave,V(18.14f,1.381f,12.627f),.086f,Navy);
        wood.Box(eave-Y*.713f,V(17.99f,.286f,12.492f),0xe8e5da,default,2.127f);
        cladding.Box(eave-Y*.531f,V(18.17f,.271f,12.642f),Gold);
        cladding.Box(eave+Y*.714f,V(18.189f,.081f,12.676f),0x212926);
        for(int s=-1;s<=1;s+=2){
            girder.Box(V(4.683f*s,3.173f,0),V(.806f,6.113f,1.115f),0xc8c8c0);
            girder.Box(V(4.683f*s,5.961f,0),V(1.158f,.371f,1.47f),0x9c9b99);
            Label(kit,1,eave+Z*(6.336f*s)+Y*.132f-X*s*6.396f,X*4.037f*s,Y*.979f);
            Label(kit,1,eave+X*(9.087f*s)+Y*.132f,-Z*4.014f*s,Y*.967f);
            for(int k=-1;k<=1;k++){
                var bulb=V(6.78f*s,5.97f,4.52f*k);
                lights.Box(bulb,V(.57f,.061f,.981f),0xffefcf);
                if(k!=0)lights.Box(V(1.57f*s,5.97f,4.52f*k),V(.59f,.059f,.981f),0xffefcf);
            }
            kit["slab"].Round(V(4.683f*s,.101f,0),V(1.912f,.447f,10.729f),.162f,0xaea494,3,default,1.42f);
            for(int j=-1;j<=1;j+=2){
                for(int l=-1;l<=1;l+=2){
                    Vector3 pin=V(4.683f*s+.534f*l,0,4.711f*j);
                    cladding.Rod(pin,pin+Y*1.413f,.133f,Gold,12);
                    girder.Rod(pin+Y*.61f,pin+Y*.713f,.138f,Trim,12);
                }
            }
        }
        for(int j=-6;j<=6;j++)
            girder.Box(V(1.378f*j,5.962f,0),V(.068f,.076f,12.506f),0xa4a3a2);
        return kit;
    }
    static Model Dispenser()
    {
        Model m=new();
        var cabinet=m["enamel"];var hose=m["rubber"];var plain=m["plain"];
        cabinet.Round(Y*1.166f,V(1.267f,2.356f,1.062f),.067f,0xcecec7,3);
        cabinet.Box(Y*.186f,V(1.303f,.243f,1.078f),0x494c49);
        cabinet.Box(Y*2.272f,V(1.295f,.263f,1.083f),Navy);
        for(int side=-1;side<=1;side+=2){
            Label(m,7,V(0,2.267f,.549f*side),X*1.193f*side,Y*.226f);
            plain.Box(V(0,1.631f,.521f*side),V(1.069f,.741f,.082f),0x252b2d);
            Label(m,8,V(0,1.717f,.566f*side),X*.758f*side,Y*.424f);
            cabinet.Box(V(0,.82f,.522f*side),V(1.169f,.906f,.103f),0xe0ded2);
            Label(m,0,V(0,.922f,.582f*side),X*.995f*side,Y*.452f);
            for(int i=-1;i<=1;i++){
                var top=V(.63f*side,2.096f,.29f*i);
                var stay=top-Y*.864f;
                plain.Box(stay,V(.206f,.52f,.154f),0x222522);
                var handle=stay+X*side*.084f;
                cabinet.Box(handle,V(.115f,.319f,.098f),i==0?0x316149u:Gold,RZ(-.24f*side));
                hose.Tube([handle-Y*.121f,handle+V(.117f*side,-.844f,-.163f),handle+V(.196f*side,-1.067f,-.143f),
                    handle+V(.34f*side,-1.104f,-.109f),handle+V(.448f*side,-.984f,-.074f),
                    top+V(.278f*side,-.38f,0),top+X*.137f*side,top],.032f,0x212324,7);
            }
        }
        return m;
    }
}
