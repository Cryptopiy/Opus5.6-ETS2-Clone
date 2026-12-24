using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    // Lifting ramp geometry is in hinge coordinates. The cylinder and retaining
    // wire connect real anchor points in this frame to brackets on the bed.
    static void FoldingRamp(Model m,float tail,int i)
    {
        float x=.784f*i;
        var origin=V(x,1.293f,tail-.119f);
        var tilt=RX(-.093f);
        Vector3 u=tilt.Y,n=tilt.Z,e=X*i;
        Vector3 Local(float r,float h,float z)=>origin+e*r+u*h+n*z;
        Surface plate=m["shipyard"],wood=m["sawn"],zinc=m["exposed"],black=m["enclosure"];
        Surface silver=m["alloy"];
        const float h=2.271f;
        const uint worn=0x304f70;
        for(int k=-1;k<=1;k+=2){
            float along=k*.342f;
            Vector3 axis=e*k;
            var leg=Local(along,0,0);
            Vector2[] cut=[new(-.143f,.012f),new(.101f,.017f),new(.111f,.31f),new(.108f,1.858f),
                new(.086f,h-.119f),new(.013f,h),new(-.083f,h),new(-.132f,1.982f),new(-.16f,.274f)];
            var channel=new Die(leg,n,u,axis);
            channel.Stop(plate,cut,.005f,.016f,.033f,.037f,Hauler,3);
            // Flanges around each upright and return at the high end.
            channel.Roll(plate,cut,0x446482,[(0,.048f,.034f),(.003f,.052f,.033f),(.022f,.051f,.029f),(.024f,.014f,.023f)],3);
            channel.Roll(plate,cut,worn,[(0,-.041f,.029f),(.0f,.048f,.034f)],3);
            channel.Roll(plate,cut,Hauler,[(.022f,-.015f,.024f),(.022f,-.043f,.025f),
                (.018f,-.046f,.028f),(.003f,-.046f,.029f),(0,-.041f,.029f)],3);
            for(int j=0;j<7;j++){
                float level=.198f+j*.296f;
                zinc.Round(Local(along,level,.116f),V(.059f,.086f,.021f),.006f,0x695f50,2,tilt);
                Rivet(m,Local(along,level,.127f),n,.011f,0xa49b90);
                for(int sign=-1;sign<=1;sign+=2)Rivet(m,Local(along+.021f*k,level,.059f*sign),axis,.012f);
            }
            plate.Round(Local(along,1.11f,-.096f),V(.121f,2.14f,.049f),.009f,worn,2,tilt);
            var saddle=leg-axis*.018f;
            plate.Round(saddle-Z*.094f-Y*.063f,V(.197f,.154f,.286f),.019f,0x385771,3);
            zinc.Rod(saddle-axis*.076f,saddle+axis*.063f,.094f,0x605e55,23);
            silver.Lathe(saddle,axis,[(.057f,.079f),(.07f,.076f),(.078f,.067f),(.078f,.042f),
                (.073f,.04f),(.072f,.021f)],0x858074,18);
            Rivet(m,saddle+axis*.076f,axis,.026f,0x736855);
        }
        plate.Round(Local(0,.084f,-.013f),V(.698f,.091f,.213f),.013f,worn,2,tilt);
        zinc.Rod(Local(-.331f,0,0),Local(.331f,0,0),.052f,0x484742,21);
        plate.Round(Local(0,h-.049f,-.028f),V(.674f,.089f,.144f),.011f,0x355d7a,2,tilt);
        for(int j=0;j<13;j++){
            float y=.105f+(j+.5f)*.16f;
            var centre=Local(0,y,-.031f);
            Slat(wood,centre,X,n,.608f,.156f,.088f,j+i*128,Blend(0x9d9d97,0xd3dddc,Hash(j+63*i)));
            for(int k=-1;k<=1;k+=2){
                LagBolt(m,centre+e*(.238f*k)+n*.044f,n);
                LagBolt(m,centre+e*(.243f*k)-n*.044f,-n);
            }
        }
        for(int j=0;j<7;j++){
            float b=.185f+j*.302f;
            var anchor=Local(0,b,.046f);
            plate.Round(anchor,V(.628f,.064f,.078f),.009f,Hauler,2,tilt);
            zinc.Round(anchor+n*.034f,V(.589f,.039f,.022f),.004f,0x8c867d,1,tilt);
            for(int k=-13;k<=13;k++){
                var foot=anchor+X*(k*.0213f)+n*.043f;
                var crown=foot+n*.018f;
                float reach=.0098f;
                for(int sign=-1;sign<=1;sign+=2){
                    var basep=foot+X*(reach*sign);
                    zinc.Quad(basep-u*.018f,basep+u*.018f,crown+u*.018f,crown-u*.018f,
                        k%3==0?0x9f998du:0x797367u,n);
                    zinc.FlatTri(basep+u*.018f,foot+u*.018f,crown+u*.018f,0x736d63,u);
                }
            }
            // Retaining strip on the forward face of the gate.
            plate.Round(Local(0,b-.019f,-.091f),V(.614f,.041f,.039f),.004f,0x304968,1,tilt);
        }
        ChevronPanel(m,Local(0,.748f,.126f),tilt,i);
        ReturnSpring(m,origin,tilt,i);
        LiftingRam(m,origin,tilt,i);
        HazardBeacon(m,Local(.157f,h+.01f,-.014f));
    }

    static void ChevronPanel(Model m,Vector3 c,Basis b,int i)
    {
        var zinc=m["exposed"];var film=m["boards"];
        var n=b.Z;var u=b.X*i;var v=b.Y;
        var p=c+n*.014f;
        zinc.Round(c,V(.409f,.409f,.023f),.008f,0x625e51,2,b);
        film.Rect(p,u*.393f,v*.393f,0xcac7b8,n);
        // Stripes clipped to a square with the outer corner facing traffic.
        Vector3 Point(float x,float y)=>p+n*.0013f+(u*x+v*y)*.1965f;
        for(int j=-1;j<=1;j+=2){
            film.Quad(Point(-j,-.78f*j),Point(-j,-.144f*j),Point(.144f*j,j),Point(.78f*j,j),0xa21d19,n);
        }
        for(int k=-1;k<=1;k+=2){
            for(int a=-1;a<=1;a+=2)Rivet(m,p+u*(k*.168f)+v*(a*.168f)+n*.002f,n,.011f,0x787263);
        }
    }

    static void HazardBeacon(Model m,Vector3 p)
    {
        var seal=m["enclosure"];var zinc=m["exposed"];var lamp=m["strobe"];
        seal.Lathe(p,Y,[(-.037f,.086f),(.034f,.096f),(.052f,.096f),(.058f,.082f),(.058f,0)],0x202121,19);
        zinc.Lathe(p,Y,[(.007f,.092f),(.011f,.103f),(.022f,.103f),(.031f,.094f)],0x5c5b55,24);
        zinc.Torus(p+Y*.05f,Y,.089f,.005f,0x807969,26,6);
        zinc.Rod(p+Y*.052f,p+Y*.096f,.033f,0x8f7e66,12);
        m["flash"].Ellipsoid(p+Y*.105f,V(.036f,.026f,.036f),0xffb640,15,7);
        lamp.Lathe(p,Y,[(.053f,.079f),(.067f,.077f),(.132f,.068f),(.152f,.066f),
            (.161f,.059f),(.167f,.038f),(.168f,0)],0xffa810,28);
        Glare.Sprite(m["glare"],p+Y*.119f,Y,.823f,0xff8423,-10);
    }
}
