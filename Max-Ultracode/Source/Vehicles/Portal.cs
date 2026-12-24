using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    static void RearPortal(Model m,float tail)
    {
        const float h=2.673f,low=1.285f,top=h+low,mid=low+h*.5f;
        float back=tail-.068f;
        var panel=m["boards"];var iron=m["tow_iron"];var zinc=m["brushed"];
        var seal=m["enclosure"];var silver=m["alloy"];var rubber=m["rubber"];
        var lamp=m["rear"];
        const uint grey=0x9b9b93,tape=0x901620;
        Vector3 Pos(float x,float y,float a=0)=>V(x,y,back+a);
        seal.Box(Pos(0,mid,-.041f),V(2.45f,h,.072f),0x212324);
        rubber.Round(Pos(0,mid,-.005f),V(.059f,h-.069f,.023f),.009f,0x151716,2);
        foreach(int i in new[]{-1,1}){
            float x=i*.611f;
            var n=X*i;
            panel.Round(Pos(x,mid,-.031f),V(1.162f,h-.11f,.062f),.008f,0xbfbeb6,2);
            seal.Round(Pos(.024f*i,mid,.005f),V(.012f,h-.086f,.014f),.004f,0x393a3a,3);
            // Weatherstrip around each leaf, masked red and amber retroreflectors.
            iron.Round(Pos(1.221f*i,mid,-.042f),V(.071f,h-.03f,.116f),.009f,0x676863,2);
            zinc.Round(Pos(1.207f*i,mid,.009f),V(.023f,h-.064f,.028f),.005f,grey,2);
            panel.Rect(Pos(1.138f*i,mid,.0011f),X*.051f,Y*(h-.211f),tape,Z);
            for(int j=-1;j<=1;j+=2){
                panel.Rect(Pos(.602f*i,mid+(h*.5f-.102f)*j,.0012f),X*1.126f,Y*.054f,tape,Z);
                for(int k=-3;k<=3;k++)
                    Rivet(m,Pos(x+.167f*k,mid+(h*.5f-.065f)*j,.0008f),Z,.0054f,0x979288);
            }
            var board=Pos(1.011f*i,1.694f,.002f);
            seal.Round(board,V(.229f,.56f,.012f),.006f,0x372a25,2);
            panel.Round(board+Z*.007f,V(.222f,.551f,.009f),.004f,0x921821,2);
            panel.Rect(board+Z*.014f,X*.148f,Y*.481f,0xe89b19,Z);
            for(int k=-1;k<=1;k+=2){
                Rivet(m,board+V(.086f,.244f*k,.015f),Z,.007f,0x70685c);
                Rivet(m,board+V(-.086f,.244f*k,.015f),Z,.007f,0x70685c);
            }
            WarningTriangle(m,Pos(.712f*i,1.589f,.016f));
            foreach(float y in new[]{1.514f,2.053f,2.817f,3.588f})
                DoorHinge(m,Pos(1.211f*i,y,.003f),i,0xa5a296);
            CamLock(m,Pos(.158f*i,low),h,i,false);
            if(i<0)Label(m,1,Pos(-.649f,1.89f,.002f),X*.461f,Y*.231f);
            else Label(m,0,Pos(.621f,3.437f,.002f),X*.652f,Y*.412f);
            for(int j=-2;j<=2;j++){
                var spot=Pos((i>0&&j==2?.253f:.349f)*i,mid+j*.401f,.001f);
                Rivet(m,spot,Z,.005f,0x998e81);
                if(j<2)Rivet(m,spot+n*.48f,Z,.005f,0x998e81);
            }
            // Profile lamps are placed inboard of the hinge pins.
            foreach(float y in new[]{1.731f,2.269f,3.012f,3.721f}){
                var p=Pos(i*1.236f,y,.016f);
                seal.Round(p,V(.034f,.133f,.022f),.009f,0x181a1b,2);
                lamp.Round(p+Z*.011f,V(.022f,.114f,.014f),.006f,0xc71b0e,2);
            }
        }
        foreach(int j in new[]{-1,1}){
            float c=mid+(h*.5f-.015f)*j;
            iron.Round(Pos(0,c,-.03f),V(2.494f,.074f,.112f),.009f,0x4a4b49,3);
            zinc.Round(Pos(0,c+j*.026f,.022f),V(2.484f,.021f,.017f),.005f,0x74746b,2);
            for(int k=-5;k<=5;k++)Rivet(m,Pos(k*.231f,c,.026f),Z,.0068f);
        }
        foreach(int i in new[]{-1,1}){
            for(int j=0;j<2;j++){
                float s=j==0?.398f:1.034f;
                var p=Pos(s*i,top-.026f,.032f);
                seal.Round(p,V(.188f,.049f,.033f),.013f,0x212323,3);
                lamp.Round(p+Z*.017f,V(.164f,.027f,.021f),.009f,0xb71811,3);
                Glare.Sprite(m["glare"],p+Z*.028f,Z,.237f,0xfb1609,-18);
                for(int k=-1;k<=1;k+=2)Rivet(m,p+V(.07f*k,0,.026f),Z,.005f);
            }
        }
    }

    static void SlidingRoof(Model m,float z)
    {
        const float start=TarpFront;
        const int slats=14,rows=12;
        var panel=m["boards"];var iron=m["tow_iron"];var edging=m["brushed"];
        for(int j=0;j<slats;j++){
            float s0=Lerp(start,z,j/(float)slats),s1=Lerp(start,z,(j+1f)/slats);
            uint tint=Tint(0xada99f,.94f+.072f*Hash(33+j));
            for(int a=0;a<=rows;a++){
                float u=a/(float)rows;
                float cross=Sin(PI*u);
                for(int k=0;k<=rows;k++){
                    float v=k/(float)rows;
                    float lift=cross*(.031f-.022f*Sin(PI*v))+.00069f*Sin(6.286f*u+Tau*v);
                    var p=V((u-.5f)*2.435f,TarpTop+.04f+lift,Lerp(s0,s1,v));
                    int id=panel.Vert(p,(Y+X*.028f*(u-.5f)+Z*.057f*Cos(PI*v)).Normalized(),new(u,v),tint);
                    if(k*a>0)panel.SmartGrid(id-rows-2,id-rows-1,id,id-1);
                }
            }
            for(int k=0;k<rows;k++){
                Vector3 Edge(int index)=>V((index/(float)rows-.5f)*2.435f,TarpTop+.041f+Sin(index*PI/rows)*.031f,s0);
                panel.Beam(Edge(k),Edge(k+1),.033f,.006f,0x928f86,Y);
            }
            for(int i=-1;i<=1;i+=2){
                var runner=V(i*1.176f,TarpTop+.04f,s0);
                iron.Round(runner,V(.126f,.044f,.058f),.009f,0x696b65,2);
                Rivet(m,runner+Y*.024f,Y,.01f);
            }
        }
        for(int i=-1;i<=1;i+=2)
            edging.Round(V(i*1.187f,TarpTop+.051f,(z+start)*.5f),V(.053f,.02f,z-start),.006f,0x83827f,2);
    }
}
