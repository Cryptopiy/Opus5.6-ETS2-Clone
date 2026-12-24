using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    static void Label(Model m,int index,Vector3 c,Vector3 right,Vector3 up,uint tint=0xffffff)
    {
        m["waymarks"].Rect(c,right,-up,tint,right.Cross(up),.5f,.25f,new Vector2(index%2*.5f,index/2*.25f));
    }

    static void DoorHinge(Model m,Vector3 p,int i,uint tint)
    {
        var bright=m["brushed"];var iron=m["tow_iron"];var hub=m["alloy"];
        var seal=m["enclosure"];var n=X*i;
        var axis=p+Z*.038f;
        var a=new Die(p,X*i,Y,Z);
        var tongue=Die.Rectangle(-.203f,-.062f,-.027f,.062f);
        a.Stop(iron,tongue,-.004f,.003f,.009f,.009f,0x44423c,3);
        a.Roll(bright,tongue,tint,[(0,.002f,.009f),(.001f,.012f,.008f),(.004f,.016f,.007f)],3);
        a.Fill(bright,tongue,.004f,.016f,.007f,tint,3);
        bright.Round(axis-n*.037f-Z*.011f,V(.062f,.119f,.043f),.009f,tint,2);
        iron.Rod(axis-Y*.092f,axis+Y*.092f,.015f,0x4a4741,12);
        bright.Lathe(axis,Y,[(-.059f,.018f),(-.058f,.029f),(-.053f,.031f),(.053f,.031f),
            (.059f,.028f),(.059f,.018f)],tint,15);
        for(int k=-1;k<=1;k+=2){
            var clip=axis+Y*(.074f*k);
            iron.Round(clip-Z*.033f,V(.053f,.027f,.095f),.006f,Tint(tint,.81f),2);
            bright.Rod(clip-Y*.014f,clip+Y*.014f,.029f,Tint(tint,.91f),16);
            hub.Disk(clip+Y*(k*.015f),k*Y,.017f,0x797974,12);
            seal.Rod(clip-Y*(k*.016f),clip-Y*(k*.013f),.0285f,0x393935,16);
            for(int j=0;j<2;j++){
                var bolt=a.At(-.181f+j*.094f,k*.036f,.0165f);
                Rivet(m,bolt,Z,.009f,0x9b9891);
            }
        }
        bright.Round(p-n*.03f+Z*.041f,V(.013f,.115f,.025f),.005f,0x808179,2);
    }

    static void CamLock(Model m,Vector3 p,float height,int i,bool box)
    {
        var zinc=m["brushed"];var silver=m["alloy"];var iron=m["tow_iron"];
        var seal=m["enclosure"];var n=X*i;
        var pin=p+Z*.043f;
        uint tint=box?0x86867eu:0xa8a597u;
        // A continuous shaft with forged cams that engage the top and bottom keeps.
        zinc.Rod(pin+Y*.014f,pin+Y*(height-.013f),.021f,tint,23);
        for(int k=-1;k<=1;k+=2){
            var d=Y*k;
            var shoe=pin+(k<0?Y*.013f:Y*(height-.014f));
            var rim=shoe-d*.029f;
            iron.Round(shoe-Z*.011f,V(.092f,.044f,.054f),.008f,0x656562,2);
            iron.Round(shoe+n*.047f-Z*.016f,V(.063f,.027f,.062f),.005f,0x686966,2);
            silver.Lathe(shoe,-d,[(0,.003f),(0,.021f),(.005f,.0235f),(.009f,.0235f),(.012f,.021f),
                (.041f,.021f),(.044f,.023f),(.052f,.023f),(.053f,.02f)],tint,18);
            seal.Rod(rim+d*.013f,rim+d*.016f,.024f,0x333434,15);
            Rivet(m,shoe+n*.061f+Z*.012f,Z,.008f);
        }
        float[] bands=box?[.121f,.817f,1.665f,height-.12f]:[.118f,.489f,1.529f,height-.163f];
        for(int j=0;j<bands.Length;j++){
            float y=bands[j];
            float quarter=j==0?.019f:.032f;
            var centre=pin+Y*y;
            var pad=p+Y*y;
            var a=new Die(pad,n,Y,Z);
            var f=Die.Rectangle(-.071f,-.046f,.059f,.046f);
            a.Stop(iron,f,0,.011f,.013f,.014f,Tint(tint,.836f),3);
            // Rolled bearing and returns under the fixing screws.
            zinc.Lathe(centre,Y,[(-quarter-.001f,.021f),(-quarter,.028f),(-quarter+.003f,.03f),
                (quarter-.003f,.03f),(quarter,.028f),(quarter+.001f,.021f)],tint,18);
            zinc.Round(pad+Z*.024f,V(.058f,quarter*2,.039f),.006f,tint,2);
            for(int k=-1;k<=1;k+=2){
                var pos=pad+n*(k<0?-.052f:.043f);
                for(int s=-1;s<=1;s+=2)Rivet(m,pos+Y*(s*.022f)+Z*.012f,Z,.0087f,0x98988a);
            }
        }
        if(box){
            Hasp(m,p+Y*.406f,i);
            return;
        }
        // A recessed pull on the lower panel. It is a die-formed rim around a dark
        // pocket with a small pivot rather than a solid pad in front of the door.
        var hinge=pin+Y*.319f;
        var root=hinge+n*.171f-Z*.043f;
        var die=new Die(root,n,Y,Z);
        var recess=Die.Rectangle(-.131f,-.078f,.139f,.077f);
        die.Stop(seal,recess,-.002f,.005f,.023f,.009f,0x23221f,4);
        die.Roll(zinc,recess,tint,[(0,.004f,.023f),(.004f,.014f,.021f),(.009f,.018f,.018f),
            (.02f,.017f,.016f),(.024f,.024f,.014f),(.029f,.031f,.013f),(.035f,.032f,.012f),
            (.039f,.028f,.012f),(.041f,.008f,.009f)],5);
        die.Fill(m["rubber"],recess,.041f,.009f,.008f,0x171816);
        var handle=root+n*.027f+Z*.024f;
        var lever=RX(.32f);
        seal.Round(handle,V(.136f,.058f,.021f),.008f,0x313336,3,lever);
        m["rubber"].Box(handle-Y*.019f+Z*.005f,V(.114f,.006f,.009f),0x212324);
        iron.Round(hinge+n*.052f,V(.101f,.081f,.041f),.008f,0x807f76,3);
        zinc.Rod(hinge-Y*.043f,hinge+Y*.043f,.026f,0x95948c,15);
        for(int k=-1;k<=1;k+=2)
            for(int j=-1;j<=1;j+=2)Rivet(m,die.At(k*.116f,j*.061f,.018f),Z,.0068f,0xa8a699);
    }
}
