using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    void LorryCanopy()
    {
        float w=CabHalf,s=Brow,f=F+CrownRake-.052f,b=CabEnd;
        int n=Rounds;
        Loft(Gasket,[new(s-.076f,w-.042f,f-.019f,b-.019f,.172f),new(s+.006f,w-.025f,f,b,.179f)],0x222528,n);
        Loft(Paint,[new(s-.023f,w-.034f,f-.019f,b-.024f,.159f),new(s+.032f,w-.024f,f-.028f,b-.021f,.177f),
            new(s+.106f,w-.043f,f+.013f,b-.024f,.184f),new(s+.177f,w-.073f,f+.092f,b-.036f,.203f),
            new(s+.19f,w-.091f,f+.15f,b-.054f,.225f)],White,n);
        if(!LocalVan){
            float cap=Maritime?H-.064f:Express?H-.14f:H-.29f;
            Loft(Paint,[new(s+.151f,w-.082f,f+.066f,b-.049f,.17f),
                new(s+.246f,w-.091f,f+.091f,b-.026f,.206f),new(cap-.182f,w-.113f,f+.251f,b-.041f,.249f),
                new(cap-.061f,w-.15f,f+.373f,b-.064f,.272f),new(cap-.01f,w-.215f,f+.567f,b-.1f,.269f),
                new(cap,w-.28f,f+.683f,b-.178f,.28f)],0xf7f7f7,n);
            if(Express&&!far){
                var ledge=V(0,s+.069f,f-.019f);
                Shell.Round(ledge,V(1.938f,.024f,.039f),.011f,0x88292a,Fillet);
                Trim.Round(V(0,cap,f+1.106f),V(.682f,.069f,.617f),.034f,0x42464a,Fillet);
                for(int i=-1;i<=1;i+=2){
                    var post=V(.714f*i,cap-.003f,f+.684f);
                    Trim.Rod(post,post+Y*.099f,.024f,0x26282a,9);
                    var bell=post+Y*.096f;
                    Alloy.Lathe(bell,-Z,[(-.29f,.021f),(-.203f,.025f),(-.055f,.036f),(.041f,.076f),
                        (.049f,.073f),(.034f,.062f),(.013f,.046f)],0xafaba2,close?16:7);
                    Gasket.Disk(bell+Z*.013f,-Z,.055f,Dark,12);
                    if(i==1){
                        var basept=V(1.01f,cap-.289f,f+.277f);
                        Gasket.Rod(basept,basept+Y*.097f,.037f,Dark,9);
                        Gasket.Rod(basept+Y*.089f,basept+V(.041f,.69f,.13f),.007f,Dark,6,true,.002f);
                    }
                }
            }else if(!Maritime&&!Express){
                // Pitched fairing carried on two adjustable hoops.
                for(int i=-1;i<=1;i+=2){
                    Vector3 pin=V(.853f*i,cap-.033f,b-.541f);
                    Trim.Rod(pin,pin+V(0,.224f,.32f),.044f,Dark,far?4:9);
                    Alloy.Rod(pin+Z*.137f,pin+V(0,.246f,.137f),.017f,Satin,far?4:8);
                }
                var bod=V(0,cap+.136f,b-.814f);
                Paint.Round(bod,V(2.069f,.092f,1.561f),.045f,0xeeeeee,n,RX(-.174f));
                if(!far)for(int j=-2;j<=2;j++){
                    var heel=bod+V(j*.393f,.057f,.032f);
                    Paint.Round(heel,V(.103f,.032f,1.257f),.015f,0xe7e7e7,Fillet,RX(-.174f));
                    for(int k=-1;k<=1;k+=2){
                        var lug=heel+RX(-.174f)*V(0,.014f,k*.564f);
                        Trim.Rod(lug,lug+Y*.008f,.0095f,0x6a6e71,6);
                    }
                }
                for(int i=-1;i<=1;i+=2){
                    var stamp=new Die(V(i*1.005f,cap,b-.821f),Z,Y,X*i);
                    Vector2[] edge=[new(-.701f,-.118f),new(.739f,-.169f),new(.769f,.289f),new(.61f,.266f),new(-.619f,.041f)];
                    stamp.Stop(Paint,edge,0,.014f,.057f,.079f,0xe7e7e7,Fillet);
                    if(!far)stamp.Roll(Paint,edge,0xe5e5e5,[(.008f,.016f,.038f),(.014f,.031f,.029f),(.037f,.032f,.028f),(.049f,.013f,.022f)],Fillet);
                }
            }else if(!far){
                var hatch=V(0,cap,f+1.205f);
                Gasket.Round(hatch,V(.844f,.046f,.746f),.022f,0x282b2d,n);
                Trim.Round(hatch+Y*.026f,V(.77f,.043f,.666f),.02f,0x57595a,n);
                for(int i=-1;i<=1;i+=2){
                    var q=V(i*.765f,cap-.021f,f+.492f);
                    Gasket.Rod(q,q+Y*.073f,.043f,0x222527,9);
                    Trim.Rod(q+Y*.071f,q+V(0,.328f,.079f),.006f,0x222729,6,true,.002f);
                    Paint.Tube([q-Y*.019f,q+V(0,-.055f,-.108f),q+V(-i*.025f,-.183f,-.241f),
                        q+V(-i*.102f,-.437f,-.359f)],.014f,0xc0c0c0,8);
                }
            }
        }
        // Curved acrylic peak. Warm identification markers on the taller long-haul cab.
        if(!LocalVan){
            Blade(Gasket,s-.147f,s+.026f,w-.04f,w-.092f,f-.202f,.097f,0x1a1e22,0,.112f,.164f);
            Blade(Trim,s-.102f,s+.02f,w-.081f,w-.116f,f-.219f,.098f,0x303438,.018f,.109f,.029f);
            if(!far)Blade(Gasket,s-.151f,s-.13f,w-.041f,w-.042f,f-.209f,.091f,0x0f1215,0,.017f,.037f);
        }
        for(int i=-1;i<=1;i+=2){
            float brow=LocalVan?s+.045f:s-.041f;
            var p=V(i*(w-.24f),brow,f+(LocalVan?-.059f:-.081f));
            Gasket.Round(p,V(.169f,.051f,.096f),.02f,Dark,Fillet,RY(-i*.258f));
            Pilot.Round(p+V(-i*.013f,0,-.046f),V(.092f,.027f,.051f),.012f,0xdacdb2,Fillet,RY(-i*.258f));
            if(!Maritime&&!LocalVan&&!Express)for(int j=0;j<2;j++){
                float x=(.245f+j*.421f)*i;
                var lamp=V(x,s-.065f,f-.166f+.098f*x*x);
                Gasket.Round(lamp,V(.237f,.083f,.054f),.022f,0x131619,Fillet);
                Warm.Round(lamp-Z*.032f,V(.19f,.048f,.023f),.009f,0xef9127,Fillet);
                if(close)for(int k=-2;k<=2;k++)
                    Warm.Disk(lamp+V(k*.036f,0,-.045f),-Z,.01f,0xffcb76,8);
            }
        }
    }

}
