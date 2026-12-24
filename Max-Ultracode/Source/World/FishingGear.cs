using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public static partial class Nautical
{
    static void FishingGear(SheerPlan shape,Model m,Model fine)
    {
        PotBoat(shape,m,fine);
        var metal=m["ironwork"];var cast=fine["ironwork"];var rubber=m["rubber"];
        for(int j=-1;j<=1;j+=2){
            for(int k=0;k<2;k++){
                float a=k==0?.069f:.68f,b=k==0?.413f:.931f;
                Vector3 At(float t)=>shape.Edge(Lerp(a,b,t),0,j,-.072f);
                var rail=new Vector3[27];
                for(int i=0;i<=18;i++)rail[4+i]=At(i/18f)+Y*.682f;
                for(int i=0;i<=1;i++){
                    var p=At(i);var d=(At(i==0?.058f:.942f)-p).Normalized();
                    for(int t=0;t<4;t++){
                        var end=t switch{0=>p+Y*.018f,1=>p+Y*.526f,2=>p+Y*.593f+d*.012f,_=>p+Y*.659f+d*.033f};
                        rail[i==0?t:26-t]=end-d*.072f;
                    }
                    var foot=rail[i==0?0:26];
                    cast.Rod(foot-Y*.038f,foot+Y*.071f,.058f,0x6a6052,8);
                }
                metal.Tube(rail,.025f,0xd4d3c7,8);
                for(int i=1;i<=3;i++){
                    var p=At(i*.25f);
                    metal.Rod(p,p+Y*.682f,.021f,0xbdb7a5,7);
                    cast.Rod(p,p+Y*.078f,.044f,0x6f6556,8);
                }
            }
        }
        // Foredeck winch.
        var drum=V(0,1.377f,-2.671f);
        metal.Rod(drum-X*.69f,drum+X*.69f,.087f,0x5d4838,12);
        metal.Rod(drum-X*.34f,drum+X*.34f,.218f,0x5a4130,14);
        metal.Box(drum-Y*.493f,V(1.032f,.137f,.584f),0x897868);
        for(int j=-1;j<=1;j+=2){
            var foot=drum+X*.431f*j;
            metal.Plate([foot+V(0,-.469f,-.21f),foot+V(0,-.469f,.205f),foot+V(0,.098f,.113f),foot+Y*.147f,foot+V(0,.096f,-.109f)],X*.051f*j,0xb6ab99);
            metal.Rod(drum+X*(.299f*j),drum+X*(.328f*j),.34f,0x7d5741,16);
            cast.Rod(foot,foot+X*.101f*j,.123f,0x543a2d,11);
            cast.Torus(foot+X*.09f*j,X,.105f,.026f,0x877051,14,5);
            for(int k=0;k<6;k++){
                var d=RX(k*PI/3f)*Y;
                cast.Rod(foot+X*.117f*j+d*.099f,foot+X*.14f*j+d*.099f,.017f,0x494741,6);
            }
        }
        var turns=new Vector3[211];
        for(int i=0;i<turns.Length;i++){
            float a=Tau*i/15f;
            float offset=.253f+Cos(a*.24f)*.006f;
            turns[i]=drum+V(-.272f+i*.541f/210f,Cos(a)*offset,Sin(a)*offset);
        }
        fine["layrope"].Tube(turns,.022f,0xbc935d,6,true);
    }
}
