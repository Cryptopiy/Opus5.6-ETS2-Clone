using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class Port
{
    static void HydraulicArm(Model m,Model fine)
    {
        var black=m["lead"];var steel=m["foundry"];var latch=fine["iron"];var mesh=fine["gunmetal"];
        var pipe=m["steel"];var socket=fine["foundry"];var line=fine["rubber"];
        var hinge=V(0,2.973f,.072f);
        var heel=V(0,7.344f,-6.81f);
        var link=(heel-hinge).Normalized();
        var rise=link.Cross(X).Normalized();
        if(rise.Y<0)rise=-rise;
        Vector3 Joint(float t,float height=0,float sideways=0)=>hinge.Lerp(heel,t)+X*sideways+rise*height;
        // A box section boom, sleeve and two chromed lift rams. Pin barrels
        // share axes with the cylinder eyes at top and bottom.
        steel.Beam(Joint(-.016f),Joint(.739f),1.189f,.989f,Graphite,rise);
        steel.Beam(Joint(.724f),Joint(.993f),.897f,.721f,Ash,rise);
        steel.Round(heel,V(1.283f,.717f,.868f),.102f,0x44484c,2);
        foreach(float f in new[]{.017f,.371f,.682f,.728f,.951f}){
            float w=f>.74f?1.014f:1.291f,h=f>.74f?.832f:1.107f;
            steel.Beam(Joint(f-.008f),Joint(f+.009f),w,h,0x57595c,rise);
            for(int i=-1;i<=1;i+=2){
                for(int l=-1;l<=1;l+=2){
                    var eye=Joint(f,l*h*.354f,i*w*.5f);
                    mesh.Rod(eye-X*(.037f*i),eye+X*(.039f*i),.037f,0x897456,6);
                }
            }
        }
        for(int i=-1;i<=1;i+=2){
            var n=X*i;
            var web=new Die(Vector3.Zero,Z,Y,n);
            Vector2[] outline=[new(-.689f,1.951f),new(.698f,1.951f),new(.511f,2.92f),new(.251f,3.319f),new(-.168f,3.312f),new(-.474f,2.799f)];
            web.Stop(steel,outline,0,.941f,.076f,.263f,Ochre,3);
            var axis=hinge+n*.886f;
            steel.Rod(hinge,axis+n*.168f,.269f,Ash,20);
            black.Rod(axis+n*.154f,axis+n*.204f,.211f,0x353330,18);
            socket.Rod(axis+n*.193f,axis+n*.218f,.131f,0x696159,16);
            var pivot=Joint(.351f,.049f,i*1.013f);
            var mount=V(i*1.253f,1.81f,-3.221f);
            var dir=(pivot-mount).Normalized();
            float len=pivot.DistanceTo(mount);
            var cap=mount+dir*(len*.573f);
            black.Rod(mount,cap,.216f,0x343632,16);
            pipe.Rod(cap-dir*.216f,pivot,.126f,0xcacdd1,18);
            var plate=mount+dir*.089f;
            steel.Rod(mount-n*.249f,mount+n*.263f,.232f,0x686761,14);
            steel.Rod(mount+n*.252f,mount+n*.316f,.153f,Graphite,12);
            for(int k=0;k<4;k++){
                var centre=k==0?cap+dir*.033f:k==1?cap-dir*.256f:k==2?plate:plate+dir*.157f;
                steel.Rod(centre-.048f*dir,centre+.046f*dir,k==0?.263f:.243f,0x5d5c59,16);
                if(k==0){
                    Surface.Axes(dir,out var a,out var b);
                    for(int j=0;j<7;j++){
                        var bolt=centre+.194f*(a*Sin(Tau*j/7)+b*Cos(Tau*j/7));
                        socket.Rod(bolt+dir*.039f,bolt+dir*.081f,.027f,0x8e7961,7);
                    }
                }
            }
            steel.Rod(pivot-n*.478f,pivot+n*.277f,.279f,Graphite,18);
            steel.Rod(pivot+n*.263f,pivot+n*.306f,.193f,0x897452,18);
            socket.Rod(pivot+n*.297f,pivot+n*.339f,.139f,0x4f4c47,14);
            for(int k=0;k<8;k++){
                var spot=pivot+n*.311f+RX(k*PI/4).Y*.168f;
                latch.Rod(spot,spot+n*.027f,.023f,0x493d31,6);
            }
            // Loop the flexible feed around the heel and clip it to both sleeves.
            for(int k=-1;k<=1;k++){
                float h=.208f+.077f*k;
                Vector3[] hose=[hinge+n*(.924f+.084f*k)-Y*.804f-Z*.687f,Joint(.109f,-.196f,i*(.874f+.053f*k)),
                    Joint(.162f,h-.302f,.703f*i),Joint(.238f,h-.103f,.704f*i),Joint(.261f,h+.01f,.723f*i),
                    Joint(.323f,h+.159f,.699f*i),Joint(.39f,h+.171f,.694f*i),Joint(.431f,h+.118f,.701f*i),
                    Joint(.519f,h-.221f,.676f*i),Joint(.563f,h-.279f,.667f*i),Joint(.701f,h-.238f,.721f*i),
                    Joint(.751f,h-.189f,.648f*i),Joint(.803f,h-.133f,.544f*i),Joint(.936f,h-.121f,.562f*i),
                    Joint(.985f,h-.226f,.71f*i),heel+n*(.688f+.081f*k)+V(0,-.701f,-.237f),
                    heel+n*(.537f+.106f*k)+V(0,-.912f,-.298f),heel+V(.281f*i,-.98f,-.174f+.149f*k)];
                line.Tube(hose,.038f,k==0?0x312f29u:0x242527u,8);
                foreach(int l in new[]{1,4,8,11,15}){
                    var a=hose[l];
                    var b=hose[l+1];
                    var d=(b-a).Normalized();
                    mesh.Rod(a,a+d*.147f,.051f,0x9a8b71,8);
                    socket.Rod(a+d*.047f,a+d*.117f,.064f,0xb6ab92,6);
                }
            }
            foreach(float a in new[]{.187f,.419f,.612f,.86f}){
                float at=a<.31f?.012f:a<.48f?.361f:a<.8f?-.033f:.104f;
                float across=a<.8f?.759f:.631f;
                var bracket=Joint(a,at,i*across);
                mesh.Beam(bracket+rise*.163f,bracket-rise*.162f,.063f,.059f,0x958163,n);
                for(int k=-1;k<=1;k+=2){
                    var pin=bracket+rise*(.154f*k);
                    latch.Rod(pin-n*.248f,pin,.022f,0x473b2d,6);
                }
            }
            for(int k=0;k<2;k++){
                var start=cap-dir*(.129f+.148f*k)+n*.186f;
                line.Tube([start,start+n*.127f,start+n*.186f-dir*.097f,mount+n*.355f,mount+n*.26f-Y*.21f,mount-Y*.377f],.024f,0x292925,7);
            }
        }
    }
}
