using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class Port
{
    static void WaterMain(out Model m,out Model fine)
    {
        m=new();fine=new();
        var oak=m["oakreel"];var steel=m["gunmetal"];var bore=m["lead"];
        var lip=m["scrap"];var band=fine["iron"];var nut=fine["gunmetal"];var strap=fine["enamel"];
        const float span=3.111f,delta=.58f,low=.716f,top=1.712f;
        const float axisRadius=.471f,outer=.459f;
        var centres=new[]{Y*low+Z*delta,Y*low-Z*delta,Y*top};
        for(int i=0;i<3;i++){
            // Each flange is built as 16 annular sectors, each with a bevelled
            // open bolt seat. The small bore is visible from both ends.
            var p=centres[i];
            uint coat=i==0?0x7d8485u:i==1?0x8c7967u:0x88857fu;
            steel.Rod(p-X*(span-.021f),p+X*(span-.021f),outer,coat,33,false);
            bore.Lathe(p,X,[(span+.059f,.398f),(span-.327f,.393f),(span-.459f,.397f),(-span+.523f,.397f),(-span-.051f,.398f)],0x483a2d,33,false);
            for(int j=-1;j<=1;j+=2){
                var axis=X*j;
                var origin=p+axis*(span-.043f);
                steel.Lathe(origin,axis,[(0,.506f),(.012f,.544f),(.083f,.544f),(.104f,.529f)],0x9b9891,48,false);
                steel.Lathe(origin,axis,[(.104f,.409f),(.096f,.393f),(-.057f,.393f),(-.049f,.402f)],0x978066,48,false);
                lip.Torus(origin-axis*.016f,axis,.456f,.027f,0x806344,31,5);
                var boreColor=0x433322u;
                for(int l=0;l<16;l++){
                    float a=Tau*(l+.5f)/16;
                    var r=Y*Cos(a)+Z*Sin(a);var t=Z*Cos(a)-Y*Sin(a);
                    var center=origin+r*axisRadius;
                    const float h=.104f;
                    Vector3 Outline(int k){
                        // Three segments per edge. Cardinal corners line up across sectors.
                        float v=(k%3)/3f;
                        float s=k/3==0?1:k/3==1?1-2*v:k/3==2?-1:2*v-1;
                        float w=k/3==0?2*v-1:k/3==1?1:k/3==2?1-2*v:-1;
                        return origin+(.469f+.060f*s)*(r*Cos(w*PI/16)+t*Sin(w*PI/16));
                    }
                    Vector3 Inner(int k,float radius)=>center+radius*(r*Cos(k*Tau/12-PI*.25f)+t*Sin(k*Tau/12-PI*.25f));
                    for(int k=0;k<12;k++){
                        var a0=Outline(k);var b0=Outline((k+1)%12);
                        var c0=Inner(k+1,.031f);var d0=Inner(k,.031f);
                        steel.Quad(a0,b0,c0,d0,0x776b59,-axis);
                        var a1=Inner(k,.036f);var b1=Inner(k+1,.036f);
                        steel.Quad(a0+axis*h,b0+axis*h,b1+axis*h,a1+axis*h,0x989893,axis);
                        bore.Quad(c0,d0,d0+axis*.09f,c0+axis*.09f,boreColor,center-(d0+c0)*.5f);
                        steel.Quad(c0+axis*.09f,d0+axis*.09f,a1+axis*h,b1+axis*h,0x988464,axis);
                    }
                }
            }
        }
        // Two sills and an upper pair of bearer blocks keep the flanges clear.
        for(int j=-1;j<=1;j+=2){
            float u=j*2.293f;
            for(int i=-1;i<=1;i+=2){
                var p=V(u,.078f,i*.691f);
                oak.Box(p,V(.968f,.153f,.323f),0x6a543f);
                oak.Box(V(u,.203f,i*.527f),V(.818f,.119f,1.076f),0x95764f);
                var p0=V(u,.255f,i*.962f);
                oak.Plate([p0-X*.302f-Z*(i*.123f),p0-X*.302f+Z*(i*.141f),p0-X*.302f+Z*(i*.141f)+Y*.381f,p0-X*.302f+Z*(i*.036f)+Y*.297f],X*.604f,0x745a42);
                var hold=V(u,1.172f,i*.417f);
                oak.Box(hold,V(.522f,.121f,.523f),0x89724d,RI(i));
                static Basis RI(int i)=>RX(-i*.129f);
                var anchor=V(u,.908f,i*1.004f);
                var face=Z*i;
                nut.Box(anchor,V(.128f,.173f,.052f),0x856646,RX(-i*.291f));
                band.Rod(anchor+Y*.037f-X*.063f,anchor+Y*.037f+X*.063f,.034f,0xa38a54,9);
                nut.Tube([anchor+face*.012f,anchor-Y*.117f+face*.091f,anchor-Y*.184f+face*.071f],.024f,0x4c4233,7);
            }
            Vector3 U(float z,float h)=>V(u,h,z);
            var tie=new System.Collections.Generic.List<Vector3>{U(-1.076f,.122f),U(-1.047f,.71f),U(-1.009f,.937f)};
            for(int k=-5;k<=5;k++){
                float a=PI*k/15f;
                tie.Add(U(.47f*Sin(a),top+.47f*Cos(a)));
            }
            tie.Add(U(1.009f,.937f));tie.Add(U(1.047f,.71f));tie.Add(U(1.076f,.122f));tie.Add(U(1.05f,.012f));tie.Add(U(-1.05f,.012f));tie.Add(U(-1.076f,.122f));
            for(int k=0;k+1<tie.Count;k++){
                var a=tie[k];var b=tie[k+1];
                var up=(a-b).Cross(X).Normalized();
                strap.Beam(a,b,.085f,.014f,0x535740,up);
                band.Beam(a+X*.031f,b+X*.031f,.009f,.016f,0x8c7c53,up);
            }
        }
    }
}
