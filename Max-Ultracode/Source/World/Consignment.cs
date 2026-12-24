using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public static partial class Port
{
    internal static void PackedStock(Materials mats,Instances items)
    {
        foreach(var (mat,id) in new (string,int)[]{("carton",0),("sack",1),("powdercoat",2),("oldblue",3)}){
            var coat=mats.Custom(mat,"consignment");
            coat.SetShaderParameter("packing",mats.Tex("freight.png"));
            coat.SetShaderParameter("patina",mats.Tex("noise.png"));
            coat.SetShaderParameter("item",id);
        }
        var paint=mats.Custom("signal","oldpaint");
        paint.SetShaderParameter("paint_tex",mats.Tex("freight.png"));
        paint.SetShaderParameter("loss_tex",mats.Tex("noise.png"));
        mats.Emit("stocklight",3.3f);
        items.Add("skid",Skid(),143);
        items.Add("cartons",Packed(),233);
        items.Add("fibc",BigBag(),208);
        items.Add("handtruck",PalletJack(),126);
        items.Add("cases",Cases(),168);
        items.Add("wetcone",MarkerCone(),153);
        items.Add("dunnage",Stack(),181);
        items.Add("bin",Waste(),202);
    }
    static Model Skid(int seed=128)
    {
        Model kit=new();
        var r=new Dice(seed);var boards=kit["oak"];
        for(int i=-1;i<=1;i++){
            uint tone=Blend(0xcbb294,0xf2e5c7,r.Next());
            boards.Box(V(i*.428f,.011f,0),V(.143f,.022f,1.2f),tone,default,.41f);
            boards.Box(V(0,.11f,i*.527f),V(.996f,.022f,.144f),tone,default,.67f);
            for(int j=-1;j<=1;j++){
                boards.Box(V(i*.429f,.061f,j*.527f),V(.141f,.078f,.143f),
                    Tint(tone,r.Range(.69f,.854f)),default,.314f);
            }
        }
        for(int i=-3;i<=3;i++)
            boards.Box(V(i*.144f,.132f,0),V(i%3==0?.136f:.098f,.022f,1.194f),
                Blend(0xcab08e,0xffe6be,r.Next()),default,.71f);
        return kit;
    }
    static Model Stack()
    {
        Model kit=new();
        var item=Skid();
        for(int i=0;i<8;i++){
            float v=Hash(i*257+312);
            kit.Add(item,new(RY(.04f*(v-.5f)),V(v*.058f,.1433f*i,.026f*Sin(i))),C(Blend(0xbbb2ad,White,v)));
        }
        return kit;
    }
    internal static Model Packed(bool straps=false)
    {
        var kit=Skid(700);
        var cargo=kit["carton"];
        cargo.Round(V(0,.753f,0),V(.994f,1.223f,1.189f),.041f,0xf1edeb,3);
        // Keep the packing print upright on all faces of the rounded cuboid.
        for(int i=0;i<cargo.Count;i++){
            var p=cargo.Points[i];var n=cargo.Normals[i];
            float u=Abs(n.X)>Abs(n.Z)?-p.Z/1.189f*Sign(n.X):p.X/.994f*Sign(n.Z);
            var v=(p.Y-.142f)/1.223f;
            if(Abs(n.Y)>.95f){u=p.X;v=.5f-p.Z/1.189f;}
            cargo.Tex[i]=new Vector2(.5f+u,1-v);
        }
        if(straps){
            foreach(int j in new[]{-1,1}){
                var x=.281f*j;
                kit["black"].Box(V(x,.745f,0),V(.019f,1.245f,1.196f),0x46635c);
            }
        }
        return kit;
    }
    static Model BigBag()
    {
        var kit=Skid(369);
        var cloth=kit["sack"];
        var loop=kit["cloth"];
        int across=10,rows=14;
        for(int j=0;j<4;j++){
            var outwards=RY(j*.5f*PI);
            for(int v=0;v<=rows;v++)for(int i=0;i<=across;i++){
                float u=i/(float)across,t=v/(float)rows;
                float theta=(u-.5f)*PI*.5f;
                float y=.146f+t*1.35f;
                float x=Sin(theta),z=Cos(theta);
                float xy=Pow(Pow(Abs(x),4.6f)+Pow(Abs(z),4.6f),-.2174f);
                float pinch=1.032f-.21f*(1-S(.0f,.11f,t))-.23f*S(.76f,1,t)-.17f*S(.912f,1,t);
                float a=Sin(PI*t);
                float corr=.017f*Sin(4.44f*i+j+t*3.14f)*(.7f+.93f*t);
                var p=outwards*V(x,0,z)*xy*(.48f*pinch+corr+.069f*a);
                p.Z*=1.058f;p.X*=.967f;
                p.Y=y+.026f*Sin(3*i+4*j+2.17f*t)*a+S(.75f,1,t)*Cos(Tau*u)*.062f;
                var n=outwards*V(x,a*.14f,z);
                int k=cloth.Vert(p,n,new(u,1-t),0xf3eeeb);
                if(v*i>0)cloth.Grid(k-across-2,k-across-1,k,k-1);
            }
            int end=cloth.Count-1;
            for(int i=end-across+1;i<=end;i++){
                var a=cloth.Points[i-1];var rim=cloth.Points[i];
                cloth.FlatTri(a,rim,V(0,1.437f,0),0xc9c0a3,Y);
            }
            var b=outwards*V(.302f,1.381f,.336f);
            loop.Tube([b,b+outwards*V(.061f,.186f,.021f),b+Y*.234f,b-outwards*V(.078f,-.176f,.021f),b-outwards.X*.133f],.024f,0xd1c9b9,5);
        }
        cloth.SmoothNormals();
        loop.Rod(V(0,1.431f,0),V(-.014f,1.593f,-.043f),.108f,0xc0b89f,8,true,.174f);
        return kit;
    }
    static Model Cases()
    {
        var kit=Skid();
        var boards=kit["oak"];var bands=kit["galva"];var dark=kit["iron"];
        boards.Box(Y*.694f,V(.993f,1.103f,1.189f),0xc0a37a,default,.703f);
        for(int i=-1;i<=1;i+=2){
            for(int j=-1;j<=1;j+=2){
                boards.Box(V(.486f*i,.68f,.533f*j),V(.086f,1.14f,.104f),0xd9c298,default,.4f);
                bands.Box(V(.486f*i,1.23f,.58f*j),V(.098f,.118f,.081f),0x8e928a);
                boards.Box(V(0,.68f+.473f*j,.609f*i),V(1.13f,.106f,.043f),0xd7b880,default,.57f);
            }
            dark.Box(V(.292f*i,.694f,0),V(.025f,1.129f,1.295f),0x282f30);
            boards.Beam(V(-.458f,.247f,.628f*i),V(.475f,1.11f,.628f*i),.051f,.1f,0xb1936f,Z,.481f);
        }
        return kit;
    }
    static Model MarkerCone()
    {
        Model m=new();
        m["rubber"].Round(V(0,.035f,0),V(.384f,.071f,.384f),.024f,0x211f20,1);
        for(int j=0;j<5;j++){
            float y=.06f+j*.124f;
            m[j%2==1?"reflector":"enamel"].Rod(Y*y,Y*(y+.1239f),.148f-y*.17f,j%2==1?0xebe6d3u:0xf35d1au,14,true,.148f-(y+.124f)*.17f);
        }
        return m;
    }
    static Model PalletJack()
    {
        var m=new Model();
        var paint=m["powdercoat"];var dark=m["iron"];var tyre=m["rubber"];
        for(int j=-1;j<=1;j+=2){
            var start=X*j*.221f;
            paint.Round(start+V(0,.084f,-.61f),V(.169f,.074f,1.161f),.023f,White,1);
            tyre.Rod(start+V(-.063f,.045f,-1.092f),start+V(.058f,.045f,-1.092f),.048f,0x292823,10);
            tyre.Rod(V(j*.027f,.103f,.134f),V(j*.112f,.103f,.134f),.105f,0x201e1c,18);
            m["galva"].Rod(V(j*.087f,.103f,.134f),V(j*.121f,.103f,.134f),.044f,0xc7c8c0,10);
            paint.Beam(start+V(0,.096f,-.106f),X*j*.087f+V(0,.369f,.115f),.17f,.128f,White);
        }
        paint.Round(V(0,.261f,.023f),V(.37f,.149f,.211f),.044f,0xffeee0,2);
        dark.Rod(V(0,.098f,.114f),V(0,.44f,.14f),.071f,0x363639,10);
        dark.Rod(V(0,.317f,.147f),V(0,1.105f,.351f),.027f,0x3e3a34,8);
        tyre.Tube([V(0,.926f,.304f),V(-.172f,1.186f,.38f),V(-.148f,1.243f,.39f),V(.148f,1.243f,.39f),V(.172f,1.186f,.38f),V(0,.926f,.304f)],.026f,0x272727,8);
        return m;
    }
    static Model Waste()
    {
        Model m=new();
        var steel=m["steel"];var shell=m["enamel"];
        shell.Round(V(0,.61f,0),V(1.294f,.891f,.948f),.079f,0x355963);
        shell.Round(V(0,1.076f,0),V(1.377f,.12f,1.011f),.04f,0x232e32);
        for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2){
            var a=V(.51f*j,.083f,.348f*k);
            m["rubber"].Rod(a-X*.031f,a+X*.031f,.085f,0x222629,10);
            steel.Box(a+Y*.089f,V(.104f,.126f,.071f),0x797267);
            shell.Box(V(.31f*j,.641f,.479f*k),V(.049f,.633f,.042f),0x3a5b66);
        }
        return m;
    }
}
