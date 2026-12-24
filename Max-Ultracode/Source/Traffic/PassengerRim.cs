using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    // Values are per car, measured radially outwards from each hub. A separate
    // fixed caliper bridges the rotating disc through the openings in the rim.
    void PassengerAxle(float z,float lateral)
    {
        float r=R;
        float half=R*(Van?.327f:Utility?.343f:Compact?.311f:.346f);
        float rim=R*(Van?.596f:Compact?.662f:Estate?.705f:Saloon?.724f:.679f);
        const int n=44;
        Surface s=pieces["rotor"];
        foreach(int i in new[]{-1,1}){
            var axis=X*i;
            Surface.Axes(axis,out var x,out var y);
            int start=s.Count;
            var c=V(i*lateral,r,z);
            Vector3 at(float dx)=>c+axis*dx;
            Vector3 radial(float a)=>x*Cos(a)+y*Sin(a);
            Vector3 hub(float angle,float ratio,float offset)=>at(offset)+radial(angle)*(ratio*rim);
            float lip=half*.953f;
            s.Lathe(c,axis,[(-half*.914f,rim*.957f),(-half,r*.818f),(-half*.948f,r*.936f),
                (-half*.816f,r*.985f),(-half*.651f,r*.998f),(-half*.46f,r),
                (half*.462f,r),(half*.656f,r*.998f),(half*.782f,r*.989f),
                (half*.846f,r*.977f),(half*.935f,r*.949f),(half,r*.883f),
                (half*1.013f,r*.838f),(half*.995f,Lerp(rim,r,.25f)),
                (lip+.005f,rim+.006f),(lip-.005f,rim*.974f)],0x2d2e30,n);
            int casing=s.Count;
            s.Disk(at(-half*.924f),-axis,rim,0x1e2022,26);
            s.Lathe(c,axis,[(lip-.008f ,rim*1.018f),(lip+.003f,rim*1.021f),(lip+.007f,rim*1.013f),
                (lip+.008f,rim*.985f),(lip+.004f,rim*.97f),(lip-.028f,rim*.944f),
                (lip-.063f,rim*.921f),(-.057f,rim*.909f)],Van?0x92908bu:0x848689u,n);
            s.Disk(at(-half*.577f),axis,rim*.964f,0x202226,26);
            float disc=lip-.076f;
            s.Lathe(c,axis,[(disc-.042f,rim*.671f),(disc-.012f,rim*.672f),(disc,rim*.635f),
                (disc,rim*.418f)],0x777470,32);
            s.Disk(at(disc+.0006f),axis,rim*.643f,0x7d7a76,40,rim*.402f);
            s.Rod(at(disc-.005f),at(disc+.017f),rim*.393f,0x585552,24);
            int plate=s.Count;
            int bolts=Van?6:5;
            float face=Van?lip-.022f:lip-.017f;
            if(Van)Steel(s,c,axis,rim,lip,face);
            else{
                var a=c+Z*(rim*.585f*(z<0?1:-1))+Y*.026f+axis*(disc-.009f);
                var fixedMount=pieces["rotor"];
                int startFixed=fixedMount.Count;
                fixedMount.Round(a,V(.071f,rim*.681f,.074f),.027f,Utility?0x71322bu:0x888780u,2,RX(z>0?.171f:-.171f));
                fixedMount.Beam(a+axis*.035f-Y*.037f,a+axis*.035f+Y*.037f,.017f,.008f,0x48494a,Z);
                for(int j=startFixed;j<fixedMount.Count;j++)fixedMount.Data[j]=new(123+R,z);
                for(int j=0;j<5;j++){
                    float angle=Tau*j/5-.086f;
                    if(Utility){
                        Vane(angle,0,0,.091f,.193f,.34f,.23f,.738f,0x41454b,0xc0c1c3);
                        for(int sign=-1;sign<=1;sign+=2)
                            Vane(angle,sign*.028f,sign*.32f, .092f,.112f,.161f,.549f,.982f,0x40444a,0xb6b7b9);
                    }else if(Compact){
                        Vane(angle,-.02f,.102f,.136f,.243f,.247f,.233f,.991f,0x44484c,0x626568);
                        Vane(angle,.055f,.473f,.119f,.212f,.296f,.214f,.992f,0x46484c,0xc6c7c6,.009f);
                    }else{
                        for(int sign=-1;sign<=1;sign+=2){
                            float pair=Saloon?.272f:.172f;
                            Vane(angle,.087f*sign,pair*sign,.068f,.093f,.154f,.219f,.981f,
                                Saloon?0x46484cu:0x73767au,Saloon?0x939698u:0xbbbdbeu);
                        }
                    }
                }
            }
            float neck=Van?.469f:.325f;
            s.Lathe(c,axis,[(face-.021f,neck*rim),(face+.005f,neck*rim),
                (face+.009f,neck*rim*.902f),(face+.009f,.122f*rim)],Van?0x858480u:0x64676au,26);
            s.Rod(at(face-.011f),at(face+(Van?.04f:.016f)),rim*(Van?.249f:.15f),Van?0x292b2du:0x56595cu,22);
            if(!Van)s.Disk(at(face+.017f),axis,rim*.116f,Saloon?0x9a9b9bu:0x373a3cu,17);
            for(int j=0;j<bolts;j++){
                float angle=Tau*j/bolts+(Van?.212f:.541f);
                var p=hub(angle,Van?.372f:.248f,face+.007f);
                s.Rod(p,p+axis*.004f,.017f,0x2d3034,9);
                s.Rod(p+axis*.004f,p+axis*(Van?.019f:.013f),.011f,Van?0x736c61u:0xa8aaadu,6);
            }
            var valve=hub(.506f,.955f,lip-.021f);
            s.Rod(valve,valve-axis*.003f-radial(.506f)*.037f,.005f,0x212327,7);
            for(int j=start;j<s.Count;j++)
                if(s.Data[j].X<120)s.Data[j]=new((j<casing?85:j<plate?43:23)+R,z);

            void Vane(float center,float skew0,float skew1,float w0,float w1,float w2,
                       float min,float max,uint dark,uint bright,float raise=0)
            {
                int first=s.Count;
                for(int j=0;j<=4;j++){
                    float f=j*.25f;
                    float a=center+Lerp(skew0,skew1,f);
                    float u=Lerp(min,max,f);
                    float b=Lerp(w0,w1,f)+S(.668f,1,f)*(w2-w1);
                    float width=b*rim*.5f;
                    var tangent=radial(a+PI*.5f);
                    var p=hub(a,u,Lerp(face+.012f,lip+.003f,f)+.009f*Sin(f*PI)+raise);
                    for(int k=0;k<6;k++){
                        float sign=k<3?-1:1;
                        float wt=k==0||k==5?1.18f:k==1||k==4?1:.73f;
                        float h=k==0||k==5?-.032f:k==1||k==4?-.005f:0;
                        Vector3 q=p+tangent*(width*sign*wt)+axis*h;
                        var m=(axis+tangent*sign*(k==0||k==5?7:k==1||k==4?1.11f:.153f)).Normalized();
                        var idx=s.Vert(q,m,new(u,k),k<2||k>3?dark:bright);
                        if(k>0&&j>0)s.SmartGrid(idx-7,idx-1,idx,idx-6);
                    }
                }
                int last=s.Count-6;
                s.Quad(s.Points[last],s.Points[last+5],s.Points[last+3],s.Points[last+2],dark,radial(center+skew1));
                s.Quad(s.Points[first+5],s.Points[first],s.Points[first+2],s.Points[first+3],dark,-radial(center+skew0));
            }
        }
        // The rotor is the only object whose shader rotates about the axle.
        Gasket.Rod(V(-lateral+half,R,z),V(lateral-half,R,z),.053f,0x2c3032,9);
    }

    static void Steel(Surface s,Vector3 c,Vector3 n,float r,float lip,float face)
    {
        Surface.Axes(n,out var x,out var y);
        s.Lathe(c,n,[(lip-.046f,r*.931f),(lip-.02f,r*.891f),
            (lip-.013f,r*.874f)],0x9d9c99,40);
        s.Lathe(c,n,[(lip-.001f,r*.615f),(lip+.005f,r*.561f),(lip+.005f,r*.531f),
            (face+.011f,r*.492f),(face+.004f,r*.452f)],0xaaa9a5,40);
        const int l=14;
        for(int j=0;j<l;j++){
            float phase=(j+.5f)*Tau/l;
            Vector3 section(float u,float v){
                float a=phase+u*PI/l,rr=r*(.745f+.131f*v);
                return c+n*(lip-.006f-.006f*v)+(x*Cos(a)+y*Sin(a))*rr;
            }
            Vector3 edge(int i,bool hole){
                float theta=i*Tau/16;
                float u=Cos(theta),v=Sin(theta);
                float m=1/Max(.001f,Max(Abs(u),Abs(v)));
                return hole?section(u*.554f,v*.691f):section(u*m,v*m);
            }
            for(int i=0;i<16;i++){
                var a=edge(i,false);var b=edge(i+1,false);
                var u=edge(i,true);var v=edge(i+1,true);
                s.Quad(a,b,v,u,0xa4a4a2,n);
                s.Quad(u,v,v-n*.016f,u-n*.016f,0x5c5958,section(0,0)-u);
            }
        }
    }
}
