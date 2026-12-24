using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class Port
{
    const uint Ochre=0xe6a328,Graphite=0x434647,Ash=0x4e5053;
    internal static readonly Vector3 DriverChair=V(-.093f,2.127f,1.966f);
    static void Stacker(out Model shell,out Model trim)
    {
        Model main=new(),fine=new();
        shell=main;trim=fine;
        var contact=main["fleetAO"];
        var body=main["foundry"];var iron=main["lead"];var black=main["rubber"];
        body.Round(V(0,1.168f,-.169f),V(1.678f,1.301f,6.651f),.112f,0x44433f,2);
        iron.Round(V(0,.698f,-.179f),V(2.42f,.663f,3.713f),.091f,0x393735,2);
        iron.Round(V(0,1.027f,2.639f),V(2.481f,1.167f,1.816f),.181f,0x333234,2);
        body.Round(V(0,1.319f,-.127f),V(3.564f,1.621f,2.951f),.114f,Ochre,2);
        body.Round(V(0,.937f,-3.596f),V(2.068f,.553f,.689f),.089f,0x3e3b38,2);
        body.Round(V(0,2.035f,1.624f),V(3.621f,.321f,3.88f),.124f,Ochre,2);
        iron.Box(V(0,1.803f,-1.621f),V(2.01f,.714f,1.137f),0x2d3233);
        body.Round(V(0,1.838f,-2.576f),V(1.449f,.678f,2.372f),.12f,0x514f47,1);
        for(int i=-1;i<=1;i+=2){
            contact.Rect(V(i*1.479f,.021f,FrontTruck),X*1.677f,-Z*1.619f,0xdfdfdf,Y);
            contact.Rect(V(i*1.611f,.021f,RearTruck),X*1.194f,-Z*1.439f,0xdfdfdf,Y);
            ReachWheel(main,fine,i,true);
            ReachWheel(main,fine,i,false);
            var axis=X*i;
            var at=V(1.797f*i,.0f,0);
            var tin=new Die(at,Z,Y,axis);
            Vector2[] outline=[new(-1.938f,.438f),new(1.289f,.438f),new(1.587f,1.697f),
                   new(2.266f,1.963f),new(2.278f,2.114f),new(-2.401f,2.114f)];
            tin.Stop(body,outline,0,.0f,.059f,.151f,Ochre,2);
            // Wrap-around fenders built from consecutive sections of the rolled pressing.
            Vector2[] outside=[new(-3.849f,1.722f),new(-3.363f,2.041f),new(-2.934f,2.081f),new(-2.193f,2.081f),new(-1.897f,1.948f),new(-1.736f,1.69f),new(-1.484f,.598f)];
            for(int j=0;j+1<outside.Length;j++){
                var a=outside[j];var b=outside[j+1];
                var p0=tin.At(a,-.412f);var p1=tin.At(b,-.412f);
                body.Beam(p0,p1,.164f,1.537f,Ochre,axis);
                var edge=axis*.782f;
                iron.Beam(p0+edge,p1+edge,.038f,.049f,0x40382e,axis);
                var lug=p0+edge;
                fine["gunmetal"].Rod(lug-axis*.041f,lug+axis*.037f,.043f,0x665238,6);
            }
            // Mud flaps and weight-bearing rims.
            body.Round(V(i*1.527f,2.023f,RearTruck),V(1.057f,.147f,2.259f),.038f,0x715b30,2);
            black.Box(V(i*1.661f,.719f,3.506f),V(.733f,1.086f,.073f),0x2b2c2d,RX(-.103f));
            var pad=tin.At(-.97f,1.268f,.021f);
            var shaft=tin.At(-.126f,1.287f,.021f);
            iron.Box(pad,V(.043f,1.032f,.979f),0x222521);
            body.Box(pad+axis*.033f,V(.061f,.987f,.935f),Ochre);
            iron.Box(pad+axis*.076f,V(.024f,.67f,.761f),0x25231f);
            for(int j=-4;j<=4;j++)
                fine["foundry"].Box(pad+axis*.102f+Y*(.071f*j),V(.053f,.031f,.719f),Ochre,RZ(i*.42f));
            body.Rod(shaft,shaft+axis*.04f,.277f,Ochre,17);
            for(int k=0;k<8;k++){
                var p=shaft+.239f*RX(PI*k/4).Y;
                fine["gunmetal"].Rod(p+axis*.031f,p+axis*.068f,.023f,0x5c4832,6);
            }
            foreach(float z in new[]{-1.558f,-.457f,.307f,1.112f}){
                var edge=tin.At(z,1.32f,.018f);
                iron.Box(edge,V(.032f,1.473f,.015f),0x342e25);
                for(int l=0;l<4;l++){
                    var pin=edge+V(0,l*.391f-.579f,.063f);
                    fine["iron"].Rod(pin-axis*.033f,pin+axis*.065f,.028f,0x554331,6);
                }
            }
            iron.Box(tin.At(-.671f,.739f,.032f),V(.026f,.034f,1.761f),0x4f4130);
            Stamp(main,21,tin.At(-.954f,1.932f,.042f),-Z*i*.774f,Y*.219f);
            AccessSteps(main,fine,i);
        }
        Counterweight(main,fine);
        ReachCab(main,fine);
        HydraulicArm(main,fine);
        ContainerHead(main,fine);
    }
}
