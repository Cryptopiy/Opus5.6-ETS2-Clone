using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    static void RoundCover(Model m,Vector3 c,uint alum)
    {
        var metal=m["brushed"];var trim=m["alloy"];var black=m["enclosure"];var lug=m["tow_iron"];
        metal.Lathe(c,Y,[(-.048f,.247f),(.0f,.251f),(.018f,.248f),(.021f,.23f),(.062f,.233f),(.072f,.242f),
            (.083f,.241f),(.084f,.198f)],0x8a8882,40);
        trim.Torus(c+Y*.006f,Y,.245f,.004f,alum,41,5);
        black.Rod(c+Y*.08f,c+Y*.096f,.234f,0x353639,40);
        metal.Lathe(c,Y,[(.093f,.208f),(.093f,.242f),(.103f,.244f),(.112f,.232f),(.114f,.201f),(.109f,.181f),
            (.114f,.111f),(.121f,.008f),(.121f,.0f)],alum,43);
        for(int k=0;k<8;k++){
            var b=RY(k*Tau/8);
            var p=c+b.Z*.249f+Y*.061f;
            lug.Round(p,V(.041f,.058f,.056f),.006f,0x646560,2,b);
            var hinge=p+b.Z*.028f;
            trim.Rod(hinge-b.X*.03f,hinge+b.X*.03f,.008f,0x97948b,9);
            metal.Beam(hinge,hinge-b.Z*.007f+Y*.084f,.016f,.019f,0x837f73,b.Z);
            var block=hinge-b.Z*.03f+Y*.064f;
            metal.Round(block,V(.043f,.025f,.091f),.006f,0x989583,2,b);
            Rivet(m,block+b.Z*.019f+Y*.013f,Y,.012f,0x807d76);
        }
        var grab=c+V(0,.109f,-.139f);
        trim.Tube([grab-X*.072f,grab-X*.072f+Y*.039f,grab-X*.063f+Y*.049f,
            grab+X*.063f+Y*.049f,grab+X*.072f+Y*.039f,grab+X*.072f],.008f,0x9a968b,10);
        var lugPos=c+V(0,.112f,.191f);
        metal.Round(lugPos,V(.091f,.051f,.071f),.008f,0x939187,2);
        trim.Rod(lugPos-X*.061f,lugPos+X*.061f,.013f,alum,12);
        Rivet(m,lugPos+Y*.026f,Y,.012f);
    }

    static void Catwalk(Model m,float end)
    {
        const float h=3.607f;
        const uint alum=0xa7a699;
        float start=BarrelFront+.332f,finish=end-.287f;
        var metal=m["brushed"];var bright=m["alloy"];var shade=m["tow_iron"];
        var rubber=m["enclosure"];var board=m["treadplate"];
        float mid=(start+finish)*.5f,length=finish-start;
        metal.Round(V(0,h-.049f,mid),V(.651f,.081f,length),.017f,0x818179,3);
        metal.Round(V(0,h-.011f,mid),V(.618f,.019f,length-.012f),.007f,0xa7a39a,2);
        for(int k=0;k<=12;k++){
            var p=V(0,h-.025f,Lerp(start+.014f,finish-.016f,k/12f));
            shade.Round(p,V(1.197f,.045f,.043f),.006f,0x72746f,2);
            if(k>0&&k<12&&k%2==0){
                var pos=p+Y*.024f;
                bright.Box(pos,V(.611f,.007f,.014f),0x8b8881);
            }
        }
        for(int i=-1;i<=1;i+=2){
            float x=.461f*i;
            board.Rect(V(x,h,mid),X*.295f,Z*length,0xb7b7ad,Y,.295f/.019f,length/.019f);
            for(int t=-1;t<=1;t+=2)
                metal.Round(V(x+.145f*t,h-.001f,mid),V(.024f,.063f,length),.005f,alum,2);
            float outer=.622f*i,upper=h+(i==1?.104f:.243f);
            for(int k=0;k<=7;k++){
                float z=Lerp(start+.104f,finish-.099f,k/7f);
                var p=V(outer,h,z);
                shade.Round(p,V(.057f,.112f,.093f),.008f,0x75756f,2);
                for(int t=-1;t<=1;t+=2)
                    Rivet(m,p+V(.029f*i,.013f,.029f*t),i*X,.009f,0x969185);
                var q=V(outer,upper,z);
                metal.Rod(p,q,.0175f,alum,12);
                metal.Round(q-Y*.015f,V(.049f,.073f,.05f),.009f,0x8a8780,2);
                bright.Rod(q-Z*.038f,q+Z*.038f,.025f,alum,12);
                Rivet(m,q+V(.024f*i,0,0),i*X,.011f);
            }
            var b=V(outer,upper,start+.009f);var a=V(outer,upper,finish-.017f);
            bright.Tube([b-Y*.087f,b-Y*.03f,b+Z*.008f-Y*.012f,b+Z*.026f,
                a-Z*.027f,a-Z*.01f-Y*.011f,a-Y*.031f,a-Y*.091f],.019f,alum,13);
            if(i<0)metal.Rod(a-Y*.103f,b-Y*.103f,.013f,0x979488,11);
        }
        const int mouths=5;
        for(int k=0;k<mouths;k++){
            float z=Lerp(start+.977f,finish-.847f,k/(mouths-1f));
            var p=V(0,h,z);
            RoundCover(m,p,alum);
            // Breathing dome and instrument box
            var vent=p-Z*.574f;
            metal.Lathe(vent,Y,[(-.012f,.106f),(.031f,.107f),(.035f,.079f),(.108f,.076f),
                (.116f,.082f),(.143f,.082f),(.149f,.107f),(.151f,.128f),(.18f,.128f),
                (.218f,.109f),(.245f,.073f),(.251f,.005f)],alum,28);
            bright.Torus(vent+Y*.14f,Y,.085f,.006f,0xc0baad,26,6);
            rubber.Rod(vent+Y*.094f,vent+Y*.099f,.079f,0x313333,23);
            var box=vent+V(.196f,.054f,.096f);
            metal.Round(box,V(.138f,.106f,.18f),.008f,0x939187,2);
            metal.Round(box+Y*.056f,V(.143f,.016f,.184f),.004f,alum,2);
            for(int t=-1;t<=1;t+=2){
                for(int j=-1;j<=1;j+=2)Rivet(m,box+V(.057f*t,.065f,.08f*j),Y,.007f);
            }
            var tap=V(.202f,h+.022f,z-.231f);
            shade.Rod(tap-Y*.022f,tap+Y*.022f,.027f,0x7f7f78,6);
            rubber.Tube([box+Z*.075f,box+Z*.119f,box+Y*.016f+Z*.169f,tap+Y*.053f-Z*.039f,
                tap+Y*.046f-Z*.009f,tap+Y*.029f,tap],.009f,0x28282a,8);
        }
        metal.Round(V(0,h+.029f,finish-.011f),V(.769f,.157f,.09f),.011f,0x98958b,2);
        for(int k=-1;k<=1;k+=2)Rivet(m,V(k*.341f,h+.062f,finish+.036f),Z,.012f);
    }

    static void Handrail(Model m,float end)
    {
        var metal=m["brushed"];var shiny=m["alloy"];var shade=m["tow_iron"];
        const float x=-.713f,step=.252f,width=.34f;
        float z=end+.237f;
        const uint rail=0x9c9b95;
        var a=V(x,1.395f,z);
        var root=a-Y*.016f;
        metal.Round(root,V(.426f,.119f,.153f),.013f,0x807e76,3);
        for(int i=-1;i<=1;i+=2){
            var foot=a+X*(width*.5f*i);
            Rivet(m,foot+V(0,.017f,.077f),Z,.015f);
            Rivet(m,foot+V(0,-.045f,.077f),Z,.014f);
            var head=foot+Y*2.321f;
            var inner=V(-.38f+i*.133f,3.664f,end-.36f);
            shiny.Tube([foot+Y*.021f,head,head+Y*.083f-Z*.014f,head+Y*.136f-Z*.061f,head+Y*.162f-Z*.132f,
                head+Y*.161f-Z*.214f,head+Y*.13f-Z*.276f,inner+Y*.184f+Z*.146f,
                inner+Y*.114f,inner],.022f,0xb3b4aa,15);
            for(int j=0;j<2;j++){
                float y=2.089f+j*.97f;
                var bolt=V(foot.X,y,z);var refPoint=TankFace(foot.X,y,end);
                var leg=new Die(refPoint,X,Y,Z);
                var mount=Die.Rectangle(-.047f,-.064f,.047f,.064f);
                leg.Stop(shade,mount,0,.026f,.008f,.084f,0x646561,3);
                metal.Round(bolt,V(.071f,.062f,.074f),.012f,rail,2);
                metal.Beam(refPoint,bolt,.041f,.038f,rail);
                Rivet(m,bolt+Z*.037f,Z,.011f);
            }
            shade.Round(inner,V(.064f,.093f,.073f),.011f,0x686966,2);
        }
        for(int j=0;j<9;j++){
            var r=a+Y*(.123f+j*step);
            metal.Rod(r-X*(width*.5f),r+X*(width*.5f),.021f,rail,12);
            for(int t=-1;t<=1;t+=2){
                var endRung=r+X*(t*(width*.5f-.023f));
                shiny.Rod(endRung-X*.008f,endRung+X*.008f,.024f,0x9b9b93,12);
            }
            if(j%3==0)
                metal.Round(r+Y*.013f,V(.287f,.021f,.063f),.007f,0x97988f,2);
        }
    }
}
