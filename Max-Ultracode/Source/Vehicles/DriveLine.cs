using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class VehicleArt
{
    static void Differential(Model m,Vector3 c,bool through)
    {
        var cast=m["tow_iron"];var tube=m["enclosure"];var alloy=m["alloy"];
        const uint grey=0x42413e;
        var p=c+Y*.006f;
        cast.Lathe(p,Z,[(-.365f,.085f),(-.327f,.097f),(-.272f,.105f),(-.165f,.178f),(-.144f,.211f),
            (-.016f,.221f),(.047f,.218f),(.052f,.233f),(.082f,.234f),(.092f,.211f),
            (.117f,.193f),(.148f,.166f),(.177f,.112f),(.189f,.086f),(.19f,.0001f)],grey,34);
        // Polygonal flange over the round casting with cover screws and drain.
        Vector2[] outline=new Vector2[12];
        for(int j=0;j<12;j++){
            float a=Tau*(j+.5f)/12;
            outline[j]=new Vector2(.258f*Cos(a),.247f*Sin(a));
        }
        var die=new Die(p,X,Y,Z);
        die.Roll(cast,outline,grey,[(0,.047f,.044f),(-.002f,.083f,.043f),(.003f,.091f,.041f),
            (.033f,.094f,.027f),(.045f,.122f,.023f),(.056f,.124f,.02f)],3);
        die.Fill(cast,outline,.055f,.124f,.021f,grey,3);
        m["rubber"].Rod(p+Z*.064f,p+Z*.07f,.239f,0x211e1a,24,false);
        for(int j=0;j<12;j++)Rivet(m,die.At(outline[j]*.917f,.093f),Z,.0137f,0x67625a);
        for(int i=-1;i<=1;i+=2){
            var n=X*i;
            cast.Lathe(p,n,[(.114f,.207f),(.209f,.144f),(.286f,.112f),(.348f,.092f),(.377f,.092f),(.385f,.109f),
                (.422f,.11f),(.431f,.096f),(.593f,.094f),(.624f,.127f)],0x3e3f40,16);
            cast.Round(p+n*.061f+Z*.151f,V(.077f,.281f,.061f),.021f,0x393a3a,3,RX(-.087f));
            var root=p+n*.026f+Z*.178f;
            cast.Beam(root,root+n*.117f+Y*.099f-Z*.028f,.039f,.035f,0x484742,Z);
            cast.Beam(p+n*.204f+Y*.096f,p+n*.354f+Y*.071f,.105f,.041f,grey,Z);
            var bell=p+n*.303f+Y*.054f-Z*.157f;
            cast.Rod(bell-Z*.123f,bell+Z*.139f,.096f,0x383937,15);
            alloy.Rod(bell-Z*.047f,bell-Z*.033f,.104f,0x686663,16);
        }
        var sump=p-Y*.215f;
        cast.Rod(sump,sump-Y*.038f,.049f,0x3f3d37,15);
        Rivet(m,sump-Y*.039f,-Y,.025f);
        // High-pressure feed over the casting, branches down to the brake pots.
        foreach(int i in new[]{-1,1}){
            var n=X*i;
            var elbow=c+Y*.213f+n*.027f+Z*.119f;
            var stop=c+V(i*.371f,.032f,.13f);
            tube.Tube([elbow,elbow+n*.071f,elbow+n*.139f-Y*.016f,
                c+n*.234f+V(0,.141f,.129f),c+n*.284f+V(0,.111f,.123f),
                stop-n*.042f+Y*.065f,stop,stop-Y*.049f-Z*.025f],.0148f,0x353639,9);
            alloy.Rod(elbow+n*.035f,elbow+n*.066f,.0198f,0x82755e,9);
            alloy.Rod(stop-Y*.002f,stop+Y*.022f,.021f,0x9a8066,6);
        }
        var tee=c+V(0,.214f,.119f);
        cast.Round(tee,V(.091f,.059f,.061f),.011f,0x776a57,2);
        Rivet(m,tee+Z*.03f,Z,.0136f,0x887550);
        tube.Tube([tee,tee+Y*.038f,tee+Y*.069f-Z*.041f,tee+V(.108f,.084f,-.131f),
            tee+V(.108f,.075f,-.287f)],.015f,0x252627,8);
        if(through)return;
        // Two air-reservoir ends and the distribution T are visible from aft.
        for(int i=-1;i<=1;i+=2){
            var n=X*i;
            var air=c+n*.139f+Y*.32f+Z*.18f;
            cast.Lathe(air,Z,[(-.254f,.01f),(-.223f,.073f),(-.178f,.111f),(-.129f,.115f),
                (.073f,.115f),(.108f,.107f),(.126f,.091f),(.143f,.053f),(.148f,.002f)],0x4d4f4c,20);
            m["rubber"].Rod(air+Z*.016f,air+Z*.046f,.12f,0x242527,19,false);
            alloy.Rod(air+Z*.021f,air+Z*.041f,.124f,0x6e6b62,19,false);
            var elbow=air+Z*.163f;
            alloy.Rod(elbow-Z*.029f,elbow+Z*.021f,.017f,0x8e7c62,6);
            tube.Tube([elbow,elbow+Z*.037f,elbow+Z*.056f-n*.029f,elbow+Z*.056f-n*.129f],.0128f,0x292828,8,true);
        }
        var valve=c+Y*.319f+Z*.394f;
        cast.Round(valve,V(.081f,.062f,.069f),.011f,0x837f73,2);
        Rivet(m,valve+Z*.032f,Z,.012f,0x968667);
        alloy.Rod(valve,valve-Y*.057f,.02f,0x696768,8);
        tube.Tube([valve-Y*.056f,valve-Y*.09f,valve-Y*.112f-Z*.072f,valve-Y*.128f-Z*.169f],.013f,0x343434,8);
    }

    static void CrossJoint(Model m,Vector3 c,Vector3 dir,bool vertical)
    {
        Vector3 u=vertical?X:Y;
        Vector3 v=dir.Cross(u).Normalized();u=v.Cross(dir);
        var metal=m["tow_iron"];var chrome=m["alloy"];
        metal.Rod(c-u*.108f,c+u*.108f,.042f,0x444342,15);
        metal.Rod(c-v*.106f,c+v*.106f,.039f,0x4b4d4b,13);
        foreach(int i in new[]{-1,1}){
            var side=c+u*(.081f*i);
            var other=c+v*(.082f*i);
            metal.Beam(side,side-dir*.092f-u*(.043f*i),.069f,.049f,0x474646,u);
            metal.Beam(other,other+dir*.099f-v*(.044f*i),.064f,.054f,0x383736,v);
            chrome.Rod(side+u*(.024f*i),side+u*(.033f*i),.025f,0x6f6b63,9);
            chrome.Rod(other+v*(.021f*i),other+v*(.03f*i),.026f,0x6f6b63,9);
        }
        for(int k=-1;k<=1;k+=2){
            var axis=k*dir;
            metal.Rod(c+axis*.077f,c+axis*.109f,.106f,0x414241,16);
            metal.Rod(c+axis*.105f,c+axis*.197f,.077f,0x363839,18);
        }
    }
    static void PropShaft(Model m,Vector3 a,Vector3 b)
    {
        var shaft=m["tow_iron"];var alloy=m["brushed"];
        Vector3 delta=b-a;
        float len=delta.Length();
        if(len<.38f)return;
        var axis=delta/len;
        shaft.Rod(a+axis*.16f,b-axis*.16f,.068f,0x383a39,19);
        shaft.Rod(a+axis*.155f,a+axis*Min(.426f,len*.58f),.078f,0x474846,17);
        alloy.Rod(a+axis*.201f,a+axis*.222f,.081f,0x77756a,17);
        alloy.Rod(b-axis*.215f,b-axis*.202f,.073f,0x88847b,16);
        CrossJoint(m,a,axis,true);CrossJoint(m,b,axis,false);
    }
    static void DrivePath(Model m,TruckSpec t,float first)
    {
        var casting=m["tow_iron"];var rubber=m["enclosure"];var alloy=m["brushed"];
        // Sump and ribbed bell housing. The propshaft sits below the crossmembers.
        var engine=V(0,.676f,-t.Base-.254f);
        casting.Round(engine,V(.52f,.344f,.973f),.081f,0x4c4a49,4);
        casting.Round(engine-Y*.113f+Z*.058f,V(.453f,.17f,.746f),.047f,0x363739,3);
        for(int i=-3;i<=3;i++)casting.Box(engine+V(0,-.196f,.06f+i*.093f),V(.368f,.012f,.026f),0x494945);
        var bell=V(0,.629f,-t.Base+.314f);
        casting.Lathe(bell,Z,[(-.119f,.212f),(.006f,.247f),(.031f,.268f),(.062f,.256f),
            (.137f,.218f),(.324f,.161f),(.783f,.147f),(.834f,.089f),(.943f,.087f)],0x555656,21);
        for(int j=1;j<=7;j++){
            var p=bell+Z*(.224f+.076f*j);
            casting.Rod(p,p+Z*.025f,j>1?.172f:.192f,0x535553,18);
        }
        PropShaft(m,bell+Z*.995f,V(0,Radius,first-.428f));
        if(t.Tandem)PropShaft(m,V(0,Radius,-.407f),V(0,Radius,.268f));
        for(int i=-1;i<=1;i+=2){
            var n=X*i;
            for(int j=0;j<3;j++){
                var a=n*(.284f+.023f*(j%2))+Y*(.636f+.038f*j)-Z*(t.Base-.517f);
                var b=a+Z*(t.Base+first-.707f);
                var tube=j==0?alloy:rubber;
                tube.Rod(a,b,j==0?.014f:.018f,j==0?0x807d72u:0x282826u,8);
                for(float s=.26f;s<b.Z-a.Z;s+=.53f){
                    var pin=a+Z*s;
                    alloy.Rod(pin,pin+Z*.039f,.023f,0x858178,8);
                    casting.Box(pin+n*.029f,V(.066f,.041f,.034f),0x595856);
                }
            }
        }
    }
}
