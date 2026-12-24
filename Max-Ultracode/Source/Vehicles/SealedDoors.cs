using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    static void Waytag(Model m,int index,Vector3 c,Vector3 right,Vector3 up,uint tint=0xffffff)
    {
        m["manifest"].Rect(c,right,-up,tint,right.Cross(up),.5f,.25f,new Vector2(index%2*.5f,index/2*.25f));
    }

    static void DryDoors(Model m,float rear)
    {
        Surface steel=m["containersteel"],rubber=m["enclosure"],zinc=m["brushed"];
        const float y=BoxBase+.5f*BoxRise;
        const uint enamel=0xed22c6;
        Vector3 Pos(float x,float h,float a=0)=>V(x,h,rear+a);
        rubber.Round(Pos(0,y,-.079f),V(2.222f,2.383f,.044f),.019f,0x151617,2);
        rubber.Round(Pos(0,y,-.03f),V(.059f,2.334f,.067f),.008f,0x151617,3);
        for(int i=-1;i<=1;i+=2){
            float x=i*.542f;
            Vector3 n=X*i;
            steel.Round(Pos(x,y,-.053f),V(1.015f,2.27f,.034f),.008f,enamel,2);
            var side=new Die(Pos(x,y,-.036f),X,Y,Z);
            var rim=Die.Rectangle(-.534f,-1.172f,.534f,1.172f);
            side.Roll(rubber,rim,0x191918,[(0,-.041f,.021f),(.002f,.031f,.019f),
                (.009f,.039f,.011f),(.018f,.039f,.01f),(.021f,.031f,.011f),(.025f,.034f,.009f),(.032f,.037f,.007f)],3);
            side.Roll(steel,rim,BoxSeam,[(.027f,.035f,.008f),(.035f,.04f,.007f),(.042f,.037f,.006f),
                (.047f,.029f,.006f),(.049f,-.004f,.007f)],3);
            // Pressed horizontal flutes. The stencil is projected over all returns.
            ReadOnlySpan<float> ribs=[-1.071f,-.747f,-.414f,-.177f,.381f,.511f,.929f,1.072f];
            foreach(float row in ribs){
                var tool=new Die(Pos(x,y+row,-.036f),X,Y,Z);
                var strip=Die.Rectangle(-.497f,-.061f,.497f,.061f);
                tool.Roll(steel,strip,0xe279cd,[(0,-.002f,.018f),(.011f,.006f,.014f),
                    (.031f,.03f,.012f),(.039f,.033f,.009f)],3);
                tool.Fill(steel,strip,.039f,.033f,.009f,enamel,3);
            }
            // Flat uprights are welded across the ends of the ribs.
            foreach(float x0 in new[]{.118f,.997f}){
                steel.Round(Pos(x0*i,y,-.018f),V(x0<.2f?.15f:.066f,2.249f,.041f),.004f,BoxFrame,2);
            }
            steel.Round(Pos(.066f*i,y,.001f),V(.018f,2.237f,.018f),.004f,BoxLip,1);
            foreach(float t in new[]{1.693f,2.33f,3.019f,3.598f}){
                steel.Round(Pos(.951f*i,t,-.013f),V(.136f,.147f,.039f),.006f,BoxPost,2);
                DoorHinge(m,Pos(1.108f*i,t,.006f),i,0x777369);
            }
            for(int j=-1;j<=1;j+=2){
                float stamp=j<0?BoxBase+.058f:BoxTop-.061f;
                var band=Pos(i*.636f,stamp,-.011f);
                var tape=m["boards"];
                tape.Rect(band,X*.417f,Y*.054f,0x161611,Z);
                var mark=band+Z*.0018f;
                for(int h=-2;h<=2;h++){
                    var a=mark+X*(h*.076f);
                    tape.Quad(a-V(.041f,.026f,0),a-V(.003f,.026f,0),a+V(.041f,.026f,0),a+V(.003f,.026f,0),
                        0xe9a625,Z);
                }
                for(int h=0;h<3;h++)Rivet(m,Pos(i*(.253f+h*.341f),stamp,-.014f),Z,.009f,0x736c60);
                var bearing=Pos(.168f*i,stamp,-.007f);
                zinc.Round(bearing,V(.183f,.078f,.033f),.007f,0x666456,2);
            }
            CamLock(m,Pos(.153f*i,BoxBase+.052f,.004f),BoxRise-.104f,i,true);
        }
        // Rated plate on the left leaf with a rolled edge and four fasteners.
        var plate=Pos(-.683f,2.113f,-.021f);
        zinc.Round(plate,V(.329f,.202f,.027f),.006f,0x8e8d85,2);
        Label(m,7,plate+Z*.0155f,X*.317f,Y*.189f);
        for(int j=-1;j<=1;j+=2)
            for(int k=-1;k<=1;k+=2)
                Rivet(m,plate+V(.152f*j,.09f*k,.016f),Z,.0046f);
        Waytag(m,1,Pos(.72f,2.11f,-.0341f),X*.255f,Y*.139f);
        Waytag(m,2,Pos(.297f,2.093f,-.034f),X*.121f,Y*.098f,0xccccbd);
        Waytag(m,2,Pos(-.318f,2.879f,-.034f),X*.147f,Y*.081f,0x9a9583);
    }

    static void Hasp(Model m,Vector3 p,int i)
    {
        var zinc=m["brushed"];var iron=m["tow_iron"];
        var cast=m["alloy"];var rubber=m["enclosure"];
        var n=X*i;
        var axis=p+Z*.043f;
        const uint steel=0x8c867c;
        zinc.Lathe(axis,Y,[(-.069f,.021f),(-.064f,.033f),(-.059f,.033f),(-.057f,.029f),(.057f,.029f),
            (.059f,.034f),(.063f,.034f),(.069f,.021f)],steel,17);
        var press=new Die(p,n,Y,Z);
        Vector2[] root=[new(0,-.034f),new(.04f,-.035f),new(.078f,-.018f),
            new(.078f,.018f),new(.04f,.035f),new(0,.034f)];
        press.Stop(iron,root,0,.066f,.007f,.041f,0x635e53,3);
        press.Stop(zinc,root,.002f,.073f,.005f,.007f,steel,4);
        Rivet(m,press.At(.027f,0,.073f),Z,.009f,0xaaa79c);
        var arm=Die.Rectangle(.052f,-.016f,.318f,.017f);
        press.Roll(zinc,arm,steel,[(0,.033f,.012f),(.001f,.057f,.012f),(.004f,.06f,.01f)],4);
        press.Fill(zinc,arm,.004f,.06f,.01f,steel,4);
        press.Fill(iron,arm,.003f,.033f,.011f,0x5e5c52,4);
        var grip=Die.Rectangle(.218f,-.022f,.346f,.022f);
        press.Stop(zinc,grip,0,.058f,.012f,.02f,steel,4);
        press.Roll(cast,grip,0x968e7d,[(.001f,.058f,.011f),(.004f,.062f,.009f),(.009f,.062f,.008f),(.012f,.06f,.005f)],4);
        var eye=press.At(.321f,0,.06f);
        iron.Disk(eye+Z*.001f,Z,.009f,0x4c4940,14);
        zinc.Torus(eye+Z*.002f,Z,.009f,.002f,0xb0a996,15,4);
        float offset=.138f;
        var latch=Die.Rectangle(offset-.033f,-.082f,offset+.034f,.082f);
        // Steel pedestal for the swivelling closure, welded directly to the door.
        m["containersteel"].Round(p+n*offset-Z*.023f,V(.096f,.202f,.05f),.008f,BoxFrame,3);
        press.Stop(iron,latch,0,.017f,.015f,.019f,0x514f47,4);
        press.Roll(zinc,latch,steel,[(0,.013f,.014f),(.003f,.02f,.011f),(.009f,.022f,.006f)],4);
        press.Fill(zinc,latch,.009f,.022f,.005f,steel,4);
        for(int j=-1;j<=1;j+=2){
            var post=press.At(offset,.041f*j,.04f);
            zinc.Round(post,V(.049f,.033f,.059f),.008f,steel,3);
            cast.Round(post+Z*.019f-Y*(.011f*j),V(.059f,.014f,.039f),.005f,0x938b7c,3);
            Rivet(m,press.At(offset,.066f*j,.024f),Z,.008f,0xb1a999);
        }
        var shackle=press.At(offset,0,.081f);
        zinc.Round(shackle,V(.019f,.072f,.02f),.004f,0x8b877d,3);
        iron.Round(shackle+Y*.036f-Z*.009f,V(.035f,.023f,.037f),.007f,0x736f66,3);
        zinc.Rod(shackle-n*.026f+Y*.033f,shackle+n*.026f+Y*.033f,.007f,0xa9a090,9);
        if(i>0){
            var tab=m["enamel"];
            const uint yellow=0xf0b520;
            var cap=shackle+Y*.001f+Z*.008f;
            tab.Round(cap,V(.029f,.026f,.036f),.006f,yellow,4);
            var plug=cap-Y*.047f+Z*.013f;
            tab.Rod(cap+Z*.01f,plug,.007f,0xc78507,13);
            tab.Rod(plug+Y*.005f,plug-Y*.007f,.011f,yellow,11);
            tab.Round(plug-Y*.025f,V(.042f,.052f,.018f),.005f,yellow,3);
            Waytag(m,0,plug-Y*.025f+Z*.0098f,X*.039f,Y*.032f);
            for(int j=-1;j<=1;j+=2)Rivet(m,plug+V(j*.014f,-.046f,.008f),Z,.002f,0xa77212);
        }
    }
}
