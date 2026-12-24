using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Shipping
{
    static void RadarTree(Model m,Model fine)
    {
        const uint copper=0xd66a20;
        var plate=m["flame"];var steel=fine["iron"];var white=m["counter"];
        var rail=fine["flame"];var beam=m["gunmetal"];var lamp=m["street_lamp"];
        var foot=V(0,9.52f,-1.877f);
        var peak=foot+Y*6.324f;
        plate.Rod(foot,peak,.247f,copper,16,true,.091f);
        plate.Rod(foot,foot+Y*.149f,.361f,0xa3451a,14);
        white.Rod(peak,peak+Y*.367f,.119f,Whitener,11);
        steel.Rod(peak+Y*.32f,peak+Y*2.186f,.021f,0x443f39,6,true,.012f);
        for(int side=-1;side<=1;side+=2){
            var pad=V(side*2.389f,9.511f,-2.337f);
            var ball=pad+Y*1.531f;
            white.Rod(pad,ball,.069f,Whitener,9);
            white.Rod(ball-Y*.239f,ball-Y*.181f,.387f,0x948e80,13);
            white.Ellipsoid(ball,V(.334f,.434f,.334f),White,20,10);
            steel.Rod(ball-Y*.142f,ball-Y*.118f,.337f,0x6a6860,14);
            steel.Rod(ball+Y*.386f,ball+Y*.751f,.014f,0x5f5e56,6);
            var post=V(side*2.321f,9.561f,-.986f);
            beam.Rod(post,post+Y*4.538f,.032f,0x524c46,9,true,.012f);
            var stay=V(side*2.26f,9.531f,-1.81f);
            steel.Rod(stay,peak-Y*1.538f,.014f,0x353931,5);
            beam.Beam(stay,foot+Y*1.427f,.079f,.078f,0x6e665a);
            plate.Beam(foot+X*(.77f*side),foot+Y*2.097f,.107f,.131f,copper);
            var bar=V(side*.263f,9.54f,-1.323f);
            rail.Rod(bar,bar+Y*5.777f,.026f,copper,6);
            for(int i=1;i<17;i++){
                var rung=bar+Y*(.339f*i);
                if(side>0)rail.Rod(rung,rung-X*.526f,.024f,copper,7);
                if(i%3==0)rail.Rod(rung,rung-Z*.527f-X*(.155f*side),.034f,copper,6);
            }
            var eye=V(side*3.279f,8.981f,-1.702f);
            var sideLight=eye+X*(.201f*side)+Y*.302f;
            uint colour=side>0?0x2fee8eu:0xfe281fu;
            beam.Box(sideLight-X*(.176f*side),V(.143f,.37f,.472f),0x3e403a);
            m[side>0?"marker":"red"].Rod(sideLight-Y*.132f,sideLight+Y*.113f,.117f,colour,12);
            Glare.Sprite(m["glare"],sideLight+X*(.14f*side),X*side,1.161f,colour,-12);
            var work=V(3.282f*side,9.078f,-4.315f);
            beam.Box(work,V(.379f,.439f,.386f),0x3c3934);
            lamp.Box(work+X*(.196f*side),V(.061f,.287f,.301f),0xffe6bc,RZ(-.113f*side));
            Glare.Sprite(m["glare"],work+X*(.258f*side),X*side,1.37f,0xffd294,-12);
        }
        for(int i=0;i<4;i++){
            var mid=foot+Y*(3.681f+.774f*i);
            float width=1.741f-.241f*i;
            plate.Box(mid,V(2*width,.106f,.247f),copper);
            for(int f=-1;f<=1;f+=2){
                var end=mid+X*(f*(width-.111f));
                plate.Beam(mid-Y*.478f,end,.066f,.094f,copper);
                beam.Rod(end,end+Y*.175f,.091f,0x343936,9);
                bool run=i%2==0;
                m[run?"street_lamp":"red"].Rod(end+Y*.176f,end+Y*.378f,.119f,run?0xf9df9du:0xfa2821u,11);
                beam.Rod(end+Y*.377f,end+Y*.442f,.137f,0x413b32,10,true,.046f);
                if(i==3)Glare.Quay(m,end+Y*.372f,.813f,0xf83216,-13,.07f);
                else if(run)Glare.Sprite(m["glare"],end+Y*.339f,Z,.744f,0xffd687,-12);
            }
        }
        plate.Beam(foot+Y*2.976f,RadarBase-Y*.192f,.312f,.127f,copper);
        plate.Beam(foot+Y*1.706f,RadarBase-Y*.192f,.103f,.116f,0xb25821);
        beam.Rod(RadarBase-Y*.261f,RadarBase,.211f,0x494848,12);
        var signal=foot+V(.584f,1.873f,-.083f);
        plate.Rod(foot+Y*1.731f,signal,.066f,copper,8);
        beam.Rod(signal+Z*.291f,signal-Z*.39f,.112f,0x474742,12,true,.243f);
        fine["rubber"].Disk(signal-Z*.397f,-Z,.212f,0x1d1b19,12);
    }

    static void AnchorWinch(Model m,Model fine)
    {
        var navy=m["keel"];var steel=m["gunmetal"];var yellow=m["crane_yellow"];
        var braid=fine["counter"];var dark=fine["iron"];var red=fine["flame"];
        var drum=V(0,3.519f,6.113f);
        navy.Box(drum-Y*1.01f,V(6.359f,.47f,3.187f),Navy);
        steel.Rod(drum-X*3.712f,drum+X*3.712f,.236f,0x4c4946,16);
        for(int i=-1;i<=1;i+=2){
            var axis=X*i;
            var hub=drum+axis*1.404f;
            steel.Rod(hub-X*.961f,hub+X*.961f,.774f,0x494539,22);
            for(int f=-1;f<=1;f+=2){
                var rim=hub+axis*(.96f*f);
                steel.Rod(rim-X*.061f,rim+X*.061f,1.121f,0x675844,23);
                yellow.Torus(rim,X,1.09f,.046f,0xc3892f,23,5);
                for(int l=0;l<9;l++){
                    var t=V(0,Cos(Tau*l/9f),Sin(Tau*l/9f));
                    dark.Beam(rim+t*.25f+axis*.112f,rim+t*1.05f+axis*.112f,.09f,.099f,0x39362f,axis);
                }
            }
            for(int j=-8;j<=8;j++)
                braid.Torus(hub+X*(j*.099f),X,.781f,.061f,i==1?0xb5ab92u:0x544d42u,27,6);
            for(int l=-1;l<=1;l+=2){
                var support=hub+axis*(l*1.234f);
                navy.Plate([support+V(0,-.974f,-1.191f),support+V(0,.348f,-.301f),support+V(0,.348f,.32f),support+V(0,-.974f,1.217f)],axis*.191f,Navy);
                steel.Rod(support,support+axis*.329f,.281f,0x9c835c,11);
            }
            var brake=drum+axis*3.177f;
            navy.Box(brake-Y*.317f,V(.58f,1.493f,.887f),Navy);
            yellow.Torus(brake+axis*.613f,axis,.327f,.039f,Safety,17,6);
            for(int k=0;k<4;k++)
                yellow.Rod(brake+axis*.613f,brake+axis*.613f+.314f*V(0,Cos(k*PI/2),Sin(k*PI/2)),.03f,Safety,7);
            for(int j=0;j<3;j++){
                var baseA=V(i*3.859f,2.351f,8.91f+2.331f*j);
                navy.Box(baseA,V(.774f,.19f,1.77f),Navy);
                for(int f=-1;f<=1;f+=2){
                    var top=baseA+V(0,.827f,.469f*f);
                    steel.Rod(top-Y*.772f,top,.185f,0x52473a,11);
                    yellow.Rod(top,top+Y*.096f,.252f,Safety,14);
                }
            }
            var guide=V(i*2.358f,4.703f,-10.575f);
            steel.Rod(guide-Y*.361f,guide+Y*.701f,.177f,0x333434,11);
            yellow.Rod(guide+Y*.668f,guide+Y*.776f,.246f,0xd19325,13);
            ShipGuard(fine,V(i*4.141f,2.321f,4.056f),V(i*4.145f,2.322f,7.268f),.961f,Safety);
            var front=V(3.51f*i,4.437f,-10.245f);
            ShipGuard(fine,front,front+Z*2.283f-Y*.317f,.904f,Whitener);
            var lower=V(1.989f*i,2.419f,4.273f);
            for(int l=-1;l<=1;l+=2)
                braid.Rod(lower+X*(l*.312f),lower+X*(l*.312f)+Y*4.879f,.037f,Whitener,7);
            for(int j=0;j<12;j++){
                var rung=lower+Y*(.271f+.336f*j);
                braid.Rod(rung-X*.317f,rung+X*.317f,.027f,0x959387,7);
            }
            var section=V(i*2.743f,4.89f,4.209f);
            red.Torus(section,Z,.344f,.099f,0xed5429,29,8);
            for(int k=0;k<4;k++)
                braid.Torus(section,Z,.344f,.104f,White,4,6,PI*.5f*k,.175f);
        }
        var heel=V(0,2.43f,9.102f);
        steel.Round(heel,V(1.497f,.287f,1.416f),.075f,0x776b5a,2);
        yellow.Rod(heel,heel+Y*.598f,.233f,Safety,13);
        yellow.Torus(heel+Y*.769f,X,.396f,.127f,Safety,21,6);
        for(int k=-2;k<=2;k++)
            dark.Box(V(.669f*k,2.506f,13.119f),V(.512f,.081f,.626f),0x675e55);
    }
}
