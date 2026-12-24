using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class VehicleArt
{
    static void Exhaust(Model m,TruckSpec t,float start,float aft)
    {
        var cast=m["tow_iron"];var shield=m["treadplate"];
        var pipe=m["brushed"];var iron=m["steel"];var black=m["black"];
        // Longitudinal can. Leave room both sides of the propshaft, clear the tank straps.
        float length=Min(.852f,(aft-start)*.671f);
        var c=V(.341f,.421f,aft-length*.5f-.313f);
        float h=length*.5f;
        cast.Lathe(c,Z,[(-h,.071f),(-h+.011f,.109f),(-h+.018f,.137f),(-h+.027f,.149f),
            (-h+.047f,.146f),(h-.047f,.146f),(h-.027f,.149f),(h-.018f,.137f),
            (h-.011f,.109f),(h,.066f)],0x656055,28);
        int columns=36,rows=(int)(length/.028f)-6;
        for(int i=0;i<=columns;i++){
            float a=Tau*i/columns;
            var n=V(Cos(a),Sin(a),0);
            var p=c+n*.161f;
            int k=shield.Vert(p-Z*(rows*.014f),n,new(i,0),0x8c867e);
            shield.Vert(p+Z*(rows*.014f),n,new(i,rows),0x8c867e);
            if(i>0)shield.Grid(k-2,k,k+1,k-1);
        }
        foreach(int i in new[]{-1,1}){
            var band=c+Z*(i*rows*.014f);
            pipe.Rod(band-Z*.022f,band+Z*.022f,.163f,0x948b80,30);
            pipe.Torus(band+Z*(i*.02f),Z,.161f,.004f,0x757168,26,6);
            pipe.Torus(c+Z*(i*(h-.034f)),Z,.148f,.005f,0x9b927f,26,5);
            cast.Round(band+Y*.172f,V(.143f,.09f,.06f),.021f,0x565654,2);
            var lug=band+V(.135f,.108f,0);
            cast.Beam(lug,lug+V(-.041f,.143f,0),.043f,.062f,0x5d5a56,Z);
            Rivet(m,lug+X*.016f,X,.015f,0x877768);
        }
        var p0=c-Z*h;
        var p1=c+Z*h;
        pipe.Tube([V(.195f,.609f,-t.Base+.04f),V(.312f,.61f,-t.Base+.246f),
            V(.34f,.526f,-t.Base+.367f),V(.341f,.421f,-t.Base+.553f),p0,p0+Z*.037f],
            .057f,0x695a4d,19);
        // Long brush-polished elbow and rolled exit aperture with two weld beads.
        var outCenter=V(.515f,.302f,aft+.029f);
        pipe.Tube([p1-Z*.012f,p1,p1+Z*.061f,p1+V(.004f,-.024f,.134f),
            p1+V(.016f,-.065f,.201f),p1+V(.041f,-.1f,.269f),p1+V(.084f,-.118f,.319f),
            p1+V(.134f,-.119f,.339f),outCenter,V(1.026f,.302f,aft+.029f)],.061f,0x736658,24);
        for(int i=-1;i<=1;i+=2){
            var b=c+Z*((h+.028f)*i);
            pipe.Rod(b-Z*.011f,b+Z*.011f,.066f,0x91857a,24,false);
        }
        var elbow=outCenter+X*.221f;
        pipe.Torus(elbow,X,.063f,.0051f,0x6a5842,21,6);
        iron.Round(elbow+Y*.058f,V(.061f,.063f,.115f),.014f,0x66625c,2);
        cast.Beam(elbow+Y*.024f,elbow+V(-.292f,.356f,.009f),.059f,.046f,0x545450,Z);
        var mouth=outCenter+X*.557f;
        pipe.Lathe(mouth,X,[(-.095f,.061f),(-.071f,.062f),(-.059f,.067f),(.033f,.067f),
            (.041f,.069f),(.044f,.068f),(.045f,.065f),(.043f,.063f),(.026f,.062f)],0x7d746a,27);
        black.Lathe(mouth,X,[(.03f,.0625f),(-.065f,.06f)],0x171719,28);
        black.Disk(mouth-X*.064f,X,.061f,0x121314,26);
    }
}
