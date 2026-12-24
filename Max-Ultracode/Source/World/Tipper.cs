using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

using static Kammweg.VehicleArt;
namespace Kammweg;

public static partial class Fieldwork
{
    internal static void GrainCart(Model shell,Model trim)
    {
        const float width=1.214f,depth=3.116f;
        const float foot=1.336f,lip=3.117f;
        const uint Ladle=0x9b4430,BeamRed=0x993b27;
        var chassis=shell["iron"];var panels=shell["tipper"];var dark=shell["black"];
        var mount=shell["galva"];var enamel=trim["enamel"];var metal=trim["steel"];
        var tyre=trim["rubber"];var optics=shell["marker"];
        shell["contact_foot"].Rect(V(0,.067f,.01f),X*3.872f,Z*7.996f,White,Y);
        for(int s=-1;s<=1;s+=2){
            float d=width*s;
            var draw=V(.491f*s,.925f,-2.636f);
            chassis.Box(V(s*.482f,1.043f,.126f),V(.156f,.276f,5.928f),0x554435);
            chassis.Beam(draw,Binding.Ring,.132f,.193f,0x443a35);
            metal.Beam(draw+Y*.114f,Binding.Ring+Y*.076f,.203f,.039f,0x65594c);
            panels.Box(V(d,2.214f,0),V(.074f,lip-foot,2*depth),Ladle);
            for(int j=0;j<6;j++){
                float z=(j-2.5f)*1.232f;
                panels.Box(V(d+s*.056f,2.23f,z),V(.096f,1.826f,.113f),0x9d4732);
                for(float h=1.45f;h<3.12f;h+=.46f)metal.Box(V(d+s*.11f,h,z),V(.039f,.044f,.054f),0x7d695b);
                enamel.Beam(V(d+s*.088f,1.361f,z-.231f),V(d+s*.088f,1.603f,z),.063f,.034f,0x924531);
            }
            foreach(float y in new[]{foot,2.411f,lip})
                panels.Box(V(d+.037f*s,y,0),V(.087f,.098f,depth*2+.047f),BeamRed);
            panels.Box(V(d,1.254f,.01f),V(.074f,.086f,6.27f),0x612d25);
            for(int j=-1;j<=1;j+=2){
                float axis=.646f*j;
                dark.Rod(V(0,.561f,axis),V(s*1.078f,.561f,axis),.147f,0x2d2726,9);
                mount.Box(V(.689f*s,.753f,axis),V(.122f,.127f,1.226f),0x60584e,RX(.037f*j));
                ArchCover(shell,"iron",V(1.039f*s,.569f,axis),s,.503f,.618f,0x645951,j>0?.31f:1.034f,j>0?2.104f:2.86f,.046f);
                optics.Box(V(s*1.264f,1.34f,j*2.866f),V(.035f,.062f,.144f),0xec8612);
                enamel.Box(V(s*1.243f,1.335f,j*2.598f),V(.026f,.061f,.324f),0xe6cc73);
            }
            // Stamped tailgate, reinforcement, locking bar, reflector and rear flap.
            panels.Box(V(0,2.226f,depth*s),V(width*2,1.804f,.082f),s>0?0xac4c32u:0x9f462eu);
            for(int j=-1;j<=1;j++)
                panels.Box(V(.756f*j,2.197f,(depth+.059f)*s),V(.108f,1.758f,.133f),0x8e3524);
            foreach(float h in new[]{foot,2.246f,lip})panels.Box(V(0,h,(depth+.068f)*s),V(width*2,.09f,.078f),0x8b3626);
            for(int k=-1;k<=1;k+=2){
                var pos=V(.769f*k,1.472f,s*(depth+.097f));
                metal.Box(pos,V(.13f,.423f,.109f),0x665549);
                metal.Rod(pos-X*.161f,pos+X*.161f,.063f,0x5a4b41,9);
            }
            var back=V(.923f*s,.914f,3.126f);
            dark.Round(back,V(.612f,.297f,.167f),.038f,0x262525);
            for(int j=-1;j<=1;j++){
                var bulb=back+X*(j*s*.157f)+Z*.099f;
                optics.Rod(bulb,bulb+Z*.038f,.075f,j==1?0xf08c18u:0xcf2d16u,10);
            }
            tyre.Box(back-Y*.278f-Z*.1f,V(.59f,.53f,.077f),0x2e2a26,RX(-.109f));
            var stop=V(1.044f*s,.967f,1.331f);
            dark.Box(stop-Y*.257f,V(.442f,.693f,.077f),0x312922,RX(.162f));
        }

        chassis.Box(V(0,1.161f,0),V(2.287f,.138f,6.11f),0x554841);
        panels.Box(V(0,1.272f,0),V(2.421f,.11f,6.231f),Ladle);
        chassis.Box(V(0,.957f,3.012f),V(2.332f,.177f,.138f),0x3e322b);
        metal.Torus(Binding.Ring,Y,.108f,.041f,0x554a3f,14,5);
        var cover=shell["cloth"];
        var end=V(-width,lip+.112f,depth+.065f);
        cover.Rod(end,end-Z*(depth*2+.13f),.134f,0x736855,17,true,.126f);
        for(int j=0;j<7;j++){
            var mid=end-Z*(j*1.011f+.152f);
            tyre.Torus(mid,Z,.133f,.019f,0x514539,14,4);
            tyre.Beam(mid-X*.139f,mid-X*.072f-Y*.366f,.043f,.025f,0x513f33);
        }
        for(int j=0;j<4;j++)tyre.Torus(end+Z*.009f,Z,.037f+j*.029f,.008f,0x483e30,15,4);
        var load=shell["gravel"];
        float Heap(float u,float v){
            float q=Max(0,(1-Pow(Abs(u),1.69f))*(1-Pow(Abs(v),3.4f)));
            return lip-.117f+q*(.713f+.266f*Noise(u*1.576f+27,v*3.13f+17))+.048f*Noise(u*4,v*6);
        }
        for(int i=0;i<42;i++)
        for(int j=0;j<17;j++){
            float u=(j-8)/8f,v=(i-20.5f)/20.5f;
            Vector3 point=V(width*u,Heap(u,v),depth*v);
            var n=V((Heap(u-.08f,v)-Heap(u+.08f,v))/width,.16f,(Heap(u,v-.08f)-Heap(u,v+.08f))/depth).Normalized();
            int t=load.Vert(point,n,new(u*1.286f,v*3.155f),0xf5c270);
            if(i*j>0)load.Grid(t-18,t-1,t,t-17);
        }
        // Hydraulic cylinder and tipping hinge.
        metal.Rod(V(0,.667f,-2.62f),V(0,1.31f,-2.12f),.136f,0x887968,13);
        mount.Rod(V(-1.138f,1.19f,2.944f),V(1.138f,1.19f,2.944f),.097f,0x5d493a,11);
        for(int j=0;j<3;j++){
            var pos=V(.899f+j*.061f,2.972f,-3.195f);
            metal.Beam(pos,pos-Y*1.629f,.037f,.043f,0x9c9284);
        }
    }
}
