using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Hand-hewn rails with a flattened underside. The axial mapping survives
    // curvature and the twist in old posts, including the end grain.
    static void Pole(Surface wood,Vector3 start,Vector3 end,float radius,int seed)
    {
        var r=new Dice(seed+8224);
        var up=(end-start).Normalized();
        var axis=Frame(up,Y);
        var x=axis.X;var y=axis.Y;
        var length=end.DistanceTo(start);
        const int steps=14;
        int n=(int)Max(3,length*2.7f);
        int root=wood.Count;
        uint tint=Blend(0xc5c0ae,0xefecdf,r.Next());
        float angle=r.Range(0,Tau),bow=r.Range(-.217f,.183f);
        float offset=r.Next();
        for(int i=0;i<=n;i++){
            float s=i/(float)n;
            var centre=start.Lerp(end,s)+y*(Sin(PI*s)*bow*radius);
            for(int j=0;j<=steps;j++){
                float f=angle+(j%steps)*Tau/steps+s*.186f;
                float age=.91f+.161f*Hash(seed+44*(j%steps))+.074f*Sin(6.11f*f+7*s);
                float a=Cos(f),b=Sin(f);
                var dir=x*a+y*b;
                var point=centre+radius*age*(x*a+y*Max(-.827f,b));
                var q=new Vector2(offset+j*Tau*radius/steps/.596f,offset+length*s/.596f);
                int ix=wood.Vert(point,dir,q,tint,new(1,2));
                if(i>0&&j>0)wood.SmartGrid(ix-steps-2,ix-steps-1,ix,ix-1);
            }
        }
        foreach(int sign in new[]{-1,1}){
            int rim=sign<0?root:root+n*(steps+1);
            var centre=sign<0?start:end;
            var normal=up*sign;
            int k=wood.Vert(centre,normal,new(.57f,.44f),tint,new(1,3));
            for(int j=0;j<=steps;j++){
                var from=wood.Points[rim+j]-centre;
                var uv=new Vector2(.57f+from.Dot(x)*2.12f,.44f+from.Dot(y)*2.12f);
                int a=wood.Vert(centre+from,normal,uv,tint,new(1,3));
                if(j>0){
                    if(sign<0)wood.Tri(k,a-1,a);
                    else wood.Tri(k,a,a-1);
                }
            }
        }
    }

    static Model Watering()
    {
        Model kit=new();
        var wet=kit["spalt"];var bronze=kit["hurdle"];var brass=kit["hurdle"];
        var stone=kit["lichen"];
        var iron=kit["iron"];
        Stake(wet,V(-1.438f,-.322f,0),V(-1.46f,1.52f,.01f),Z,.163f,350174);
        var r=new Dice(72781);
        foreach(int sign in new[]{-1,1}){
            stone.Round(V(.816f*sign,.036f,0),V(.297f,.322f,.832f),.089f,0xf5ebd7,2,RY(.083f*sign),1.062f);
            Pole(wet,V(-1.301f,.487f,.321f*sign),V(1.301f,.476f,.32f*sign),.107f,28163+sign);
            Pole(wet,V(-1.301f,.313f,.276f*sign),V(1.301f,.301f,.281f*sign),.117f,247163+sign);
            Stave(wet,V(-1.293f,.368f,.246f*sign),V(1.293f,.368f,.246f*sign),.127f,.326f,4151317+sign);
            Stave(wet,V(-1.292f,.493f,.29f*sign),V(1.293f,.492f,.29f*sign),.156f,.18f,176112+sign);
            var grain=wet.Count;
            wet.Round(V(sign*1.193f,.399f,0),V(.181f,.384f,.642f),.024f,0xe3dbc6,2,RY(.007f*sign),.711f);
            for(int k=grain;k<wet.Count;k++){
                var rel=wet.Points[k]-V(sign*1.193f,.399f,0);
                var dir=wet.Normals[k].Abs();
                float w=dir.Z>.64f?rel.X:rel.Z;
                wet.Tex[k]=new Vector2(.217f,.368f)+new Vector2(w,dir.Y>.641f?rel.X:rel.Y)/.73f;
                wet.Data[k]=new(1,1);
            }
            for(int j=-1;j<=1;j+=2){
                var root=V(j*1.172f,.476f,sign*.413f);
                iron.Rod(root-Z*.057f*sign,root+Z*.01f*sign,.018f,0x645044,9);
                bronze.Rod(root+Z*.013f*sign,root+Z*.022f*sign,.014f,0x947862,6);
                var foot=V(j*1.172f,.308f,sign*.391f);
                iron.Rod(foot-Z*.051f*sign,foot+Z*.009f*sign,.013f,0x645044,8);
            }
        }
        Stave(wet,V(-1.287f,.227f,0),V(1.285f,.225f,0),.559f,.091f,53107);
        var mount=V(-1.271f,1.163f,0);
        bronze.Round(mount,V(.074f,.209f,.196f),.021f,0x8e6e4a);
        for(int j=0;j<4;j++){
            var pin=mount+V(.041f,j%2==0?.076f:-.076f,j<2?.071f:-.071f);
            iron.Rod(pin-X*.017f,pin+X*.014f,.012f,0x615443,6);
        }
        var a0=mount+X*.04f;
        brass.Lathe(a0,X,[(0,.064f),(.029f,.064f),(.041f,.052f),(.044f,.054f),(.049f,.052f),(.071f,.036f),(.079f,.037f)],0xaa8146,23);
        var neck=a0+X*.471f;
        var curve=new Vector3[14];
        curve[0]=a0;
        for(int i=0;i<=11;i++){
            float t=PI*.5f*i/11f;
            curve[i+1]=neck+.069f*(X*Sin(t)+Y*(Cos(t)-1));
        }
        var tap=curve[^2]-Y*.059f;
        curve[^1]=tap;
        bronze.Tube(curve,.029f,0xb59a68,21);
        brass.Lathe(tap,Y,[(.008f,.028f),(.011f,.034f),(.015f,.033f),(.019f,.035f),(.032f,.035f),(.035f,.036f),(.039f,.028f)],0xcdad75,24);
        brass.Torus(tap+Y*.026f,Y,.034f,.003f,0x927543,25,7);
        brass.Torus(tap+Y*.002f,Y,.026f,.003f,0x6a7958,25,6);
        for(int i=0;i<5;i++){
            float s=.098f+i*.0063f;
            bronze.Torus(a0+X*s,X,.029f,.002f,i==0?0x57492au:0xa88253u,19,6);
        }
        bronze.Disk(tap,-Y,.027f,0x241e14,19);
        var water=kit["springwater"];
        float level=.519f;
        var pool=V(tap.X,level,0);
        // Absolute distance from the entry point allows the wake to move
        // outwards while the stream itself remains attached to the nozzle.
        foreach(var c in new[]{V(-1.137f,level,-.243f),V(-1.137f,level,.243f),V(1.137f,level,.243f),V(1.137f,level,-.243f)})
            water.Vert(c,Y,new(c.X-pool.X,c.Z),0xffffff,new(0,0));
        water.Grid(0,1,2,3);
        const int sides=13;
        for(int i=0;i<=19;i++){
            float t=i/19f;
            float radius=.019f/(1+.731f*Sqrt(t));
            for(int j=0;j<=sides;j++){
                float arg=Tau*j/sides;
                var n=V(Cos(arg),0,Sin(arg));
                var centre=tap.Lerp(pool-Y*.017f,t);
                int ix=water.Vert(centre+n*radius,n,new(j/(float)sides,t),0xffffff,new(1,t));
                if(j*i>0)water.SmartGrid(ix-15,ix-14,ix,ix-1);
            }
        }
        for(int i=0;i<69;i++){
            float height=r.Range(.009f,.051f);
            float l=r.Range(.021f,.086f);
            var pos=pool+Heading(i*2.39f)*l+Y*height;
            int at=water.Count;
            water.Ellipsoid(pos,Vector3.One*r.Range(.001f,.0047f),0xffffff,5,4);
            for(int j=at;j<water.Count;j++)water.Data[j]=new(2,r.Range(.017f,.051f)+i*.173f);
        }
        var ao=kit["contact_foot"];
        ao.Rect(V(0,.031f,0),X*4.75f,Z*1.73f,0x88816b,Y);
        ao.Rect(V(-1.43f,.02f,0),X*.87f,Z*.86f,0x5b4834,Y);
        return kit;
    }
}
