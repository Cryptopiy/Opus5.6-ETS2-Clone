using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class VehicleArt
{
    // One cellular pressed tread. The lip is pierced all the way through and the
    // flanges return underneath it to the brackets at the back wall of the step well.
    static void Stair(Model m,int sign,float front,float rear,float reach,float high,int rows,uint paint,bool grip)
    {
        var metal=m["alloy"];var seat=m["tow_iron"];
        var n=sign*X;
        int cols=grip?10:9;
        float inner=.987f;
        float width=reach-inner,length=rear-front;
        var center=V(sign*(reach+inner)*.5f,high,(front+rear)*.5f);
        float dx=(width-.028f)/rows,dz=(length-.037f)/cols;
        foreach(int k in new[]{-1,1}){
            var end=V(sign*(inner+width*.5f),high-.031f,k>0?rear-.01f:front+.01f);
            metal.Round(end,V(width,.043f,.0189f),.0056f,paint,1);
            metal.Box(end+Y*.018f,V(width,.024f,.0189f),paint);
            var tie=end-Z*k*.021f-Y*.026f;
            seat.Beam(tie+n*.017f,tie-n*.16f-Y*.084f,.032f,.037f,0x43433f,Z);
            var pin=end+n*(width*.5f+.002f)-Z*k*.016f;
            m["black"].Disk(pin,n,.0095f,0x25231f,9);
            metal.Rod(pin,pin+n*.0027f,.007f,0x706f68,6);
        }
        foreach(int k in new[]{-1,1})
            metal.Round(center+n*(k*(width*.5f-.007f))-Y*.026f,V(.0144f,.052f,length-.012f),.0057f,paint,2);
        for(int i=0;i<rows;i++){
            for(int j=0;j<cols;j++){
                Vector3 p=center+n*((i-(rows-1)*.5f)*dx)+Z*((j-(cols-1)*.5f)*dz);
                Vector3 Cell(int k,float radius,float height,bool square=false)
                {
                    float d=k*(PI*.25f);
                    float u=Cos(d),v=Sin(d);
                    float t=square?.5f/Max(Abs(u),Abs(v)):radius;
                    return p+V(t*dx*u,height,t*dz*v);
                }
                float crown=grip?.0047f:.0025f;
                for(int k=0;k<8;k++){
                    var a=Cell(k,.394f,crown);var b=Cell(k+1,.394f,crown);
                    var aa=Cell(k,.322f,crown);var bb=Cell(k+1,.322f,crown);
                    metal.Quad(Cell(k,0,0,true),Cell(k+1,0,0,true),b,a,paint,Y);
                    metal.Quad(a,b,bb,aa,0xcac9c2,Y);
                    metal.Quad(aa,bb,Cell(k+1,.312f,-.013f),Cell(k,.312f,-.013f),0x6d6f6b,p-aa);
                }
            }
        }
        // Reflecting strap and return behind the tread. The space in between is a real recess.
        seat.Box(center+Y*-.04f,V(width-.028f,.009f,length-.03f),0x302d28);
    }

    static void Well(Model m,TruckSpec t,Tractor type,int sign)
    {
        bool a=type==Tractor.Veldra,b=type==Tractor.Rovant,c=type==Tractor.Brannar;
        var dark=m["enclosure"];var step=m["tow_iron"];
        var trim=c?step:m["coach"];
        uint hue=c?0x585956:White;
        var n=X*sign;
        float z0=-1.157f;
        // Two pressed sides and three heels bolted to a ladder behind the wheel apron.
        dark.Round(V(sign*.949f,.649f,-.89f),V(.11f,.866f,.645f),.044f,0x1c1c1a,3);
        foreach(int k in new[]{-1,1}){
            float z=k>0?-.75f:-1.099f;
            step.Round(V(sign*1.011f,.638f,z),V(.033f,.77f,.047f),.009f,0x454239,2);
            for(int j=0;j<3;j++){
                var p=V(sign*1.026f,.409f+.268f*j,z);
                m["alloy"].Rod(p,p+n*.0046f,.013f,0x5e615a,6);
            }
        }
        // Door sill steps down over the handle of the upper tread.
        float depth=a?1.202f:b?1.184f:1.193f;
        trim.Round(V(sign*1.055f,1.103f,-.899f),V((depth-1.055f)*2,.167f,.762f),.038f,hue,4);
        var contour=new Die(V(depth*sign,0,0),Z,Y,n);
        Vector2[] apron=[new(-1.217f,.974f),new(-.695f,1.008f),new(-.486f,1.09f),new(-.377f,1.20f),new(-1.203f,1.204f)];
        if(!c)contour.Stop(trim,apron,0,.014f,.021f,.088f,hue);
        float rise=a?.326f:b?.313f:.31f;
        float gap=a?.283f:b?.278f:.285f;
        float projection=a?1.238f:b?1.211f:1.244f;
        for(int j=0;j<3;j++){
            float rear=j==0?-.661f:j==1?-.7f:-.61f;
            float height=rise+gap*j;
            Stair(m,sign,z0+.005f,rear,projection-.008f*j,height,c?3:4,c?0x918e85u:0xb1b1a9u,c);
            if(a||b){
                float zi=-.662f+(j==2?.025f:0);
                trim.Round(V(sign*1.105f,height-.078f,(zi+z0)*.5f),
                    V(j==0?.235f:.199f,j==0?.095f:.069f,zi-z0+.043f),.023f,hue,3);
            }
        }
        if(!c){
            var v=new Die(V(depth*sign,0,0),Z,Y,n);
            // The outer edge on the bottom step meets the valance.
            v.Stop(trim,Die.Rectangle(-1.227f,.202f,-.655f,.271f),0,.017f,.029f,.168f,hue,3);
        }else{
            step.Round(V(1.087f*sign,.214f,-.895f),V(.293f,.079f,.584f),.022f,hue,3);
            dark.Beam(V(1.021f*sign,.236f,-.653f),V(1.02f*sign,.992f,-.547f),.06f,.085f,0x2a2929,n);
        }
        // Close off the cab floor above the arch and the side of the wheelhouse.
        dark.Plate([V(sign*1.133f,.815f,-.656f),V(sign*1.133f,.963f,-.732f),
            V(sign*1.133f,1.114f,-.705f),V(sign*1.133f,1.152f,-.253f),
            V(sign*1.133f,.983f,-.355f)],-n*.262f,0x211e1a);
        dark.Round(V(sign*1.078f,.324f,-.623f),V(.244f,.263f,.138f),.027f,0x403e39,2);
        // Encapsulated amber repeater with a chrome rim on the side of the recess.
        float marker=b?-.828f:-1.003f;
        float y=b?1.094f:1.107f;
        var bezel=Die.Rectangle(marker-.096f,y-.042f,marker+.096f,y+.042f);
        contour.Roll(dark,bezel,0x212322,[(-.007f,-.03f,.016f),(-.003f,.019f,.015f),(.002f,.025f,.012f),(.009f,.022f,.009f)]);
        contour.Stop(m["sides"],bezel,.005f,.024f,.009f,.01f,0xf18a27);
        for(int j=-7;j<=7;j++){
            var p=contour.At(marker+.0106f*j,y,.0246f);
            m[Turn(sign)].Rod(p-Y*.032f,p+Y*.032f,.0016f,0xf49732,4,false);
        }
    }
}
