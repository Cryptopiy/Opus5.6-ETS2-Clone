using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    // Telescoping wind-down leg. Both are linked by the transverse shaft,
    // with a reduction box and a retained crank on the kerb side.
    static void Landing(Model m,bool low,uint tint)
    {
        float width=low?.915f:.788f;
        float z=low?2.387f:2.593f;
        var deck=m["deck"];var iron=m["tow_iron"];var zinc=m["brushed"];
        var rubber=m["enclosure"];var alloy=m["alloy"];
        const uint enamel=0x32383a;
        var centre=V(0,.881f,z);
        iron.Rod(centre-X*width,centre+X*width,.026f,0x4e5051,12);
        foreach(int i in new[]{-1,1}){
            var n=X*i;
            Vector3 p=V(i*width,0,z);
            var tie=p+Y*.628f;
            deck.Beam(tie,tie-n*(width*1.52f)+Y*.479f+Z*.138f,.054f,.055f,tint,Z);
            var knee=p+Y*.703f;
            float offset=low?.32f:.701f;
            deck.Beam(knee,knee+V(-i*(width-.52f),.408f,offset),.066f,.081f,tint);
            deck.Beam(p+Y*1.142f,p+V(-i*.361f,.981f,.022f),.061f,.063f,tint);
            deck.Round(p+Y*1.086f-n*.097f,V(.357f,.178f,.165f),.012f,Tint(tint,.79f),2);
            deck.Round(p+Y*.844f,V(.17f,.639f,.178f),.014f,enamel,2);
            deck.Round(p+Y*.572f,V(.191f,.09f,.211f),.012f,0x36393a,3);
            // Lower stage, foot crown, pivot, base with rolled front and rear lips.
            zinc.Round(p+Y*.47f,V(.137f,.16f,.144f),.008f,0x797767,2);
            deck.Round(p+Y*.413f,V(.191f,.095f,.226f),.011f,0x383c3d,3);
            iron.Round(p+Y*.353f,V(.268f,.034f,.293f),.013f,0x464646,3);
            iron.Round(p+Y*.327f,V(.27f,.023f,.295f),.009f,0x393e3d,2);
            foreach(int k in new[]{-1,1}){
                iron.Round(p+Y*.352f+Z*(.145f*k),V(.269f,.067f,.024f),.009f,0x43433f,2);
                var edge=p+Y*.366f+n*(.101f*k);
                var die=new Die(edge,Z,Y,n*k);
                Vector2[] outline=[new(-.143f,.012f),new(.133f,.012f),new(.125f,.044f),new(.05f,.1f),new(-.064f,.1f),new(-.141f,.049f)];
                die.Stop(iron,outline,0,.013f,.0095f,.024f,0x383b3c,2);
                zinc.Rod(edge-n*.023f,edge+n*.021f,.031f,0x76746d,11);
                Rivet(m,edge+n*(.021f*k),n*k,.018f);
            }
            var locator=p+Y*.531f;
            iron.Round(locator,V(.252f,.018f,.246f),.008f,0x484842,2);
            var gear=p+Y*.881f;
            var bracket=new Die(p+n*.086f,Z,Y,n);
            Vector2[] flange=[new(-.078f,.551f),new(.111f,.551f),new(.18f,.651f),new(.207f,1.116f),
                new(-.092f,1.116f),new(-.117f,.912f)];
            bracket.Stop(deck,flange,0,.016f,.015f,.024f,Tint(enamel,.876f),3);
            for(int j=0;j<4;j++)Rivet(m,bracket.At(.112f+j*.013f,.66f+j*.131f,.016f),n,.016f,0x72726a);
            for(int k=-1;k<=1;k+=2){
                Rivet(m,locator+n*.111f+Z*(k*.081f)+Y*.011f,Y,.011f);
                Rivet(m,bracket.At(.078f*k,.583f,.016f),n,.013f);
            }
            var bearing=gear+n*.105f;
            iron.Lathe(bearing,n,[(0,.068f),(.012f,.068f),(.022f,.06f),(.032f,.054f),(.034f,.026f)],0x494b4b,18);
            if(i<0){
                rubber.Rod(bearing+n*.029f,bearing+n*.041f,.038f,0x25272a,18);
                Rivet(m,bearing+n*.042f,n,.018f);
            }else{
                var g=bearing+Y*.103f;
                deck.Round(g,V(.092f,.217f,.181f),.017f,0x404141,3);
                iron.Rod(g+n*.036f,g+n*.077f,.057f,0x424443,16);
                for(int k=-1;k<=1;k+=2){
                    for(int t=-1;t<=1;t+=2)
                        Rivet(m,g+V(.049f,.077f*k,.062f*t),n,.011f);
                }
                alloy.Lathe(g,n,[(.069f,.038f),(.088f,.038f),(.093f,.028f),(.128f,.028f),(.131f,.017f)],0x90918a,14);
                var h=g+n*(low?.098f:.127f);
                zinc.Tube([h,h+n*.042f,h+n*.061f-Y*.006f,h+n*.074f-Y*.029f,
                    h+n*.076f-Y*.201f+Z*.03f,h+n*.085f-Y*.219f+Z*.034f,h+n*.105f-Y*.226f+Z*.041f,
                    h+n*(low?.095f:.215f)-Y*.228f+Z*(low?.168f:.047f)],.013f,0xada99d,10);
                var baseHandle=h+n*.095f-Y*.226f+Z*.043f;
                var grip=low?Z:n;
                rubber.Lathe(baseHandle,grip,[(0,.018f),(.008f,.021f),(.016f,.019f),(.12f,.018f),(.134f,.021f),
                    (.14f,.022f),(.144f,.017f),(.146f,.001f)],0x252729,16);
                zinc.Disk(baseHandle+grip*.146f,grip,.008f,0x817e76,12);
                var retainer=h+n*.079f-Y*.115f+Z*.018f;
                iron.Round(retainer,V(.045f,.041f,.058f),.009f,0x41413f,2);
                plateClip(m,retainer,gear+n*.115f);
                Rivet(m,retainer+n*.023f,n,.0067f,0x8c867e);
                static void plateClip(Model m,Vector3 r,Vector3 a)
                {
                    m["tow_iron"].Beam(a,r,.022f,.027f,0x676863,Z);
                    m["tow_iron"].Rod(a,a+X*.051f,.029f,0x434639,9);
                    m["steel"].Torus(r,X,.019f,.004f,0x8d8982,11,5);
                }
            }
        }
    }
}
