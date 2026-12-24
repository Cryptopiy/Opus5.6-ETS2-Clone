using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    // The saddle straddles the strap and tensions it with three small rollers.
    static void Cinch(Model m,float z,int i,int count)
    {
        var strap=m["enclosure"];var zinc=m["brushed"];var steel=m["tow_iron"];
        var n=X*i;
        var band=V(1.244f*i,1.497f,z);
        var tilt=RX(.027f*(Hash(771+count+16*i)-.5f));
        uint shade=Tint(0x373534,.858f+.326f*Hash(count*103+7));
        uint galvanized=Tint(0x928d81,.893f+.172f*Hash(count*53+7));
        Vector3 Pos(float x,float y,float a=0)=>band+n*x+tilt.Y*y+tilt.Z*a;
        var buckle=new Die(Pos(.006f,0),n,tilt.Y,tilt.Z);
        void Band(ReadOnlySpan<Vector2> turns,uint tint)
        {
            for(int j=1;j<turns.Length;j++){
                var a=turns[j-1];var b=turns[j];
                var start=Pos(a.X,a.Y);var end=Pos(b.X,b.Y);
                var dir=(end-start).Normalized();
                strap.Beam(start-dir*.0008f,end+dir*.0008f,.0067f,.056f,tint,tilt.Z);
            }
        }
        Band([new(.001f,.216f),new(.003f,.142f),new(.005f,.119f),new(.015f,.08f),new(.023f,.066f),
              new(.028f,.065f),new(.039f,.058f),new(.042f,.05f),new(.04f,.04f),new(.034f,.035f),
              new(.028f,.033f),new(.021f,.034f),new(.013f,.04f),new(.009f,.051f),
              new(.007f,.111f),new(.006f,.13f),new(.007f,.141f)],shade);
        Band([new(.042f,-.049f),new(.041f,-.104f),new(.032f,-.182f),new(.032f,-.245f),new(.028f,-.249f),
              new(.024f,-.254f),new(.018f,-.257f),new(.009f,-.254f),new(.004f,-.248f),new(.003f,-.239f),
              new(.012f,-.22f),new(.012f,-.19f),new(.024f,-.153f),new(.022f,-.079f),
              new(.013f,-.061f),new(.012f,-.05f)],shade);
        for(int k=-1;k<=1;k+=2){
            float edge=k*.034f;
            Vector2[] outline=[new(.002f,-.073f),new(.042f,-.066f),new(.044f,-.021f),new(.036f,.059f),
                new(.021f,.078f),new(-.001f,.067f),new(-.009f,.009f)];
            var cheek=new Die(buckle.At(0,0,edge),n,tilt.Y,k*tilt.Z);
            cheek.Stop(steel,outline,0,.0027f,.008f,.0057f,galvanized,2);
            for(int j=-1;j<=1;j+=2){
                var p=Pos(.025f,.055f*j,edge);
                Rivet(m,p+tilt.Z*(k*.003f),tilt.Z*k,.0068f,0x928e85);
            }
            strap.Rod(Pos(.045f,-.057f,k*.024f),Pos(.045f,-.104f,k*.024f),.00086f,0x897456,4,false);
            strap.Rod(Pos(.045f,-.104f,k*.024f),Pos(.035f,-.182f,k*.024f),.00086f,0x897456,4,false);
            strap.Rod(Pos(.035f,-.182f,k*.024f),Pos(.035f,-.239f,k*.024f),.00086f,0x897456,4,false);
            strap.Box(Pos(.006f,.158f,.024f*k),V(.002f,.098f,.002f),0x686050,tilt);
        }
        foreach(int j in new[]{-1,0,1}){
            float y=.0495f*j;
            zinc.Rod(Pos(.026f,y,-.035f),Pos(.026f,y,.035f),j==0?.011f:.013f,galvanized,12);
        }
        var roller=Pos(.027f,-.0495f);
        strap.Rod(roller-Z*.029f,roller+Z*.029f,.0176f,shade,16);
        for(int k=-3;k<=3;k++){
            var pin=Pos(.026f,.0495f,.007f*k);
            steel.Rod(pin-Z*.0015f,pin+Z*.0015f,.0142f,galvanized,8);
        }
        // Box-X sewing pattern on the fold over the lower hook.
        for(int j=-1;j<=1;j+=2){
            var x0=Pos(.0368f,-.183f,.019f*j);var x1=Pos(.0368f,-.228f,.019f*j);
            m["cloth"].Rod(x0,x1,.00096f,0x8e7c5e,4,false);
            m["cloth"].Rod(x0,x1-tilt.Z*(.038f*j),.00087f,0x8e7c5e,4,false);
            var d=Pos(.0368f,-.2055f+.0225f*j);
            m["cloth"].Rod(d-Z*.019f,d+Z*.019f,.0009f,0x8e7c5e,4,false);
        }
        var clasp=Pos(.018f,-.272f);
        var hook=new Die(clasp,Z,Y,n);
        var outlineHook=Die.Rectangle(-.035f,-.035f,.035f,.039f);
        hook.Stop(steel,outlineHook,0,.008f,.009f,.026f,galvanized,2);
        zinc.Rod(clasp+Y*.028f-Z*.04f,clasp+Y*.028f+Z*.04f,.011f,0x948f88,10);
        strap.Rod(clasp+Y*.028f-Z*.029f,clasp+Y*.028f+Z*.029f,.015f,shade,11);
        zinc.Round(clasp+n*.001f-Y*.034f,V(.049f,.018f,.068f),.005f,0x736e67,2);
        for(int j=-1;j<=1;j+=2){
            var foot=clasp+n*.009f+Z*(j*.031f);
            steel.Beam(foot-Y*.027f,foot+n*.009f+Y*.002f,.005f,.016f,galvanized,Z);
            steel.Beam(foot+n*.009f+Y*.002f,foot-n*.003f+Y*.031f,.005f,.016f,galvanized,Z);
        }
        for(int k=-1;k<=1;k+=2)Rivet(m,clasp+n*.009f+V(0,-.015f,k*.021f),n,.006f,0x8e836f);
    }
}
