using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{

    void Crown(Model m,uint lining)
    {
        float z=Front+Rake;
        var dark=m["keycap"];var soft=m["suit"];
        var head=V(center,Header+(classic?.014f:.039f),z+.313f);
        soft.Round(V(center,Header+.253f,z+.079f),V(2.396f,.583f,.24f),.036f,lining,5);
        var tilt=RX(classic?.35f:.452f);
        Model g=new();
        var key=g["keycap"];var casework=g["nappa"];var shell=g["tpe"];
        var panel=luxury?g["ash"]:classic?g["machined"]:g["suit"];
        uint cover=luxury?0x9f7756u:classic?0x363537u:0x26282au;
        // Space behind the panel is the actual front locker. Its side cheeks
        // close the sightline between the two sun shades and the A-posts.
        shell.Round(V(0,.204f,-.163f),V(2.319f,.574f,.246f),.057f,0x141619,5);
        for(int i=-1;i<=1;i+=2){
            g["suit"].Round(V(i*1.099f,.218f,-.053f),V(.185f,.581f,.294f),.061f,lining,4);
        }
        // Lower brow with the driving-time recorder, grille and reading lights.
        var datum=V(0,-.013f,.014f);
        g["suit"].Round(datum-Z*.047f,V(2.167f,.165f,.104f),.031f,lining,4);
        var socket=datum+V(-.548f,0,.006f);
        Logger(g,socket);
        Vessel(g,datum+V(0,0,.007f),luxury||classic);
        if(classic){
            var control=datum+V(-.875f,0,.009f);
            panel.Round(control,V(.194f,.098f,.016f),.0079f,0x595450,4);
            for(int j=0;j<3;j++)
                BankKey(g,control+V(.049f*(j-1),0,.012f),.043f,.068f,18+j,j==1?5:-1,true);
            foreach(int i in new[]{-1,1}){
                Grub(g,control+V(i*.084f,.036f,.009f),.0063f,.6f);
                Grub(g,control+V(i*.084f,-.036f,.009f),.0063f,.1f);
            }
        }else{
            for(int j=-1;j<2;j+=2){
                var stud=datum+V(-.908f,j*.022f,.005f);
                for(int i=-1;i<=1;i+=2)Key(g,stud+X*i*.029f,.054f,.041f,18+(j+1)+(i+1)/2);
            }
        }
        var latch=datum+V(.63f,0,.006f);
        key.Round(latch,V(.621f,.094f,.012f),.0058f,0x131516,4);
        casework.Round(latch+Z*.005f,V(.605f,.086f,.019f),.009f,luxury?0x9b785bu:cover,4);
        key.Round(latch+V(0,-.025f,.015f),V(.09f,.012f,.004f),.0019f,0x1a1614,3);
        // Distinct shape of the shallow roof on the tandem model.
        float y=classic?.196f:.239f;
        panel.Round(V(0,.078f,-.004f),V(2.111f,.047f,.105f),.022f,cover,6);
        if(luxury){
            Diode(g,V(0,.072f,.049f),2.013f,.0038f,5,0xff9637);
            g["cabmetal"].Round(V(0,.086f,.0478f),V(2.009f,.003f,.005f),.0014f,accent,3);
        }
        if(!classic){
            key.Round(V(0,.331f,-.056f),V(2.096f,.495f,.146f),.044f,0x191b1d,5);
            Coffer(g,V(0,y,.048f),.573f,.289f);
            foreach(int i in new[]{-1,1})
                Coffer(g,V(i*.653f,y,.048f),.724f,.289f);
            panel.Round(V(0,.461f,.019f),V(2.144f,.154f,.068f),.029f,cover,6);
            Border(shell,V(0,.406f,.053f),1.287f,.036f,.016f,vinyl,[(0,-.009f),(.003f,.004f),(.006f,.002f)]);
        }else{
            Coffer(g,V(-.64f,.199f,.049f),.731f,.204f);
            Webbing(g,V(.381f,.199f,.046f),1.271f,.206f);
            shell.Round(V(0,.38f,-.035f),V(2.085f,.156f,.194f),.04f,cover,4);
            // Abrasion at the lip of the storage tray.
            for(int i=-6;i<=6;i++)
                Grub(g,V(i*.156f,.318f,.063f),.0065f,i*1.448f);
        }
        m.Add(g,head,tilt);
        for(int i=-1;i<=1;i+=2){
            Visor(m,V(center+i*.529f,Header-.106f,z+.136f),i);
        }
    }

    void Visor(Model m,Vector3 c,int i)
    {
        Model g=new();
        var soft=g["suit"];var steel=g["cabmetal"];var key=g["keycap"];
        uint tint=luxury?0xb3997fu:classic?0x323234u:0x292d32u;
        var pattern=new Die(default,X,Y,Z);
        var edge=Card(1.039f,.142f);
        Press(g["tpe"],pattern,edge,.035f,Tint(tint,.531f),
            [(0,-.011f),(.001f,.003f),(.004f,.007f),(.008f,.0094f)],true,8);
        Press(soft,pattern,edge,.036f,tint,
            [(.006f,.0072f),(.008f,.0127f),(.013f,.0151f),(.02f,.0159f)],true,8);
        if(!classic){
            for(int j=0;j<2;j++){
                float inset=.017f+.005f*j;
                Seam(soft,pattern.Loop(edge,inset,.0163f,.024f-.005f*j,9),.0066f,.000592f,
                    luxury?0xe1c79bu:0x72787eu);
            }
        }else{
            Border(g["machined"],V(.0f,0,.0145f),1.011f,.117f,.023f,0x48433f,
                [(0,-.002f),(.002f,.003f),(.004f,.0037f),(.006f,.001f)]);
        }
        for(int k=-1;k<=1;k+=2){
            var hook=V(k*.386f,.065f,.021f);
            key.Round(hook,V(.044f,.054f,.035f),.011f,0x141415,5,RX(.198f));
            var temp=classic?g["machined"]:g["cabmetal"];
            temp.Rod(hook-X*.0235f,hook+X*.0235f,.0145f,accent,25);
            key.Rod(hook-X*.024f,hook+X*.024f,.007f,0x111212,22);
            temp.Tube([hook+Y*.006f,hook+V(0,.036f,.016f),hook+V(0,.042f,.041f),
                hook+V(0,.058f,.113f)],.0082f,accent,14);
            if(luxury||classic){
                temp.Round(hook+V(0,-.016f,.007f),V(.036f,.063f,.009f),.0042f,accent,3,RX(-.232f));
            }
        }
        if(luxury&&i==-1){
            for(int j=0;j<2;j++){
                var a=RZ(-.071f+.133f*j);
                var p=V(-.376f-.051f*j,-.006f,.0176f+j*.0015f);
                var slip=g["documents"];
                slip.Box(p,V(.067f,.113f,.0006f),0xc0ad9a,a);
                slip.Rect(p+Z*.00054f,a.X*.067f,-a.Y*.113f,White,Z,310f/2048,716f/2048,new((1044+331*j)/2048f,808f/2048));
            }
        }else if(classic&&i==1){
            var tab=V(.269f,0,.018f);
            key.Round(tab,V(.219f,.105f,.006f),.003f,0x211c19,3);
            g["documents"].Rect(tab+Z*.0034f,X*.168f,-Y*.083f,0xffdeb4,Z,.464f,.368f,new(.016f,.183f));
            foreach(int j in new[]{-1,1})Grub(g,tab+V(.098f*j,-.04f,.0036f),.0054f,-j*.061f);
        }
        m.Add(g,c,RX(.535f));
    }

}
