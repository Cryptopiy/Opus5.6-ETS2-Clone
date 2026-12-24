using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
namespace Kammweg;

public static partial class Town
{
    // Wrought-iron bracket, brass finials, hanging lettering and leaded glass lantern.
    static void TavernSign(Model m,Model trim,bool bakery)
    {
        var mount=V(bakery?-4.943f:-5.106f,3.535f,.054f);
        var iron=m["iron"];var forged=trim["steel"];var brass=trim["polished"];
        const uint black=0x312c29,gold=0xbb8744;
        iron.Box(mount-Y*.355f,V(.113f,1.533f,.158f),black);
        var end=mount+Z*2.013f;
        iron.Rod(mount,end,.033f,black,10);
        var scroll=new Vector3[26];
        void Curl(Vector3 c,float radius,float start,int sign){
            for(int j=0;j<scroll.Length;j++){
                float u=(float)j/(scroll.Length-1);
                float t=start+sign*(u*Tau*1.173f);
                scroll[j]=mount+c+(Z*Cos(t)+Y*Sin(t))*radius*(1-u*.863f);
            }
            forged.Tube(scroll,.016f,black,7);
            brass.Ellipsoid(scroll[^1],Vector3.One*.028f,gold,9,6);
        }
        Curl(V(0,-.335f,.389f),.393f,-PI,1);
        Curl(V(0,-.195f,.87f),.24f,.574f,-1);
        Curl(V(0,.176f,.575f),.261f,.172f,1);
        Curl(V(0,.049f,1.945f),.146f,.347f,-1);
        for(int j=0;j<scroll.Length;j++){
            float u=(float)j/(scroll.Length-1);
            scroll[j]=mount+Z*(u*1.974f)+Y*(Lerp(-1.025f,.149f,u)+Sin(u*PI)*.441f);
        }
        forged.Tube(scroll,.022f,black,8);
        for(int k=0;k<6;k++){
            float u=.129f+k*.138f;
            float a=.668f-Cos(PI*u)*.33f;
            var here=mount+Z*(u*1.974f)+Y*(Lerp(-1.025f,.149f,u)+Sin(u*PI)*.441f);
            for(int x=-1;x<=1;x+=2)brass.Ellipsoid(here+V(0,.052f*x,.03f),V(.022f,.027f,.082f),gold,9,5,RX(-a*x));
        }
        brass.Ellipsoid(end,Vector3.One*.063f,gold,12,8);
        var panel=mount+V(0,-.581f,1.348f);
        var lamp=mount+V(.041f,-.882f,.438f);
        for(int j=-1;j<=1;j+=2){
            var p=panel+V(0,.346f,.432f*j);
            iron.Rod(p,p+Y*.23f,.017f,black,8);
            for(int i=0;i<5;i++){
                var a=p+Y*(.054f*i);
                forged.Torus(a,i%2==0?X:Z,.043f,.009f,0x443a35,12,6);
            }
        }
        iron.Round(panel,V(.082f,.658f,1.292f),.037f,0x262b28);
        for(int k=-1;k<=1;k+=2){
            m["schrift"].Rect(panel+X*k*.044f,Z*(-k*1.281f),-Y*.642f,White,X*k,.5f,.25f,new(bakery?.5f:0f,608f/2048));
            // Gilded crest and lower scroll, visible from both carriageways.
            brass.Torus(panel+Y*(k*.319f),X,.122f,.026f,gold,24,7);
            for(int j=-1;j<=1;j+=2){
                var pos=panel+V(0,k*.311f,j*.122f);
                forged.Torus(pos,X,.076f,.014f,black,12,6);
                brass.Ellipsoid(pos+Z*j*.059f,V(.041f,.029f,.112f),gold,11,7,RX(.244f*k*j));
            }
        }
        iron.Rod(lamp+Y*.331f,lamp+Y*.848f,.016f,black,8);
        iron.Lathe(lamp,Y,[(-.405f,.009f),(-.318f,.066f),(-.254f,.195f),(-.227f,.191f)],0x382e24,6);
        iron.Lathe(lamp,Y,[(.214f,.25f),(.241f,.252f),(.294f,.181f),(.344f,.078f),(.411f,.045f)],0x3c3026,6);
        brass.Torus(lamp-Y*.231f,Y,.167f,.013f,gold,6,6);
        m["street_lamp"].Rod(lamp-Y*.232f,lamp+Y*.218f,.149f,0xffcb7a,6,true,.19f);
        for(int j=0;j<6;j++){
            var d=Heading(j*Tau/6);
            iron.Rod(lamp-Y*.247f+d*.17f,lamp+Y*.235f+d*.215f,.017f,black,6);
        }
        trim["glass"].Rod(lamp-Y*.229f,lamp+Y*.219f,.177f,0xffdaae,6,false,.216f);
    }

    internal static void Chalkboard(Model model,Transform3D mount,int first)
    {
        var m=new Model();
        var oak=m["applewood"];var nail=m["iron"];
        foreach(int sign in new[]{-1,1}){
            float pitch=-.253f*sign;
            var angle=RX(pitch);
            var centre=V(0,1.146f,0)-angle.Y*.401f;
            oak.Box(centre,V(.691f,.826f,.042f),0xb29974,angle,.912f);
            var slate=centre+angle.Z*(.025f*sign);
            m["schrift"].Rect(slate,angle.X*(.655f*sign),angle.Y*-.772f,White,angle.Z*sign,.25f,416/2048f,
                new((first+(sign<0?2:0))*.25f,1632f/2048));
            for(int i=-1;i<=1;i+=2){
                oak.Box(centre+V(i*.373f,0,0)-angle.Y*.147f,V(.059f,1.207f,.059f),0xc4ad8b,angle,.781f);
                oak.Box(centre+angle.Y*i*.421f,V(.724f,.053f,.061f),0xe0ceab,angle,.786f);
                nail.Rod(centre+X*i*.39f+angle.Y*.343f,centre+X*i*.41f+angle.Y*.343f,.013f,0x574d42,7);
            }
        }
        for(int j=-1;j<=1;j+=2){
            nail.Box(V(.404f*j,.412f,0),V(.019f,.029f,.423f),0x6a5942,RX(.06f));
            nail.Rod(V(.396f*j,1.075f,0),V(.444f*j,1.075f,0),.028f,0x655a53,10);
        }
        m["contact_foot"].Rect(Y*.018f,X*1.63f,Z*1.424f,White,Y);
        model.Add(m,mount);
    }

    static Model BakeryBasket()
    {
        Model m=new();
        Dice r=new(612015);
        Botany.Wicker(m,29,.172f,.226f,.494f,ref r);
        var wicker=m["cloth"];
        for(int j=-1;j<=1;j+=2){
            var curve=new Vector3[12];
            for(int k=0;k<12;k++){
                float t=k*PI/11;
                curve[k]=V(.117f*Cos(t),.482f+.118f*Sin(t),.204f*j);
            }
            wicker.Tube(curve,.013f,0xa7814d,8);
        }
        for(int i=0;i<=7;i++){
            float a=i*Tau/7;
            var dir=i==7?Z:Heading(a);
            var place=dir*(i==7?0:.142f)+Y*r.Range(.467f,.651f);
            var straight=(Y+(i==7?Z*.067f:dir*r.Range(.19f,.375f))).Normalized();
            float w=r.Range(.052f,.066f);
            var toast=Blend(0xc87839,0x925220,r.Next());
            var bread=m["loaf"];
            bread.Lathe(place,straight,[(-.35f,.009f),(-.31f,w*.76f),(-.21f,w*.996f),(.194f,w),(.276f,w*.94f),(.319f,w*.73f),(.34f,w*.39f),(.347f,.004f)],toast,12);
            var b=Frame(-dir,straight);
            for(int k=0;k<4;k++){
                var v=place+straight*(.266f-.095f*k)+b.Z*(w*.944f);
                bread.Ellipsoid(v,V(.011f,.051f,.009f),0xce8f54,8,5,b*RZ(.55f));
            }
        }
        return m;
    }
    static Model Terrace()
    {
        Model m=new();
        var wood=m["applewood"];var metal=m["iron"];
        for(int i=0;i<8;i++){
            var p=V((i-3.5f)*.099f,.754f,0);
            wood.Round(p,V(.095f,.028f,.735f),.004f,i%3==0?0xc2b7aau:0xddd4c6u,1,default,.74f);
            for(int j=-1;j<=1;j+=2)metal.Disk(p+V(0,.0148f,.282f*j),Y,.0046f,0x4d4d40,6);
        }
        for(int i=-1;i<=1;i+=2){
            float a=i*.281f;
            metal.Box(V(0,.719f,a),V(.783f,.042f,.039f),0x354230);
            for(int j=-1;j<=1;j+=2){
                float p=a+.016f*j;
                metal.Beam(V(-.305f*j,.012f,p),V(.288f*j,.711f,p),.026f,.035f,0x2d3b2e,Z);
                metal.Rod(V(j*.306f,.024f,-.307f),V(j*.306f,.024f,.307f),.017f,0x2d3b2e,7);
            }
            metal.Rod(V(0,.383f,i*.249f),V(0,.383f,i*.32f),.023f,0x626255,7);
        }
        var tray=m["slab"];
        tray.Lathe(V(.139f,.772f,.038f),Y,[(0,.035f),(.116f,.048f),(.126f,.043f),(.125f,.036f),(.09f,.033f)],0xf7eed4,13);
        m["black"].Disk(V(.139f,.891f,.038f),Y,.037f,0x251714,12);
        return m;
    }
    static Model Chair()
    {
        Model m=new();
        var iron=m["iron"];var lath=m["enamel"];
        const uint shade=0x3c503d;
        for(int s=-1;s<=1;s+=2){
            float x=.201f*s;
            iron.Beam(V(x,.022f,-.231f),V(x,.438f,.188f),.029f,.021f,shade,X);
            iron.Beam(V(.217f*s,.015f,.215f),V(.217f*s,.608f,-.177f),.03f,.016f,shade,X);
            iron.Beam(V(.217f*s,.608f,-.177f),V(.217f*s,.92f,-.219f),.031f,.016f,shade,X);
            iron.Rod(V(.207f*s,.216f,0),V(.239f*s,.216f,0),.014f,0x817466,8);
            iron.Rod(V(-.209f,.062f,s*.192f),V(.214f,.062f,s*.192f),.011f,shade,8);
            iron.Box(V(x,.424f,0),V(.022f,.028f,.438f),shade);
        }
        for(int i=0;i<5;i++){
            var p=V(0,.449f+Abs(i-2)*.004f,.084f*(i-2));
            lath.Round(p,V(.426f,.021f,.076f),.006f,shade,1);
            if(i<2)lath.Round(V(0,.746f+i*.119f,-.174f-.019f*i),V(.449f,.089f,.021f),.007f,0x41573f,1,RX(-.14f));
        }
        return m;
    }
}
