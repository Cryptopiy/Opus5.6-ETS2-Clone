using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class VehicleArt
{
    static void CouplingSeat(Model m,TruckSpec t,float first)
    {
        var metal=m["tow_iron"];var satin=m["brushed"];var pin=m["steel"];var dark=m["enclosure"];
        var stud=m["alloy"];
        float h=t.Hitch,s=t.Kingpin;
        const uint baseCol=0x42413e;
        metal.Round(V(0,.944f,s),V(.97f,.039f,1.076f),.015f,baseCol,3);
        for(int i=-1;i<=1;i+=2){
            for(int j=-3;j<=3;j++)Rivet(m,V(.457f*i,.964f,s+j*.155f),Y,.018f);
            var lug=V(.336f*i,1.032f,s);
            metal.Round(lug,V(.155f,.148f,.853f),.034f,0x353534,3);
            pin.Rod(lug-X*.105f,lug+X*.105f,.068f,0x4a4944,18);
            stud.Rod(lug+X*.105f*i,lug+X*.116f*i,.045f,0x615e55,16);
            Rivet(m,lug+X*.117f*i,X*i,.021f);
            var lever=lug+Z*.322f;
            pin.Tube([lever,lever+X*.143f*i,lever+X*.168f*i-Z*.087f],.011f,0x676056,9,true);
            for(int j=-1;j<=1;j+=2){
                var pad=lug+Z*.288f*j;
                Rivet(m,pad+Y*.075f,Y,.022f);
            }
        }
        // Split plate: radiused entrance narrows to the pin bore rather than
        // terminating the coupling with a solid disc.
        var c=V(0,h-.006f,s);
        Vector3 Pos(float a,float r)=>c+V(r*Sin(a),0,r*Cos(a));
        const int steps=54;
        float start=.49f;
        for(int j=0;j<steps;j++){
            float a=start+j*(Tau-2*start)/steps;
            float b=start+(j+1)*(Tau-2*start)/steps;
            var p=Pos(a,.476f);var q=Pos(b,.476f);
            var u=Pos(a,.07f);var v=Pos(b,.07f);
            metal.Quad(p,q,v,u,0x393631,Y);
            metal.Quad(p,q,q-Y*.083f,p-Y*.083f,0x4a4844,p-c);
            metal.Quad(u,v,v-Y*.083f,u-Y*.083f,0x333333,c-u);
            metal.Quad(p-Y*.083f,q-Y*.083f,v-Y*.083f,u-Y*.083f,0x313234,-Y);
        }
        for(int i=-1;i<=1;i+=2){
            var outer=Pos(start*i,.476f);
            var inner=Pos(start*i,.07f);
            metal.Plate([inner,outer,V(.407f*i,h-.014f,s+.232f),
                V(.414f*i,h-.052f,s+.516f),V(.35f*i,h-.067f,s+.592f),
                V(.266f*i,h-.067f,s+.586f)],-Y*.067f,0x353330);
        }
        dark.Rod(c-X*.201f-Y*.037f,c+X*.201f-Y*.037f,.041f,0x262625,10);
        // Steel catwalk. Use whole pitches between flanges so edges are uncut.
        float front=t.Aft+.129f,rear=Min(s-.608f,first-.714f);
        void Walk(float x,float z,int columns,int rows)
        {
            float pitch=.046f;
            float w=columns*pitch,l=rows*pitch;
            Vector3 p=V(x,1.087f,z+l*.5f);
            var web=m["treadplate"];
            web.Rect(p,X*w,Z*l,0xa2a099,Y,columns,rows);
            for(int i=-1;i<=1;i+=2){
                var edge=p+X*(w*.5f+.009f)*i;
                var angle=p+Z*(l*.5f+.01f)*i;
                satin.Round(edge-Y*.017f,V(.017f,.036f,l+.029f),.004f,0x979895,2);
                satin.Round(angle-Y*.017f,V(w+.012f,.037f,.022f),.005f,0xa3a298,2);
                metal.Box(edge-Y*.037f,V(.023f,.013f,l+.03f),0x6a6b63);
                for(int s=-1;s<=1;s+=2){
                    Rivet(m,angle+X*(w*.5f-.048f)*s+Y*.002f,Y,.009f,0x757570);
                    Rivet(m,edge+Z*(l*.5f-.062f)*s+Y*.002f,Y,.0075f,0x73736e);
                }
            }
        }
        int count=(int)((rear-front)/.046f);
        int half=(count-1)/2;
        Walk(0,front,25,half);
        Walk(0,front+half*.046f+.046f,25,count-half-1);
        for(int i=-1;i<=1;i+=2){
            // Short outer steps. Keep the filler caps accessible from above.
            Walk(.787f*i,front,8,7);
            metal.Beam(V(i*.876f,1.041f,front+.303f),V(i*.376f,.899f,front+.303f),.054f,.062f,0x43464a,Z);
            var p=V(i*.386f,.997f,(front+rear)*.5f);
            pin.Box(p,V(.074f,.108f,rear-front),0x343737);
            for(int k=-1;k<=1;k+=2)
                metal.Box(p+Z*(rear-front)*(.38f*k)+Y*.037f,V(.35f,.036f,.077f),0x5c5b55);
        }
    }
}
