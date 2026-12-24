using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class Port
{
    static void Counterweight(Model m,Model fine)
    {
        var coat=m["foundry"];var iron=m["lead"];var black=m["rubber"];
        var rail=fine["iron"];var mesh=fine["gunmetal"];var detail=fine["foundry"];
        var die=new Die(Z*4.033f,X,Y,Z);
        Vector2[] cut=[new(-1.459f,.526f),new(1.459f,.526f),new(1.823f,.857f),new(1.893f,1.411f),
                       new(1.561f,2.553f),new(1.219f,2.717f),new(-1.219f,2.717f),new(-1.561f,2.553f),new(-1.893f,1.411f),new(-1.823f,.857f)];
        die.Stop(coat,cut,.031f,-.176f,.082f,.412f,Graphite,2);
        die.Roll(coat,cut,Graphite,[(.03f,-.272f,.096f),(0,-.157f,.092f),(.022f,-.042f,.082f),(.063f,0,.078f)],3);
        die.Fill(coat,cut,.063f,-.002f,.078f,0x444441,3);
        var grille=V(0,2.035f,4.068f);
        iron.Round(grille,V(2.261f,1.121f,.144f),.048f,0x25231f,2);
        black.Box(grille+Z*.074f,V(2.018f,.962f,.043f),0x171816);
        for(int i=-4;i<=4;i++){
            var slat=grille+V(0,i*.104f,.131f);
            coat.Box(slat,V(2.036f,.06f,.122f),0x525455,RX(.421f));
            mesh.Box(slat+Z*.063f,V(1.94f,.023f,.019f),0x57534a);
        }
        coat.Round(V(0,2.447f,3.319f),V(2.729f,.572f,.83f),.061f,Graphite,2);
        for(int i=-1;i<=1;i+=2){
            var axis=X*i;
            Vector2[] reveal=[new(1.267f,.754f),new(1.778f,.774f),new(1.878f,1.42f),new(1.659f,2.154f),new(1.248f,2.22f)];
            var plate=new Die(Z*4.039f,axis,Y,Z);
            plate.Stop(coat,reveal,.035f,.023f,.041f,.076f,0x585956,2);
            var lamp=V(i*1.382f,1.194f,4.107f);
            iron.Round(lamp,V(.753f,.432f,.178f),.048f,0x242525,2);
            for(int j=-1;j<=1;j++){
                var bulb=lamp+V(j*.202f,0,.095f);
                m[j==0?"red":j==i?"marker":"steel"].Round(bulb,V(.179f,.217f,.077f),.025f,j==0?0xc52c15u:j==i?0xba6b1cu:0x9d9787u,2);
                for(int l=-2;l<=2;l++)mesh.Box(bulb+V(.034f*l,0,.041f),V(.007f,.199f,.012f),0x5b4b42);
            }
            for(int k=-3;k<=3;k++)rail.Box(lamp+V(.102f*k,0,.149f),V(.019f,.355f,.02f),0x423e37);
            for(int k=-2;k<=2;k++)rail.Box(lamp+V(0,.084f*k,.151f),V(.709f,.019f,.026f),0x574833);
            // Diagonal hatching is physical paint on the casting, including a worn toe.
            for(int k=0;k<3;k++){
                var start=V(0,1.41f,4.048f);
                if(k==0||k==1){
                    var top=start+axis*(.304f*k);
                    var below=top+axis*.631f-Y*.773f;
                    var width=axis*.141f;
                    coat.Quad(top,top+width,below+width,below,Ochre,Z);
                }else{
                    coat.Quad(start+axis*.61f,start+axis*.757f,start+axis*.978f-Y*.249f,start+axis*.978f-Y*.44f,Ochre,Z);
                }
            }
            foreach(float y in new[]{.832f,1.533f,2.522f}){
                for(int k=0;k<3;k++){
                    var pin=V(i*(.23f+.409f*k),y,4.202f);
                    if(k<2&&y<1)continue;
                    float height=y<1?-.129f:0;
                    mesh.Rod(pin+Z*(height-.103f),pin+Z*(height-.01f),.036f,0x8c795f,6);
                }
            }
            for(int k=0;k<5;k++){
                var bolt=grille+V(i*1.064f,(k-2)*.214f,.078f);
                detail.Rod(bolt-Z*.031f,bolt+Z*.026f,.036f,0x97805e,7);
            }
            var lug=V(.202f*i,.744f,4.051f);
            coat.Round(lug,V(.117f,.186f,.206f),.029f,0x514839,2);
            mesh.Rod(lug,lug+Z*.133f,.057f,0x6a5638,7);
        }
        var bit=V(0,.742f,4.146f);
        coat.Round(bit,V(.357f,.195f,.219f),.041f,0x766047);
        coat.Torus(bit+V(0,-.124f,.103f),Z,.129f,.047f,0x574e46,18,8);
        mesh.Rod(bit+V(-.22f,0,.133f),bit+V(.22f,0,.133f),.056f,0x705437,10);
        var vent=V(-1.231f,2.28f,3.221f);
        iron.Rod(vent,vent+Y*1.21f,.206f,0x484441,15);
        for(int k=0;k<11;k++)mesh.Box(vent+V(0,.568f+k*.053f,.208f),V(.201f,.028f,.039f),0x252526);
        var topPipe=vent+Y*1.19f;
        coat.Tube([topPipe,topPipe+Y*.341f,topPipe+V(0,.487f,.082f),topPipe+V(0,.616f,.257f)],.137f,0x554539,13);
        black.Disk(topPipe+V(0,.618f,.259f),V(0,.614f,.79f),.127f,0x1b1716,14);
        for(int i=0;i<2;i++)mesh.Torus(vent+Y*(.421f+.774f*i),Y,.214f,.013f,0x635845,13,5);
    }
}
