using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;
public static partial class Town
{
    static Model Herbs(int index)
    {
        Model kit=new();
        var leaf=kit["garden"];Dice r=new(144+index);
        int count=index==4?3:index==5?7:index>=6?3:5;
        float u=index%4*.25f,v=index/4*.5f;
        for(int j=0;j<count;j++){
            var frame=RY((j+r.Range(-.17f,.17f))*PI/count);
            var p=V(0,-.013f,0)+frame.Z*r.Range(-.093f,.116f);
            float h=r.Range(.92f,1.083f)*(index==7?1.27f:1);
            float wide=r.Range(.93f,1.13f);
            if(index==4){
                frame=RY((j-1)*.52f);p.Z=.014f;
                p.X=r.Range(-.068f,.063f);wide*=1.33f;
            }
            for(int k=0;k<=2;k++){
                float s=k*.5f;
                var bottom=p+frame.X*(s-.5f)*wide;
                var n=(Y*.56f+frame.Z*.26f+frame.X*(s-.5f)).Normalized();
                var top=bottom+Y*h+frame.Z*(1-4*(s-.5f)*(s-.5f))*.139f;
                float col=u+.004f+s*.242f;
                int a=leaf.Vert(bottom,n,new(col,v+.493f),0xb6b8a2,new(.38f,0));
                leaf.Vert(top,n.Lerp(Y,.25f),new(col,v+.012f),0xfdfbed,new(1,index==6?.93f:.26f));
                if(k>0)leaf.Grid(a-2,a,a+1,a-1);
            }
        }
        return kit;
    }
    static void GardenGoods(Materials mats,Instances items)
    {
        items.Add("roadster",Bicycle(),196);
        items.Add("post",Post(),254);
        Model pot=new();
        pot["plain"].Lathe(default,Y,[(0,.146f),(.268f,.219f),(.271f,.24f),(.337f,.243f),(.358f,.234f),(.358f,.213f),(.301f,.2f)],0xb46544,14);
        pot["black"].Disk(Y*.334f,Y,.221f,0x423626,14);
        items.Add("pot",pot,288);
        Model planter=new();
        planter["oak"].Box(default,V(.994f,.209f,.311f),0xcb9b77,default,.95f);
        planter["plain"].Box(Y*.11f,V(1.034f,.028f,.321f),0x6a462d);
        for(int k=-1;k<=1;k+=2)
            planter["iron"].Box(X*.329f*k,V(.04f,.277f,.354f),0x3c352e);
        items.Add("planter",planter,253);
        var hedge=mats.Custom("hedgerow","boxwood");
        hedge.SetShaderParameter("crown",mats.Tex("fl_hecke.png"));
        var twig=mats.Custom("heckzweig","leaves");
        twig.SetShaderParameter("crown",mats.Tex("fl_zweig.png"));
        twig.SetShaderParameter("reach",new Vector4(0,0,2600,3000));
        twig.SetShaderParameter("balance",V(1.12f,1.10f,1.02f));
        twig.SetShaderParameter("below",.60f);twig.SetShaderParameter("cut",.36f);twig.SetShaderParameter("flexible",.09f);
        hedge.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        var shorn=new Model();
        shorn["hedgerow"].Round(Y*.426f,V(1,1.027f,.819f),.142f,0xc0c9a9,2,default,.58f);
        items.Add("hedges",shorn,418);
        Crops(mats,items);
    }
    static Model Post()
    {
        Model m=new();
        var iron=m["steel"];var face=m["enamel"];
        face.Box(default,V(.418f,.397f,.151f),0x39463d);
        face.Box(V(0,.189f,.03f),V(.473f,.054f,.236f),0x404532,RX(.15f));
        face.Box(Z*.091f,V(.36f,.279f,.037f),0x616450);
        iron.Box(V(0,.092f,.128f),V(.262f,.044f,.054f),0x2d3025);
        face.Box(V(0,-.041f,.111f),V(.216f,.044f,.019f),0xe2dfcc);
        iron.Rod(V(0,-.101f,.116f),V(0,-.101f,.143f),.022f,0x9f8052,8);
        return m;
    }
    /// <summary>Женский велосипед, который ведут рядом: 1 - рама с корзиной, 2 - одно колесо вокруг своей оси.</summary>
    internal static Model Wheeled(int part)
    {
        Model m=new();var rubber=m["rubber"];var paint=m["lacquer"];var alloy=m["chrome"];var dark=m["poly"];
        if(part==2){
            rubber.Torus(default,Z,.334f,.021f,0x262422,44,9);alloy.Torus(default,Z,.311f,.011f,0xa9aba6,40,7);alloy.Rod(-Z*.052f,Z*.052f,.019f,0x8d918c,12);
            for(int s=-1;s<=1;s+=2)alloy.Disk(Z*(.034f*s),Z*s,.031f,0x9a9d98,14);
            for(int j=0;j<32;j++){
                float a=Tau*j/32,h=a+(j%4<2?.62f:-.62f);
                alloy.Rod(V(.028f*Cos(h),.028f*Sin(h),.034f*(j%2==0?1:-1)),V(.303f*Cos(a),.303f*Sin(a),0),.0011f,0xc2c5c0,4,false);
            }
            alloy.Rod(V(.31f,0,0),V(.276f,0,0),.004f,0xb9b9ae,6);
            return m;
        }
        const uint col=0x1f3a4d,cream=0xe6e1d2;
        Vector3 gear=V(-.105f,.292f,0),rear=V(-.547f,.352f,0),front=V(.547f,.352f,0),seat=V(-.262f,.742f,0),neck=V(.322f,.808f,0),crown=V(.386f,.655f,0);
        void Bar(Vector3 a,Vector3 b,float w=.014f,uint c=col)=>paint.Rod(a,b,w,c,12);
        // Рама с низким проходом: две трубы изогнуты к каретке
        paint.Tube([neck,V(.262f,.628f,0),V(.142f,.452f,0),V(.010f,.345f,0),gear],.0168f,col,12);paint.Tube([neck+V(.018f,-.052f,0),V(.300f,.560f,0),V(.190f,.392f,0),V(.030f,.300f,0),gear-Y*.006f],.0150f,col,12);
        Bar(gear,seat,.0160f);Bar(crown,neck+(neck-crown)*.10f,.0195f);
        for(int s=-1;s<=1;s+=2){
            Bar(gear+Z*(.026f*s),rear+Z*(.058f*s),.0105f);Bar(seat+V(.006f,-.03f,.014f*s),rear+Z*(.058f*s),.0085f);
            paint.Tube([crown+Z*(.020f*s),V(.420f,.560f,.052f*s),V(.482f,.452f,.056f*s),front+Z*(.054f*s)],.0118f,col,10);
            alloy.Rod(rear+Z*(.050f*s),rear+Z*(.075f*s),.0085f,0xb5b7b0,8);alloy.Rod(front+Z*(.048f*s),front+Z*(.070f*s),.0085f,0xb5b7b0,8);
            // Грипсы, рычаги, педали
            rubber.Rod(V(.196f,1.086f,.196f*s),V(.166f,1.090f,.303f*s),.0165f,0x3a2a20,12);alloy.Rod(V(.226f,1.072f,.186f*s),V(.206f,1.050f,.276f*s),.0045f,0xb9bab4,7);
            var crank=gear+V(.118f*s,.118f*s,.082f*s);alloy.Rod(gear+Z*(.052f*s),gear+Z*(.080f*s),.012f,0x9d9f99,8);alloy.Rod(gear+Z*(.078f*s),crank,.0088f,0xaeb0aa,8);rubber.Round(crank+Z*(.052f*s),V(.082f,.023f,.092f),.006f,0x222325,2);
            Bar(rear+Z*(.074f*s),rear+V(-.020f,.372f,.062f*s),.0048f,0x23282b);
        }
        // Крылья, полный кожух цепи, багажник
        void Guard(Vector3 at,float a0,float a1,uint tone){
            var path=new System.Collections.Generic.List<Vector3>();
            for(int i=0;i<=22;i++){float a=Lerp(a0,a1,i/22f);path.Add(at+V(Cos(a),Sin(a),0)*.376f);}
            for(int i=1;i<path.Count;i++){var d=(path[i]-path[i-1]).Normalized();var o=((path[i]+path[i-1])*.5f-at).Normalized();paint.Beam(path[i-1]-d*.002f,path[i]+d*.002f,.056f,.0024f,tone,o);}
        }
        Guard(rear,.12f,3.05f,cream);Guard(front,.30f,2.95f,cream);
        dark.Round(gear+V(-.225f,.028f,.051f),V(.590f,.118f,.021f),.010f,0x1b1d1f,3,RZ(-.135f));alloy.Torus(gear+Z*.062f,Z,.082f,.004f,0xa9aba6,26,6);
        for(int j=-2;j<=2;j++)alloy.Rod(rear+V(-.190f,.386f,.028f*j),rear+V(.150f,.386f,.028f*j),.0042f,0x33363a,6);
        for(int j=0;j<4;j++)alloy.Rod(rear+V(-.185f+.108f*j,.386f,-.060f),rear+V(-.185f+.108f*j,.386f,.060f),.0042f,0x33363a,6);
        // Седло на пружинах, подседельный штырь
        alloy.Rod(seat,seat+V(-.018f,.078f,0),.0128f,0xb9bbb5,10);var sit=seat+V(-.030f,.112f,0);
        m["leather"].Ellipsoid(sit+V(-.055f,.004f,0),V(.098f,.030f,.092f),0x2a2320,18,9);m["leather"].Ellipsoid(sit+V(.066f,.004f,0),V(.098f,.022f,.036f),0x2a2320,16,8);
        for(int s=-1;s<=1;s+=2)for(int i=0;i<4;i++)alloy.Torus(sit+V(-.086f,-.046f+.011f*i,.052f*s),Y,.014f,.0024f,0x9fa19b,12,5);
        // Руль ласточкой, звонок, фара
        alloy.Rod(neck+(neck-crown)*.08f,V(.268f,1.032f,0),.0125f,0xc3c5bf,10);
        alloy.Tube([V(.196f,1.086f,-.200f),V(.250f,1.092f,-.150f),V(.292f,1.062f,-.080f),V(.280f,1.040f,0),V(.292f,1.062f,.080f),V(.250f,1.092f,.150f),V(.196f,1.086f,.200f)],.0110f,0xc6c8c2,10);
        alloy.Ellipsoid(V(.252f,1.118f,-.128f),V(.022f,.015f,.022f),0xd2d4cd,14,8);
        alloy.Rod(V(.430f,.792f,0),V(.485f,.788f,0),.030f,0xb9bbb5,16,true,.036f);m["white"].Disk(V(.486f,.788f,0),X,.032f,0xf2efe4,16);
        m["reflector"].Round(rear+V(-.392f,.232f,0),V(.012f,.052f,.066f),.004f,0xb3201a,2);
        // Плетёная корзина: прутья по высоте и поясами
        var basket=m["oak"];Vector3 box=V(.470f,.905f,0);
        for(int k=0;k<13;k++){
            float h=k/12f,w=Lerp(.112f,.142f,h),d=Lerp(.150f,.186f,h),y=-.088f+.205f*h;var ring=new System.Collections.Generic.List<Vector3>();
            for(int i=0;i<=28;i++){float a=Tau*i/28,c=Cos(a),s=Sin(a);ring.Add(box+V(w*Sign(c)*Pow(Abs(c),.62f),y+.0022f*((i+k)%2==0?1:-1),d*Sign(s)*Pow(Abs(s),.62f)));}
            basket.Tube(ring.ToArray(),k==12?.0085f:.0062f,k%2==0?0xa87d4fu:0x94693fu,6);
        }
        for(int i=0;i<28;i++){
            float a=Tau*i/28,c=Cos(a),s=Sin(a);Vector3 At(float w,float d,float y)=>box+V(w*Sign(c)*Pow(Abs(c),.62f),y,d*Sign(s)*Pow(Abs(s),.62f));
            basket.Rod(At(.112f,.150f,-.090f),At(.142f,.186f,.118f),.0042f,0x9b7044,5,false);
        }
        basket.Round(box-Y*.090f,V(.216f,.008f,.292f),.003f,0x7c5835,1);
        m["cloth"].Ellipsoid(box+V(.012f,.006f,-.040f),V(.080f,.060f,.092f),0xe8e2d2,14,8);basket.Rod(box+V(-.05f,.0f,.095f),box+V(.030f,.165f,.060f),.026f,0xc98f4c,10,true,.019f);
        return m;
    }
    static Model Bicycle()
    {
        Model m=new();
        var rubber=m["rubber"];var pipe=m["enamel"];var alloy=m["chrome"];
        const uint col=0x354747;
        Vector3 gear=V(-.13f,.29f,0),seat=V(-.32f,.92f,0),head=V(.31f,.911f,0);
        Vector3 rear=V(-.547f,.352f,0),front=V(.547f,.352f,0);
        void Bar(Vector3 a,Vector3 b,float w=.018f)=>pipe.Rod(a,b,w,col,7);
        foreach(var center in new[]{rear,front}){
            rubber.Torus(center,Z,.33f,.027f,0x302b27,32,8);
            alloy.Torus(center,Z,.306f,.012f,0x878974,30,6);
            alloy.Rod(center-Z*.079f,center+Z*.079f,.041f,0x7d8176,8);
            for(int j=0;j<20;j++){
                var a=center+RZ(Tau*j/20)*X*.309f;
                alloy.Rod(center+Z*.046f*(j%2==0?1:-1),a,.0025f,0x939691,4);
            }
            for(int i=-1;i<=1;i+=2){
                Bar(center+Z*i*.062f,center==rear?seat-Y*.045f:head-Y*.12f);
                if(center==rear)Bar(center+Z*i*.066f,gear);
            }
        }
        Bar(gear,head-Y*.154f,.023f);Bar(head,front+V(-.164f,.324f,0));
        Bar(gear,seat,.026f);Bar(seat-Y*.078f,head-Y*.042f);
        Bar(seat,seat+Y*.099f,.021f);
        m["leather"].Ellipsoid(seat+V(.041f,.128f,0),V(.168f,.046f,.109f),0x80563b,12,6);
        alloy.Rod(head,head+Y*.187f,.016f,0xc3bfb3,8);
        alloy.Tube([head+V(-.117f,.18f,-.292f),head+V(0,.178f,-.186f),head+V(.019f,.161f,.171f),head+V(-.114f,.187f,.291f)],.014f,0xc6c6b8);
        for(int j=-1;j<=1;j+=2){
            rubber.Rod(head+V(-.133f,.181f,.281f*j),head+V(-.016f,.181f,.26f*j),.023f,0x302524,7);
            var pedal=gear+V(.071f*j,.135f*j,.151f*j);
            alloy.Rod(gear+Z*.086f*j,pedal,.013f,0x858276,7);
            rubber.Box(pedal,V(.094f,.032f,.13f),0x272927);
            Bar(rear+Z*j*.087f,rear+V(-.084f,.436f,.118f*j),.009f);
        }
        m["oak"].Box(rear+Y*.426f,V(.428f,.031f,.226f),0x916646,default,.52f);
        alloy.Torus(gear+Z*.048f,Z,.103f,.017f,0xa5a394,18,6);
        rubber.Rod(rear+V(0,.05f,.045f),gear+V(0,.107f,.048f),.008f,0x252327,5);
        rubber.Rod(rear+V(0,-.05f,.045f),gear+V(0,-.107f,.048f),.008f,0x252327,5);
        return m;
    }
}
