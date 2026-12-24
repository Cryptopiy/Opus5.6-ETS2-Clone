using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public sealed partial class RunningGear
{
    static float Offset(Axle type)=>type switch{Axle.Power=>-.373f,Axle.Semi=>-.148f,_=>-.082f};
    static void Disc(Model art,Axle type,float face,int lod)
    {
        float x=Offset(type);
        var bell=art["ferrous"];var steel=art["rotor"];
        var mark=art["pot"];var seat=art["shine"];
        var c=X*x;
        int n=lod==0?72:40;
        // Hollow ventilation slots around a two-sided machined brake ring.
        const uint grey=0x5c534a;
        bell.Lathe(c,X,[(-.146f,.089f),(-.137f,.106f),(-.109f,.114f),(-.033f,.112f),(-.028f,.123f),
            (-.025f,.143f),(-.021f,.152f),(.014f,.151f),(.023f,.137f),(.038f,.124f),
            (.045f,.111f),(face-x-.057f,.112f),(face-x-.035f,.138f),(face-x-.032f,.159f),
            (face-x-.016f,.159f),(face-x-.011f,.109f)],grey,n);
        var hub=c-X*.082f;
        bell.Rod(hub-X*.011f,hub+X*.017f,.121f,0x484441,37);
        mark.Rod(hub-X*.009f,hub+X*.003f,.122f,0x2d2926,29,false);
        for(int i=-1;i<=1;i+=2){
            var outer=c+X*(.0233f*i);
            var axis=X*i;
            bell.Lathe(c,axis,[(.008f,.139f),(.008f,.214f),(.021f,.215f),
                (.023f,.214f),(.023f,.141f),(.019f,.133f)],0x6a5a4d,n,false);
            steel.Disk(outer,axis,.211f,0xa7a29b,n,.147f);
            if(lod==0)for(int j=0;j<4;j++){
                float r=.147f+.064f*(j/3f);
                steel.Disk(outer+axis*.00008f,axis,r,0x6e6c6b,n,r-.001f);
            }
        }
        mark.Rod(c-X*.011f,c+X*.011f,.148f,0x393631,36,false);
        if(lod==0){
            for(int j=0;j<44;j++){
                var d=Out(Tau*j/44);var e=X.Cross(d);
                bell.Beam(c+d*.15f-e*.01f,c+d*.212f+e*.006f,.012f,.02f,0x514539,X);
            }
            for(int j=0;j<10;j++){
                var d=Out(j*Tau/10);var e=X.Cross(d);
                var a=c+X*.019f+d*.118f;
                var b=X*(face-.044f)+d*.111f;
                bell.Beam(a,b,.032f,.026f,grey,d);
                var pin=c+d*.128f-X*.024f;
                seat.Rod(pin,pin-X*.011f,.0104f,0x8c8275,6);
                mark.Rod(pin-X*.011f,pin-X*.012f,.004f,0x40342e,6);
                if(type==Axle.Power)bell.Beam(a-e*.024f,b-e*.023f,.011f,.017f,grey,d);
            }
        }
    }

    public static float Bracket(Axle type)=>type==Axle.Power?1.237f:type==Axle.Semi?1.718f:1.393f;
    static void Caliper(Model art,Axle type,int lod)
    {
        var cast=art["ferrous"];var black=art["pot"];var bright=art["shine"];
        const uint iron=0x716963;
        float angle=Bracket(type);
        Vector3 u=Out(angle),t=X.Cross(u),c=X*Offset(type);
        var basis=new Basis(X,u,t);
        Vector3 At(float x,float r,float s)=>c+basis*V(x,r,s);
        foreach(int j in new[]{-1,1}){
            var normal=j*X;
            var shoe=At(.038f*j,.186f,0);
            black.Round(shoe,V(.027f,.062f,.172f),.011f,0x282728,2,basis);
            cast.Round(shoe+normal*.019f,V(.018f,.081f,.183f),.008f,0x6d6158,2,basis);
            // Outer cheeks held together by bridges above the rotor.
            var flange=At(.064f*j,.183f,-.004f);
            cast.Round(flange,V(.042f,.091f,.179f),.02f,iron,3,basis);
            for(int k=-1;k<=1;k+=2){
                var p=flange+t*(k*.081f)+u*.012f;
                var q=flange+t*(k*.049f)+u*.05f;
                cast.Beam(p,q,.043f,.053f,iron,X);
                var lug=p-u*.042f;
                cast.Rod(lug-normal*.021f,lug+normal*.028f,.023f,0x5e5954,14);
                bright.Rod(lug+normal*.028f,lug+normal*.039f,.0139f,0x878375,6);
                if(lod==0){
                    var bump=flange+t*(k*.052f)-u*.009f;
                    cast.Rod(bump,bump+normal*.028f,.041f,0x675e55,16);
                    black.Rod(bump+normal*.019f,bump+normal*.023f,.042f,0x373432,16,false);
                }
            }
            var cross=At(0,.229f,.055f*j);
            cast.Round(cross,V(.141f,.033f,.048f),.012f,0x655f59,3,basis);
            if(lod==0){
                cast.Round(cross+u*.013f,V(.09f,.016f,.03f),.005f,0x6d645c,2,basis);
                bright.Rod(cross-t*(j*.024f)+u*.007f,cross+t*(j*.019f)+u*.007f,.0095f,0x86827b,10);
            }
        }
        // Pneumatic actuator on the stationary inboard cheek.
        var servo=At(-.105f,.174f,0);
        cast.Lathe(servo,-X,[(-.044f,.058f),(-.026f,.069f),(.018f,.072f),(.037f,.069f),
            (.066f,.064f),(.077f,.058f),(.084f,.032f),(.085f,.001f)],0x504b47,22);
        black.Rod(servo-X*.031f,servo-X*.019f,.075f,0x302e2a,19,false);
        bright.Rod(servo-X*.027f,servo-X*.023f,.077f,0x89857e,19,false);
        cast.Beam(servo-X*.013f,At(-.119f,.08f,-.072f),.046f,.054f,0x57524c,X);
        var barb=servo-X*.082f;
        bright.Rod(barb,barb-X*.024f,.013f,0x927c60,6);
        if(lod!=0)return;
        black.Tube([barb-X*.022f,barb-X*.04f,barb-X*.054f-t*.024f,
            barb-X*.059f-t*.052f,barb-X*.057f-t*.097f-u*.013f,
            At(-.225f,.114f,-.139f),At(-.196f,.054f,-.124f),At(-.168f,.023f,-.036f)],.011f,0x272728,9);
        for(int j=0;j<12;j++){
            var r=barb-X*.057f-t*(.033f+.0047f*j);
            black.Rod(r,r+t*.0029f,.0127f,0x303030,9,false);
        }
    }
}
