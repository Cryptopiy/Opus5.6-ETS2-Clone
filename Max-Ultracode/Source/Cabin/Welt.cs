using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    // The inside of the section swells below the thumbs. Small scallops on
    // the back follow the finger spacing. The seam follows this same surface.
    Vector3 RimPoint(float a,float b,float extra=0)
    {
        float s=Sin(a),c=Cos(a),inboard=Max(0,-Cos(b));
        float stock=classic?.0171f:luxury?.0185f:.0189f;
        float thumb=Bell(s-.294f,.127f)*inboard;
        float heel=Bell(s+.174f,.216f)*inboard;
        float left=Bell(s-.034f,.459f);
        float back=S(.066f,-.79f,Sin(b));
        float knuckles=back*left*(1+Cos(58*a));
        float radius=stock+.0021f*left+.008f*thumb+.0043f*heel-.0015f*knuckles;
        if(classic){
            float fold=a*52/Tau-Sin(b)*.183f;
            float wave=Abs(fold-Round(fold));
            radius=stock-.00078f*knuckles+.0027f*heel+.0035f*thumb-.00108f*Bell(wave,.035f)+.00031f*Bell(wave-.068f,.048f);
        }
        radius+=extra;
        float x=rim+Cos(b)*radius;
        return V(c*x,s*x,Sin(b)*(radius*(classic?1:1.034f))+.0015f*left);
    }
    void Binding(Model m)
    {
        const int steps=36;
        float[] bands=classic?[0,360]:[-38,42,138,218,322];
        uint leatherTone=luxury?0x452a1du:0x191c21u;
        uint hand=luxury?0x603822u:0x1c1e23u;
        for(int k=0;k<bands.Length-1;k++){
            float start=bands[k]*Deg,span=(bands[k+1]-bands[k])*Deg;
            bool handle=(k&1)==0;
            var surface=m[classic?"antique":luxury&&handle?"wrapped":"milled"];
            uint col=classic?0xeeeef1u:handle?hand:leatherTone;
            int samples=classic?624:Math.Max(12,(int)(span*54));
            for(int i=0;i<=samples;i++){
                for(int j=0;j<=steps;j++){
                    float b=Tau*j/steps;
                    float a=start+span*i/samples;
                    if(classic)a+=Sin(b)*.183f*Tau/52;
                    var p=RimPoint(a,b);
                    var da=RimPoint(a+.0004f,b)-RimPoint(a-.0004f,b);
                    var db=RimPoint(a,b+.002f)-RimPoint(a,b-.002f);
                    Vector3 n=da.Cross(db).Normalized();
                    uint tone=col;
                    if(classic){
                        int e=i%12;
                        tone=e==0?0x857663u:e==1?0xffead8u:col;
                        if(e==1&&Sin(a*32+4*b)>-.3f)tone=0xffd0a6;
                    }
                    int v=surface.Vert(p,n,new(a*rim,b*.018f),tone,new(1,0));
                    if(i*j>0)surface.Grid(v-steps-2,v-1,v,v-steps-1);
                }
            }
            if(classic)continue;
            var polymer=m["keycap"];
            for(int j=0;j<2;j++){
                float a=start+j*.0076f;
                Vector3[] end=new Vector3[41];
                for(int q=0;q<end.Length;q++)end[q]=RimPoint(a,Tau*q/(end.Length-1),.000017f);
                polymer.Tube(end,j==0?.00087f:.00048f,j==0?0x070806u:Blend(hand,0xa18b72,.28f),6);
            }
        }
        if(classic)return;
        // Two rails of thread with alternating short cross-links inside the roll.
        var stitch=m["suit"];
        var trim=m["tpe"];
        const int count=256;
        uint cord=luxury?0xad7a45u:0x98928bu;
        var inside=new Vector3[count+1];
        for(int i=0;i<=count;i++)inside[i]=RimPoint(i*Tau/count,2.88f,.00008f);
        trim.Tube(inside,.00098f,Blend(leatherTone,Black,.71f),6);
        for(int j=0;j<2;j++){
            float b=2.76f+j*.244f;
            for(int i=0;i<count;i++){
                Vector3 a=RimPoint(i*Tau/count,b,.00028f);
                Vector3 c=RimPoint((i+.76f)*Tau/count,b,.00028f);
                stitch.Rod(a,c,.00046f,cord,5,false);
                if(((j+i)&1)==0){
                    var q=RimPoint((i+1)*Tau/count,3-j*.244f,.00031f);
                    stitch.Rod(a,q,.000356f,Tint(cord,.818f),4,false);
                }
            }
        }
    }
}
