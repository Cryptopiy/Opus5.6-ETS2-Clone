using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public sealed partial class Cabin
{
    void Fascia(Model m)
    {
        var soft=m["nappa"];var shell=m["tpe"];
        // Padded scuttle. Raised defroster slots and left/right A-pillar side vents.
        shell.Round(V(center,-.82f,-1.035f),V(2.31f,.657f,.571f),.084f,baseColor,6);
        soft.Round(V(center,-.512f,-1.034f),V(2.269f,.134f,.498f),.061f,vinyl,8);
        shell.Round(V(center,-.604f,-1.26f),V(2.26f,.204f,.17f),.04f,leather,4);
        for(int i=-1;i<=1;i+=2){
            Channel(m,V(center+.54f*i,-.445f,-1.184f),RX(-PI*.5f),.798f,.076f,4);
            var slotP=V(center+i*.999f,-.443f,-1.072f);
            Channel(m,slotP,RY(.42f*i)*RX(-PI*.5f),.132f,.069f,4);
            var speaker=V(center+1.018f*i,-.427f,-1.116f);
            shell.Round(speaker,V(.116f,.067f,.126f),.029f,0x171b1c,5,RX(-.158f));
            for(int j=0;j<6;j++)
                m["keycap"].Box(speaker+V(0,.026f,.054f-.012f*j),V(.079f,.002f,.003f),0x0b0c0d,RX(-.158f));
        }
        // Glove compartment and passenger shelf continuing below the curved centre stack.
        PassengerSide(m);
        // Long return panel extending towards the driver.
        var rail=V(-.403f,-.463f,-.88f);
        soft.Round(rail,V(.363f,.403f,.273f),.056f,vinyl,5,RY(.268f));
        if(luxury){
            var trim=RY(.29f)*RX(-.193f);
            var boss=rail+V(.015f,.094f,.137f);
            m["ash"].Round(boss,V(.255f,.158f,.026f),.012f,0x95673f,5,trim);
            Border(m["cabmetal"],boss,.256f,.16f,.027f,accent,[(0,-.013f),(.001f,.014f),(.0032f,.015f),(.005f,.011f)],trim);
            for(int j=0;j<2;j++)Thread(m,boss+trim*V(-.124f,-.084f-.006f*j,.0002f),boss+trim*V(.117f,-.084f-.006f*j,.0002f),seam,.0047f);
        }
        Vent(m,rail+V(.015f,.094f,.16f),RY(.29f)*RX(-.193f),.126f,.151f,luxury);
        if(classic){
            for(int j=0;j<3;j++)Key(m,rail+V(-.041f+j*.047f,-.031f,.166f),.042f,.044f,j==0?18:j==1?23:9,j==2,RY(.25f));
        }else{
            for(int j=0;j<3;j++)Key(m,rail+V(-.068f+j*.041f,-.093f,.158f),.036f,.039f,15+j,false,RY(.245f));
        }
        var bin=V(0,classic?-.34f:luxury?-.319f:-.349f,classic?-.851f:-.862f);
        var b=RX(-.245f);
        Binnacle(m,bin,b);
        Stack(m);
        // Collapsible column with boot, paddle stalks and their printed markings.
        var target=hub-wheelBase.Z*.089f-Y*.022f;
        var col=V(0,-.739f,-.855f);
        shell.Round(col+V(0,.034f,.0095f),V(.26f,.254f,.115f),.048f,baseColor,6);
        Border(m["keycap"],col+Z*.074f,.226f,.178f,.058f,0x101213,
            [(0,-.041f),(.001f,-.002f),(.004f,.003f),(.009f,.0038f),(.015f,-.0002f),(.021f,-.016f)]);
        shell.Rod(col,target,.069f,0x15171a,32,true,.046f);
        var pivot=col.Lerp(target,.184f);
        var axis=(target-col).Normalized();
        shell.Lathe(pivot,axis,[(-.06f,.091f),(.0f,.084f),(.011f,.082f),(.017f,.074f),(.021f,.06f)],0x202327,46);
        foreach(int j in new[]{-1,1})Grub(m,col+V(j*.081f,-.031f,.066f),.0072f,.47f+j);
        shell.Rod(target,hub-wheelBase.Z*.044f,.044f,0x1b1b1c,37,true,.038f);
        for(int k=0;k<8;k++)shell.Torus(col.Lerp(target,.28f+.074f*k),(target-col).Normalized(),.065f-k*.0018f,.008f,0x202226,33,8);
        for(int i=-1;i<=1;i+=2){
            var p=hub+wheelBase*V(.074f*i,-.003f,-.101f);
            var q=hub+wheelBase*V(.246f*i,.029f,-.074f);
            shell.Tube([p,p+V(.083f*i,0,0),q],.012f,0x15171a,13);
            var stick=RY(-i*.174f)*RZ(.085f*i)*RX(-.464f);
            shell.Round(q,V(.089f,.031f,.034f),.014f,0x2a2a2a,4,stick);
            for(int n=0;n<3;n++)Icon(m,n==0?18:n==1?14:2,q+stick*V((n-1)*.021f,0,.0178f),stick.X*.014f,-stick.Y*.014f,0xd3d5d4);
        }
    }
}
