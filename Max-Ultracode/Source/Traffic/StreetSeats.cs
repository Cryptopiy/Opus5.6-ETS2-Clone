using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    void Doors(int i,float split,float rear)
    {
        Vector3 outside=X*i;
        var pillar=SidePane(i,.062f,.156f);
        var eye=pillar+V(i*(Van?.294f:.239f),Van?.143f:.028f,Van?.06f:0);
        Vector3 size=Van?V(.212f,.423f,.148f):V(.214f,.128f,.147f);
        var yaw=RY(i*(Van?-.241f:-.223f));
        Gasket.Beam(pillar-outside*.023f,eye-V(0,.034f,0),Van?.067f:.046f,Van?.103f:.078f,Dark,Y);
        Gasket.Round(pillar,V(.039f,Van?.212f:.094f,.136f),.019f,Dark,Fillet);
        Gasket.Round(eye,size,size.Z*.371f,0x15191b,Fillet,yaw);
        if(!Van)Paint.Round(eye+Y*.018f-yaw.Z*.018f,V(.217f,.096f,.133f),.047f,White,Fillet,yaw);
        var glass=eye+yaw.Z*(size.Z*.497f);
        pieces["lens"].Round(glass,size*V(.873f,.818f,.122f),.008f,0x7d9198,Fillet,yaw);
        if(Van)Trim.Box(glass-Y*.064f+yaw.Z*.012f,V(.182f,.011f,.013f),Dark,yaw);
        var turn=eye-yaw.Z*size.Z*.47f+outside*.027f-Y*.019f;
        Amber.Round(turn,V(.107f,.017f,.017f),.007f,0xff9833,Fillet,yaw);
        float start=A+ArchR+ArchGap,end=B-ArchR-ArchGap;
        float zc=(start+end)*.5f;
        float span=end-start;
        var skirt=Side(i,zc,Rocker+.059f,-.017f);
        var lower=Van||Utility?Gasket:Paint;
        lower.Round(skirt,V(.137f,.119f,span+.066f),.032f,Van||Utility?Dark:White,Fillet);
        if(Utility||Estate||Saloon){
            var foot=skirt+V(i*(Utility?.085f:.063f),Utility?.031f:-.016f,0);
            Alloy.Round(foot,V(Utility?.164f:.024f,Utility?.071f:.023f,span-.079f),.011f,Satin,Fillet);
            if(Utility&&close)Gasket.Round(foot+Y*.032f,V(.114f,.009f,span-.167f),.004f,Dark,2);
        }
        if(!close)return;
        // The shut line runs down the door and turns along the wheel arch.
        void Line(float u,int place)
        {
            var path=new List<Vector3>();
            var foot=SidePane(i,u,0);
            float upper=Elbow(foot.Z)-.006f;
            float baseZ=Math.Clamp(foot.Z,start+.062f,end-.061f);
            if(place==0)baseZ=start+.089f;
            if(place==2&&!Van)baseZ=end-.081f;
            for(int j=0;j<=23;j++){
                float t=j/23f;
                float y=Lerp(upper,Rocker+.1f,t);
                float z=Lerp(foot.Z,baseZ,place==2?S(.046f,.592f,t):S(.016f,.91f,t));
                float slide=ArchR+.044f;
                if(y<=R+slide){
                    float off=Sqrt(Max(0,slide*slide-Pow(Max(y-R,0),2)));
                    z=Math.Clamp(z,A+off,B-off);
                }
                path.Add(Side(i,z,y,.0025f));
            }
            Gasket.Tube(path.ToArray(),.0031f,0x191c1f,5);
            if(place==0)return;
            var zH=foot.Z-(place==2&&Van?.314f:.176f);
            var yH=Elbow(zH)-(Van?.271f:.121f);
            if(Van&&place==2)zH=SidePane(i,split,0).Z+.169f;
            var handle=Side(i,zH,yH,.009f);
            var frame=Van?Gasket:Paint;
            var dims=Van?V(.056f,.092f,.237f):V(.034f,.046f,.172f);
            Gasket.Round(handle-outside*.008f,dims*1.11f,dims.Y*.31f,Van?Dark:0x25292c,2);
            frame.Round(handle+outside*.015f,dims,dims.Y*.294f,Van?0x373a3cu:White,3);
            if(!Van&&(Estate||Saloon))Alloy.Round(handle+outside*.031f+Y*.008f,V(.009f,.014f,.139f),.004f,Satin,2);
            if(place==1&&i<0)Alloy.Rod(handle+Z*.057f,handle+outside*.043f+Z*.057f,.008f,0x889092,8);
        }
        Line(.038f,0);Line(split,1);Line(rear,2);
        if(!Van)return;
        void Outline(float lo,float hi)
        {
            var panel=new List<Vector3>();
            Vector3 at(float u,float v)=>SidePane(i,Lerp(lo,hi,u),v)+outside*.002f;
            for(int j=0;j<=10;j++)panel.Add(at(.023f+.946f*j/10,.017f));
            for(int j=0;j<=10;j++)panel.Add(at(1,.056f+.678f*j/10));
            for(int j=0;j<=10;j++)panel.Add(at(.966f-.938f*j/10,.779f));
            for(int j=0;j<=10;j++)panel.Add(at(0,.745f-.691f*j/10));
            panel.Add(panel[0]);
            Paint.Tube(panel.ToArray(),.007f,0xbbbbbb,5);
        }
        Outline(split+.032f,rear-.025f);
        Outline(rear+.031f,.957f);
        var slider=new List<Vector3>();
        for(int j=0;j<=14;j++)slider.Add(SidePane(i,Lerp(rear-.037f,.972f,j/14f),.041f)+X*(i*.029f));
        Gasket.Tube(slider.ToArray(),.035f,0x252829,7);
        Alloy.Tube(slider.ConvertAll(v=>v+Y*.019f+outside*.022f).ToArray(),.009f,0x969da0,5);
        foreach(float u in new[]{split,rear,.963f}){
            var seam=new List<Vector3>();
            for(int j=0;j<=14;j++)seam.Add(SidePane(i,u,.951f*j/14)+outside*.004f);
            Gasket.Tube(seam.ToArray(),.004f,0x292d2f,5);
        }
        for(int j=0;j<=2;j++){
            float s0=j==0?start:j==1?SidePane(i,split,0).Z:SidePane(i,rear,0).Z;
            float s1=j==2?end:SidePane(i,j==0?split:rear,0).Z;
            Gasket.Round(Side(i,(s0+s1)*.5f,.548f),V(.09f,.152f,s1-s0-.027f),.024f,0x272b2e,2);
            if(j==1)continue;
            pieces["outline"].Round(Side(i,Lerp(s0,s1,.71f),.566f,.047f),V(.019f,.044f,.122f),.009f,0xeb912a,2);
        }
    }

    void CabSeats()
    {
        float z=Van?-1.343f:Compact?-.168f:Saloon?.043f:Utility?-.18f:-.106f;
        float y=H-(Van?.827f:Utility?.381f:Compact?.314f:Saloon?.322f:.318f);
        Vector3 head=V(-W*.46f,y,z);
        var speaker=Screen(-1,0,.81f);
        var dash=V(0,Elbow(Cowl)-.165f,Cowl+.262f);
        uint fabric=Saloon?0x4d4641u:0x2d3034u;
        Trim.Round(dash,V(W*1.641f,.222f,Van?.58f:.493f),.086f,0x202428,Fillet);
        Trim.Round(speaker+Z*.089f,V(.242f,.075f,.038f),.014f,0x1b1d1e,Fillet);
        Gasket.Rod(speaker-Y*.012f,speaker+Z*.078f,.012f,0x1b1d1e,6);
        for(int i=-1;i<=1;i+=2){
            var rest=V(i*W*.46f,y-.023f,z+.22f);
            Trim.Round(rest-Y*.367f,V(.494f,.571f,.171f),.079f,fabric,Fillet,RX(-.136f));
            Trim.Round(rest,V(.272f,.218f,.137f),.057f,fabric,Fillet);
            if(!Van){
                var back=rest+V(0,-.054f,Compact?.748f:Saloon?.785f:.88f);
                Trim.Round(back,V(.247f,.202f,.139f),.061f,fabric,Fillet);
                Trim.Round(back-Y*.261f,V(W*.896f,.363f,.177f),.071f,fabric,Fillet);
            }
            if(!close)continue;
            Trim.Round(V(i*(W-.19f),Park()-.254f,.01f),V(.112f,.432f,1.88f),.03f,0x2d2f31,2);
        }
        if(Van){
            Trim.Box(V(0,1.42f,-.321f),V(1.751f,1.871f,.064f),0x474849);
        }
        if(kind is Vehicle.Police or Vehicle.DamageCar or Vehicle.DamageVan)return;
        Motorist(head,(int)kind%4,close?0:1);
        // Руль стоит под ладонями водителя
        var hub=head+V(0,-.337f,-.587f);
        var column=V(0,.383f,1).Normalized();
        Trim.Rod(hub-Z*.231f,hub-column*.018f,.058f,0x212324,10);
        Trim.Torus(hub,column,.186f,.018f,Dark,close?28:12,6);
        Trim.Round(hub,V(.168f,.118f,.046f),.022f,Dark,close?2:1,RX(-.374f));
        for(int i=-1;i<=1;i+=2){
            Trim.Beam(hub,hub+V(i*.178f,-.022f,.008f),.040f,.016f,Dark,Y);
        }
    }
}
