using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.Nautical;
using static Kammweg.VehicleArt;
namespace Kammweg;

/// <summary>Local passenger ferry. Steel displacement hull, mast, enclosed saloons,
/// wing bridges, stern rescue launch and a foam wake in the ship's frame.</summary>
public sealed partial class Pilotage
{
    static Model Boat()
    {
        Model kit=new();
        Lines form=new(9.76f,39.6f,2.4f,false);
        Plates(kit,form);
        const uint snow=0xf5f2e8,blue=0x28415a,orange=0xe66a28,night=0x192331,frame=0x191f24;
        Surface steel=kit["plating"],rubber=kit["rubber"],glass=kit["window"],spar=kit["iron"],paint=kit["enamel"];
        Loft(steel,[new(2.31f,4.27f,-10.51f,12.58f,.87f),new(2.92f,4.33f,-10.53f,12.58f,.77f),
                new(4.79f,4.33f,-9.82f,12.34f,.58f),new(5.14f,4.33f,-9.71f,12.31f,.49f)],snow);
        steel.Round(V(0,5.13f,1.26f),V(9.11f,.312f,23.24f),.148f,snow,2);
        paint.Round(V(0,5.302f,1.32f),V(9.07f,.093f,23.21f),.046f,0x535f64,1);
        Loft(steel,[new(5.26f,3.376f,-9.72f,9.21f,.54f),new(6.76f,3.382f,-8.7f,9.06f,.44f),
                new(7.54f,3.34f,-8.1f,9.06f,.41f)],snow);
        steel.Round(V(0,7.58f,.32f),V(7.09f,.296f,18.57f),.143f,snow,2);
        paint.Round(V(0,7.747f,.37f),V(7.07f,.066f,18.54f),.031f,0x525b60,1);
        // Raked bridge windows under the rain lip of the bridge roof.
        Loft(steel,[new(7.51f,3.41f,-8.88f,-2.36f,.56f),new(8.43f,3.768f,-9.27f,-2.09f,.73f)],snow);
        Loft(glass,[new(8.42f,3.73f,-9.27f,-2.11f,.73f),new(9.86f,4.112f,-9.64f,-1.92f,.89f)],0x233d48);
        Loft(steel,[new(9.85f,4.377f,-9.86f,-1.74f,.91f),new(10.03f,4.31f,-9.8f,-1.77f,.9f),
                 new(10.28f,4.04f,-9.54f,-2.04f,.93f)],snow);
        for(int i=-3;i<=3;i++){
            float x=i*1.042f;
            spar.Beam(V(x*.937f,8.4f,-9.33f),V(x,9.88f,-9.71f),.118f,.116f,night);
            spar.Beam(V(x*.935f,8.4f,-2.03f),V(x,9.88f,-1.846f),.116f,.118f,night);
            if(i<3){
                float at=x+.52f;
                spar.Rod(V(at-.283f,8.46f,-9.36f),V(at+.23f,9.49f,-9.64f),.019f,frame,5);
                spar.Beam(V(at-.185f,9.33f,-9.63f),V(at+.512f,9.29f,-9.61f),.034f,.041f,frame);
            }
        }
        for(int k=-2;k<=2;k++){
            var mid=V(1.38f*k,3.987f,-10.245f);
            var tilt=RX(.366f);
            rubber.Round(mid,V(1.322f,1.54f,.118f),.054f,frame,2,tilt);
            glass.Round(mid-Z*.069f,V(1.267f,1.471f,.112f),.048f,0x23313c,2,tilt);
            glass.Box(V(k*1.23f,4.08f,12.529f),V(1.131f,1.34f,.09f),night);
            glass.Box(V(k*1.11f,6.42f,9.112f),V(.972f,1.23f,.16f),night);
        }
        for(int i=-2;i<=2;i++){
            var mid=V(1.11f*i,6.42f,-8.983f);
            var tilt=RX(.576f);
            rubber.Round(mid,V(1.135f,1.34f,.204f),.087f,frame,2,tilt);
            glass.Round(mid-Z*.096f,V(1.073f,1.23f,.16f),.067f,0x263947,2,tilt);
        }
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<13;j++){
                float s=-8.04f+1.562f*j;
                if(j!=11){
                    rubber.Round(V(4.339f*side,4.021f,s),V(.117f,1.493f,1.582f),.057f,frame,2);
                    glass.Round(V(4.38f*side,4.02f,s),V(.146f,1.369f,1.459f),.071f,0x30414d,2);
                    if(j%3!=1)kit["room"].Box(V(4.456f*side,4.618f,s),V(.033f,.047f,.698f),0xffcf84);
                }
                if(j<9){
                    rubber.Box(V(3.393f*side,6.483f,s+1.53f),V(.17f,1.441f,1.592f),frame);
                    glass.Box(V(3.457f*side,6.49f,s+1.53f),V(.129f,1.314f,1.444f),0x293f4b);
                    if(j%3==0)kit["room"].Box(V(3.534f*side,7.033f,s+1.51f),V(.034f,.041f,.693f),0xffd19f);
                }
                if(j<5)spar.Beam(V(3.812f*side,8.414f,-8.388f+1.34f*j),V(4.19f*side,9.96f,-8.419f+1.385f*j),.127f,.131f,frame);
            }
            float zDoor=-8.04f+1.562f*11;
            spar.Round(V(4.411f*side,3.56f,zDoor),V(.193f,2.25f,1.21f),.092f,frame,2);
            paint.Round(V(4.487f*side,3.58f,zDoor),V(.143f,2.1f,1.07f),.068f,snow,2);
            glass.Round(V(4.582f*side,4.01f,zDoor),V(.13f,1.11f,.78f),.061f,night,2);
            spar.Box(V(4.61f*side,3.38f,zDoor+.35f),V(.12f,.064f,.21f),night);
            spar.Box(V(4.35f*side,2.54f,0),V(.14f,.184f,17.4f),blue);
            // Chafe strip, fairleads, tyres in pairs and orange mooring floats.
            for(int j=0;j<5;j++){
                float z=-8.05f+5.73f*j;
                var position=form.Edge(form.U(z),side,.63f);
                for(int l=0;l<(j==4?1:2);l++){
                    float a=z+l*.943f;
                    var centre=form.Edge(form.U(a),side,.63f)+side*X*.209f;
                    rubber.Torus(centre,X,.373f,.134f,0x2d2927,24,7);
                    spar.Rod(centre+Y*.376f,centre+Y*1.029f-Z*.29f,.036f,0xb09262,6);
                    spar.Rod(centre+Y*.964f-Z*.29f,centre-side*X*.57f+Y*.99f-Z*.73f,.042f,0xa58961,6);
                }
                if(j==3||j==0){
                    var centre=form.Edge(form.U(z+1.83f),side,.64f)+side*X*.28f;
                    paint.Ellipsoid(centre,V(.292f,.407f,.314f),orange,16,8);
                    spar.Rod(centre+Y*.36f,centre+Y*.918f-side*X*.26f,.038f,0xaf996f,6);
                }
                var drain=form.Edge(form.U(z),side,.86f);
                rubber.Round(drain+side*X*.046f,V(.12f,.21f,.56f),.057f,frame,2);
            }
            for(int j=0;j<24;j++){
                float u=.17f+j*.034f;
                rubber.Beam(form.Edge(u,side,.527f),form.Edge(u+.0341f,side,.527f),.138f,.12f,0x53463a);
            }
            for(int j=0;j<7;j++){
                float u=.035f*j;
                Safety(spar,form.Edge(u,side),form.Edge(u+.035f,side),1.093f,1.31f,.054f,snow);
            }
            for(int j=0;j<5;j++){
                float u=.815f+.037f*j;
                Safety(spar,form.Edge(u,side),form.Edge(u+.037f,side),1.06f,1.27f,.054f,snow);
            }
            Safety(spar,V(side*4.42f,5.32f,-9.6f),V(side*4.42f,5.32f,11.86f),1.12f,1.64f,.054f,snow);
            Safety(spar,V(side*3.48f,7.77f,-1.62f),V(side*3.48f,7.77f,9.12f),1.11f,1.37f,.051f,snow);
            Ladder(kit,V(side*3.38f,2.77f,-13.17f),V(side*3.38f,5.23f,-10.11f),.87f,snow);
            Buoy(kit,V(4.527f*side,6.12f,6.92f),X,.338f);
            Buoy(kit,V(4.527f*side,6.01f,-7.95f),X,.304f);
            Buoy(kit,V(4.15f*side,3.69f,-11.54f),X,.281f);
            var (bow,stern)=(form.Edge(.148f,side,.781f),form.Edge(.224f,side,.781f));
            var normal=(bow-stern).Cross(Y).Normalized();
            Identity(kit,0,(bow+stern)*.5f+normal*(.226f*side),(bow-stern)*side,Y*1.25f);
            var fair=form.Edge(.105f,side,.81f);
            var along=(form.Edge(.113f,side,.81f)-fair).Normalized();
            var dir=Y.Cross(along)*side;
            var frameA=Frame(-dir,Y);
            spar.Round(fair+dir*.156f,V(.85f,.23f,.16f),.079f,0xaead9d,1,frameA);
            rubber.Round(fair+dir*.245f,V(.69f,.152f,.149f),.067f,frame,1,frameA);
            var davit=form.Edge(.109f,side,.451f);
            spar.Round(davit+dir*.068f,V(.95f,.784f,.196f),.076f,0x966d50,1,frameA);
            rubber.Box(davit+dir*.182f,V(.81f,.647f,.086f),0x241e1b,frameA);
            spar.Rod(davit+dir*.225f-Y*.239f,davit+dir*.27f+Y*.23f,.084f,0x6a4832,7);
            spar.Rod(davit+dir*.245f-Y*.232f-along*.32f,davit+dir*.245f-Y*.232f+along*.32f,.089f,0x8e5e3a,8);
            for(int k=0;k<6;k++){
                var a=form.Edge(.116f,side,.165f+.052f*k);
                paint.Box(a+dir*.135f,V(.19f,.047f,.045f),snow,frameA);
            }
            for(int j=0;j<3;j++){
                float z=2.68f+j*1.2f;
                var origin=V(side*2.39f,7.8f,z);
                spar.Rod(origin,origin+Y*1.346f,.314f,frame,12,true,.23f);
                spar.Rod(origin+Y*1.29f,origin+Y*1.672f+Z*.261f,.227f,0x413b32,12);
            }
            paint.Box(V(side*2.39f,8.231f,3.97f),V(1.47f,.853f,4.35f),blue);
            steel.Round(V(3.13f*side,6.15f,10.69f),V(1.37f,.85f,4.29f),.37f,orange,3);
            spar.Rod(V(3.16f*side,10.26f,-6.8f),V(3.16f*side,12,-6.8f),.051f,snow,6,true,.023f);
            paint.Box(V(4.29f*side,10.11f,-6.64f),V(.31f,.23f,.63f),frame);
            kit[side>0?"marker":"red"].Box(V(4.44f*side,10.139f,-6.64f),V(.15f,.188f,.22f),side>0?0x297837u:0xbb2212u);
            for(int j=0;j<6;j++){
                float z=-8.2f+3.74f*j;
                steel.Box(V(4.136f*side,7.26f,z),V(.171f,.13f,.61f),frame);
                spar.Rod(V(4.136f*side,7.25f,z),V(4.136f*side,6.2f,z),.053f,snow,6);
                kit["room"].Box(V(4.19f*side,7.328f,z),V(.14f,.104f,.43f),0xffd0a6);
            }
        }
        Safety(spar,form.Edge(1,-1),form.Edge(1,1),1.072f,1.19f,.052f,snow);
        Safety(spar,V(-4.42f,5.32f,12.41f),V(4.42f,5.32f,12.41f),1.13f,1.11f,.049f,snow);
        Safety(spar,V(-4.42f,5.32f,-10.14f),V(4.42f,5.32f,-10.14f),1.13f,1.11f,.049f,snow);
        Identity(kit,14,V(0,3.11f,12.635f),X*5.61f,Y*1.21f);
        // Foredeck windlass, fairleads and mooring bitts.
        for(int i=-1;i<=1;i+=2){
            spar.Rod(V(i*2.21f,2.98f,-14.87f),V(i*2.21f,3.77f,-14.87f),.142f,frame,9);
            spar.Rod(V(i*2.21f,3.74f,-14.87f),V(i*2.21f,3.827f,-14.87f),.191f,0x9b7131,9);
        }
        spar.Box(V(0,3.21f,-15.473f),V(2.06f,.64f,1.55f),0x525b65);
        spar.Rod(V(-1.26f,3.58f,-15.473f),V(1.26f,3.58f,-15.473f),.287f,0x987143,16);
        spar.Rod(V(0,7.717f,1.68f),V(0,15.29f,1.68f),.219f,snow,12,true,.058f);
        for(int i=0;i<3;i++){
            float y=11+i*1.34f;
            spar.Beam(V(-1.59f,y,1.64f),V(1.59f,y,1.64f),.14f,.141f,snow);
            spar.Rod(V(-1.56f,y,1.64f),V(0,y-.86f,1.64f),.034f,snow,6);
            spar.Rod(V(1.56f,y,1.64f),V(0,y-.86f,1.64f),.034f,snow,6);
        }
        spar.Box(V(0,11.93f,1.33f),V(3.28f,.42f,.66f),0xcacdd3);
        paint.Ellipsoid(V(0,9.59f,-.21f),V(.744f,.79f,.744f),snow,16,10);
        spar.Rod(V(0,7.81f,-.21f),V(0,9,-.21f),.231f,snow,12);
        spar.Rod(V(0,2.43f,16.41f),V(0,6.8f,16.41f),.112f,snow,8,true,.045f);
        paint.Ellipsoid(V(-1.21f,8.63f,7.13f),V(.69f,.81f,.69f),snow,16,10);
        Glare.Sprite(kit["glare"],new Vector3(0,13.61f,1.38f),-Z,2.4f,0xffe7b4,-6);
        return kit;
    }
}
