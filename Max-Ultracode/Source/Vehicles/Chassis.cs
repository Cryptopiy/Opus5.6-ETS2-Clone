using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class VehicleArt
{
    static readonly uint FrameColor=0x323434;
    public static Model TractorFrame(TruckSpec t,Tractor type)
    {
        Model m=new();
        var frame=m["tow_iron"];
        float back=t.Rear;
        float first=t.Tandem?-.67f:0;
        float fuelStart=t.Aft+.21f,end=first-.71f;
        for(int i=-1;i<=1;i+=2){
            float offset=.395f*i,l=(back-t.Front)-.42f;
            frame.Box(V(offset,.76f,back-l/2),V(.099f,.29f,l),FrameColor);
            foreach(float y in new[]{.608f,.915f})frame.Box(V(offset,y,back-l/2),V(.154f,.029f,l),0x2d3031);
            Tanks(m,t,type,i,fuelStart,end);
            float extent=t.Tandem?1.34f:.67f;
            for(int j=0;j<(t.Tandem?2:1);j++)Fender(m,first+j*1.34f,i);
            RearApron(m,extent,i);
            var corner=V(1.19f*i,.611f,t.Aft-.086f);
            var rim=m["enclosure"];
            rim.Round(corner,V(.083f,.343f,.174f),.034f,0x2d3031,4);
            var lightMount=corner+V(i*.044f,.058f,-.009f);
            Marker(m,lightMount,i,true);
            frame.Round(corner-Y*.157f,V(.096f,.047f,.192f),.016f,0x4a4947,2);
        }
        foreach(float z in (t.Tandem?new[]{-t.Base,-.67f,.67f}:new[]{-t.Base,0})){
            AxleFrame(m,z,z> -2);
        }
        for(float z=t.Front+.66f;z<back;z+=.91f)frame.Box(V(0,.808f,z),V(.79f,.129f,.151f),FrameColor);
        frame.Box(V(0,.742f,back-.045f),V(1.067f,.342f,.131f),0x353638);
        Plate(m,(int)type,V(0,.744f,back+.04f),Basis.Identity);
        CouplingSeat(m,t,first);
        DrivePath(m,t,first);
        Exhaust(m,t,fuelStart,end);
        return m;
    }
    public static void AxleFrame(Model m,float pos,bool powered)
    {
        Vector3 p=V(0,Radius,pos);
        bool head=pos< -2;
        var axle=m["tow_iron"];
        if(powered)Differential(m,p,pos<-.14f);
        else if(head){
            axle.Round(p-Y*.081f,V(1.42f,.089f,.103f),.022f,0x444545,3);
            axle.Box(p-Y*.118f,V(1.41f,.028f,.139f),0x4d4d4b);
            axle.Rod(p-Y*.038f+Z*.204f-X*.737f,p-Y*.038f+Z*.204f+X*.737f,.0235f,0x5f605c,15);
        }else axle.Rod(p-X*.808f,p+X*.808f,.091f,0x464745,20);
        for(int side=-1;side<=1;side+=2){
            var n=X*side;
            float w=powered?.563f:head?.796f:.857f;
            axle.Rod(p+n*(w-.182f),p+n*w,.103f,0x494945,16);
            axle.Rod(p+n*(w-.075f),p+n*(w-.034f),.118f,0x46484a,16);
            if(head)SteeringLink(m,p,n);
            else Cushion(m,p,n,powered);
        }
    }
}
