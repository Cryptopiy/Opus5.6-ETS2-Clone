using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>ISO 20 and 40 foot boxes, in-mesh stencils and individually modelled lock gear
/// on the stacks closest to the access road. The same geometry is used on the cranes.</summary>
public static partial class Port
{
    internal static readonly uint[] Colours=[
        0x37536e,0x405e6d,0x2d4556,0xa04d38,0x80362c,0x924431,0x254557,0xb2543a,
        0x245e68,0x236371,0xcac9b9,0xc2bdb2,0xd18c2c,0xc08036,0x38544d,0x825640];
    internal const float Length=12.192f,Width=2.438f,Height=2.591f;
    public static void Register(Materials mats,Instances shapes)
    {
        Nautical.Register(mats);
        var face=mats.Custom("isobox","iso");
        face.SetShaderParameter("ink",mats.Tex("harbour.png"));
        face.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        face.SetShaderParameter("rust_tex",mats.Tex("oxidation.jpg"));
        var mark=mats.Custom("portmark","print");
        mark.SetShaderParameter("ink",mats.Tex("harbour.png"));
        mark.SetShaderParameter("dust",mats.Tex("noise.png"));
        var basin=mats.Custom("basin","basin",true);
        basin.SetShaderParameter("freight_tex",mats.Tex("loading.png"));
        basin.SetShaderParameter("floor_tex",mats.Tex("floor.jpg"));
        basin.SetShaderParameter("nr_tex",mats.Tex("floor_nr.png"));
        basin.SetShaderParameter("tread_tex",mats.Tex("mended.jpg"));
        basin.SetShaderParameter("patch_tex",mats.Tex("repair.png"));
        basin.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        mats.Custom("palisade","wire");
        shapes.Add("iso20",Box(true,false),1900);
        shapes.Add("iso40",Box(false,false),1900);
        shapes.Add("iron20",Box(true,true),337);
        shapes.Add("iron40",Box(false,true),337);
        shapes.Add("ship40",Box(false,false),2620,0,Shadow.Off);
    }
    static Model Floodlight()
    {
        Model kit=new();
        kit["form"].Box(Y*.41f,V(.91f,.92f,.91f),0xb2aba1,default,1.14f);
        var post=kit["postmat"];var steel=kit["galva"];var dark=kit["iron"];
        post.Rod(Y*.879f,Y*21.46f,.214f,0x818482,12,true,.119f);
        post.Box(Y*.881f,V(.721f,.058f,.721f),0x6a716c,default,.31f);
        for(int i=0;i<8;i++){
            Vector3 outward=RY((i+.5f)*PI*.25f).Z;
            var b=outward*.326f+Y*.916f;
            dark.Rod(b-Y*.006f,b+Y*.019f,.043f,0x37332a,10);
            steel.Rod(b+Y*.018f,b+Y*.068f,.028f,0x817766,6);
            dark.Rod(b+Y*.067f,b+Y*.091f,.016f,0x494537,8);
            post.Beam(Y*.936f+outward*.289f,Y*1.231f+outward*.172f,.038f,.077f,0x5b605e);
        }
        post.Box(Y*1.461f+Z*.193f,V(.541f,.869f,.326f),0x89857b);
        dark.Box(Y*1.461f+Z*.362f,V(.501f,.794f,.021f),0x272c2a);
        post.Box(Y*1.461f+Z*.377f,V(.488f,.781f,.013f),0x969184);
        Notice(kit,0,Y*1.636f+Z*.386f,X*.192f,Y*.167f);
        Notice(kit,14,Y*1.161f+Z*.386f,X*.223f,Y*.06f);
        dark.Box(V(.18f,1.428f,.398f),V(.03f,.121f,.031f),0x28251e);
        for(int i=0;i<5;i++){
            float y=2.081f+i*.172f;
            post.Rod(Y*y,Y*(y+.17f),.217f,i%2==0?0xcfa03cu:0x20201fu,12,false);
        }
        for(int i=0;i<3;i++){
            float y=3.12f+5.687f*i;
            post.Rod(Y*y,Y*(y+.086f),.232f-.028f*i,0x555753,12);
        }
        for(int i=0;i<8;i++){
            var b=RY(i*PI*.25f);
            var col=Y*21.3f;
            var rod=b.Z*1.14f+col;
            kit["steel"].Rod(col,rod,.076f,0x757b80,7);
            var baseP=rod+Y*.23f;
            kit["iron"].Box(baseP,V(.69f,.31f,1.14f),0x565856,b*RX(.17f));
            kit["street_lamp"].Box(baseP-Y*.173f,V(.626f,.104f,.87f),0xffeddb,b*RX(.17f));
        }
        kit["red"].Box(Y*21.99f,V(.221f,.329f,.281f),0xf81a11);
        Glare.Sprite(kit["glare"],Y*22.14f,Y,.96f,0xff2921,-13);
        for(int i=0;i<4;i++){
            var n=RY(i*PI*.5f).Z;
            Glare.Sprite(kit["glare"],Y*21.13f+n*1.25f,-Y,2.966f,0xffcc89,-16);
        }
        return kit;
    }
    public static void Label(Model m,int index,Vector3 p,Vector3 right,Vector3 up)
    {
        m["portmark"].Rect(p,right,-up,White,right.Cross(up).Normalized(),.25f,.125f,new(index%4*.25f,index/4*.125f));
    }
    public static Model Box(bool compact,bool fixings,uint tone=White)
    {
        Model kit=new();
        var s=kit["isobox"];
        float h=Height,l=compact?6.058f:Length,z=l*.5f,x=Width*.5f;
        void Skin(Vector3 p,Vector3 right,Vector3 up,float type,float ridges){
            int a=s.Count;
            s.Rect(p,right,-up,tone);
            for(int j=a;j<s.Count;j++)s.Data[j]=new Vector2(type,ridges);
        }
        void Metal(float type,Vector3 p,Vector3 size,uint c=White){
            int a=s.Count;
            s.Box(p,size,c==White?tone:c);
            for(int j=a;j<s.Count;j++)s.Data[j]=new Vector2(type,0);
        }
        if(!fixings){
            for(int i=-1;i<=1;i+=2){
                Skin(V(i*(x-.027f),h*.5f,0),-Z*i*(l-.121f),Y*(h-.139f),0,compact?20:40);
                Skin(V(0,h*.5f,i*(z-.069f)),X*i*(2*x-.104f),Y*(h-.162f),1,i==1?3:12);
                Skin(V(0,i==1?h-.034f:.029f,0),X*2*x,-Z*l*i,2,14);
                for(int j=-1;j<=1;j+=2){
                    Metal(3,V(i*(x-.07f),h*.5f,j*(z-.074f)),V(.14f,h,.148f),Tint(tone,.79f));
                    float y=i>0?h-.061f:.061f;
                    Metal(3,V(0,y,j*(z-.066f)),V(2*x-.25f,.122f,.132f),Tint(tone,.81f));
                    Metal(3,V(j*(x-.053f),y,0),V(.106f,.122f,l-.265f),Tint(tone,.86f));
                }
            }
        }else{
            for(int i=-1;i<=1;i+=2){
                for(int j=-1;j<=1;j+=2){
                    for(int k=-1;k<=1;k+=2){
                        var lockP=V(i*(x-.068f),k>0?h-.071f:.071f,j*(z-.072f));
                        Metal(4,lockP,V(.147f,.145f,.161f));
                        Metal(5,lockP+Z*j*.085f,V(.057f,.032f,.012f));
                        Metal(5,lockP+X*i*.078f,V(.012f,.034f,.064f));
                    }
                }
                for(int j=0;j<2;j++){
                    var rod=V((.209f+j*.745f)*i,h*.5f,z-.013f);
                    Metal(4,rod,V(.037f,h-.145f,.041f));
                    for(int k=0;k<4;k++)
                        Metal(4,rod+Y*(k*.73f-1.11f),V(.082f,.063f,.069f));
                    Metal(4,rod-Y*.697f+X*i*(.18f-j*.36f)+Z*.036f,V(.39f,.045f,.055f));
                }
                for(int j=0;j<4;j++)
                    Metal(4,V(i*(x-.145f),.299f+j*.665f,z-.024f),V(.224f,.061f,.081f));
            }
        }
        return kit;
    }
    public static void Drop(Scatter g,Transform3D pose,bool small,uint rgb,bool near=true)
    {
        g.Place(small?"iso20":"iso40",pose,C(rgb));
        if(near)g.Place(small?"iron20":"iron40",pose,C(White));
    }
}
