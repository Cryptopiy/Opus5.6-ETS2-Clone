using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

public sealed partial class Backlot
{
    static Model Drum(bool fuel)
    {
        Model model=new();var steel=model["machine"];
        var color=fuel?0xb5332du:0x305071u;
        uint rim=0x323837;
        steel.Lathe(Vector3.Zero,Y,[(0,.279f),(.014f,.298f),(.032f,.298f),(.036f,.288f),(.238f,.288f),(.245f,.302f),
            (.27f,.302f),(.28f,.288f),(.603f,.288f),(.612f,.302f),(.639f,.302f),(.646f,.288f),(.842f,.288f),
            (.852f,.301f),(.878f,.301f),(.878f,.29f),(.854f,.286f),(.854f,0f)],color,32);
        model["steel"].Rod(V(-.199f,.852f,0),V(-.199f,.892f,0),.044f,rim,10);
        model["steel"].Rod(V(.217f,.852f,0),V(.217f,.892f,0),.029f,rim,8);
        steel.Rod(Y*.353f,Y*.551f,.29f,White,32);
        Label(model,fuel?9:8,V(0,.448f,.292f),X*.324f);
        return model;
    }
    void Rubbers(int n,Vector3 start)
    {
        var stock=new Model();
        var casing=stock["tyre"];
        for(int i=0;i<8;i++){
            float x=-.138f+i*.0394f;
            casing.Lathe(Vector3.Zero,X,[(x-.019f,.494f),(x-.016f,.514f),(x+.015f,.514f),(x+.019f,.494f)],0x292b2b,40);
        }
        foreach(int s in new[]{-1,1}){
            casing.Lathe(Vector3.Zero,X,[(s*.129f,.311f),(s*.169f,.368f),(s*.147f,.481f),(s*.13f,.497f)],0x262727,44);
            casing.Torus(X*(s*.163f),X,.38f,.008f,0x353434,40,5);
            casing.Torus(X*(s*.131f),X,.313f,.014f,Anvil,40,6);
        }
        casing.Rod(-X*.129f,X*.129f,.3f,Anvil,44,false);
        var mesh=stock.Bake(mats,"Stock");
        for(int i=0;i<n;i++)bay.AddChild(new MeshInstance3D{
            Mesh=mesh,Transform=new(RY(i*1.013f)*RZ(PI*.5f),start+Y*(.171f+i*.331f)+Z*(Sin(i)*.041f))});
    }
    partial void Furnish(Model shop)
    {
        var red=Toolbox(Carmine);
        var jack=Jack();
        var blue=Drum(false);var oil=Drum(true);
        var bench=Workbench(764);
        shop.Add(bench,V(6.923f,0,1.34f),RY(-1.43f));
        shop.Add(red,V(5.692f,0,-.485f),RY(-1.875f));
        shop.Add(blue,V(7.538f,0,-2.015f));
        shop.Add(jack,V(4.128f,0,-3.95f),RY(-.902f));
        Rubbers(3,V(5.596f,0,-2.543f));
        shop.Add(jack,V(-7.74f,0,5.342f),RY(1.562f));
        Rubbers(4,V(-7.641f,0,6.845f));
        for(int i=0;i<4;i++){
            int side=i%2==0?1:-1;float z=i<2?19:-12;
            var b=RY(-side*PI*.5f);
            shop.Add(bench,V(side*16.877f,0,z),b);
            shop.Add(red,V(side*15.498f,0,z+2.55f),b*RY(.39f));
            for(int j=0;j<4;j++)shop.Add(j%2==0?oil:blue,V(side*16.638f,0,z-2.612f-j*.663f),b);
            Rubbers(i%3+2,V(side*16.52f,0,z+4.18f));
            shop.Add(red,V(side*12.98f,0,z-1.42f),b);
            shop.Add(jack,V(side*13.85f,0,z-1.981f),b*RY(-.71f));
        }
        for(int s=-1;s<=1;s+=2){
            shop.Add(bench,V(s*6.28f,0,27.34f),RY(PI));
            shop.Add(red,V(s*8.46f,0,23.545f),RY(PI-.21f));
            shop.Add(blue,V(s*5.82f,0,20.435f));
            shop.Add(oil,V(s*6.47f,0,20.526f));
            Rubbers(2,V(s*4.8f,0,21.235f));
            for(int i=0;i<=7;i++){
                var p=V(s*5.855f,0,-15.52f+i*5.522f);
                var plate=shop["black"];
                plate.Box(p,V(.331f,.015f,1.38f),0x21211e);
                for(int k=-1;k<=1;k+=2)
                    shop["steel"].Box(p+X*(.156f*k)+Y*.012f,V(.028f,.018f,1.377f),Chrome);
                for(int k=0;k<33;k++)
                    shop["steel"].Box(p+Z*(.042f*k-.672f)+Y*.012f,V(.291f,.018f,.018f),0x6d6c68);
            }
        }
        for(int j=0;j<2;j++){
            float side=j==0?-1:1;
            var p=V(side*7.54f,0,-18.845f);
            Label(shop,10,p+Y*2.661f,X*.889f);
            Label(shop,12,p+X*.783f+Y*1.74f,X*.458f);
            shop["machine"].Round(p+Y*1.21f-Z*.186f,V(1.321f,2.426f,.245f),.027f,0x4b6972);
            shop["machine"].Rod(p+X*.783f,p+X*.783f+Y*.876f,.128f,Carmine,21);
            shop["rubber"].Tube([p+V(.805f,.912f,0),p+V(.975f,.857f,.052f),p+V(1.008f,.741f,.112f),p+V(.967f,.435f,.15f)],.021f,Anvil,9);
            shop["machine"].Rod(p+X*.783f+Y*.376f,p+X*.783f+Y*.632f,.131f,Wash,21);
        }
    }
}
