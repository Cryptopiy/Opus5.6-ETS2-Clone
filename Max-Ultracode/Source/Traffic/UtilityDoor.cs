using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    void LorryDoor(int i)
    {
        float w=CabHalf,s=CowlTop,b=Brow,d=DoorEnd-F,h=CabEnd-F;
        var outwards=i*X;
        var seal=new Die(V(i*(w-.036f),0,F),Z,Y,outwards);
        // Slanted lower edge of the side glass and separate weather seals.
        Vector2[] outline=[new(.236f,s-.061f),new(d-.046f,s+.065f),new(d-.026f,b-.048f),new(.236f+CrownRake,b-.026f)];
        int n=Fillet;
        seal.Roll(Paint,outline,White,[(-.09f,.018f,.12f),(-.044f,.048f,.088f),(-.001f,.049f,.073f)],n);
        seal.Roll(Gasket,outline,0x15181b,[(0,.048f,.074f),(.023f,.053f,.056f),(.037f,.031f,.044f)],n);
        seal.Fill(Glazing,outline,.036f,.029f,.042f,Window,n);
        var board=V(i*(w-.114f),(s+b)*.5f,F+(h+d)*.5f-.023f);
        Paint.Round(board,V(.192f,b-s+.116f,h-d+.18f),.074f,0xf2f2f2,n);
        Vector3 foot=WindLorry(i,0),top=WindLorry(i,1);
        var p=seal.At(.269f,s-.029f,.017f);
        var q=seal.At(.269f+CrownRake,b-.017f,.017f);
        Paint.Quad(foot,top,q,p,0xcbcbcb,outwards-Z);
        Gasket.Beam(foot,top,.079f,.115f,0x222528,Z);
        Paint.Beam(p,q,.105f,.134f,0xeeeeee,Z);
        for(int end=0;end<=1;end++){
            Vector3 a=end==0?foot:top,corner=end==0?p:q;
            var inner=V(i*(w-.157f),end==0?s-.047f:b+.017f,F+.394f);
            Trim.Polygon([a,corner,inner],end==0?Y:-Y,0x272b2e);
        }
        // Continuous door skin below the side glass.
        float y=WaistLine;
        var door=new Die(V(i*w,0,F),Z,Y,outwards);
        Vector2[] belt=[new(.231f,y+.014f),new(d+.014f,y+.014f),new(d+.014f,s+.12f),new(.213f,s-.01f)];
        door.Stop(Paint,belt,0,.014f,.042f,.047f,White,n);
        if(!LocalVan){
            var aft=new Die(V(i*(w-.021f),0,F),Z,Y,outwards);
            Vector2[] recess=[new(d+.145f,s+.166f),new(h-.171f,s+.238f),new(h-.138f,b-.157f),new(d+.139f,b-.124f)];
            aft.Roll(Paint,recess,0xe5e5e5,[(0,.001f,.092f),(.042f,.031f,.087f),(.073f,.032f,.066f),(.103f,.012f,.056f)],n);
            aft.Fill(Paint,recess,.101f,.012f,.056f,0xdadada,n);
            var fair=V(i*(w-.099f),1.977f,CabEnd+.102f);
            Paint.Round(fair,V(.092f,1.938f,.329f),.044f,0xe8e8e8,n);
            if(!far){
                var tip=fair+Y*1.214f-Z*.052f;
                Paint.Round(tip,V(.088f,.674f,.367f),.038f,0xd9d9d9,n);
                Gasket.Round(fair+V(.039f*i,.036f,.127f),V(.034f,1.831f,.079f),.016f,0x313336,n);
            }
        }
        if(far)return;
        Gasket.Tube([door.At(d+.023f,y+.038f,.016f),door.At(d+.023f,s+.023f,.017f),
            door.At(d+.04f,b-.021f,.014f)],.006f,0x1e2224,close?6:4);
        Gasket.Tube([door.At(.259f,y+.006f,.013f),door.At(.248f,s-.032f,.015f),
            door.At(.253f+CrownRake,b-.032f,.015f)],.005f,Dark,close?6:4);
        Vector2[] pinch=[new(.281f,s-.274f),new(d-.046f,s-.131f),new(h-.123f,s-.104f),
            new(h-.103f,s-.059f),new(.284f,s-.171f)];
        door.Roll(Paint,pinch,0xf6f6f6,[(0,.011f,.027f),(.016f,.033f,.017f),(.022f,.036f,.013f)],n);
        door.Fill(Paint,pinch,.018f,.035f,.023f,0xefefef,n);
        Vector3 handle=door.At(d-.18f,s-.271f,.035f);
        Gasket.Round(handle,V(.06f,.124f,.251f),.029f,0x171b1d,n);
        Trim.Round(handle+outwards*.02f+Y*.018f,V(.047f,.039f,.159f),.016f,0x2e3133,n);
        if(close){
            Alloy.Rod(handle+Z*.081f+outwards*.027f,handle+Z*.081f+outwards*.035f,.016f,0x828381,9);
            Trim.Rod(handle+Z*.081f+outwards*.034f,handle+Z*.081f+outwards*.036f,.006f,Dark,8);
            for(float pos=.31f;pos<h-.104f;pos+=.386f){
                var pin=door.At(pos,y+.049f,.016f);
                Alloy.Rod(pin,pin+outwards*.004f,.008f,0x888b8a,6);
            }
        }
        LorryMirror(i,seal);
    }

    void LorryMirror(int side,Die tool)
    {
        float s=CowlTop,b=Brow;
        var axis=X*side;
        var top=tool.At(.352f+CrownRake,b-.089f,.036f);
        var bot=tool.At(.347f,s+.071f,.037f);
        var centre=V(side*(CabHalf+.201f),.5f*(s+b),F+.441f);
        var elbow=centre-axis*.061f;
        int n=close?9:5;
        Gasket.Tube([bot,bot+axis*.083f,elbow-Y*.391f,elbow+Y*.389f,
            top+axis*.151f,top+axis*.082f,top],.031f,0x191c1e,n);
        if(close){
            foreach(var p in new[]{top,bot})
                Gasket.Round(p,V(.12f,.136f,.199f),.052f,0x25282b,3);
        }
        for(int j=0;j<2;j++){
            bool upper=j==0;
            float height=(upper==Maritime?.324f:.431f)*(LocalVan?.864f:1f);
            var p=centre+Y*((upper?1:-1)*(.396f-height*.5f)*(LocalVan?.914f:1));
            var yaw=RY(-side*(side>0?.486f:.238f));
            Gasket.Round(p,V(.244f,height,.196f),.057f,0x202428,Fillet,yaw);
            Trim.Round(p+yaw.Z*.071f,V(.239f,height-.011f,.087f),.039f,0x36393b,Fillet,yaw);
            Alloy.Round(p+yaw.Z*.106f,V(.209f,height-.038f,.027f),.011f,0x667376,Fillet,yaw);
            if(close)Gasket.Box(p-yaw.Z*.097f,V(.166f,.008f,.009f),0x111314,yaw);
        }
    }

}
