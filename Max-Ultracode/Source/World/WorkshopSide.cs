using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class Port
{
    // Two continuous hoops with floor flanges over individual bolt groups.
    static Model Protect()
    {
        Model kit=new();
        var paint=kit["signal"];var dark=kit["iron"];var frame=kit["galva"];
        for(int i=-1;i<=1;i+=2){
            float x=i*.819f;
            frame.Round(V(x,.018f,0),V(.238f,.036f,.212f),.014f,0x735d51,1);
            dark.Rod(V(x,.036f,0),V(x,.108f,0),.074f,0x503c2f,14);
            paint.Rod(V(x,.105f,0),V(x,.899f,0),.052f,0xf2bc24,12);
            dark.Rod(V(x,.27f,0),V(x,.48f,0),.0537f,0x191c1b,12);
            for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2){
                var tip=V(x+.082f*k,.033f,.074f*j);
                frame.Rod(tip,tip+Y*.018f,.016f,0x837363,6);
            }
            Vector3 Arc(float a)=>V((.68f+.139f*Cos(a))*i,.898f+.139f*Sin(a),0);
            Vector3[] curve=new Vector3[10];
            for(int k=0;k<10;k++)curve[k]=Arc(k*PI/18);
            paint.Tube(curve,.052f,0xf4af24,12);
        }
        foreach(float height in new[]{.584f,1.037f}){
            float radius=height>.7f?.052f:.034f;
            float span=height>.7f?.683f:.8f;
            paint.Rod(V(-span,height,0),V(span,height,0),radius,0xe3aa29,12);
            for(int i=-1;i<=1;i++)dark.Rod(V(i*.431f-.091f,height,0),V(i*.431f+.091f,height,0),radius+.0019f,0x1e1f1f,12);
        }
        return kit;
    }

    static Model CrewHatch()
    {
        var kit=new Model();
        var steel=kit["freshsteel"];var hatch=kit["hatch"];var dark=kit["iron"];
        var rail=kit["galva"];var red=kit["enamel"];
        dark.Box(V(0,1.183f,.027f),V(1.234f,2.351f,.067f),0x2d3031);
        hatch.Box(V(0,1.167f,.069f),V(1.084f,2.261f,.056f),0xc9c7bc);
        for(int i=-1;i<=1;i+=2){
            rail.Box(V(i*.599f,1.21f,.112f),V(.082f,2.395f,.142f),0x5f5e54);
            hatch.Box(V(.583f*i,1.222f,.182f),V(.038f,2.346f,.016f),0xb6b8b2);
        }
        dark.Box(V(0,2.389f,.107f),V(1.318f,.076f,.203f),0x525550);
        for(int i=0;i<3;i++){
            var hinge=V(.526f,.242f+.876f*i,.12f);
            dark.Box(hinge,V(.103f,.072f,.053f),0x56514a);
            rail.Rod(hinge-Y*.062f+Z*.013f,hinge+Y*.062f+Z*.013f,.024f,0x81694d,9);
        }
        var light=V(.162f,1.724f,.104f);
        dark.Box(light,V(.439f,.903f,.042f),0x3f382b);
        steel.Box(light+Z*.018f,V(.389f,.864f,.032f),0x958c7c);
        kit["inlet_window"].Box(light+Z*.032f,V(.346f,.819f,.013f),0xd8ae75);
        var key=V(-.418f,1.09f,.117f);
        rail.Round(key-Y*.063f,V(.103f,.243f,.051f),.013f,0x787777,1);
        dark.Rod(key-Y*.122f,key-Y*.122f+Z*.043f,.018f,0x35312d,9);
        rail.Tube([key,key+Z*.122f,key+Z*.149f+X*.02f,key+Z*.15f+X*.203f],.023f,0x918b77,12,true);
        var fitting=V(0,2.68f,.18f);
        dark.Box(fitting+Y*.049f,V(.588f,.126f,.354f),0x453e35);
        kit["street_lamp"].Box(fitting-Y*.051f,V(.495f,.097f,.285f),0xffcf82);
        Glare.Sprite(kit["glare"],fitting+Z*.149f-Y*.062f,Z,1.113f,0xffcb85,-12);
        for(int i=-4;i<=4;i++)rail.Rod(fitting+V(i*.051f,-.099f,.151f),fitting+V(i*.051f,.031f,.151f),.007f,0x4c443c,6);
        for(int j=0;j<2;j++){
            var plate=V(1.463f,2.063f-.554f*j,.096f);
            hatch.Round(plate,V(1.061f,.512f,.03f),.012f,0x645546,1);
            Notice(kit,j+1,plate+Z*.017f,X*1.043f,Y*.511f);
        }
        var wire=V(-.915f,1.381f,.105f);
        rail.Tube([wire,V(-.915f,2.579f,.105f),V(-.812f,2.685f,.105f),fitting],.019f,0x7d7771,9);
        steel.Box(wire,V(.201f,.276f,.166f),0xa4a69e);
        dark.Rod(wire+Z*.074f,wire+Z*.124f,.043f,0x20231d,12);
        red.Rod(wire+Z*.116f,wire+Z*.158f,.031f,0xa53018,12);
        var mat=V(0,.026f,.491f);
        dark.Box(mat,V(1.365f,.052f,.597f),0x312f2c);
        for(int i=-16;i<=16;i++)rail.Box(mat+X*(.04f*i)+Y*.029f,V(.013f,.021f,.563f),0x716757);
        return kit;
    }

    static Model Fireline()
    {
        var kit=new Model();
        var mount=kit["steel"];var paint=kit["enamel"];
        var coil=kit["rubber"];var pipe=kit["galva"];
        var pivot=V(0,1.577f,.29f);
        mount.Box(pivot-Z*.24f,V(.367f,.416f,.157f),0x494945);
        mount.Rod(pivot-Z*.204f,pivot+Z*.166f,.139f,0x58554c,15);
        for(int i=-1;i<=1;i+=2){
            var end=pivot+Z*(.146f*i);
            paint.Rod(end,end+Z*.023f,.378f,0x832d21,32);
            paint.Torus(end+Z*.015f,Z,.377f,.017f,0x661914,32,8);
        }
        paint.Rod(pivot+Z*.164f,pivot+Z*.171f,.333f,0xa33727,32);
        var rim=pivot+Z*.173f;
        for(int i=0;i<6;i++){
            var spoke=V(Cos(i*PI/3),Sin(i*PI/3),0);
            paint.Rod(rim+spoke*.081f,rim+spoke*.299f,.017f,0x872d21,7);
            var boss=rim+spoke*.314f;
            mount.Rod(boss,boss+Z*.014f,.016f,0x878172,6);
        }
        pipe.Rod(rim-Z*.006f,rim+Z*.078f,.101f,0x7c7466,18);
        mount.Rod(rim+Z*.071f,rim+Z*.161f,.063f,0x494543,12);
        for(int j=0;j<6;j++)coil.Torus(pivot+Z*(j*.041f-.113f),Z,.321f,.023f,0x462e23,26,6);
        var left=V(-.306f,1.56f,.31f);
        var right=V(.326f,1.56f,.31f);
        coil.Tube([right,V(.314f,.697f,.36f),V(.267f,.459f,.358f),V(.176f,.351f,.34f),V(.021f,.297f,.31f),V(-.134f,.32f,.298f),V(-.241f,.391f,.284f),V(-.31f,.611f,.244f),left],.033f,0x252123,10);
        var nozzle=V(-.32f,.69f,.263f);
        paint.Rod(nozzle,nozzle+Y*.342f,.054f,0x8e291c,10);
        for(int i=0;i<3;i++)pipe.Rod(nozzle+Y*(.139f*i),nozzle+Y*(.139f*i+.041f),.062f,0x827964,9);
        mount.Box(V(0,2.284f,.074f),V(.367f,.174f,.016f),0x631c15);
        Notice(kit,12,V(0,2.284f,.087f),X*.368f,Y*.171f);
        return kit;
    }
}
