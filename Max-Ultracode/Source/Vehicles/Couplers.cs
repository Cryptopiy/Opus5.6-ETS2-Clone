using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;

public static partial class VehicleArt
{
    internal static Vector3 AirBar(bool trailer,Body kind)
    {
        if(!trailer)return V(0,1.836f,1.136f);
        float offset=kind switch{
            Body.Curtain=>-1.704f,Body.Tanker=>-1.536f,Body.Container=>-1.428f,_=>-1.466f
        };
        return V(0,kind==Body.Lowbed?1.701f:1.824f,offset);
    }
    internal static Vector3 LinePort(int j,bool trailer,Body body)
    {
        var n=trailer?-Z:Z;
        return AirBar(trailer,body)+n*.116f+X*((j-1)*.224f)+Y*(j==2?-.021f:.011f);
    }
    static void Cocks(Model m,bool rear,Body kind)
    {
        Vector3 p=AirBar(rear,kind),n=rear?-Z:Z;
        var alloy=m["alloy"];var iron=m["tow_iron"];var rib=m["enclosure"];var rubber=m["rubber"];
        if(rear){
            var deck=m["deck"];
            uint hue=kind switch{Body.Lowbed=>0x345264u,Body.Tanker=>0x632624u,Body.Container=>0x38414bu,_=>0x696b6au};
            for(int i=-1;i<=1;i+=2){
                var mount=p+X*(.326f*i)-n*.061f;
                var basePoint=V(mount.X,1.23f,mount.Z);
                deck.Round(mount,V(.061f,.245f,.052f),.009f,hue,2);
                deck.Beam(basePoint,mount,.062f,.052f,hue,X);
                var elbow=basePoint+Y*.114f;
                iron.Beam(mount-Y*.117f,elbow+Z*.107f,.037f,.047f,0x474b4d,X);
                deck.Round(elbow,V(.164f,.088f,.131f),.016f,hue,2);
                for(int k=-1;k<=1;k+=2)Rivet(m,elbow+V(.049f*k,0,-.066f),n,.012f,0x686865);
                deck.Box(mount-Y*.074f+Z*.029f,V(.061f,.034f,.133f),hue);
            }
        }
        iron.Round(p-n*.024f,V(.767f,.208f,.051f),.014f,0x3b4141,3);
        alloy.Round(p-n*.002f,V(.736f,.172f,.014f),.004f,0x777974,2);
        for(int i=-1;i<=1;i+=2){
            for(int k=-1;k<=1;k+=2)Rivet(m,p+V(.349f*i,.069f*k,.005f*n.Z),n,.0073f);
            var grip=p+X*(.377f*i);
            iron.Round(grip,V(.028f,.197f,.047f),.009f,0x494c4d,2);
        }
        for(int line=0;line<3;line++){
            var nozzle=LinePort(line,rear,kind);
            var stem=nozzle-n*.116f;
            uint marking=line==0?0xb0281cu:line==1?0xeabc35u:0x333333u;
            bool plug=line==2;
            rubber.Round(stem+n*.011f,V(.137f,.132f,.021f),.009f,0x222325,2);
            iron.Round(stem+n*.02f,V(.117f,.115f,.028f),.012f,0x515352,2);
            for(int k=-1;k<=1;k+=2){
                for(int q=-1;q<=1;q+=2)
                    Rivet(m,stem+n*.034f+V(k*.045f,q*.043f,0),n,.006f);
            }
            if(plug){
                rib.Lathe(stem,n,[(.033f,.046f),(.047f,.045f),(.058f,.037f),(.088f,.039f),
                    (.095f,.027f),(.102f,.025f),(.122f,.017f),(.124f,.009f)],0x272728,16);
                for(int k=-2;k<=2;k++)
                    rubber.Torus(stem+n*(.073f+k*.006f),n,.038f,.0025f,0x151716,16,5);
                var lid=stem+Y*.043f+n*.062f;
                iron.Round(lid,V(.077f,.012f,.068f),.004f,0x505150,1);
                alloy.Rod(lid-X*.047f-n*.013f,lid+X*.047f-n*.013f,.008f,0x838381,10);
            }else{
                const uint brass=0xb88e55;
                alloy.Lathe(stem,n,[(.03f,.039f),(.038f,.043f),(.048f,.043f),(.05f,.036f),(.063f,.036f),
                    (.067f,.041f),(.075f,.038f),(.077f,.029f)],0x9a988f,19,false);
                rib.Rod(stem+n*.049f,stem+n*.06f,.039f,marking,19);
                alloy.Rod(stem+n*.076f,stem+n*.097f,.026f,brass,6);
                alloy.Lathe(stem,n,[(.097f,.019f),(.102f,.017f),(.114f,.015f),
                    (.117f,.017f),(.12f,.017f),(.12f,.009f)],0xaaa799,15);
                iron.Rod(stem+n*.101f,stem+n*.111f,.018f,0x494947,10);
                var yoke=stem+Y*.032f;
                alloy.Tube([yoke-n*.004f,yoke+n*.031f+Y*.009f,yoke+n*.063f+Y*.011f,
                    yoke+n*.074f,yoke+n*.077f-Y*.017f],.0056f,0xb7b6ac,7);
            }
            var back=stem-Y*.09f-n*.033f;
            rubber.Tube([stem-n*.017f,back,back-Y*.051f,back+V(.035f,-.176f,.027f),back+V(.068f,-.299f,.043f),
                V(.162f+line*.057f,1.201f,stem.Z+.063f)],.014f,0x232527,8);
            iron.Rod(back-Y*.046f,back-Y*.061f,.021f,0x605e55,9);
        }
    }
    public static void TrailerPanel(Model model,Body kind)=>Cocks(model,true,kind);
}
