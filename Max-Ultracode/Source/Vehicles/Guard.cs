using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;

public static partial class VehicleArt
{
    // One moulded guard with a fitted return and two stiffening channels.
    public static void Fender(Model m,float z,int i,bool bogie=false)
    {
        float mid=bogie?1.005f:.869f;
        float width=bogie?.437f:.704f;
        const int steps=42;
        var axis=X*i;
        var c=V(i*mid,Radius,z);
        var shell=m["enclosure"];var dark=m["rubber"];var pipe=m["tow_iron"];
        var bright=m["brushed"];
        uint tint=bogie?0x383a3bu:0x303335u;
        float r=bogie?.579f:.584f;
        (float f,float d)[] cut=[(-.495f,-.041f),(-.502f,-.014f),(-.497f,.001f),(-.483f,.009f),
            (-.465f,.011f),(-.447f,.006f),(-.414f,.003f),(-.348f,.002f),(-.326f,.007f),
            (-.304f,.013f),(-.239f,.013f),(-.224f,.009f),(-.197f,.004f),(-.067f,.002f),
            (-.052f,.007f),(-.037f,.009f),(.043f,.009f),(.061f,.004f),(.18f,.002f),
            (.196f,.006f),(.224f,.014f),(.308f,.014f),(.324f,.007f),(.344f,.004f),(.43f,.004f),
            (.453f,.011f),(.477f,.016f),(.493f,.008f),(.502f,-.004f),(.504f,-.03f),(.49f,-.046f),
            (.473f,-.051f),(.461f,-.043f),(.454f,-.014f),(-.464f,-.014f),(-.472f,-.042f)];
        int ring=cut.Length;
        const float span=PI+.147f;
        Vector3 Radial(float a)=>V(0,Sin(a),Cos(a));
        for(int j=0;j<=steps;j++){
            float a=span*j/steps-.0735f;
            Vector3 outward=Radial(a);
            for(int k=0;k<ring;k++){
                var (x,h)=cut[k];
                var before=cut[(k+ring-1)%ring];var after=cut[(k+1)%ring];
                var p=c+outward*(r+h)+axis*(width*x);
                var normal=(outward*((after.f-before.f)*width)-axis*(after.d-before.d)).Normalized();
                float rough=k>=32?.432f:k==28||k==29?.793f:1;
                int id=shell.Vert(p,normal,new(x,a),Tint(tint,rough));
                if(j>0&&k>0)shell.SmartGrid(id-ring-1,id-ring,id,id-1);
            }
            if(j>0){
                int first=shell.Count-ring,last=shell.Count-1;
                shell.SmartGrid(last-ring,first-ring,first,last);
            }
        }
        foreach(int sign in new[]{-1,1}){
            var n=Radial(sign>0?.587f:PI-.587f);
            var tilt=V(0,n.Z,-n.Y);
            var bar=c+n*(r+.034f);
            pipe.Rod(bar-axis*(mid-.408f),bar+axis*(width*.512f),.017f,0x353639,11);
            pipe.Rod(bar+axis*(width*.483f),bar+axis*(width*.522f),.022f,0x414342,10);
            // Band clips over the rod, and two stamped cradle screws.
            foreach(int k in new[]{-1,1}){
                var site=bar+axis*(width*(k<0?-.265f:.261f));
                pipe.Rod(site-axis*.034f,site+axis*.034f,.0235f,0x595b59,11);
                var b=new Basis(X,tilt,n);
                for(int l=-1;l<=1;l+=2){
                    var bracket=site+tilt*(l*.044f)-n*.016f;
                    bright.Round(bracket,V(.056f,.083f,.013f),.004f,0x818076,2,b);
                    Rivet(m,bracket+tilt*(l*.018f)+n*.009f,n,.0107f);
                }
            }
            var crest=bar-axis*(mid-.453f);
            pipe.Beam(crest,crest-Z*(sign*.11f)-Y*.166f,.052f,.078f,0x393a3b,X);
            var seam=c+n*(r+.009f)-tilt*.086f;
            dark.Rod(seam-axis*(width*.487f),seam+axis*(width*.492f),.006f,0x131516,7);
            var end=c+Radial(sign>0?-.063f:PI+.063f)*(r-.017f);
            shell.Round(end,V(width,.028f,.052f),.009f,tint,2);
        }
        if(bogie||z<-.1f)Marker(m,c+axis*(width*.52f)+Radial(.364f)*(r-.024f),i);
    }
    static void RearApron(Model m,float end,int i)
    {
        var rubber=m["enclosure"];var bar=m["tow_iron"];var alloy=m["brushed"];
        var axis=i*X;
        var c=V(i*.876f,.429f,end+.012f);
        rubber.Round(c,V(.673f,.571f,.029f),.013f,0x262727,2);
        for(int k=0;k<=17;k++){
            var p=c+V(-.301f+.0354f*k,-.045f,.017f);
            rubber.Round(p,V(.013f,.405f,.009f),.004f,0x303232,1);
        }
        rubber.Box(c-Y*.254f,V(.67f,.037f,.043f),0x212324);
        bar.Round(c+Y*.167f+Z*.019f,V(.689f,.057f,.067f),.011f,0x484848,2);
        var bracket=V(.876f*i,.731f,end-.018f);
        rubber.Round(bracket,V(.667f,.236f,.187f),.027f,0x2d3032,4);
        rubber.Round(bracket+Y*.119f-Z*.072f,V(.651f,.032f,.271f),.012f,0x404141,2);
        bar.Beam(bracket-axis*.416f-Z*.091f,bracket,.05f,.117f,0x424440);
        var brace=bracket+Y*.102f-Z*.113f;
        bar.Beam(brace+X*.308f,brace-X*.308f,.06f,.058f,0x363738,Z);
        for(int k=-1;k<=1;k+=2){
            var x=k*.249f;
            bar.Beam(bracket+V(x,.038f,-.07f),bracket+V(x,-.108f,-.108f),.065f,.058f,0x353636,X);
            Rivet(m,c+V(x,.169f,.054f),Z,.012f,0x777772);
            Rivet(m,bracket+V(x,.137f,.018f),Y,.011f,0x888881);
        }
        TailLamp(m,bracket+Z*.106f,i,.581f);
        Marker(m,bracket+axis*.342f,i);
    }
}
