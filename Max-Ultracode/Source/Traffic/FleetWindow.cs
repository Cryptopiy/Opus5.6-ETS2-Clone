using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    Vector3 WindLorry(float u,float v)
    {
        float s=CowlTop,b=Brow;
        float w=CabHalf-.14f-.044f*v;
        return V(u*w,Lerp(s+.017f,b-.019f,v),F+.029f+v*CrownRake*.87f+(.097f-.041f*v)*u*u);
    }
    void LorryWindow()
    {
        float s=CowlTop,b=Brow,w=CabHalf;
        int n=far?7:close?27:13;
        var glass=Glazing;
        var grid=new Surface();
        for(int j=0;j<=n;j++){
            float u=-1+2f*j/n;
            var a=WindLorry(u,0);var d=WindLorry(u,1);
            var normal=V(.158f*u,.148f,-1).Normalized();
            float t=(u+1)*.5f;
            int k=grid.Vert(a,normal,new(t,1),Window);
            grid.Vert(d,normal,new(t,0),Window);
            if(j==0)continue;
            grid.SmartGrid(k-2,k-1,k+1,k);
            float e=u-2f/n;
            Vector3 edge=WindLorry(e,0),head=WindLorry(e,1);
            Trim.Quad(edge,edge+Y*.093f-Z*.002f,a+Y*.093f-Z*.002f,a,0x181b1e,-Z);
            Trim.Quad(head-Z*.004f,d-Z*.004f,d-Y*.09f-Z*.027f,head-Y*.09f-Z*.027f,0x191c1f,-Z);
        }
        glass.Append(grid,Transform3D.Identity,Colors.White);
        Trim.Box(V(0,(b+s)*.5f,CabEnd-.078f),V(w*1.846f,b-s+.119f,.15f),0x212327);
        Trim.Box(V(0,b-.057f,(F+.421f+CabEnd)*.5f),V(2*w-.139f,.084f,CabEnd-F-.241f),0x202327);
        if(far)return;
        for(int i=-1;i<=1;i+=2){
            var post=WindLorry(i,0);
            var head=WindLorry(i,1);
            Gasket.Rod(post,head,.036f,0x12161a,close?9:5);
            // Parallel-arm wipe, lower blade and linkage cover.
            float a=i<0?-.605f:.334f;
            Vector3 pivot=WindLorry(a,.015f)-Z*.064f;
            Vector3 joint=WindLorry(a+.203f,.157f)-Z*.082f;
            Gasket.Rod(pivot+Z*.065f,pivot-Z*.013f,.029f,0x141619,9);
            Trim.Beam(pivot,joint,.026f,.034f,0x282b2c);
            Vector3 start=WindLorry(a-.172f,.159f)-Z*.054f;
            Vector3 end=WindLorry(a+.591f,.151f)-Z*.054f;
            Gasket.Tube([start,joint,end],.012f,0x191a1b,close?7:4);
            var ledge=WindLorry(i*.469f,.033f)-Z*.052f;
            Gasket.Round(ledge,V(.412f,.04f,.072f),.016f,0x17191b,2);
            if(close){
                Trim.Rod(start.Lerp(joint,.511f),joint-Y*.021f,.005f,0x383c3e,6);
                Trim.Rod(end.Lerp(joint,.561f),joint-Y*.021f,.005f,0x383c3e,6);
                Alloy.Rod(pivot-Z*.014f,pivot-Z*.018f,.012f,0x56595b,6);
                Trim.Rod(ledge+Y*.011f-X*.136f-Z*.036f,ledge+Y*.011f+X*.136f-Z*.036f,.004f,0x444648,6);
            }
        }
        if(!close){
            // Silhouettes remain at medium distance. A fully opaque mesh would
            // otherwise turn the glass black during the transition.
            Trim.Box(V(0,s+.068f,F+.477f),V(w*1.893f,.211f,.694f),0x303437);
            var head=V(-w*.468f,s+(LocalVan?.457f:.479f),A-(LocalVan?.123f:.157f));
            for(int i=0;i<2;i++)
                Trim.Box(head+V(i*w*.936f,-.21f,.226f),V(.453f,.901f,.199f),0x313336);
            Motorist(head,(int)kind%4,1);
            Trim.Torus(head+V(0,-.300f,-.600f),RX(-.446f).Z,.212f,.028f,0x151719,12,4);
            return;
        }
        // Cab shades, head restraints, instrument shelf and a seated driver.
        var dash=V(0,s+.068f,F+.477f);
        Trim.Round(dash,V(w*1.902f,.211f,.694f),.081f,0x303437,3);
        Trim.Round(dash-X*.539f+V(0,.086f,.201f),V(.564f,.159f,.364f),.075f,0x26282a,3);
        Trim.Round(dash+V(.066f,.149f,-.046f),V(.176f,.117f,.053f),.017f,0x222629,2);
        var driver=V(-w*.468f,s+(LocalVan?.457f:.479f),A-(LocalVan?.123f:.157f));
        var tilt=RX(-.446f);
        Vector3 steering=driver+V(0,-.300f,-.600f);
        Trim.Torus(steering,tilt.Z,.212f,.024f,0x121414,24,7);
        Trim.Round(steering,V(.285f,.137f,.121f),.037f,0x272a2b,2,tilt);
        for(int i=-1;i<=1;i+=2){
            var chair=driver+V((i+1)*w*.468f,-.197f,.24f);
            Trim.Round(chair,V(.498f,.858f,.191f),.074f,0x2a2e30,3);
            Trim.Round(chair+Y*.265f,V(.337f,.216f,.215f),.069f,Dark,3);
            var rail=V(i*(w-.182f),b-.139f,F+.813f);
            Trim.Rod(rail,rail-Y*.347f,.027f,0x26292a,8);
        }
        Motorist(driver,(int)kind%4);
        Gasket.Beam(driver+V(-.198f,-.142f,-.058f),driver+V(.148f,-.528f,-.212f),.049f,.017f,0x1d2123);
        if(!LocalVan){
            var pack=V(0,b-.073f,F+.531f);
            Trim.Round(pack,V(1.965f,.208f,.39f),.061f,0x303436,2);
            for(int j=-1;j<=1;j++)Trim.Round(pack+V(j*.572f,-.064f,-.061f),V(.559f,.157f,.317f),.045f,Dark,2);
            for(int j=-6;j<=6;j++)
                Trim.Rod(V(j*.131f,s,CabEnd-.214f),V(j*.131f,b,CabEnd-.214f),.077f,Maritime?0x4c4841u:0x43403cu,7);
        }
    }

}
