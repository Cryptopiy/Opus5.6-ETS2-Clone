using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

public sealed partial class Airspace
{
    enum Species { Gull,Kite,Swift }
    // Long axis -Z. Individual flight feathers overlap the trailing edge of the arm wing.
    // Marker UV2 distinguishes the wrist from the shoulder and encodes the flight style.
    static Model Bird(Species kind)
    {
        bool gull=kind==Species.Gull,swallow=kind==Species.Swift;
        Model model=new();
        var g=model["plumage"];
        uint down=gull?0xcecfc8u:swallow?0x65594fu:0x906039u;
        uint back=gull?0x757f8au:swallow?0x1d2126u:0x4a2f21u;
        uint cheek=gull?0xeeeae4u:swallow?0x8e7962u:0xa99a83u;
        uint bill=gull?0xe5a934u:swallow?0x2a2119u:0xb99138u;
        // Tapered cross sections from the forehead into the nape, breast and rump.
        (float z,float h,float dx,float dy)[] ribs=[
          (-.253f,.045f,.017f,.015f),(-.246f,.051f,.033f,.031f),(-.233f,.053f,.043f,.041f),
          (-.211f,.051f,.047f,.045f),(-.19f,.048f,.047f,.044f),(-.157f,.037f,.043f,.039f),
          (-.12f,.021f,.046f,.046f),(-.09f,.008f,.061f,.063f),(-.048f,0,.074f,.075f),
          (.013f,-.004f,.082f,.079f),(.058f,-.006f,.078f,.072f),(.105f,-.003f,.066f,.055f),
          (.16f,.003f,.052f,.036f),(.21f,.012f,.026f,.018f),(.231f,.015f,.002f,.003f)];
        Vector3 point(int i,float r){
            var v=ribs[i];
            return V(v.dx*Cos(r),v.h+Sin(r)*v.dy,v.z);
        }
        for(int i=0;i<ribs.Length;i++){
            for(int j=0;j<=18;j++){
                float a=j*Tau/18;
                var p=point(i,a);
                var n=(point(i,a+.01f)-point(i,a-.01f)).Cross(point(Math.Min(i+1,ribs.Length-1),a)-point(Math.Max(i-1,0),a)).Normalized();
                float crown=S(-.172f,-.091f,p.Z);
                uint pigment=Blend(cheek,Blend(down,back,S(-.04f,.51f,Sin(a))),crown);
                var v=g.Vert(p,n,new Vector2(p.Z,a),pigment);
                if(i*j>0)g.SmartGrid(v-20,v-19,v,v-1);
            }
        }
        float distal=gull?.333f:swallow?.269f:.286f;
        Vector3 beak=V(0,.044f,-.245f),end=V(0,.038f,-distal);
        g.Rod(beak,end,.0146f,bill,9,true,.0052f);
        g.Rod(beak-Y*.009f,end-Y*.005f,.0113f,Tint(bill,.73f),8,true,.0048f);
        g.Rod(end,end+V(0,gull?-.012f:-.018f,-.003f),.006f,gull?0x902f19u:0x392b1fu,8,true,.0014f);
        foreach(int sign in new[]{-1,1}){
            var eye=V(sign*.043f,.058f,-.227f);
            g.Ellipsoid(eye,V(.0046f,.0074f,.0084f),0x554633,9,7);
            g.Ellipsoid(eye+X*sign*.0022f,V(.0042f,.0057f,.0066f),0x0b0908,9,7);
            g.Ellipsoid(eye+V(sign*.0056f,.0023f,-.002f),Vector3.One*.0014f,0xe4ddca,6,5);
            if(!gull)g.Rod(eye+Z*.003f,eye+V(.0005f*sign,-.01f,.044f),.006f,0x48352a,7,true,.003f);
            g.Rod(V(sign*.021f,-.049f,.112f),V(sign*.031f,-.052f,.213f),.006f,gull?0xd89a70u:0xb5834eu,6);
            int start=g.Count;
            float chord(float t)=>Lerp(.214f,.159f,t)*S(.995f,.514f,t)+.014f;
            float nose(float t)=>-.107f+.079f*t-(gull?.035f:.019f)*Sin(t*PI)+S(.48f,1,t)*(swallow?.176f:gull?.103f:.051f);
            Vector3 at(float t,float v){
                float rise=.044f+(gull?.146f:.068f)*Sin(PI*t*.84f)-(gull?.116f:.018f)*t-
                    (swallow?.065f:gull?.112f:.024f)*S(.42f,1,t);
                float y=rise+Sin(v*PI)*.024f*(1-t*.87f)-.005f*v;
                return V(sign*(.025f+.724f*t),y,nose(t)+v*chord(t));
            }
            Vector3 featherAxis(int j,float a){
                return swallow?V(.06f*sign,-.005f,.171f-.113f*a):
                     gull?V(.073f*sign,-.031f,.08f-.009f*a):V(.138f*sign,.059f*a,.182f-.197f*a);
            }
            for(int j=0;j<=12;j++){
                float t=j/12f;
                for(int k=0;k<=4;k++){
                    float v=k*.25f;
                    Vector3 p=at(t,v);
                    var n=(at(t,.998f)-at(t,0)).Cross(at(t+.002f,v)-at(t-.002f,v)).Normalized()*sign;
                    uint top=t>.735f&&gull?0x25272bu:Blend(back,down,.056f+.27f*v);
                    var i=g.Vert(p,n,new Vector2(t,v),top);
                    if(k*j!=0)g.SmartGrid(i-6,i-5,i,i-1);
                }
            }
            for(int j=0;j<20;j++){
                float t=(j+.432f)*.048f;
                Vector3 p=at(t,.641f);
                float span=.027f+.005f*S(.42f,.79f,t);
                Vector3 bar=V(span*sign,-.0012f,-span*.327f);
                float a=S(.58f,1f,t);
                var dir=V(.018f*sign,-.009f,.111f).Lerp(featherAxis(j,a),a);
                var q=p+dir;
                uint pigment=j>=14?gull?0x24262au:swallow?0x292124u:0x291e16u:
                             gull?Blend(0x92979e,0xe5e4d8,j%3*.137f):swallow?0x29282du:Blend(0x705238,0xbeaa91,.19f+.095f*(j%3));
                float tipWidth=!gull&&!swallow&&j>=16?.54f:.81f;
                var b=q+bar*tipWidth;var c=q-bar*tipWidth;
                var lower=p-bar;var upper=p+bar;
                g.Quad(lower,upper,b,c,pigment,Y);
                var cap=q+dir*.122f;
                g.Quad(c,b,cap+bar*.22f,cap-bar*.33f,gull&&j>=17?0xd4d8d6u:pigment,Y);
                if(!gull&&!swallow&&j<14){
                    var shift=.0021f*Y;
                    g.Quad(lower.Lerp(c,.64f)-shift,upper.Lerp(b,.635f)-shift,
                           upper.Lerp(b,.765f)-shift,lower.Lerp(c,.769f)-shift,0x362625,-Y);
                }
            }
            for(int j=start;j<g.Count;j++)g.Data[j]=new(1,(int)kind);
        }
        // Spread, distinctly forked tail on the kite and swift.
        for(int i=-5;i<=5;i++){
            float a=i*.2f;
            float tip=gull?.276f-.026f*a*a:.325f+Abs(a)*(swallow?.136f:.081f);
            var p=V(.033f*a,.009f,.116f);
            var t=V((gull?.097f:.158f)*a,.025f-.038f*a*a,tip);
            var col=gull?0xe8e6e1u:swallow?0x222027u:0xaa5631u;
            g.Quad(p-X*.011f,p+X*.011f,t+X*.0175f,t-X*.0175f,col,Y);
        }
        for(int n=0;n<g.Count;n++)g.Data[n]=new(g.Data[n].X,(int)kind);
        return model;
    }
}
