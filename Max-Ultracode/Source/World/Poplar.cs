using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public static partial class Botany
{
    // The near trees come from the nursery file, two of them for the four painted ones.
    internal static readonly string[] Lombard={"italica1","italica2","italica1","italica2"};
    internal static readonly string[] Pyramids={"allee1","allee2","allee3","allee4"};
    static void RegisterPoplars(Instances items)
    {
        for(int i=0;i<4;i++){
            items.Add(Pyramids[i],LongPoplar(i),2075,0,Shadow.Off,1,.43f);
        }
    }
    static Model LongPoplar(int type)
    {
        Model model=new();var crown=model["tall"];
        ReadOnlySpan<(int l,int x,int r,int y,int baseY)> atlas=[(5,218,382,14,922),(407,610,809,14,922),(827,1032,1245,12,922),(1252,1426,1663,18,923)];
        var (l,x,r,y,b)=atlas[type];
        for(int low=0;low<3;low++){
            var yaw=RY(low*PI/3+type*.78f);
            for(int j=0;j<=4;j++){
                float t=j/4f,h=(Lerp(l,r,t)-x)*20f/(b-y);
                var o=yaw.X*h-Y*.24f;
                var n=(yaw.X*(t-.5f)*1.32f+yaw.Z*.28f+Y*.53f).Normalized();
                float u=Lerp(l,r,t)/1672;
                int a=crown.Vert(o,n,new(u,b/941f),0xffffff,new(.36f,.023f));
                crown.Vert(o+Y*20.55f,n.Lerp(Y,.31f).Normalized(),new(u,y/941f),0xffffff,new(.963f,2.1f));
                if(j>0)crown.Grid(a-2,a,a+1,a-1);
            }
        }
        return model;
    }
}
