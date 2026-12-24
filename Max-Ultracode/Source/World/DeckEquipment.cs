using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Nautical;
namespace Kammweg;

public sealed partial class Shipping
{
    static void Outfitting(Model kit,bool detail)
    {
        Lines form=new(28.4f,172,Freeboard,true);
        const uint snow=0xdbdbd1,cream=0xe6d4a9,ochre=0xc99d55,pale=0xe5e2dc,steel=0x535756,brown=0x7d4927;
        var panel=kit["plating"];var metal=kit["steel"];
        var spar=kit["iron"];var deck=kit["enamel"];
        if(!detail){
            // Aft stairwell and funnel casing on the poop deck.
            panel.Box(V(0,13.07f,68.3f),V(11.57f,11.38f,8.35f),pale);
            panel.Box(V(0,18.79f,68.31f),V(12.13f,.32f,8.91f),0xb2b1ab);
            panel.Box(V(0,7.59f,75.4f),V(23.61f,.63f,19.82f),0xacb4ae);
            panel.Box(V(0,14.04f,73.02f),V(3.21f,4.92f,1.53f),snow);
            for(int j=0;j<=4;j++){
                float h=8+j*2.661f;
                panel.Box(V(0,h,73.1f),V(10.27f,.17f,1.77f),0xc3bfb6);
                if(j<4){
                    var door=V(j%2==0?4.35f:-4.35f,h+1.16f,72.538f);
                    metal.Box(door,V(1.09f,2.1f,.19f),0x973b27);
                    kit["window"].Box(door+V(0,.35f,.113f),V(.63f,.85f,.041f),0x27323a);
                }
            }
            // Bulwark to stop spray over the forward stacks.
            panel.Box(V(0,9.33f,-60.65f),V(23.273f,3.98f,.54f),cream);
            panel.Box(V(0,11.35f,-60.65f),V(23.38f,.16f,.74f),ochre);
            for(int x=-5;x<=5;x++)spar.Box(V(x*2.19f,9.42f,-61),V(.17f,4,.34f),0x8c7c69);
            panel.Box(V(0,10.36f,-66.2f),V(18.196f,.352f,8.81f),0x7d7a71);
            panel.Box(V(0,9.43f,-66.01f),V(12.32f,2.236f,8.91f),0xc4bda9);
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<12;j++){
                    float a=j*.015f,b=a+.015f;
                    Vector3 PlatePoint(float t)=>form.Edge(t,side);
                    Vector3 Rail(float t)=>form.Edge(t,side)+Y*Lerp(.99f,1.692f,S(.154f,.02f,t));
                    panel.Quad(PlatePoint(a),PlatePoint(b),Rail(b),Rail(a),0x283e51,X*side);
                    spar.Beam(Rail(a),Rail(b),.121f,.125f,cream);
                    if(j%2==0)metal.Beam(Rail(a),PlatePoint(a)-X*(.5f*side),.16f,.2f,ochre);
                }
                var fair=form.Edge(.061f,side,.809f);
                var along=(form.Edge(.065f,side,.809f)-fair).Normalized();
                var outwards=Y.Cross(along)*side;
                var frame=Frame(-outwards,Y);
                var pos=fair+outwards*.31f;
                spar.Round(pos,V(3.81f,1.87f,.88f),.39f,0x6d5f4b,2,frame);
                metal.Box(pos+outwards*.573f,V(3.36f,1.51f,.322f),0x161b1f,frame);
                spar.Rod(pos+outwards*.88f+Y*.83f,pos+outwards*.961f-Y*.74f,.197f,brown,9);
                for(int j=-1;j<=1;j+=2){
                    var f=pos+outwards*.953f-Y*.73f;
                    spar.Beam(f,f+Y*.49f+along*(1.17f*j),.34f,.18f,0x4c3730);
                    metal.Box(pos+along*(1.21f*j)+outwards*.8f,V(.31f,1.36f,.42f),brown,frame);
                }
                var rollers=V(side*3.65f,10.58f,-66);
                spar.Box(rollers+Y*.31f,V(4.23f,.65f,3.25f),0x6b6660);
                metal.Rod(rollers-X*2.31f+Y*.87f,rollers+X*2.31f+Y*.87f,.871f,0x645747,14);
                for(int j=-1;j<=1;j+=2){
                    spar.Rod(rollers+X*j*1.72f+Y*.87f,rollers+X*j*2.08f+Y*.87f,1.18f,ochre,14);
                }
                for(int j=0;j<3;j++){
                    var well=V(side*(5+j*1.9f),8.35f,77.1f+j*1.16f);
                    metal.Rod(well-Y*.51f,well+Y*.44f,.42f,steel,10);
                    metal.Rod(well+Y*.41f,well+Y*.54f,.56f,ochre,10);
                }
                spar.Rod(V(4.46f*side,10.21f,-75.1f),V(4.46f*side,13.65f,-75.1f),.223f,cream,8,true,.188f);
                spar.Rod(V(4.46f*side,13.45f,-75.1f),V(4.46f*side,13.45f,-74.12f),.212f,cream,8);
                var back=V(side*8.331f,8.73f,61.65f);
                metal.Box(back,V(1.8f,1.68f,3.14f),0x3e4947);
                for(int k=0;k<8;k++){
                    metal.Box(V(side*9.944f,14.91f,49.83f+k*1.92f),V(.64f,.82f,.91f),snow);
                    metal.Box(V(side*10.283f,14.94f,49.81f+k*1.92f),V(.04f,.59f,.61f),0x606766);
                }
                spar.Box(V(side*4.77f,19.58f,53.79f),V(1.81f,1.494f,2.28f),0x767671);
                deck.Ellipsoid(V(side*4.153f,28.28f,50.14f),V(1.28f,1.43f,1.29f),snow,15,7);
                metal.Rod(V(side*4.153f,26.31f,50.14f),V(side*4.153f,27.54f,50.14f),.254f,snow,10);
            }
            return;
        }
        for(int j=0;j<4;j++){
            float h=8.14f+j*2.661f;
            float offset=j%2==0?1:-1;
            var a=V(2.6f*offset,h,74.59f);
            var b=V(-2.6f*offset,h+2.661f,74.59f);
            Ladder(kit,a,b,1.11f,cream);
            metal.Box(V(-2.54f*offset,h+2.661f,74.38f),V(1.72f,.17f,1.81f),0xc4b59c);
            Safety(metal,V(-5.09f,h,73.93f),V(5.09f,h,73.93f),1.27f,1.41f,.085f,pale);
        }
        for(int j=-4;j<=4;j++){
            var mid=V(j*1.36f,19.97f,59.42f);
            kit["window"].Box(mid,V(.66f,.92f,.12f),0x31404c);
        }
        Safety(metal,V(-12,7.97f,85.19f),V(12,7.97f,85.19f),1.48f,1.48f,.093f,snow);
        for(int side=-1;side<=1;side+=2){
            Safety(metal,V(side*12.23f,7.69f,70.22f),V(side*12.23f,7.85f,85.238f),1.34f,1.46f,.082f,pale);
            Safety(metal,V(side*8.95f,10.589f,-69.98f),V(side*8.95f,10.58f,-62.14f),1.29f,1.29f,.08f,ochre);
            Safety(metal,V(side*1.1f,10.56f,-70.24f),V(side*8.92f,10.56f,-70.24f),1.24f,1.32f,.077f,ochre);
            for(int j=0;j<20;j++){
                var pipe=V(side*(11.79f+.076f*j),7.159f,-48.12f+4.8f*j);
                spar.Box(pipe+Y*.5f,V(.242f,1.31f,.123f),0xc5c1a7);
                for(int k=0;k<3;k++){
                    var start=pipe+Y*(.3f+k*.33f)-X*(side*.07f);
                    metal.Rod(start,start+V(side*.079f,0,4.831f),.083f,0xe5d1a9,5);
                }
                if(j%4==0)metal.Torus(pipe+Y*.728f,X,.29f,.053f,0xa5442c,11,5);
            }
            for(int j=0;j<14;j++){
                var point=form.Edge(j*.0127f,side);
                var next=form.Edge((j+1)*.0127f,side);
                var up=Y*Lerp(.99f,1.69f,S(.154f,.02f,j*.0127f));
                Safety(spar,point+up,next+up,1.09f,1.178f,.072f,cream);
            }
            for(int j=0;j<15;j++){
                var f=V(5.19f*side,23.91f+.106f*j,68.17f);
                metal.Box(f,V(.16f,.069f,3.54f),0x161d21);
                metal.Box(V(0,24.17f+.139f*j,70.927f),V(5.61f,.069f,.164f),0x272a28);
            }
            metal.Box(V(11.072f*side,13.07f,60.09f),V(.77f,.58f,3.14f),0x595c5c);
            for(int j=0;j<3;j++){
                float a=39+j*4;
                Ladder(kit,V(side*11.09f,8.49f+j*2.414f,a+8),V(side*11.09f,10.93f+j*2.414f,a+12.02f),1.01f,snow);
                Buoy(kit,V(side*10.54f,11.73f,51.61f+j*4.21f),X,.468f);
            }
        }
        for(int j=0;j<9;j++){
            float x=j*1.81f-7.24f;
            spar.Box(V(x,12.58f,64.14f),V(.73f,1.2f,.34f),0x677576);
        }
        kit["room"].Box(V(0,16.91f,74.12f),V(.836f,.216f,.321f),0xffcf96);
    }
}
