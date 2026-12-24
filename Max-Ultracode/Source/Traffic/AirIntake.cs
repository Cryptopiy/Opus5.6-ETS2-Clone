using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    Surface Warm=>pieces["warm"];
    // Front coolers have a rolled rim, a recessed metal screen, vertical ribs
    // and a different taper on each generation of the cab.
    void LorryCooling()
    {
        float w=CabHalf,s=CowlTop;
        int n=Fillet;
        bool shortCab=LocalVan;
        float g=shortCab?.795f:Maritime?.856f:.911f;
        float edge=shortCab?1.241f:s-.232f;
        var tool=new Die(V(0,0,F+.016f),X,Y,-Z);
        Vector2[] basePanel=[new(-g+.188f,.348f),new(g-.188f,.348f),
            new(g,edge-.025f),new(g+.046f,edge+.011f),new(-g-.046f,edge+.011f),new(-g,edge-.025f)];
        tool.Stop(Gasket,basePanel,0,.023f,.031f,.076f,Maritime?0x202327u:shortCab?0x35393du:0x25282au,n);
        var border=shortCab?Trim:Paint;
        tool.Roll(border,basePanel,shortCab?0x3e4144u:0xefefefu,
            [(.004f,.02f,.032f),(.017f,.039f,.026f),(.035f,.04f,.02f),(.049f,.026f,.018f)],n);
        if(!far){
            var rail=V(0,.381f,F-.022f);
            Trim.Round(rail,V(1.13f,.176f,.091f),.032f,0x35393c,Fillet);
            Plate(rail-Z*.054f,-1);
            if(close)for(int i=-1;i<=1;i+=2){
                var hatch=rail+X*(i*.423f)-Z*.045f;
                Gasket.Round(hatch,V(.171f,.107f,.012f),.005f,Dark,2);
                border.Round(hatch-Z*.007f,V(.156f,.094f,.013f),.006f,shortCab?0x5d6162u:0xdfdfdfu,2);
                Trim.Rod(hatch+Y*.037f-Z*.014f-X*.032f,hatch+Y*.037f-Z*.014f+X*.032f,.005f,Dark,6);
            }
            Blade(Gasket,.249f,.295f,w-.151f,w-.052f,F-.024f,.091f,0x202326,0,.012f,.056f);
        }
        void Duct(float bottom,float top,float baseWidth,float topWidth,float over=0){
            float taper=topWidth-baseWidth;
            Vector2[] air=[new(-baseWidth+.03f,bottom),new(baseWidth-.03f,bottom),
                new(baseWidth+taper*.363f,bottom+.036f),new(topWidth,top),
                new(-topWidth,top),new(-baseWidth-taper*.363f,bottom+.036f)];
            var edgeColor=shortCab||Maritime?Trim:Paint;
            uint tint=shortCab?0x56595cu:Maritime?0x474b4fu:0xe6e5e3u;
            tool.Roll(edgeColor,air,tint,[(0,.025f,.016f),(.006f,.056f+over,.015f),
                (.018f,.062f+over,.012f),(.03f,.055f+over,.011f)],n);
            if(far){
                tool.Fill(Gasket,air,.019f,.05f,.012f,0x131618,n);
                return;
            }
            tool.Roll(Gasket,air,0x1b1f23,[(.03f,.055f+over,.01f),(.048f,.031f,.008f)],n);
            tool.Fill(pieces["mesh"],air,.044f,.032f,.009f,0x181b1e,n);
            if(close){
                float half=(top-bottom)*.5f;
                for(int j=-2;j<=2;j++){
                    float x=baseWidth*.324f*j;
                    Gasket.Box(V(x,bottom+half,F-.019f),V(.012f,half*2-.08f,.009f),0x212327);
                }
                int gaps=Math.Max(1,(int)((top-bottom-.1f)/.067f));
                for(int j=1;j<=gaps;j++){
                    float u=j/(gaps+1f);
                    float radius=Lerp(baseWidth,topWidth,u)-.065f;
                    Trim.Box(V(0,Lerp(bottom+.034f,top-.034f,u),F-.02f),
                        V(2*radius,.008f,.009f),0x414346);
                }
            }
        }
        if(Express){
            for(int j=0;j<6;j++){
                float a=.472f+j*.212f;
                float b=.586f+.042f*j;
                Duct(a,a+.211f,b,b+.046f,.008f);
                var span=V(0,a+.188f,F-.046f);
                if(!far){
                    Blade(Alloy,a+.135f,a+.193f,b-.101f,b-.036f,F-.068f,.085f,0xb0b0aa,0,.014f,.056f);
                    for(int i=-1;i<=1;i+=2)
                        Trim.Box(span+V(i*(b-.128f),-.021f,-.024f),V(.113f,.018f,.008f),0x777975);
                }
            }
            Alloy.Round(V(0,1.119f,F-.069f),V(.067f,1.294f,.08f),.032f,0xadada7,n);
            Shell.Round(V(0,.322f,F-.034f),V(1.919f,.026f,.033f),.012f,0x781a1d,n);
        }else if(Maritime){
            Duct(.457f,1.016f,.591f,.705f,.003f);
            Duct(1.04f,1.401f,.701f,.758f,.014f);
            Duct(1.41f,edge-.008f,.754f,.827f,.012f);
        }else if(LocalVan){
            Duct(.462f,.723f,.502f,.546f);
            Duct(.733f,.947f,.555f,.611f);
            Duct(.961f,1.211f,.612f,.689f,.009f);
        }else{
            Duct(.468f,.759f,.621f,.668f,.013f);
            Duct(.773f,1.047f,.655f,.72f,.009f);
            Duct(1.057f,1.344f,.716f,.774f,.018f);
            Duct(1.363f,edge-.035f,.762f,.824f,.015f);
        }
        if(far)return;
        // Upper service flap. An inset shoulder catches the sky above the coolers.
        var join=V(0,0,F+.006f);
        Vector2[] lid=[new(-g-.017f,edge+.01f),new(g+.017f,edge+.01f),new(w-.167f,s-.027f),new(-w+.167f,s-.027f)];
        var service=new Die(join,X,Y,-Z);
        service.Stop(Gasket,lid,0,.012f,.008f,.027f,0x282b2d,n);
        service.Roll(Paint,lid,White,[(.007f,.014f,.009f),(.017f,.033f,.013f),(.044f,.05f,.015f)],n);
        service.Fill(Paint,lid,.043f,.049f,.012f,White,n);
        if(close){
            for(int i=-1;i<=1;i+=2){
                var latch=V((w-.382f)*i,s-.038f,F-.022f);
                Gasket.Box(latch,V(.142f,.018f,.016f),0x1a1d1e);
                Alloy.Box(latch-Y*.004f-Z*.009f,V(.087f,.006f,.004f),0x757675);
            }
        }
    }

}
