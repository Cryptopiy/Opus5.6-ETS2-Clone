using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    // The local delivery cab, the continental tractor and the dock tractor have
    // different pressings, door apertures and cooling requirements. Axle positions
    // and hitch plane are the ones used by Flow and the trailer integrator.
    bool LocalVan=>kind==Vehicle.Reefer;
    bool Maritime=>kind==Vehicle.Freight;
    bool Express=>kind==Vehicle.ColdChain;
    float CabEnd=>F+(LocalVan?1.918f:Maritime?2.659f:2.613f);
    float CabHalf=>LocalVan?1.113f:Maritime?1.219f:1.209f;
    float CowlTop=>LocalVan?1.537f:Maritime?1.972f:Express?2.013f:1.904f;
    float Brow=>LocalVan?2.509f:Maritime?3.037f:2.969f;
    float CrownRake=>LocalVan?.198f:Maritime?.246f:.203f;
    float DoorEnd=>F+(LocalVan?1.581f:1.829f);
    float WaistLine=>R*2+.121f;
    int Rounds=>close?6:far?1:3;
    int Fillet=>close?3:1;

    void Heavy()
    {
        float w=CabHalf;
        float start=WaistLine;
        float sill=CowlTop;
        int n=Rounds;
        var shield=LocalVan?Gasket:Paint;
        uint bumper=LocalVan?0x4c5051u:0xefefefu;
        // Front steps are recessed behind the lamp cassettes. The structural cross
        // member is narrower than the painted wrap and remains inboard of the footwell.
        Loft(shield,[new(.258f,w-.092f,F+.091f,F+.395f,.128f),
            new(.286f,w-.016f,F+.058f,F+.426f,.147f),
            new(.412f,w-.001f,F+.056f,F+.452f,.143f),
            new(start-.161f,w,F+.051f,F+.412f,.166f),
            new(start-.031f,w-.046f,F+.065f,F+.417f,.135f)],bumper,n);
        Gasket.Box(V(0,start-.008f,F+.616f),V(w*1.912f,.085f,.912f),0x202327);
        Gasket.Box(V(0,start*.473f+.133f,F+.712f),V(w*1.548f,start-.227f,.742f),0x25282b);
        Loft(Paint,[new(start-.023f,w-.045f,F+.066f,CabEnd-.027f,.139f),
            new(start+.021f,w-.009f,F+.041f,CabEnd-.006f,.146f),
            new(sill-.141f,w,F+.03f,CabEnd,.159f),
            new(sill-.062f,w-.004f,F+.038f,CabEnd,.181f),
            new(sill-.018f,w-.026f,F+.049f,CabEnd-.017f,.187f)],White,n);
        Loft(Gasket,[new(sill-.03f,w-.024f,F+.041f,CabEnd-.046f,.162f),
            new(sill+.025f,w-.029f,F+.032f,CabEnd-.042f,.165f),
            new(sill+.069f,w-.036f,F+.051f,CabEnd-.046f,.171f)],0x22262a,n);
        Trunk();
        LorryCooling();
        LorryCanopy();
        LorryWindow();
        for(int i=-1;i<=1;i+=2){
            SealedBeam(i);
            LorryDoor(i);
            CarrierSide(i);
        }
        if(LocalVan){
            Fridge();
            Superstructure(CabEnd+.164f,1.128f,false,true);
        }
    }

    void Trunk()
    {
        var near=V(0,R+.347f,F+.635f);
        var farEnd=V(0,R+.347f,E-.23f);
        for(int i=-1;i<=1;i+=2){
            var v=X*i*.471f;
            Trim.Beam(near+v,farEnd+v,.123f,.288f,0x292d30,Y);
        }
        Gasket.Box(V(0,R+.12f,(E+F)*.5f),V(.914f,.329f,E-F-1.11f),0x191b1d);
        Trim.Box(V(0,R+.388f,(E+F)*.5f),V(1.077f,.229f,E-F-.842f),0x373a3d);
        Rubber(A,CabHalf-.151f);Rubber(B,W-.174f,true);
        if(!LocalVan){
            Trim.Rod(Y*.979f,Y*1.133f,.463f,0x383733,14);
            if(!far){
                Gasket.Rod(Y*1.133f,Y*1.197f,.452f,0x18191a,18);
                Alloy.Box(V(0,1.021f,-1.736f),V(1.57f,.055f,.965f),0x9ca1a1);
            }
        }
        if(far)return;
        foreach(float z in new[]{A,B}){
            Trim.Rod(V(-.863f,R,z),V(.863f,R,z),.088f,0x34383b,10);
            Trim.Ellipsoid(V(0,R,z),V(.316f,.214f,.272f),0x282b2c,10,5);
            Gasket.Box(V(0,R+.321f,z),V(1.641f,.137f,.867f),0x1c1e20);
        }
    }

    void Fridge()
    {
        var center=V(0,3.126f,CabEnd-.531f);
        var housing=V(1.985f,.65f,1.469f);
        Shell.Round(center,housing,.118f,0xdddfd9,close?5:2);
        var grille=center-Z*.737f;
        Gasket.Round(grille,V(1.26f,.396f,.059f),.027f,0x25282a,2);
        Shell.Round(center+V(0,-.224f,.491f),V(2.077f,1.046f,.614f),.173f,0xdbdcd8,close?5:2);
        if(far){
            for(int k=-2;k<=2;k++)
                Shell.Rect(grille+V(0,k*.085f,-.039f),-X*1.293f,-Y*.026f,0xa3a59f,-Z);
            return;
        }
        for(int i=-1;i<=1;i+=2){
            Trim.Rod(grille+V(.268f*i,.184f,-.044f),grille+V(.268f*i,-.192f,-.044f),.013f,0x9a9d97,7);
            var side=center+X*(i*.991f);
            Trim.Round(side,V(.011f,.34f,.479f),.005f,0x484b4b,1);
            Shell.Round(side+X*(.006f*i),V(.015f,.33f,.467f),.006f,0xcacbc6,1);
            if(close){
                for(int j=0;j<6;j++)
                    Trim.Box(side+V(i*.017f,-.066f+.024f*j,-.006f),V(.011f,.009f,.204f),0x6d7070);
                Warm.Round(side+V(0,.138f,-.534f),V(.02f,.031f,.076f),.009f,0xe38734,2);
            }
        }
        for(int j=-2;j<=2;j++){
            Shell.Box(grille+V(0,j*.085f,-.047f),V(1.294f,.023f,.047f),0xbfc4c1);
            if(close)Alloy.Box(grille+V(0,j*.085f+.009f,-.07f),V(1.29f,.007f,.009f),0xbab9b5);
        }
    }

}
