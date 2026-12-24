using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    // The lower sill, lighting box and buffer blocks are fixed to the chassis.
    // The door body above them can shift independently in an impact.
    static void Sill(Model m,float tail,Body type,uint tint)
    {
        var deck=m["deck"];var iron=m["tow_iron"];var zinc=m["brushed"];
        var rubber=m["enclosure"];
        bool curtain=type==Body.Curtain;
        Vector3 Pos(float x,float y,float a)=>V(x,y,tail+a);
        deck.Round(Pos(0,1.161f,-.155f),V(2.478f,.199f,.238f),.019f,tint,3);
        deck.Round(Pos(0,1.235f,-.071f),V(2.493f,.059f,.091f),.007f,Tint(tint,1.224f),2);
        iron.Round(Pos(0,.881f,-.253f),V(2.371f,.548f,.259f),.019f,0x353838,3);
        rubber.Round(Pos(0,.747f,-.135f),V(2.359f,.29f,.08f),.016f,0x2b2e2f,3);
        deck.Round(Pos(0,.374f,-.069f),V(2.36f,.143f,.152f),.014f,Tint(tint,.892f),3);
        zinc.Round(Pos(0,.448f,-.048f),V(.746f,.028f,.19f),.009f,0x747775,2);
        // Embossed anti-slip step.
        for(int j=-9;j<=9;j++){
            for(int k=-1;k<=1;k++){
                var p=Pos(j*.037f,.463f,-.049f+k*.055f);
                zinc.Round(p,V(.011f,.006f,.049f),.0027f,0x96948a,1,RY(.63f*((j+k)%2==0?1:-1)));
            }
        }
        // Diagonal marker bars on the folded extrusion.
        zinc.Round(Pos(0,.373f,.012f),V(1.524f,.109f,.017f),.006f,0x94948c,2);
        foreach(int i in new[]{-1,1}){
            var n=X*i;
            iron.Beam(Pos(.507f*i,.981f,-.681f),Pos(.692f*i,.373f,-.18f),.136f,.157f,0x303433);
            iron.Round(Pos(.677f*i,.44f,-.218f),V(.108f,.285f,.231f),.014f,0x393c3b,2);
            iron.Round(Pos(.669f*i,.375f,-.141f),V(.19f,.17f,.078f),.014f,0x404141,2);
            for(int j=0;j<2;j++)Rivet(m,Pos(.731f*i,.38f+j*.106f,-.21f),n,.02f);
            rubber.Round(Pos(i*1.173f,.376f,-.07f),V(.079f,.149f,.157f),.009f,0x262727,2);
            Rivet(m,Pos(i*1.09f,.378f,.01f),Z,.013f);
            Rivet(m,Pos(i*.849f,.378f,.01f),Z,.013f);
            const float edge=.738f;
            m["haul"].Rect(Pos(i*edge*.5f,.373f,.021f),X*edge,Y*.081f,0xd4d0bf,Z);
            for(int j=0;j<=4;j++){
                float a=j*.152f;
                m["ribs"].Quad(Pos(i*a,.413f,.022f),Pos(i*(a+.069f),.413f,.022f),
                    Pos(i*(a+.126f),.333f,.022f),Pos(i*(a+.057f),.333f,.022f),0xba241b,Z);
            }
            // Upper buffer and rub strip, the outer corners have moulded side lights.
            var buffer=Pos(.958f*i,1.091f,-.043f);
            deck.Round(buffer,V(.376f,.193f,.101f),.016f,0x3c4041,2);
            rubber.Round(buffer+Z*.048f,V(.331f,.147f,.112f),.017f,0x282a29,4);
            for(int j=-1;j<=1;j+=2){
                var p=buffer+V(.126f*j,.014f,.104f);
                m["rubber"].Disk(p,Z,.019f,0x151515,12);
                Rivet(m,p+Z*.001f,Z,.013f,0x666560);
            }
            iron.Round(Pos(.481f*i,.711f,-.094f),V(.124f,.374f,.159f),.02f,0x383c3e,4);
            rubber.Round(Pos(.486f*i,.696f,-.036f),V(.101f,.293f,.098f),.014f,0x272b2c,3);
            iron.Round(Pos(1.188f*i,.839f,-.181f),V(.077f,.478f,.207f),.012f,0x404443,3);
            zinc.Round(Pos(1.218f*i,1.097f,-.148f),V(.037f,.11f,.141f),.011f,0x8c8a83,2);
            Rivet(m,Pos(1.222f*i,.947f,-.053f),Z,.014f);
            Rivet(m,Pos(.307f*i,1.164f,-.036f),Z,.01f);
            var screen=new Die(Pos(.931f*i,0,-.309f),X,Y,Z);
            var flap=Die.Rectangle(-.256f,.106f,.256f,.594f);
            screen.Stop(rubber,flap,0,0,.019f,.028f,0x2a2a27);
            iron.Round(screen.At(0,.587f,-.012f),V(.558f,.078f,.121f),.01f,0x353837,2);
            for(int j=-2;j<=2;j++)
                Rivet(m,screen.At(j*.106f,.582f,.05f),Z,.0105f);
            for(int k=-5;k<=5;k++)
                rubber.Box(screen.At(k*.041f,.308f,0),V(.016f,.381f,.009f),0x2b2b29);
            var position=Pos(.865f*i,.695f,-.057f);
            deck.Round(position-Z*.073f,V(.627f,.247f,.067f),.013f,0x363938,2);
            for(int j=0;j<2;j++)Glare.Sprite(m["glare"],Pos((.928f+j*.124f)*i,.694f,.015f),Z,.469f,0xec1606,-5);
            TailLamp(m,position,i,.599f);
            var mast=Pos(1.203f*i,.933f,-.223f);
            rubber.Tube([mast,mast+n*.073f,mast+V(.093f*i,-.028f,.047f)],.018f,0x2c3030,10);
            rubber.Round(mast+V(.097f*i,-.026f,.066f),V(.06f,.067f,.068f),.019f,0x212324,2);
            m["rear"].Ellipsoid(mast+V(.097f*i,-.026f,.097f),V(.023f,.024f,.014f),0xba1210,12,6);
            if(!curtain){
                var p=Pos(.575f*i,1.003f,-.08f);
                deck.Round(p-Z*.028f,V(.271f,.277f,.075f),.013f,tint,2);
                WarningTriangle(m,p+Z*.017f);
            }else{
                var clamp=Pos(.57f*i,1.045f,-.087f);
                zinc.Round(clamp,V(.207f,.047f,.083f),.008f,0x83827d,2);
                for(int k=-1;k<=1;k+=2)
                    Rivet(m,clamp+V(k*.079f,0,.043f),Z,.012f);
            }
            var plateLamp=Pos(.188f*i,.882f,-.057f);
            rubber.Round(plateLamp,V(.117f,.054f,.106f),.016f,0x303233,3);
            m["sides"].Round(plateLamp+V(0,-.015f,.046f),V(.092f,.023f,.024f),.009f,0xeeddb7,2);
            for(int k=-1;k<=1;k+=2)Rivet(m,plateLamp+V(.047f*k,.005f,.053f),Z,.006f);
        }
        rubber.Round(Pos(0,.718f,-.087f),V(.635f,.203f,.067f),.022f,0x222525,3);
        Plate(m,3,Pos(0,.716f,-.042f),Basis.Identity);
        Mark(m,24,Pos(0,1.131f,-.034f),X*.38f,Y*.107f);
    }
}
