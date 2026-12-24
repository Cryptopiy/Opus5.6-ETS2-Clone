using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class Port
{
    static void AccessSteps(Model m,Model fine,int d)
    {
        var main=m["foundry"];var latch=fine["iron"];var mesh=fine["gunmetal"];
        var axis=X*d;
        // Six steps rising to the operator's platform, with punched tread plates.
        for(int i=0;i<6;i++){
            var mid=V(2.011f*d,.376f+i*.316f,-.076f+i*.279f);
            main.Box(mid,V(.451f,.052f,.318f),0x6a665b);
            mesh.Box(mid-Z*.166f,V(.456f,.068f,.026f),0x9d8e6e);
            for(int j=-4;j<=4;j++)latch.Box(mid+V(.041f*j,.03f,0),V(.019f,.011f,.25f),0x39362f);
        }
        var a=V(d*2.174f,.381f,-.21f);var b=V(d*2.174f,2.037f,1.311f);
        main.Beam(a,b,.096f,.111f,Ochre,Y);
        var hand=a+Y*.856f;var top=b+Y*.914f;
        main.Tube([a,hand-Y*.076f,hand,hand+V(0,.098f,.061f),top,top+Z*.997f,top+Z*1.044f-Y*.067f,b+Z*1.044f],.037f,Ochre,8);
        var midA=a.Lerp(b,.58f);
        main.Rod(midA,midA+Y*.947f,.037f,Ochre,7);
        main.Box(V(1.663f*d,2.134f,2.111f),V(1.03f,.167f,1.472f),Graphite);
        var rail=V(2.054f*d,2.216f,2.343f);
        main.Tube([rail,rail+Y*.852f,rail+V(-.048f*d,.897f,.104f),rail+V(-.062f*d,.902f,.581f),rail+V(-.161f*d,.912f,.673f),rail+V(-.831f*d,.912f,.674f)],.039f,Ochre,8);
        main.Box(rail+V(-.063f*d,.072f,.317f),V(.066f,.161f,.682f),Ochre);
        for(int j=0;j<3;j++){
            var bracket=rail+V(-.116f*d-.29f*d*j,.185f,.65f);
            main.Rod(bracket-Y*.242f,bracket+Y*.734f,.036f,Ochre,7);
        }
        foreach(var basePin in new[]{a,b,midA}){
            mesh.Box(basePin,V(.076f,.141f,.112f),0x7d5535);
            latch.Rod(basePin-axis*.037f,basePin+axis*.066f,.035f,0x382d21,6);
        }
    }

    static void ReachCab(Model m,Model fine)
    {
        var posts=m["foundry"];var glass=m["clerestory"];var lamps=m["street_lamp"];
        var seals=fine["rubber"];var guard=fine["lead"];var trim=fine["iron"];var silver=fine["steel"];
        var centre=V(0,0,1.931f);
        var bottom=centre+Y*2.823f;
        var top=centre+Y*4.239f;
        // Unequal fore and aft rake for visibility of the spreader head.
        posts.Round(centre+Y*2.417f,V(2.671f,.541f,2.138f),.083f,Graphite);
        posts.Round(centre+Y*2.669f,V(2.623f,.326f,2.058f),.081f,0x625e55,2);
        posts.Round(centre+Y*4.309f,V(2.369f,.166f,1.846f),.054f,Graphite,2);
        posts.Round(centre+Y*4.417f,V(1.691f,.104f,1.361f),.044f,Ash,2);
        Vector3 Lower(int u,int z)=>bottom+V(1.281f*u,0,z*1.011f);
        Vector3 Upper(int u,int z)=>top+V(1.083f*u,0,z*.844f);
        void Window(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n){
            glass.Quad(a,b,c,d,0x8db5a8,n);
            posts.Beam(a,b,.092f,.093f,0x272b2c,Y);
            posts.Beam(c,d,.092f,.097f,0x282c2e,Y);
            var p=a.Lerp(b,.467f);var q=d.Lerp(c,.467f);
            guard.Beam(p,q,.064f,.051f,0x3e403f,n);
            trim.Beam(a+n*.056f,b+n*.056f,.039f,.026f,0x20201f,Y);
        }
        for(int i=-1;i<=1;i+=2){
            var n=X*i;
            Window(Lower(i,-1),Lower(i,1),Upper(i,1),Upper(i,-1),n);
            Window(Lower(-1,i),Lower(1,i),Upper(1,i),Upper(-1,i),Z*i);
            for(int k=-1;k<=1;k+=2){
                var post=Lower(i,k);var cap=Upper(i,k);
                posts.Beam(post,cap,.119f,.137f,0x2a2a27,Z);
                seals.Rod(post+V(i*.041f,0,k*.041f),cap+V(i*.041f,0,k*.041f),.031f,0x181a1a,7);
                var heel=cap+V(.176f*i,.098f,.094f*k);
                guard.Rod(cap,heel,.046f,0x2d2b28,7);
                posts.Round(heel,V(.284f,.211f,.202f),.034f,Graphite,2);
                lamps.Box(heel+Z*(.107f*k),V(.209f,.133f,.028f),0xffe6c1);
                Glare.Sprite(m["glare"],heel+Z*(.143f*k),Z*k,.931f,0xffdb94,-12);
                for(int l=-2;l<=2;l++)guard.Rod(heel+V(.046f*l,-.073f,.124f*k),heel+V(.046f*l,.073f,.124f*k),.0051f,0x6f6556,5);
            }
            var eye=Lower(i,-1);
            var mirror=eye+V(i*.393f,1.03f,-.136f);
            guard.Tube([Upper(i,-1)-Y*.14f,mirror+Y*.211f-X*(.08f*i),mirror+Y*.168f,mirror-Y*.076f],.027f,0x413c39,7);
            posts.Round(mirror,V(.262f,.423f,.097f),.042f,Graphite);
            silver.Round(mirror+Z*.058f,V(.223f,.382f,.022f),.015f,0x777e81);
            var arm=Lower(i,-1)+X*(-i*.522f)-Z*.064f;
            var wiper=arm+V(-.147f*i,.723f,.091f);
            trim.Rod(arm-Y*.069f,wiper,.019f,0x25231f,8);
            var blade=V(-.177f*i,1,.118f);
            seals.Rod(wiper-blade*.476f,wiper+blade*.49f,.023f,0x1e1e1e,6);
            trim.Rod(eye+V(.061f*i,.1f,.711f),eye+V(.062f*i,.127f,.914f),.018f,0x363330,7);
        }
        var beacon=V(-.787f,4.52f,2.411f);
        posts.Rod(beacon-Y*.097f,beacon+Y*.059f,.162f,0x3e3a32,12);
        m["marker"].Rod(beacon+Y*.044f,beacon+Y*.221f,.133f,0xf39622,13,true,.11f);
        m["marker"].Ellipsoid(beacon+Y*.219f,V(.114f,.049f,.114f),0xfeb122,12,6);
        trim.Rod(V(.521f,4.312f,2.446f),V(.418f,5.121f,2.479f),.014f,0x242424,6,true,.006f);
        // Suspended chair, head support, selector console and steering spinner.
        var seat=DriverChair+Y*.888f;
        trim.Rod(seat-Y*.341f,seat-Y*.061f,.126f,0x444444,10);
        trim.Box(seat-Y*.236f,V(.729f,.061f,.561f),0x242527);
        seals.Round(seat,V(.653f,.186f,.523f),.082f,0x282825,2);
        seals.Round(seat+V(0,.228f,.242f),V(.618f,.694f,.189f),.08f,0x222522,2,RX(.109f));
        seals.Round(seat+V(0,.669f,.294f),V(.37f,.196f,.132f),.061f,0x2d302e,2);
        var wheel=seat+V(.019f,.318f,-.499f);
        var axis=V(0,.809f,.588f).Normalized();
        seals.Torus(wheel,axis,.21f,.021f,0x252522,23,6);
        trim.Rod(wheel-axis*.649f,wheel,.051f,0x333333,12);
        for(int i=0;i<3;i++)trim.Rod(wheel,wheel+X.Rotated(axis,i*Tau/3)*.196f,.018f,0x292a2b,7);
        var controls=seat+V(.496f,.11f,-.331f);
        guard.Round(controls,V(.319f,.166f,.589f),.043f,0x4d4b44,1);
        for(int j=-1;j<=1;j++){
            var p=controls+X*(.099f*j);
            trim.Rod(p,p+Y*.244f,.014f,0x635c51,7);
            fine["flame"].Ellipsoid(p+Y*.279f,V(.039f,.069f,.039f),0xb74722,7,5);
        }
    }
}
