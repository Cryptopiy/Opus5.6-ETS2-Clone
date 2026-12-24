using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;
public sealed partial class Shipping
{
    static Model Feeder()
    {
        Model kit=new();
        Nautical.Plates(kit,new(28.4f,172,Freeboard,true));
        Outfitting(kit,false);
        var deck=kit["steel"];
        var paint=kit["plating"];
        var glass=kit["window"];
        const uint snow=0xe0dfd6;
        deck.Box(V(0,7.26f,-4),V(22.8f,.34f,87),0x6d7277);
        paint.Box(V(0,12.76f,55.8f),V(19.2f,11.31f,16.3f),snow);
        paint.Box(V(0,18.733f,54.89f),V(21.3f,1.3f,13.07f),0xcac9be);
        paint.Box(V(0,20.78f,54.1f),V(17.2f,3.8f,10.43f),0xf0f0ee);
        paint.Box(V(0,23.2f,54.1f),V(22.31f,2.4f,12.06f),snow);
        paint.Box(V(0,24.16f,51.2f),V(28.52f,.67f,9.45f),snow);
        paint.Box(V(0,25.15f,51.1f),V(22.4f,2.13f,8.4f),0xf2f1e7);
        paint.Box(V(0,26.313f,51.04f),V(23.62f,.34f,9.56f),snow);
        deck.Box(V(0,17.4f,68.12f),V(10.27f,18.17f,5.15f),0x294253);
        paint.Box(V(0,22.94f,68.12f),V(10.32f,2.81f,5.21f),0x992d21);
        deck.Box(V(0,26.42f,68.12f),V(10.7f,.89f,5.41f),0x20201f);
        for(int i=-2;i<=2;i++)
            deck.Rod(V(i*1.72f,26.7f,68.7f),V(i*1.72f,28.4f,69.24f),.67f,0x272829,10);
        for(int i=-7;i<=7;i++){
            glass.Box(V(i*1.431f,25.225f,46.84f),V(1.288f,1.35f,.131f),0x233640,RX(-.137f));
            glass.Box(V(i*1.431f,25.225f,55.31f),V(1.27f,1.19f,.129f),0x26373e);
        }
        for(int i=-1;i<=1;i+=2){
            for(int j=0;j<4;j++){
                kit[j==2||j==3?"inlet_window":"window"].Box(V(i*11.247f,25.18f,48.23f+j*1.84f),V(.161f,1.22f,1.52f),j>=2?0xffdda3u:0x2a3438u);
                for(int l=0;l<6;l++)
                    kit[l==0||j==2?"inlet_window":"window"].Box(V(i*9.63f,9.66f+j*2.39f,49.57f+l*2.48f),V(.133f,.85f,.72f),l==0||j==2?0xffbd70u:0x596668u);
                paint.Box(V(i*9.83f,8.35f+j*2.41f,55.84f),V(1.36f,.25f,16.55f),snow);
            }
            uint marker=i>0?0x19ed95u:0xff361au;
            var sidelamp=V(i*14.19f,25.08f,46.79f);
            deck.Box(sidelamp-Y*.05f,V(.386f,.886f,.641f),0x323837);
            kit["marker"].Box(sidelamp+X*i*.231f,V(.152f,.356f,.411f),marker);
            Glare.Quay(kit,sidelamp+X*i*.35f,1.71f,marker,-12,.144f);
            for(int k=-3;k<=3;k++){
                var foot=V(12.14f*i,7.383f,k*11.42f+.66f);
                var rod=foot+Y*2.63f;
                deck.Rod(foot,rod,.061f,snow,6);
                deck.Box(rod,V(.356f,.186f,.415f),0x3b4146);
                kit["street_lamp"].Box(rod-Y*.146f,V(.24f,.183f,.36f),0xffdfa1);
                Glare.Quay(kit,rod-Y*.22f,1.36f,0xffb163,-12,.109f);
            }
            deck.Box(V(i*11.4f,7.5f,-3.146f),V(.41f,1.36f,82),0x746e64);
            for(int j=-7;j<=7;j++){
                var a=V(i*14.15f,2.86f,j*5.31f);
                paint.Box(a,V(.18f,.146f,5.38f),0xcac8c2);
                for(int k=0;k<4;k++)
                    paint.Box(a+Y*(1.9f+k*.296f),V(.21f,.102f,.67f),0xe2dbbf);
            }
            Nautical.Identity(kit,10,V(i*14.13f,4.61f,5),-Z*i*10.51f,Y*3.63f);
            var boom=V(i*11.59f,12.1f,59.7f);
            deck.Beam(boom-X*i*2.08f,boom+Y*.42f,.5f,.5f,0xebe6d3);
            paint.Ellipsoid(boom+Y*1.74f,V(1.42f,1.32f,4.35f),0xdf4717,12,6);
            paint.Ellipsoid(boom+Y*2.32f,V(1.34f,.88f,3.86f),0xff6929,12,5);
            for(int j=-1;j<=1;j+=2){
                paint.Beam(boom+Z*j*2.61f,boom+Y*5.42f+Z*j*2.61f,.22f,.396f,snow);
                glass.Box(boom+V(i*1.34f,2.51f,j*.79f),V(.11f,.425f,1.12f),0x374855);
            }
        }
        var mast=V(0,26.427f,49.28f);
        deck.Rod(mast,mast+Y*9.2f,.34f,0xc0c1b6,9,true,.132f);
        for(int j=0;j<3;j++)
            paint.Box(mast+Y*(2.87f+j*2.17f),V(7.31f-j*1.35f,.336f,.462f),snow);
        kit["red"].Box(mast+Y*9.351f,V(.3f,.33f,.361f),0xfe4721);
        deck.Rod(V(0,8.43f,-80.6f),V(0,21.03f,-80.6f),.338f,0xe3e1d3,8,true,.136f);
        deck.Box(V(0,16.33f,-80.64f),V(4.916f,.197f,.263f),0xe0ded2);
        Glare.Quay(kit,mast+Y*9.622f,1.64f,0xff3212,-13,.049f);
        kit["street_lamp"].Box(V(0,21.27f,-80.6f),V(.334f,.437f,.392f),0xffefd2);
        Glare.Quay(kit,V(0,21.56f,-80.6f),1.69f,0xffefdc,-12,.188f);
        return kit;
    }
    static Model UpperWorks()
    {
        Model kit=new();Outfitting(kit,true);var rail=kit["steel"];
        for(int i=-1;i<=1;i+=2){
            var foot=V(i*12.23f,7.37f,71);
            for(int j=-21;j<0;j++){
                var start=foot+Z*j*5.71f;
                rail.Box(start,V(.074f,2.59f,.091f),0xc1bbb1);
                for(int k=0;k<3;k++)rail.Box(start+Y*(.421f+.33f*k)+Z*2.86f,V(.056f,.062f,5.73f),0xcac8b5);
            }
            for(int j=0;j<4;j++){
                float h=8.516f+j*2.413f;
                for(int k=0;k<=8;k++)
                    rail.Box(V(10.43f*i,h+.48f,48.12f+k*1.962f),V(.059f,1.115f,.06f),0xd3cfc5);
                for(int k=0;k<=2;k++)
                    rail.Box(V(10.43f*i,h+.375f+k*.314f,55.956f),V(.058f,.056f,15.675f),0xd6d2c8);
            }
            var mast=V(i*7.64f,26.441f,52.07f);
            rail.Rod(mast,mast+Y*6.22f,.079f,0xdcdcce,6);
            rail.Rod(mast+Y*6.1f,V(i*9.13f,26.3f,47.79f),.03f,0x71706d,5);
            rail.Rod(mast+Y*4.611f,V(0,34.49f,49.27f),.03f,0x73706c,5);
            rail.Rod(mast+Y*2.54f,mast+Y*3.47f,.71f,0xe3e0d3,12);
            rail.Rod(V(i*2.28f,9.06f,-75.06f),V(0,19.89f,-80.6f),.038f,0x55514b,5);
            for(int k=0;k<10;k++)
                rail.Box(V(i*13.336f,24.855f,47.478f+k*.866f),V(.074f,.92f,.079f),0xc9cbc5);
            rail.Box(V(i*13.336f,25.31f,51.42f),V(.079f,.081f,9),0xd2d1bd);
        }
        return kit;
    }
}
