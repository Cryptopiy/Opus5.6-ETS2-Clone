using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

public sealed partial class Backlot
{
    static Model Toolbox(uint paint)
    {
        Model kit=new();
        var red=kit["machine"];var steel=kit["alloy"];var rubber=kit["rubber"];var dark=kit["black"];
        red.Round(V(0,.448f,0),V(.812f,.674f,.512f),.018f,paint);
        dark.Box(V(0,.457f,.257f),V(.728f,.609f,.014f),Anvil);
        red.Round(V(0,.809f,0),V(.853f,.055f,.558f),.012f,0x272823);
        for(int j=0;j<7;j++){
            float y=j==0?.228f:.342f+(j-1)*.075f;
            float h=j==0?.161f:.073f;
            red.Round(V(0,y,.27f),V(.708f,h-.004f,.024f),.005f,paint,1);
            steel.Box(V(0,y+h*.32f,.298f),V(.681f,.014f,.039f),0xbfc6bf);
        }
        foreach(int s in new[]{-1,1}){
            steel.Rod(V(s*.366f,.758f,.265f),V(s*.366f,.758f,.272f),.013f,Chrome,10);
            red.Tube([V(s*.379f,.721f,-.2f),V(s*.463f,.759f,-.2f),V(s*.463f,.759f,.197f),V(s*.377f,.72f,.197f)],.014f,Anvil,8);
            for(int t=-1;t<=1;t+=2){
                var p=V(s*.345f,.061f,t*.205f);
                rubber.Rod(p-X*.023f,p+X*.023f,.061f,0x191c1e,12);
                steel.Rod(p-X*.029f,p+X*.029f,.029f,Chrome,10);
                steel.Box(p+Y*.037f,V(.061f,.081f,.028f),0x6a6862);
            }
        }
        return kit;
    }
    static Model Workbench(int seed)
    {
        var m=new Model();Dice r=new(seed);
        var red=m["machine"];var steel=m["steel"];var silver=m["alloy"];
        var wood=m["oak"];var dark=m["rubber"];
        wood.Round(V(0,.916f,0),V(3.616f,.094f,.857f),.012f,0xc89055,2,default,.82f);
        steel.Round(V(0,1.623f,-.397f),V(3.544f,1.385f,.055f),.014f,0x494941);
        steel.Box(V(0,2.351f,-.264f),V(3.615f,.098f,.38f),Anvil);
        m["phosphor"].Rod(V(-1.63f,2.297f,-.134f),V(1.63f,2.297f,-.134f),.027f,0xfef5e0,12);
        for(int i=-1;i<=1;i++){
            for(int j=-1;j<=1;j+=2){
                var at=V(i*1.72f,.436f,j*.348f);
                red.Box(at,V(.095f,.898f,.084f),Deep);
                red.Box(at-Y*.414f,V(.13f,.043f,.13f),Anvil);
                if(j<0)red.Box(at+Y*1.22f,V(.095f,1.43f,.084f),Deep);
            }
        }
        m.Add(Toolbox(Carmine),V(-1.161f,0,.03f));
        m.Add(Toolbox(Carmine),V(.561f,0,.117f));
        for(int k=0;k<4;k++){
            var p=V(-1.351f+k*.426f,1.403f,-.329f);
            var col=k<2?0x567886u:0xa94e2eu;
            red.Box(p,V(.385f,.15f,.226f),col);
            red.Box(p+Z*.064f,V(.33f,.068f,.12f),Anvil);
            steel.Box(p+Z*.13f,V(.173f,.044f,.017f),Wash);
        }
        for(int k=0;k<24;k++){
            float cut=k/23f;
            var at=V(-1.606f+.139f*k,2.116f,-.33f);
            red.Rod(at-Z*.077f,at+Z*.029f,.015f,Anvil,9);
            float len=k>11?.437f+.385f*cut:.263f+.419f*cut;
            float rad=.031f+.032f*cut;
            var tip=at-Y*len;
            silver.Beam(at-Y*.035f,tip,.017f,.037f,Chrome,Z);
            silver.Torus(at-Y*.018f,Z,rad*.81f,.008f,0xd7d8d1,11,5);
            silver.Torus(tip,Z,rad,.013f,Chrome,12,5,.79f,4.78f);
            if(k%3==0)dark.Box(tip+Y*.157f,V(.041f,.17f,.024f),k%2==0?Carmine:0x1e2221);
        }
        for(int i=0;i<13;i++){
            float x=r.Range(-1.526f,.609f);
            Vector3 p=V(x,.961f,r.Range(-.241f,.219f));
            var color=r.Coin()?Anvil:r.Coin()?Carmine:Ochre;
            float h=r.Range(.152f,.344f);
            red.Rod(p,p+Y*h,.052f,color,10);
            silver.Rod(p+Y*.048f,p+Y*(h-.051f),.054f,0xcecec6,10);
            dark.Rod(p+Y*h,p+Y*(h+.034f),.034f,0x191c1b,10);
        }
        // Bench vice with split jaws, anvil and lead screw.
        var o=V(1.221f,.965f,.264f);
        red.Rod(o,o+Y*.073f,.199f,Deep,20);
        red.Round(o+Y*.136f,V(.227f,.149f,.448f),.027f,Deep);
        foreach(int i in new[]{-1,1}){
            red.Round(o+Y*.224f+Z*(i*.098f),V(.284f,.159f,.116f),.024f,Deep);
            silver.Box(o+Y*.29f+Z*(i*.037f),V(.283f,.06f,.018f),Chrome);
        }
        silver.Rod(o+Y*.15f,o+Y*.15f+Z*.315f,.033f,Chrome);
        silver.Rod(o+Y*.31f+Z*.291f,o-Y*.122f+Z*.291f,.011f,Chrome);
        return m;
    }
    static Model Jack()
    {
        var jack=new Model();
        var red=jack["machine"];var steel=jack["steel"];var tire=jack["rubber"];
        for(int i=-1;i<=1;i+=2){
            float x=i*.176f;
            red.Round(V(x,.12f,0),V(.065f,.156f,.928f),.024f,Carmine);
            for(int y=-1;y<=1;y+=2){
                Vector3 p=V(x,.071f,y*.381f);
                tire.Rod(p,p+X*(.093f*i),.068f,0x17181a,16);
                steel.Rod(p,p+X*(.103f*i),.031f,Chrome,10);
            }
            steel.Rod(V(x,.166f,-.33f),V(x*.4f,.211f,.23f),.038f,Chrome,12);
        }
        red.Round(V(0,.156f,0),V(.301f,.11f,.36f),.018f,Carmine);
        tire.Rod(V(0,.166f,.283f),V(0,.25f,.283f),.124f,Anvil,18);
        red.Rod(V(0,.082f,-.3f),V(0,1.495f,-.748f),.039f,Carmine,10);
        tire.Rod(V(0,1.19f,-.651f),V(0,1.54f,-.761f),.047f,Anvil,11);
        return jack;
    }
}
