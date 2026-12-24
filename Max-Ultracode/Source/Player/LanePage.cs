using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Overlay;
namespace Kammweg;

public partial class Main
{
    /// <summary>Loading page of the proving lane: the arrangement from above, the unit and the bar.</summary>
    void LanePage(float alpha)
    {
        Color Fade(Color c)=>new(c.R,c.G,c.B,c.A*alpha);
        ui.Gradient(0,0,ui.W,ui.H,Fade(C(0x102337)),Fade(C(0x060e18)));
        float x=ui.Cx-420,y=ui.Cy-240;
        ui.Label("Испытание",x,y,43,Fade(Snow),ui.Blackface);
        ui.Label($"{Trial.Names[(int)car.Hit]}   ·   {car.TestSpeed*3.6f:0} км/ч",x,y+52,24,Fade(Warm),ui.Bold);
        ui.Label(NameOf(car.Build)+"   +   "+BodyLabels[(int)car.Build.Trailer],x,y+88,19,Fade(Quiet),ui.Medium);
        // Plan of the lane, the lorry drives to the right.
        float px=ui.Cx+58,py=y+232,m=23;
        Vector2 At(float along,float across)=>new(px+along*m,py+across*m);
        void Plate(Transform3D pose,float x0,float x1,float z0,float z1,Color ink)
        {
            Vector2 P(float a,float b){var p=pose*V(a,0,b);return At(-p.Z,p.X);}
            ui.Poly(Fade(ink),P(x0,z0),P(x1,z0),P(x1,z1),P(x0,z1));
        }
        for(int i=-1;i<=1;i+=2)ui.Line(x,py+i*4.6f*m,x+840,py+i*4.6f*m,Fade(C(0xb0cbdf,.2f)),1.4f);
        for(int i=0;i<14;i++)ui.Line(x+i*61,py+1.9f*m,x+i*61+32,py+1.9f*m,Fade(C(0xb0cbdf,.2f)),1.4f);
        var face=Trial.Face(car.Hit);
        if(car.Hit==Strike.Glance)Plate(face,-Trial.WallLong*.55f,Trial.WallLong*.8f,-2*Trial.WallThick,0,C(0x8d8a83));
        else Plate(face,-Trial.Block.X,Trial.Block.X,-2*Trial.Block.Z,0,C(0x8d8a83));
        var truck=car.Truck;var home=new Transform3D(Basis.Identity,V(0,0,1.6f-truck.Front));
        var coat=C(car.Build.Paint);
        Plate(home,-.45f,.45f,truck.Front+1.2f,truck.Rear,C(0x3b4c5c));
        for(int i=-1;i<=1;i+=2)foreach(float z in new[]{-truck.Base,0f})Plate(home,i*1.02f-.17f,i*1.02f+.17f,z-.5f,z+.5f,C(0x24303c));
        Plate(home,-1.24f,1.24f,truck.Front,truck.Front+2.25f,coat.Lerp(Snow,.12f));
        Plate(home.Translated(V(0,0,truck.Kingpin)),-1.26f,1.26f,-1.6f,Catalog.Tail[(int)car.Build.Trailer],C(0x6f8496));
        ui.Path(Fade(Gold),2.6f,At(-1.35f,0),At(-.35f,0));
        ui.Path(Fade(Gold),2.6f,At(-.75f,-.3f),At(-.3f,0),At(-.75f,.3f));
        float bar=y+404,done=rig.Remains?.Progress??0;
        ui.Box(x,bar,840,3,Fade(Rule));ui.Box(x,bar,840*Sat(done),3,Fade(Gold));
        ui.Label(rig.Remains?.Doing??"",x,bar+33,17,Fade(Quiet),ui.Medium);
        ui.Label($"{done*100:0} %",x+840,bar+33,17,Fade(Quiet),ui.Medium,1);
    }
}
