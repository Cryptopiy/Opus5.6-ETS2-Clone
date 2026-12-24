using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    // Each headlight is a pressed housing with a black liner, a separate pair
    // of optical bowls and a light guide that follows the upper crease.
    void SealedBeam(int hand)
    {
        float w=CabHalf;
        Vector3 u=V(.985f*hand,0,.172f),face=V(.172f*hand,0,-.985f);
        bool tall=Maritime;
        float center=w-(LocalVan?.255f:.249f);
        float y=LocalVan?.682f:tall?.824f:.819f;
        Vector3 p=V(hand*center,y,F+.073f);
        Die stamp=new(p,u,Y,face);
        int n=Fillet;
        Vector2[] rim=tall?[new(-.264f,-.218f),new(.192f,-.109f),new(.21f,.226f),new(-.175f,.154f)]:
            LocalVan?[new(-.238f,-.112f),new(.199f,-.122f),new(.202f,.088f),new(-.213f,.131f)]:
            [new(-.254f,-.13f),new(.192f,-.085f),new(.212f,.157f),new(-.202f,.106f)];
        stamp.Stop(Gasket,rim,0,.052f,.036f,.063f,0x15191c,n);
        if(!far)stamp.Roll(LocalVan?Trim:Paint,rim,LocalVan?0x303236u:0xd9d9d9u,
            [(-.041f,-.004f,.064f),(-.019f,.044f,.054f),(-.006f,.053f,.036f),(.003f,.048f,.031f)],n);
        var basin=tall?Trim:Alloy;
        if(!far){
            stamp.Roll(basin,rim,tall?0x4b5053u:0x757675u,[(0,.04f,.035f),(.004f,.064f,.031f),(.014f,.071f,.027f),(.026f,.061f,.023f)],n);
            stamp.Fill(pieces["lens"],rim,.024f,.063f,.016f,tall?0x2a3036u:0x34383cu,n);
        }
        void Optic(Vector3 q,float r,bool on){
            var surface=on?Lamp:pieces["lens"];
            uint bulb=on?0xfff0dau:0x5c6366u;
            if(close){
                Gasket.Rod(q-face*.01f,q+face*.012f,r*1.08f,0x121518,14);
                Alloy.Lathe(q,face,[(.009f,r),(.019f,r*.96f),(.021f,r*.89f),(.013f,r*.76f)],0xbab8ae,18);
                surface.Ellipsoid(q+face*.012f,V(r*.769f,r*.769f,r*.269f),bulb,14,7,
                    new Basis(-u*hand,Y,face));
                Alloy.Disk(q+face*.033f+Y*(r*.32f)-u*(r*.16f),face,r*.121f,0xe4e1d8,10);
            }else surface.Disk(q,face,r,bulb,10);
        }
        var centre=stamp.At(-.113f,tall?-.027f:-.01f,.072f);
        Optic(centre,tall?.072f:.069f,true);
        Optic(stamp.At(.047f,tall?.002f:.001f,.071f),tall?.068f:.057f,false);
        Glare.Sprite(pieces["glare"],centre+face*.042f,-Z,1.116f,0xffefd7,-2);
        if(tall){
            Vector3 a=stamp.At(-.221f,-.169f,.087f),b=stamp.At(-.149f,.107f,.087f);
            Vector3 c=stamp.At(.174f,.181f,.087f),d=stamp.At(.166f,-.069f,.087f);
            Pilot.Tube([a,a.Lerp(b,.821f),b+V(0,-.013f,0),b+u*.026f,c-u*.021f,c-Y*.017f,d],.012f,0xeef4f6,close?7:4);
            Pilot.Rod(a+u*.048f+Y*.006f,d-u*.039f,.007f,0xc0c7ca,5);
            Amber.Rod(c-u*.102f-Y*.037f,c-u*.019f-Y*.037f,.013f,0xe69546,6);
        }else{
            Pilot.Rod(stamp.At(-.178f,.068f,.081f),stamp.At(.11f,LocalVan?.051f:.102f,.081f),
                .01f,0xebedde,close?7:4);
            Amber.Box(stamp.At(.13f,.024f,.082f),V(.057f,.127f,.015f),0xca6e21,RY(-hand*.172f));
        }
        if(far)return;
        var extra=new Die(V(hand*(w-.235f),LocalVan?.456f:tall?.451f:.536f,F+.071f),u,Y,face);
        Vector2[] recess=[new(-.157f,-.087f),new(.171f,-.069f),new(.187f,.081f),new(-.186f,.062f)];
        extra.Stop(Gasket,recess,0,.046f,.024f,.061f,0x1c2023,n);
        extra.Roll(Trim,recess,0x404346,[(0,.045f,.024f),(.013f,.058f,.024f),(.024f,.052f,.019f)],n);
        var spot=extra.At(.026f,.001f,.067f);
        Alloy.Rod(spot-u*.062f,spot+u*.061f,.034f,0x9b9d9c,close?11:6);
        Pilot.Rod(spot+face*.033f-u*.042f,spot+face*.033f+u*.031f,.013f,0xdedbc8,7);
        // Diagonal moulding from the lamp to the glass.
        var die=new Die(V(hand*(w-.167f),0,F+.019f),u,Y,face);
        float low=WaistLine;
        Vector2[] shoulder=[new(-.21f,low+.02f),new(.146f,low+.049f),
            new(.131f,CowlTop-.037f),new(-.013f,CowlTop-.039f)];
        die.Stop(Paint,shoulder,0,.022f,.036f,.056f,0xe1e1e1,n);
        die.Roll(Paint,shoulder,White,[(.002f,.021f,.034f),(.026f,.049f,.026f),(.036f,.052f,.021f)],n);
        die.Fill(Paint,shoulder,.035f,.052f,.023f,White,n);
        if(close){
            var u1=die.At(.06f,low+.168f,.054f);
            if(!LocalVan){
                Gasket.Round(u1+Y*.085f,V(.063f,.249f,.028f),.013f,0x222629,2,RY(-hand*.172f));
                Paint.Rod(u1+Y*.194f+u*.021f+face*.022f,u1-Y*.016f+u*.021f+face*.021f,.009f,0xe2e2e2,6);
            }
            var part=V(hand*(w-.269f),.274f,F+.081f);
            Gasket.Round(part,V(.443f,.059f,.172f),.023f,0x26292a,2);
        }
    }

}
