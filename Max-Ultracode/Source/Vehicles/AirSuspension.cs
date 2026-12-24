using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class VehicleArt
{
    static void Shock(Model m,Vector3 start,Vector3 end,Vector3 n)
    {
        var metal=m["tow_iron"];var pin=m["brushed"];var gaiter=m["enclosure"];
        var delta=end-start;
        var axis=delta.Normalized();float L=delta.Length();
        var c=start+axis*.022f;
        const uint baseCol=0x5d5c56;
        metal.Lathe(c,axis,[(0,.018f),(.027f,.037f),(.045f,.039f),
            (L*.635f,.039f),(L*.652f,.035f),(L*.663f,.032f)],baseCol,13);
        metal.Rod(c+axis*(L*.571f),c+axis*(L*.609f),.041f,0x64625f,13);
        pin.Rod(c+axis*(L*.643f),end,.0223f,0xb4b3b0,13);
        gaiter.Rod(end-axis*(L*.183f),end-axis*.024f,.041f,0x353639,12);
        foreach(var p in new[]{start,end}){
            metal.Rod(p-n*.043f,p+n*.042f,.048f,0x575958,15);
            gaiter.Rod(p-n*.046f,p+n*.045f,.033f,0x323434,12);
            Rivet(m,p+n*.046f,n,.022f);Rivet(m,p-n*.046f,-n,.021f);
        }
    }

    static void SteeringLink(Model m,Vector3 c,Vector3 n)
    {
        var cast=m["tow_iron"];var seal=m["enclosure"];var bright=m["alloy"];
        const uint grey=0x535350;
        var yoke=c+n*.723f;
        cast.Round(yoke,V(.115f,.259f,.152f),.043f,grey,3);
        cast.Rod(yoke-Y*.129f,yoke+Y*.133f,.067f,0x5c5b5a,13);
        Rivet(m,yoke-Y*.131f,-Y,.034f);
        cast.Beam(yoke+Z*.013f,yoke-Y*.049f+Z*.22f,.071f,.054f,0x454645,n);
        var pivot=yoke+Z*.204f-Y*.048f;
        cast.Rod(pivot-Y*.043f,pivot+Y*.046f,.04f,0x4a4b4b,13);
        Rivet(m,pivot-Y*.044f,-Y,.021f);
        bright.Rod(pivot-n*.185f,pivot-n*.142f,.026f,0x928d7c,12);
        var seat=c+n*.437f-Y*.01f;
        for(int j=0;j<3;j++){
            float extent=.603f-j*.122f;
            Vector3 Curve(float t)=>seat+V(0,.045f-.021f*j+.457f*t*t,t);
            for(int k=-4;k<4;k++){
                var a=Curve(k*.25f*extent);
                var b=Curve((k+1)*.25f*extent);
                cast.Beam(a,b,.103f,.0199f,0x444443);
            }
        }
        foreach(int i in new[]{-1,1}){
            var eye=seat+V(0,.206f,i*.597f);
            cast.Round(eye+Y*.018f,V(.136f,.15f,.144f),.029f,0x4a4a48,2);
            cast.Rod(eye-n*.075f,eye+n*.076f,.052f,0x484745,16);
            Rivet(m,eye-n*.074f,-n,.03f);Rivet(m,eye+n*.076f,n,.03f);
            var tie=seat+Z*(.086f*i);
            for(int j=-1;j<=1;j+=2){
                var bar=tie+n*(j*.066f);
                bright.Rod(bar-Y*.176f,bar+Y*.1f,.0123f,0x7d7867,9);
                Rivet(m,bar-Y*.176f,-Y,.018f,0x7f755d);
            }
        }
        cast.Round(seat-Y*.143f,V(.184f,.043f,.252f),.013f,grey,2);
        cast.Box(seat+Y*.068f,V(.182f,.039f,.217f),grey);
        var stud=seat+n*.113f+Z*.116f;
        var top=seat+n*.07f+Y*.377f-Z*.146f;
        cast.Round(stud,V(.107f,.092f,.104f),.021f,grey,2);
        cast.Round(top-n*.073f,V(.204f,.13f,.106f),.031f,grey,2);
        Shock(m,stud,top,n);
        seal.Tube([top-Y*.02f,top+n*.139f-Y*.022f,top+n*.202f-Y*.043f,
            yoke+Y*.16f+Z*.037f,yoke+Y*.133f+Z*.122f,yoke+n*.052f+Y*.081f+Z*.157f,
            yoke+n*.067f+Y*.041f+Z*.168f],.0145f,0x2d2c2d,8);
    }

    static void Cushion(Model m,Vector3 c,Vector3 n,bool powered)
    {
        var cast=m["tow_iron"];var rubber=m["enclosure"];var bright=m["alloy"];
        const uint grey=0x494a48;
        float offset=powered?.383f:.513f;
        var seat=c+n*offset;
        var knuckle=seat+V(0,powered?.024f:.107f,-.532f);
        var rear=seat-Y*.096f+Z*.418f;
        // The curved radius arm has a wide forged cheek on each side and a
        // locally thickened eye over the replaceable bush.
        Vector2[] outline=[new(-.522f,-.052f),new(-.011f,-.167f),new(.468f,-.166f),
            new(.477f,-.059f),new(.029f,.076f),new(-.15f,powered?.105f:.136f),
            new(-.502f,powered?.126f:.185f),new(-.585f,powered?.083f:.117f),new(-.59f,-.016f)];
        // Forging has different relief at its pin and the rear plate.
        for(int j=-1;j<=1;j+=2){
            var die=new Die(seat+n*(j*.045f),Z,Y,n*j);
            die.Stop(cast,outline,0,0,.038f,.016f,grey,2);
        }
        cast.Beam(knuckle,seat-Y*.11f,.093f,.076f,grey);
        cast.Beam(seat-Y*.092f,rear-Y*.004f,.084f,.114f,grey);
        var heel=rear-Y*.038f;
        cast.Round(heel,V(.127f,.065f,.15f),.021f,grey,2);
        Rivet(m,heel-Y*.031f,-Y,.022f);
        var middle=seat-Y*.126f;
        cast.Round(middle,V(.146f,.059f,.253f),.021f,grey,2);
        cast.Round(seat+Y*.072f,V(.148f,.049f,.259f),.015f,grey,2);
        for(int j=-1;j<=1;j+=2){
            for(int i=-1;i<=1;i+=2){
                var bolt=middle+n*(j*.057f)+Z*(i*.105f);
                bright.Rod(bolt-Y*.03f,bolt+Y*.227f,.011f,0x676455,8);
                Rivet(m,bolt-Y*.03f,-Y,.015f,0x796f61);
                Rivet(m,bolt+Y*.221f,Y,.015f,0x70685c);
            }
        }
        cast.Round(knuckle+Y*(powered?.082f:.154f),V(.143f,powered?.241f:.369f,.209f),.036f,0x3e3d3a,3);
        cast.Rod(knuckle-n*.085f,knuckle+n*.085f,.078f,grey,18);
        rubber.Rod(knuckle-n*.087f,knuckle+n*.087f,.054f,0x272728,15);
        Rivet(m,knuckle-n*.089f,-n,.037f);Rivet(m,knuckle+n*.089f,n,.037f);

        float spring=powered?.221f:.403f;
        var flat=rear+Y*.019f;
        cast.Round(flat,V(.226f,.043f,.204f),.016f,0x565652,2);
        cast.Lathe(flat,Y,[(.012f,.106f),(.051f,.096f),(.067f,.097f),(.078f,.114f)],0x393a3a,16);
        rubber.Lathe(flat,Y,[(.039f,.099f),(.044f,.122f),(.059f,.134f),(.083f,.137f),
            (spring-.088f,.131f),(spring-.067f,.135f),(spring-.039f,.132f),(spring-.021f,.121f),
            (spring-.011f,.109f)],0x2a2a2a,19);
        var top=flat+Y*spring;
        cast.Rod(top-Y*.021f,top+Y*.018f,.129f,0x52524e,19);
        cast.Round(top+Y*.022f,V(.242f,.052f,.228f),.017f,grey,2);
        for(int j=-1;j<=1;j+=2)Rivet(m,top-n*.092f+Z*(j*.085f)+Y*.046f,Y,.015f);
        var low=seat-n*.09f-Y*.081f+Z*.163f;
        var high=seat-n*.101f+Y*(powered?.224f:.371f)-Z*.196f;
        cast.Round(low+n*.032f,V(.118f,.115f,.126f),.025f,grey,2);
        cast.Round(high+n*.058f,V(.172f,.115f,.136f),.027f,grey,2);
        Shock(m,low,high,n);
        var valve=seat-n*.162f+Y*(powered?.132f:.271f)+Z*.25f;
        cast.Round(valve,V(.091f,.107f,.087f),.014f,0x5c5a53,2);
        cast.Beam(valve,top,.046f,.068f,grey,n);
        float h=powered?.055f:.124f;
        for(int j=-1;j<=1;j+=2){
            var clip=valve+V(0,j*.023f,.04f);
            bright.Rod(clip,clip+Z*.031f,.016f,0x8e7c56,6);
            var bell=c+n*(powered?.297f:.317f);
            rubber.Tube([clip+Z*.028f,clip+Z*.067f,clip-n*.045f+Z*.113f,
                bell-n*.078f+V(0,h+j*.021f,.367f),bell-n*.106f+V(0,.067f+j*.018f,.304f),
                bell-n*.091f+V(0,.048f+j*.018f,.214f),bell+Z*.121f],.011f,0x373733,8);
        }
        if(!powered){
            var pot=seat-n*.212f+Y*.012f+Z*.119f;
            cast.Lathe(pot,Z,[(-.091f,.05f),(-.029f,.099f),(.009f,.102f),(.019f,.084f),
                (.119f,.084f),(.138f,.069f),(.147f,.001f)],0x3a3937,17);
            bright.Rod(pot,pot+Z*.023f,.105f,0x777363,17);
            Rivet(m,pot+Z*.147f,Z,.017f);
        }
    }
}
