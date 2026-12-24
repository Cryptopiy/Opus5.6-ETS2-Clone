using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class VehicleArt
{
    static void SideTrim(Model m,TruckSpec t,float foot,float top,float half,Tractor type)
    {
        float f=-t.Tip;
        var body=m["coach"];var gaps=m["black"];var trim=m["poly"];var satin=m["alloy"];
        for(int i=-1;i<=1;i+=2){
            Door(m,t,foot,top,half,type,i);
            var back=V(i*(half-.084f),1.23f,1.082f);
            float h=t.Height-1.42f;
            body.Round(back+V(0,h*.5f,.088f),V(.145f,h,.365f),.071f,White,3);
            gaps.Tube([back+V(.076f*i,0,.24f),back+V(.076f*i,h-.065f,.24f)],.016f,0x32383b,8);
            for(int j=0;j<3;j++){
                var bracket=back+V(.075f*i,.38f+j*.72f,.009f);
                trim.Round(bracket,V(.013f,.074f,.136f),.005f,0x353639,2);
                satin.Box(bracket+X*i*.006f,V(.012f,.056f,.124f),0x6a6b69);
                satin.Rod(bracket-Y*.044f,bracket+Y*.044f,.0176f,0x80807a,10);
                for(int k=-1;k<=1;k+=2)Rivet(m,bracket+V(i*.011f,0,.044f*k),X*i,.008f);
            }
            OutsideMirror(m,i,foot,top,t,type);
        }
        RearWall(m,t,type);
    }
}
