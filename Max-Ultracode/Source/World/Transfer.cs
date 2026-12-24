using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Shipping
{
    const float WireStart=1.437f,WireEnd=28.974f;
    const float FallX=.814f,FallZ=3.276f,FallR=.302f;
    static Model Carriage()
    {
        Model kit=new();
        var iron=kit["gunmetal"];var paint=kit["crane_yellow"];var dark=kit["iron"];
        var zinc=kit["galva"];var blue=kit["comb"];
        const uint ochre=0xc58b21;
        paint.Box(V(0,29.3f,0),V(4.79f,.413f,10.177f),ochre);
        iron.Box(V(0,29.053f,0),V(4.923f,.145f,10.244f),0x6a5942);
        for(int i=-1;i<=1;i+=2){
            var leg=V(i*2.091f,29.274f,0);
            blue.Box(leg,V(.452f,.777f,10.667f),0x4f6166);
            paint.Box(leg+Y*.392f,V(.584f,.134f,10.85f),Safety);
            paint.Box(leg-Y*.393f,V(.596f,.114f,10.927f),ochre);
            for(int j=-1;j<=1;j+=2){
                for(int l=0;l<=1;l++){
                    var bogie=V(i*(2.071f-1.189f*l),30.043f,4.876f*j);
                    iron.Rod(bogie-Z*.286f,bogie+Z*.286f,.491f,0x646360,17);
                    dark.Rod(bogie-Z*.391f,bogie+Z*.391f,.209f,0x41403a,13);
                    for(int f=-1;f<=1;f+=2){
                        var plate=bogie+Z*(.327f*f);
                        paint.Plate([plate+V(-.387f,-.656f,0),plate+V(-.251f,.138f,0),plate+V(.206f,.213f,0),plate+V(.37f,-.642f,0)],Z*(.074f*f),ochre);
                        zinc.Rod(plate,plate+Z*(.126f*f),.116f,0x7d7a71,10);
                    }
                }
                var bearer=V(2.396f*i,29.028f,3.966f*j);
                paint.Beam(bearer-Y*.138f,bearer+V(.328f*i,.771f,.293f*j),.137f,.141f,0xd39818);
                paint.Box(bearer+Y*.189f+X*(.388f*i),V(.769f,.157f,2.526f),Safety);
                for(int k=-1;k<=1;k++){
                    var post=bearer+V(.737f*i,.235f,1.161f*k);
                    paint.Rod(post,post+Y*1.103f,.04f,Safety,7);
                    if(k<1){
                        paint.Rod(post+Y*1.103f,post+Y*1.103f+Z*1.16f,.034f,Safety,7);
                        paint.Rod(post+Y*.605f,post+Y*.605f+Z*1.16f,.03f,Safety,7);
                    }
                }
                var pulley=V(i*FallX,WireEnd,FallZ*j);
                iron.Rod(pulley-X*.170f,pulley+X*.17f,.339f,0x494134,12);
                paint.Box(pulley-X*(.226f*i),V(.169f,.572f,.757f),Safety);
                for(int b=-1;b<=1;b+=2)zinc.Rod(pulley+X*(.189f*b),pulley+X*(.273f*b),.126f,0xa89573,9);
            }
            var flood=V(i*1.955f,28.611f,-1.811f);
            dark.Box(flood,V(.876f,.437f,1.188f),0x3e3a32);
            kit["street_lamp"].Box(flood-Y*.224f,V(.682f,.115f,1.048f),0xffe6be);
            Glare.Sprite(kit["glare"],flood-Y*.348f,-Y,1.31f,0xffcb76,-12);
            for(int j=-3;j<=3;j++){
                var load=leg+V(.316f*i,.026f,.863f*j);
                iron.Box(load,V(.098f,.706f,.088f),0x7b6345);
                if(j%2==0){
                    var baseA=load+V(.115f*i,0,0);
                    paint.Box(baseA,V(.274f,.692f,.518f),0xbf841b);
                }
            }
        }
        // External electrical cabinets on the trolleys. The cabin is tucked to
        // one side, with a glazed deck and rake in the windscreen.
        paint.Box(V(0,29.611f,0),V(3.616f,.177f,6.41f),Safety);
        for(int i=-2;i<=2;i++){
            var drum=V(0,29.966f,i*1.14f);
            iron.Rod(drum-X*1.531f,drum+X*1.531f,.466f,0x50483d,14);
            zinc.Rod(drum-X*1.901f,drum+X*1.901f,.163f,0x757875,9);
        }
        Lookout(kit);
        return kit;
    }

    static readonly Vector3 Booth=V(0,26.883f,5.246f);
    static void Lookout(Model kit)
    {
        var shell=kit["counter"];var dark=kit["iron"];var mesh=kit["glass"];
        var yellow=kit["crane_yellow"];var trim=kit["galva"];
        var c=Booth;
        const uint white=0xe0dfd2;
        shell.Round(c+Y*1.236f,V(2.919f,.419f,2.508f),.083f,white,2);
        shell.Round(c-Y*1.071f+Z*.398f,V(2.702f,.398f,1.374f),.079f,white,2);
        shell.Box(c-Y*1.069f-Z*.998f,V(2.695f,.397f,.152f),white);
        mesh.Rect(c-Y*.954f-Z*.602f,X*2.347f,-Z*.711f,0x39464b,-Y);
        for(int i=-1;i<=1;i+=2){
            shell.Box(c+V(i*1.257f,-1.079f,-.591f),V(.186f,.372f,.711f),white);
            dark.Box(c+V(i*.596f,-1.061f,-.647f),V(.061f,.186f,.771f),0x383c3b);
        }
        dark.Box(c+Y*1.856f,V(2.673f,.899f,1.791f),0x4e5143);
        var seat=kit["rubber"];
        seat.Box(c+Y*1.047f,V(2.517f,.112f,2.347f),0x292a27);
        seat.Box(c+V(0,-.859f,.339f),V(2.484f,.065f,1.299f),0x363736);
        seat.Round(c+V(0,-.38f,.202f),V(.537f,.119f,.517f),.036f,0x3e403a,2);
        seat.Round(c+V(0,.033f,.414f),V(.548f,.879f,.137f),.057f,0x494840,2,RX(.125f));
        dark.Rod(c+V(0,-.94f,.207f),c+V(0,-.37f,.207f),.109f,0x333333,10);
        var control=c+V(0,-.093f,-.43f);
        for(int i=-1;i<=1;i+=2){
            var end=control+X*(.326f*i);
            dark.Box(end-Y*.417f,V(.274f,.824f,.493f),0x454947);
            shell.Box(end,V(.331f,.127f,.51f),0x70716c);
            seat.Rod(end,end+V(-.138f*i,.144f,.137f),.034f,0x23221d,10);
            seat.Ellipsoid(end+V(-.125f*i,.138f,.12f),V(.066f,.078f,.055f),0x572d1c,8,4);
            var view=end+V(i*.313f,.295f,-.29f);
            dark.Box(view,V(.463f,.293f,.079f),0x272925,RX(-.208f));
            kit["inlet_window"].Box(view+Z*.048f,V(.416f,.241f,.012f),0x53a1ba,RX(-.208f));
            dark.Rod(view-Y*.428f,view,.031f,0x4c4941,9);
            var hood=c+V(.874f*i,.812f,.326f);
            seat.Box(hood,V(.115f,.391f,1.177f),0x45433c);
        }
        seat.Box(c+V(-.949f,-.042f,.79f),V(.416f,1.782f,.311f),0x2b2f2c);
        for(int side=-1;side<=1;side+=2){
            var end=c+Z*(side*1.104f)+Y*.042f;
            var b=RX(.092f*side);
            mesh.Rect(end,b.X*(2.57f*side),-b.Y*1.966f,0x304852,b.Z*side);
            for(int i=-2;i<=2;i++){
                var brace=end+V(i*.617f,0,.043f*side);
                shell.Box(brace,V(.068f,1.982f,.074f),white,b);
            }
            var jet=end-Y*.386f;
            trim.Box(jet+Z*(.017f*side),V(2.472f,.048f,.118f),0x757671,b);
            var spindle=end+V(.56f*side,.929f,.18f*side);
            var tip=spindle+V(-.398f*side,-.729f,-.087f*side);
            seat.Rod(spindle,tip,.017f,0x2c2d2b,7);
            seat.Rod(tip+V(-.096f,.36f,.023f*side),tip+V(.096f,-.36f,-.023f*side),.019f,0x32322f,7);
            for(int j=-1;j<=1;j+=2){
                var heel=c+V(1.279f*side,-.963f,1.013f*j);
                var pin=c+V(1.338f*side,1.071f,1.219f*j);
                shell.Beam(heel,pin,.136f,.147f,white);
                var baseA=c+V(1.217f*side,1.387f,.937f*j);
                yellow.Beam(baseA,baseA+V(.832f*side,.763f,-j*.147f),.119f,.151f,Safety);
            }
            var window=c+V(side*1.267f,.053f,0);
            mesh.Quad(window+V(0,-.977f,-1.006f),window+V(0,.973f,-1.182f),window+V(0,.973f,1.182f),window+V(0,-.977f,1.006f),0x314955,X*side);
            shell.Box(window,V(.118f,1.997f,.082f),white);
            trim.Box(window-Y*.436f,V(.099f,.068f,2.166f),0x757671);
            dark.Box(c+V(side*1.261f,-1.241f,0),V(.189f,.169f,2.232f),0x656765);
            for(int j=-1;j<=1;j+=2){
                var post=c+V(side*1.636f,-1.218f,j*.916f);
                yellow.Rod(post,post+Y*1.163f,.039f,Safety,7);
                yellow.Rod(post,post-X*(side*.47f),.056f,Safety,7);
            }
            for(int k=0;k<3;k++){
                var start=c+V(side*1.636f,-1.212f+k*.573f,-.915f);
                yellow.Rod(start,start+Z*1.83f,.038f,Safety,7);
            }
        }
        var lens=c+V(.96f,-1.054f,1.123f);
        kit["street_lamp"].Box(lens,V(.388f,.151f,.081f),0xffcd94);
        Glare.Sprite(kit["glare"],lens+Z*.059f,Z,.966f,0xffc475,-12);
        Port.Notice(kit,28,c+V(.06f,1.234f,1.26f),X*1.137f,Y*.278f);
    }

    static Model Spreader()
    {
        Model m=new();
        var red=m["flame"];var yellow=m["crane_yellow"];var steel=m["gunmetal"];var zinc=m["galva"];
        const uint oxide=0xd15026;
        for(int i=-1;i<=1;i+=2){
            float d=i*5.916f;
            var p=V(0,.348f,d);
            red.Box(p,V(2.552f,.553f,.603f),oxide);
            steel.Box(p-Y*.227f,V(2.507f,.101f,.61f),0x423930);
            yellow.Box(p+Y*.291f,V(2.587f,.085f,.669f),Safety);
            Port.Label(m,10,p+Z*(i*.308f),X*(2.418f*i),Y*.403f);
            m["marker"].Box(p+Y*.523f,V(.274f,.286f,.299f),0xfe9931);
            for(int side=-1;side<=1;side+=2){
                var k=p+X*(1.111f*side);
                var latch=k+Y*.389f;
                red.Box(latch,V(.294f,.48f,.436f),0xe35925);
                zinc.Rod(latch-Z*.241f,latch+Z*.241f,.069f,0x675948,8);
                yellow.Box(latch+V(.076f*side,.278f,0),V(.169f,.159f,.419f),Safety);
                steel.Rod(k-Y*.361f,k-Y*.186f,.107f,0x373228,9);
                var cross=V(.597f*side,.455f,3.892f*i);
                steel.Box(cross,V(.347f,.347f,3.556f),0x614d39);
            }
            var longP=V(.648f*i,.464f,0);
            red.Box(longP,V(.355f,.574f,8.778f),oxide);
            red.Box(longP+Y*.29f,V(.487f,.083f,8.933f),oxide);
            steel.Box(longP-Y*.287f,V(.458f,.081f,8.821f),0x6c4839);
            for(int k=-4;k<=4;k++){
                var connector=longP+Z*(.908f*k);
                red.Box(connector,V(.521f,.491f,.122f),0xcc5021);
                zinc.Rod(connector+X*(i*.24f),connector+X*(i*.298f),.044f,0x8e8d7e,7);
            }
            var swivel=V(0,.723f,i*FallZ);
            yellow.Box(swivel,V(2.186f,.322f,.829f),0xd29629);
            for(int side=-1;side<=1;side+=2){
                var shaft=V(FallX*side,WireStart,FallZ*i);
                yellow.Box(shaft-Y*.453f,V(.603f,.306f,.742f),Safety);
                steel.Rod(shaft-X*.162f,shaft+X*.162f,FallR,0x645444,17);
                steel.Rod(shaft-X*.281f,shaft+X*.281f,.079f,0x5d584e,9);
                for(int f=-1;f<=1;f+=2){
                    var cheek=shaft+X*(f*.191f);
                    yellow.Rod(cheek-X*.036f,cheek+X*.036f,.333f,0xdfa426,18);
                    yellow.Box(cheek-Y*.249f,V(.069f,.496f,.67f),0xd29927);
                    steel.Rod(cheek,cheek+X*(f*.091f),.113f,0x3f3c35,10);
                    zinc.Rod(cheek+X*(f*.081f),cheek+X*(f*.119f),.071f,0x867b65,8);
                    ironLug(m,cheek+Y*.11f+Z*.176f,X*f);
                    ironLug(m,cheek+Y*.11f-Z*.176f,X*f);
                }
            }
        }
        for(int n=-1;n<=1;n++){
            var brace=V(0,.56f,2.736f*n);
            steel.Box(brace,V(1.537f,.281f,.323f),0x863e2a);
        }
        m["counter"].Box(V(0,.868f,0),V(.718f,.49f,1.598f),0x9b9380);
        return m;
        static void ironLug(Model m,Vector3 p,Vector3 dir)=>m["gunmetal"].Rod(p,p+dir*.074f,.04f,0x544d42,6);
    }
    static Model Hoist()
    {
        Model kit=new();
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2)
            kit["lead"].Rod(V(i*FallX,0,j*FallZ+k*FallR),V(i*FallX,1,j*FallZ+k*FallR),.034f,Wire,6,false);
        return kit;
    }
}
