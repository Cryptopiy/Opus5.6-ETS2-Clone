using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Shipping
{
    static void FootBridge(Model kit)
    {
        const float landside=-27.21f,seaside=-3.21f;
        var yellow=kit["crane_yellow"];var beam=kit["span"];var dark=kit["gunmetal"];var silver=kit["galva"];
        var coat=kit["comb"];var plain=kit["steel"];
        void Fence(Vector3 a,Vector3 b,float h=1.162f){
            int n=(int)Ceiling(a.DistanceTo(b)/1.686f);
            for(int j=0;j<=n;j++){
                var foot=a.Lerp(b,j/(float)n);
                yellow.Rod(foot,foot+Y*h,.033f,Safety,6);
            }
            for(int k=1;k<=2;k++)
                yellow.Rod(a+Y*(h*k*.5f),b+Y*(h*k*.5f),.034f,Safety,6);
            coat.Beam(a+Y*.093f,b+Y*.093f,.054f,.165f,Petrol);
        }
        for(int i=-1;i<=1;i+=2){
            var landing=V(landside-1.28f,2.707f,4.981f*i);
            for(int t=0;t<4;t++){
                var step=landing-Y*(.231f*t)+Z*(.212f*i*t);
                if(i==1)silver.Box(step+Y*.27f,V(1.381f,.073f,.225f),0x6a6e68);
            }
            var lower=V(landside-1.267f,3.126f+(i==1?0:3.053f),4.821f*i);
            var upper=lower+Y*27.477f;
            for(int d=-1;d<=1;d+=2){
                var p=lower+X*(d*1.092f);
                coat.Box(V(p.X,17.92f,p.Z),V(.161f,31.602f,.18f),0x457187);
                for(int j=0;j<5;j++){
                    var tie=p+Y*(6.106f*j);
                    coat.Box(tie+X*1.347f,V(2.824f,.163f,.186f),Petrol);
                    Fence(tie-X*(d*.013f)+Y*.098f,lower+X*.981f+Y*(.098f+6.106f*j));
                }
            }
            for(int j=0;j<5;j++){
                var pos=lower+Y*(.095f+6.106f*j)-X*1.094f;
                Fence(pos,pos-Z*(1.46f*i));
                coat.Beam(pos-Y*.211f,pos-Y*1.635f+X*1.317f,.147f,.129f,Petrol);
            }
            coat.Box(V(landside+1.079f,31.897f,6.927f*i),V(3.899f,.378f,1.8f),Petrol);
            coat.Box(V(-14.21f,13.119f,i*KneeZ),V(24.11f,.195f,1.721f),Teal);
            for(int side=-1;side<=1;side+=2)
                Fence(V(landside,13.228f,i*(KneeZ+.821f*side)),V(seaside,13.228f,i*(KneeZ+.821f*side)));
            var pipeA=V(-25.913f,11.418f,(KneeZ+.762f)*i);
            var pipeB=V(-4.042f,11.418f,(KneeZ+.762f)*i);
            for(int j=0;j<3;j++)
                silver.Rod(pipeA+Y*.147f*j,pipeB+Y*.147f*j,.064f,0x645f52,7);
            for(int j=0;j<9;j++){
                var x=pipeA.Lerp(pipeB,j/8f);
                beam.Box(x+Y*.618f-Z*(.71f*i),V(.102f,1.902f,1.202f),0x235869);
                dark.Box(x+Y*.152f,V(.091f,.531f,.206f),0x525247);
            }
            // Power cable reel and slip ring assembly.
            if(i==1){
                var center=V(-16.369f,15.236f,KneeZ+.298f);
                dark.Rod(center-Z*.611f,center+Z*.643f,1.469f,0x2d2822,32);
                for(int j=-4;j<=4;j++)
                    dark.Torus(center+Z*(j*.122f),Z,1.454f,.081f,0x272623,30,5);
                for(int f=-1;f<=1;f+=2){
                    var plate=center+Z*(f*.666f);
                    dark.Lathe(plate,Z,[(-.07f,.421f),(-.07f,1.708f),(.063f,1.714f),(.063f,.376f)],0x76604d,36,false);
                    dark.Torus(plate,Z,1.696f,.057f,0x96826b,34,6);
                    for(int j=0;j<18;j++){
                        var d=V(Cos(j*Tau/18),Sin(j*Tau/18),0);
                        var b=plate+Z*(f*.108f);
                        silver.Beam(b+d*.348f,b+d*1.688f,.066f,.071f,0x866d54,Z);
                    }
                    var end=plate+Z*(f*.386f);
                    dark.Rod(center,end,.416f,0x474540,18);
                    silver.Rod(end,end+Z*(f*.092f),.234f,0xa18b69,12);
                    for(int side=-1;side<=1;side+=2)
                        coat.Beam(end,end+X*(side*1.04f)-Y*2.08f,.184f,.216f,Petrol);
                }
                var strand=V(-17.841f,15.231f,KneeZ+.424f);
                dark.Tube([strand,strand-Y*2.06f,strand-Y*2.119f+Z*1.04f,strand-Y*2.49f+Z*1.44f,
                           strand-Y*4.9f+V(-.32f,0,1.418f),strand-Y*5.287f+V(-1.27f,0,1.411f),
                           strand-Y*5.314f+V(-2.01f,0,1.41f),strand-Y*4.799f+V(-6.31f,0,1.397f),V(-27.443f,11.872f,9.98f)],.088f,0x2b221e,8);
            }
        }
        // Diaphragms where the main rails meet the transverse box beams.
        foreach(float x in new[]{landside,seaside}){
            for(int i=-1;i<=1;i+=2){
                var point=V(x,32,HeadZ*i);
                beam.Box(point,V(2.397f,3.027f,2.273f),Teal);
                for(int side=-1;side<=1;side+=2)
                    coat.Beam(point-Y*2.836f,point+X*(side*3.431f),.337f,.394f,Petrol);
                var brace=V(x,12,KneeZ*i);
                for(int y=0;y<2;y++){
                    var p=brace+Y*(y*1.318f-.563f);
                    beam.Box(p,V(2.495f,.116f,2.416f),0x26596c);
                }
                var beamA=V(-40.31f,32.201f,4.87f*i);
                for(int j=0;j<19;j++){
                    var a=beamA+X*(4.422f*j);
                    if(x==landside){
                        var top=a+V(0,1.56f,.981f*i);
                        coat.Box(top,V(4.421f,.135f,.849f),Teal);
                        silver.Box(top+Y*.094f,V(4.416f,.03f,.806f),0x696b69);
                        Fence(top+Z*(.401f*i),top+X*4.422f+Z*(.401f*i));
                    }
                }
            }
        }
    }
}
