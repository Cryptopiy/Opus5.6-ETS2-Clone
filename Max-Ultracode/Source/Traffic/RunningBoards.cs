using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    void CarrierSide(int i)
    {
        float w=CabHalf;
        Vector3 u=X*i;
        var axle=V(i*(w-.174f),R,A);
        var rear=V(i*(W-.201f),R,B);
        bool tall=Maritime;
        if(!far){
            ArchCover(pieces,LocalVan?"gasket":"paint",axle,i,.389f,R+.064f,LocalVan?0x36393du:0xd9d9d9u,
                -.204f,PI+.158f,.084f,close);
            ArchCover(pieces,"gasket",rear,i,.424f,R+.061f,0x35383bu,-.06f,PI+.442f,.043f,close);
            Span<Vector3> inner=stackalloc Vector3[21];
            for(int j=0;j<=20;j++){
                float t=Lerp(-.311f,PI+.311f,j*.05f);
                inner[j]=axle-u*.21f+V(0,Sin(t),Cos(t))*(R+.085f);
            }
            Gasket.Polygon(inner,u,0x151719);
            if(close){
                for(int l=0;l<=4;l++){
                    float angle=.138f+.718f*l;
                    var mount=axle+u*.195f+V(0,Sin(angle),Cos(angle))*(R+.107f);
                    Trim.Rod(mount,mount+u*.006f,.015f,0x313236,9);
                    Alloy.Rod(mount+u*.004f,mount+u*.009f,.0095f,0x8c8a83,6);
                }
                var flange=axle+u*.155f+V(0,-.116f,R+.098f);
                Trim.Round(flange,V(.051f,.048f,.07f),.008f,0x454749,2);
                Alloy.Rod(flange+u*.024f,flange+u*.035f,.011f,0x9a958d,6);
                for(int j=0;j<7;j++)Gasket.Box(flange-u*(.05f*j)-Y*.166f+Z*.01f,
                    V(.009f,.276f,.018f),0x1e2021);
            }
            Trim.Box(V(i*(w-.19f),R-.151f,A+R+.079f),V(.331f,.514f,.05f),Dark);
            Trim.Box(V(i*(W-.193f),.282f,B+R+.067f),V(.368f,.471f,.051f),Dark);
        }
        // Open step well. The rear of the headlamp module leads into two or
        // three perforated steps, tucked inside the outside edge of the wing.
        float width=A-R-.094f-F-.377f;
        var centre=V(i*(w-.169f),.309f,F+.384f+width*.5f);
        float h=WaistLine;
        var paint=LocalVan?Gasket:Paint;
        uint tint=LocalVan?0x404347u:0xe9e9e9u;
        Gasket.Box(centre+Y*((h-.314f)*.5f)-u*.135f,V(.091f,h-.28f,width+.061f),0x212528);
        paint.Round(centre,V(.304f,.125f,width+.139f),.037f,tint,Fillet);
        paint.Round(centre+Y*(h-.425f),V(.271f,.153f,width+.186f),.031f,tint,Fillet);
        Warm.Round(centre+V(i*.158f,h-.46f,-width*.017f),V(.031f,.033f,.093f),.012f,0xed8d23,Fillet);
        if(!far){
            int count=LocalVan?2:3;
            for(int j=0;j<count;j++){
                var foot=centre+Y*(.091f+j*(h-.60f)/(count-1));
                Gasket.Round(foot-Y*.041f,V(.354f,.076f,width+.051f),.019f,0x1d2123,Fillet);
                Alloy.Round(foot,V(.33f,.027f,width+.025f),.011f,0x919592,Fillet);
                if(close)for(int k=0;k<8;k++){
                    var pin=foot+Z*(width*(k-3.5f)/8);
                    Trim.Box(pin+Y*.013f,V(.304f,.006f,.014f),0x33373b);
                    Alloy.Box(pin+Y*.016f+Z*.01f,V(.313f,.004f,.008f),0xa7a8a6);
                }
            }
        }
        if(LocalVan){
            var box=V(i*.734f,.691f,CabEnd+.871f);
            Trim.Round(box,V(.716f,.781f,1.551f),.076f,0x343a3c,Fillet);
            return;
        }
        var tank=V(i*(W-.408f),.669f,-1.403f);
        Alloy.Round(tank,V(.716f,.737f,1.389f),.137f,0xa7a9a7,close?5:2);
        if(far)return;
        Gasket.Box(tank-Y*.333f,V(.73f,.091f,1.244f),0x242729);
        for(int j=-1;j<=1;j+=2){
            var band=tank+Z*j*.478f;
            Gasket.Round(band,V(.74f,.757f,.079f),.039f,0x24282b,Fillet);
            Trim.Round(band,V(.753f,.77f,.049f),.021f,0x434648,Fillet);
            if(close){
                var screw=band+u*.371f+Y*.247f;
                Alloy.Rod(screw,screw+u*.02f,.017f,0x7d817f,6);
                Alloy.Tube([screw,screw+Y*.036f,screw+Y*.071f-u*.013f],.005f,0xa8aaa8,7);
            }
        }
        var cap=tank+Y*.363f+u*.147f;
        Gasket.Rod(cap,cap+Y*.034f,.064f,Dark,12);
        Alloy.Rod(cap+Y*.029f,cap+Y*.043f,.054f,0x808482,14);
        var module=tank-Z*.912f;
        Trim.Round(module,V(.637f,.586f,.371f),.063f,0x454a4b,Fillet);
        Gasket.Round(module+u*.319f,V(.031f,.537f,.326f),.015f,0x222528,Fillet);
        Warm.Round(module+u*.336f+Y*.213f,V(.027f,.035f,.09f),.012f,0xff8826,Fillet);
        if(tall){
            var fair=V(i*(W-.036f),.681f,-1.52f);
            Paint.Round(fair,V(.084f,.738f,1.932f),.041f,0xeeeeee,close?4:2);
            Gasket.Round(fair-Y*.291f+u*.032f,V(.037f,.086f,1.854f),.018f,0x25282b,Fillet);
            for(int j=-1;j<=1;j+=2)
                Trim.Box(fair+u*.043f+Z*(j*.742f)+Y*.037f,V(.009f,.571f,.009f),0x323638);
            Warm.Round(fair+V(i*.048f,-.255f,.521f),V(.021f,.031f,.126f),.009f,0xf39021,Fillet);
        }
        if(close){
            var top=V(i*.27f,1.926f,CabEnd+.006f);
            Trim.Box(top,V(.321f,.122f,.132f),0x414344);
            var end=V(i*.441f,1.165f,-1.637f);
            Vector3[] pipe=new Vector3[55];
            for(int j=0;j<pipe.Length;j++){
                float t=j/54f;
                var dir=V(Cos(t*Tau*5),0,Sin(t*Tau*5));
                pipe[j]=top.Lerp(end,t)+dir*(.054f*Sin(t*PI))+Z*(.142f*Sin(t*PI));
            }
            Gasket.Tube(pipe,.023f,i<0?0x282628u:0x752d22u,6);
        }
    }

}
