using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;

public sealed partial class Rig
{
    static void Curtains(Model load,float tail)
    {
        Model m=load;
        var zinc=m["brushed"];var black=m["enclosure"];var deck=m["deck"];var iron=m["tow_iron"];
        var painted=m["haul"];
        const float front=TarpFront,low=TarpBase,high=TarpTop;
        float z=tail-.123f;
        float middle=(z+front)*.5f,length=z-front;
        deck.Box(V(0,low-.015f,middle),V(2.491f,.068f,length),0x6a6d68);
        painted.Round(V(0,high+.001f,middle),V(2.479f,.059f,length),.021f,0x939189,3);
        SlidingRoof(m,z);
        painted.Round(V(0,2.638f,front),V(2.459f,2.634f,.106f),.027f,0xb8b8b0,3);
        for(int j=0;j<12;j++){
            float x=(j-5.5f)*.194f;
            zinc.Round(V(x,2.624f,front-.069f),V(.028f,2.592f,.043f),.009f,0x838682,2);
            for(int q=0;q<5;q++)Rivet(m,V(x,1.426f+.605f*q,front-.091f),-Z,.007f);
        }
        foreach(int i in new[]{-1,1}){
            float outer=i*1.234f;
            var n=X*i;
            zinc.Round(V(outer,high+.016f,middle),V(.072f,.104f,length),.011f,0x8c908c,2);
            black.Box(V(i*1.241f,high-.047f,middle),V(.032f,.037f,length),0x292c2b);
            zinc.Round(V(i*1.264f,high+.038f,middle),V(.021f,.031f,length),.005f,0x9c9b96,2);
            for(int j=0;j<2;j++){
                float edge=j==0?front:z;
                var p=V(i*1.204f,2.632f,edge);
                deck.Round(p,V(.115f,2.673f,.131f),.017f,0x797c79,3);
                black.Round(p+n*.058f,V(.016f,2.622f,.044f),.005f,0x222326,2);
                for(int k=-1;k<=1;k+=2){
                    iron.Round(p+n*.055f+Z*(.048f*k),V(.018f,2.608f,.019f),.006f,0x94948b,2);
                    for(int t=-3;t<=3;t++)
                        Rivet(m,p+n*.064f+Z*(k*.048f)+Y*(t*.4f),n,.007f,0x797b75);
                }
                m["sides"].Round(V(i*1.262f,3.892f,edge),V(.039f,.051f,.088f),.011f,0xe68c32,2);
            }
            var lower=V(i*1.245f,1.246f,middle);
            zinc.Box(lower,V(.02f,.114f,length),0x83857f);
            for(int k=-1;k<=1;k+=2)
                zinc.Round(lower+n*.009f+Y*(.046f*k),V(.011f,.012f,length),.004f,0x9d9c94,2);
            black.Box(lower-n*.038f+Y*.066f,V(.082f,.014f,length),0x202323);
            CanvasSheet(m,z,i);
            for(int j=0;j<TarpBelts;j++){
                float s=Lerp(front,z,(j+.5f)/TarpBelts);
                Cinch(m,s,i,j);
                if(j%2==0){
                    var a=V(i*1.271f,3.923f,s);
                    deck.Box(a,V(.004f,.041f,.062f),0xb9bab2);
                    Rivet(m,a+n*.002f,n,.006f);
                }
            }
        }
        RearPortal(m,tail);
    }
}
