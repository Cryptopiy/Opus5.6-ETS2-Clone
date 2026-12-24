using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class Port
{
    // Substation beside the assembly lane. +Z is the outside of its access gate.
    static Model CableCutout(bool small)
    {
        Model kit=new();
        var iron=kit["iron"];var sheet=kit["hatch"];var trim=kit["galva"];
        uint grey=0x9ea6a7;
        iron.Box(Y*.133f,V(1.233f,.255f,.672f),0x554f43);
        sheet.Box(Y*1.17f,V(1.36f,2.081f,.733f),grey);
        iron.Box(Y*2.235f,V(1.467f,.063f,.789f),0x564f42);
        sheet.Round(Y*2.292f,V(1.478f,.107f,.816f),.027f,0xafaca3,2);
        for(int i=-1;i<=1;i+=2){
            var door=V(i*.326f,1.161f,.372f);
            iron.Box(door,V(.65f,2.037f,.045f),0x332f2c);
            sheet.Round(door+Z*.038f,V(.626f,2.01f,.06f),.01f,0xb7b9b6,1);
            var fan=door+V(0,-.637f,.076f);
            iron.Box(fan,V(.413f,.39f,.025f),0x4c4944);
            for(int j=0;j<8;j++){
                var louvre=fan+V(0,.044f*j-.142f,.018f);
                trim.Box(louvre,V(.416f,.022f,.051f),0x909188,RX(.381f));
            }
            for(int j=-1;j<=1;j++){
                var strap=door+X*(.301f*i)+Y*(j*.798f)+Z*.061f;
                iron.Box(strap,V(.077f,.083f,.067f),0x735744);
                trim.Rod(strap-Y*.067f+Z*.025f,strap+Y*.067f+Z*.025f,.019f,0x765540,8);
            }
            var lockAt=door-X*(i*.221f)+Z*.082f;
            iron.Round(lockAt,V(.054f,.223f,.045f),.012f,0x2c2924);
            trim.Rod(lockAt-Y*.057f+Z*.033f,lockAt+Y*.093f+Z*.036f,.018f,0x8e8272,8);
            Notice(kit,i>0?0:14,door+V(0,.452f,.072f),X*(i>0?.657f:.478f),Y*(i>0?.348f:.25f));
        }
        if(!small){
            var shaft=V(0,2.357f,-.044f);
            iron.Box(shaft,V(.922f,.069f,.474f),0x5c513f);
            for(int j=-1;j<=1;j++){
                var crown=shaft+X*j*.301f;
                trim.Rod(crown,crown+Y*.381f,.034f,0x53463d,10);
                for(int k=0;k<6;k++){
                    var lug=crown+Y*(.091f+.037f*k);
                    iron.Rod(lug,lug+Y*.028f,.056f,0x5a3d2c,10,true,.038f);
                }
            }
        }
        return kit;
    }
    static Model MotorRoom()
    {
        var kit=new Model();
        var steel=kit["hatch"];var trim=kit["galva"];var dark=kit["iron"];var seal=kit["black"];
        kit["form"].Box(Y*.128f,V(4.427f,.318f,3.126f),0x838071,default,1.232f);
        kit["form"].Box(Y*.328f,V(4.536f,.11f,3.227f),0xadaca6,default,2.371f);
        var brick=kit["form"];
        for(int i=0;i<3;i++)for(int j=0;j<17;j++){
            uint tone=Blend(0x54352a,0x935e47,Hash(i*34+j+6));
            float x=(j-8)*.262f+(i==1?.058f:-.028f);
            brick.Box(V(x,.051f+.092f*i,1.573f),V(.257f,.087f,.039f),tone,default,.51f);
        }
        kit.Add(CableCutout(false),V(-1.081f,.383f,.269f));
        var spot=V(.74f,.379f,.107f);
        for(int i=-1;i<=1;i+=2){
            var shoe=spot+X*(i*.544f);
            trim.Box(shoe+Y*.104f,V(.118f,.204f,1.46f),0x635445);
        }
        steel.Box(spot+Y*.977f,V(1.444f,1.604f,.987f),0x858784);
        var top=spot+Y*1.77f;
        dark.Box(top,V(1.721f,.055f,1.327f),0x665c4f);
        steel.Box(top+Y*.089f,V(1.621f,.161f,1.171f),0xa4a4a0);
        for(int i=-1;i<=1;i+=2){
            for(int j=-8;j<=8;j++){
                var fin=spot+V(.086f*j,1.024f,.598f*i);
                trim.Round(fin,V(.027f,1.174f,.262f),.011f,0x868986,1);
            }
            for(int k=-1;k<=1;k+=2){
                var piece=spot+V(0,1.021f+.576f*k,i*.547f);
                trim.Rod(piece-X*.738f,piece+X*.738f,.049f,0x727473,8);
                var plate=top+V(.524f*k,.015f,.64f*i);
                dark.Box(plate,V(.121f,.137f,.106f),0x645648);
                trim.Rod(plate,plate+Y*.114f,.037f,0x72695a,6);
            }
        }
        for(int i=-1;i<=1;i+=2){
            for(int j=-1;j<=1;j++){
                var root=top+V(j*.538f,.154f,.342f*i);
                float rise=i==1?.713f:.509f;
                trim.Rod(root,root+Y*rise,.048f,0x777671,11);
                for(int l=0;l<(i==1?7:4);l++){
                    var stud=root+Y*(.087f+l*.071f);
                    dark.Lathe(stud,Y,[(0,.054f),(.017f,.098f),(.033f,.095f),(.054f,.052f)],0x503428,10);
                }
                var head=root+Y*rise;
                var terminal=i<0?V(-1.08f+j*.3f,3.096f,.229f):spot+V(.41f*j,1.71f,-.722f);
                var bend=head+Y*.17f-Z*.162f;
                var loop=i<0?terminal+Y*.247f:top+V(.473f*j,.884f,-.846f);
                seal.Tube([head,bend,loop+Z*.137f,loop,terminal],.019f,0x322d27,7);
            }
        }
        for(int i=-1;i<=1;i+=2){
            float z=i*1.457f;
            for(int j=-2;j<=2;j++){
                var peg=V(j*1.053f,.382f,z);
                trim.Box(peg+Y*1.019f,V(.053f,2.037f,.05f),0x8f8e86);
                dark.Box(peg+Y*.036f,V(.137f,.076f,.141f),0x5b594d);
                trim.Box(peg+Y*2.029f,V(.081f,.029f,.076f),0x656762);
                if(j%2==0){
                    var bar=V(2.104f*i,1.389f,z);
                    trim.Box(bar,V(.078f,1.97f,.064f),0x6a6d68);
                }
            }
            kit["palisade"].Rect(V(0,1.385f,z),X*4.179f,-Y*1.901f,White,Z*i,4.179f,1.901f);
            kit["palisade"].Rect(V(2.113f*i,1.385f,0),Z*2.927f,-Y*1.901f,White,X*i,2.927f,1.901f);
            for(int l=-1;l<=1;l+=2){
                float y=1.392f+l*.948f;
                trim.Box(V(0,y,z),V(4.238f,.044f,.054f),0x737773);
                trim.Box(V(2.103f*i,y,0),V(.052f,.044f,2.937f),0x7d817c);
            }
        }
        var latch=V(-.019f,1.482f,1.518f);
        dark.Box(latch,V(.264f,.094f,.045f),0x5d5547);
        trim.Torus(latch+Z*.04f,Z,.037f,.008f,0x918a7c,12,5);
        kit["enamel"].Round(latch+V(0,-.048f,.047f),V(.076f,.073f,.044f),.009f,0xb4915d,1);
        steel.Box(V(-.581f,1.884f,1.493f),V(.52f,.461f,.034f),0xb6b8ad);
        Notice(kit,0,V(-.581f,1.879f,1.514f),X*.847f,Y*.424f);
        return kit;
    }
}
