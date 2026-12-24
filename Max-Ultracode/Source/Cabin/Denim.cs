using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{

    float footBlend;
    void Feet(float dt)
    {
        // Swing about the seated hip. Lift the heel briefly when crossing the 
        // space between treads, keep it planted for a steady throttle.
        float aim=car.Brake>.025f?1f:0;
        footBlend=dt>0?Damp(footBlend,aim,13,dt):aim;
        var hip=V(.124f,-.591f,.018f);
        var movement=RY(.197f*footBlend);
        float lift=.033f*Sin(footBlend*PI);
        greave.Transform=new(movement,hip-movement*hip+Y*lift-Z*(.009f*Max(car.Gas,car.Brake)));
    }
    Model Leg(bool driven)
    {
        int i=driven?1:-1;
        var m=new Model();
        var pants=m["dungaree"];var silk=m["suit"];
        var metal=m["machined"];
        float seam=i>0?0:PI;
        Vector3 Path(float t){
            // Two rounded cylinders united by the convex cap of the knee.
            if(t<.39f){
                return V(i*(.097f+.084f*S(0,.485f,t)),-.586f-.018f*t,-.90f*t+.016f);
            }
            if(t<.566f){
                float s=(t-.39f)/.176f;
                return V(i*(.097f+.084f*S(0,.485f,t)),-.593f-.080f*s*s,-.335f-.084f*(2*s-s*s));
            }
            float a=(t-.566f)/.434f;
            return V(i*(.181f-.035f*a),-.673f-.369f*a,-.419f-.064f*a);
        }
        Vector3 Pos(float a,float t,float lift=0){
            float pleat=0;
            float ax=Cos(3*a+.9f*i);
            for(int j=0;j<4;j++)pleat+=.007f*Flute(a,3.98f*j+i*1.1f,t-.063f-j*.058f);
            for(int j=0;j<3;j++)pleat+=.0061f*Flute(a,5.562f*j-i*1.1f,t-.803f-j*.078f);
            float loc=a-seam-.038f*Sin(t*8.15f);
            float ridge=.0029f*Bell(Rad(loc),.174f)-.0018f*Bell(Abs(Rad(loc))-.107f,.06f);
            float swell=.0029f*Sin(7*a-4*t)+.0023f*Cos(9*a+3.46f*t)+.0018f*Sin(14*a-4*t+i);
            float knee=Bell(t-.488f,.132f);
            float fat=.097f-.026f*S(.138f,.889f,t)+.008f*Bell(t-.008f,.134f);
            float end=.0019f*Bell(t-.982f,.0057f);
            var position=Path(t);
            var d=(Path(t+.0009f)-Path(t-.0009f)).Normalized();
            var across=X;
            var up=V(0,d.Z,-d.Y).Normalized();
            float radius=fat+ridge+(swell+pleat)*(1-knee*.718f)+lift+end;
            float y=Sin(a)*(radius+.0017f*ax+.006f*Bell(t-.688f,.083f));
            return position+across*(radius*Cos(a))+up*(y-.009f*knee);
        }
        Sew(pants,Pos,54,102,.079f,.935f,Jeans,(a,t)=>.86f+.228f*Bell(t-.409f,.153f)+.067f*Cos(a+t*4));
        for(int j=0;j<2;j++)
            Stitch(silk,u=>{
                float t=.018f+u*.957f;
                return Pos(seam+.038f*Sin(8.15f*t)+j*.086f-.043f,t,.00063f);
            },159,classic?0xb98551u:0x817264u);
        if(!classic){
            // Distressed knee yoke and a flat-felled side return.
            uint edge=luxury?0x63554bu:0xa5885fu;
            for(int j=0;j<2;j++){
                Stitch(silk,a=>Pos(PI*(1.15f+.68f*a),.358f+.006f*j-.034f*Sin(PI*a),.00085f),37,edge);
                Stitch(silk,t=>Pos(PI*1.5f-i*(.942f+j*.094f),.052f+.689f*t,.00089f),137,edge);
            }
        }
        if(classic){
            // Bellowed patch pocket and flap, conforming to the denim below.
            void Patch(float f,float g,float delta){
                const int nu=18,nv=11;
                for(int v=0;v<=nv;v++){
                    float t=Lerp(f,g,v/(float)nv);
                    for(int u=0;u<=nu;u++){
                        float a=PI*1.5f+i*.745f+(u/(float)nu-.5f)*1.319f;
                        float curl=S(0,2,Min(Min(nu-u,u),Min(nv-v,v)));
                        float thickness=delta+curl*.0037f;
                        var p=Pos(a,t,thickness);
                        var n=(p-Pos(a,t,thickness-.0004f)).Normalized();
                        int el=pants.Vert(p,n,new(a*.09f,t),Jeans,new(1,0));
                        if(u*v>0)pants.SmartGrid(el-nu-2,el-1,el,el-nu-1);
                    }
                }
                for(int u=-1;u<=1;u+=2){
                    float b=PI*1.5f+i*.745f;
                    Stitch(silk,j=>Pos(b+u*.616f,Lerp(f,g,j),delta+.00342f),26,ZipThread);
                    Stitch(silk,j=>Pos(b-.652f+j*1.304f,(u==-1?f+.0026f:g-.0026f),delta+.00342f),24,ZipThread);
                }
            }
            Patch(.193f,.349f,.0033f);
            Patch(.174f,.222f,.0123f);
            for(int a=-1;a<=1;a+=2){
                float alpha=PI*1.5f+i*.745f+a*.392f;
                var p=Pos(alpha,.208f,.0161f);
                var dir=(p-Pos(alpha,.208f)).Normalized();
                metal.Rod(p-dir*.002f,p+dir*.002f,.0062f,0x897254,18,true,.0053f);
            }
        }
        Boot(m,i);
        return m;
    }

    void Boot(Model m,int i)
    {
        var soft=m["milled"];var rubber=m["tpe"];
        var eye=m["machined"];var cord=m["suit"];
        var ankle=V(.146f*i,Carpet+.008f,-.48f);
        var rotate=RY(i>0?-.069f:.108f);
        Vector3 Sole(float a,float s,float lift=0){
            float x=Cos(a),z=-Sin(a);
            float w=.061f-.016f*S(.0f,.88f,z);
            float y0=.035f*S(.05f,.926f,-z);
            float y=y0+.031f*s;
            return ankle+rotate*V((w+lift)*Sign(x)*Pow(Abs(x),.73f),y,-.077f+(.151f+lift)*Sign(z)*Pow(Abs(z),.739f));
        }
        Vector3 Leather(float a,float s,float lift=0){
            float x=Cos(a),z=-Sin(a);
            var at=Sole(a,1,lift);
            float ankleX=(.052f+lift)*x;
            float ankleZ=(.062f+lift)*z;
            var top=ankle+rotate*V(ankleX,.159f,ankleZ);
            float instep=.08f*Sin(PI*s)*Bell(z+.337f,.611f);
            var point=at.Lerp(top,S(.146f,.942f,s));
            point.Y=Lerp(at.Y,top.Y,s)+instep*.317f-.021f*Sin(PI*s)*Bell(z+1,.368f);
            return point+rotate*V(.0005f*x*Sin(a*5),.0015f*Cos(a*7+s),0);
        }
        uint leather=luxury?0x975e36u:classic?0x473e32u:0x53392bu;
        Sew(rubber,Sole,48,3,.056f,.032f,0x161719);
        Sew(soft,Leather,48,18,.068f,.174f,leather);
        for(int j=0;j<2;j++){
            var loop=new Vector3[48];
            for(int k=0;k<48;k++)loop[k]=Leather(Tau*k/48,.059f+.113f*j,.00057f);
            Seam(cord,loop,.004f,.00061f,0xa48463);
        }
        for(int j=0;j<5;j++)for(int k=-1;k<=1;k+=2){
            float t=.376f+j*.106f;
            var q=Leather(PI*.5f+.424f*k,t,.0011f);
            var u=(q-Leather(PI*.5f+.424f*k,t)).Normalized();
            eye.Torus(q,u,.0043f,.00098f,0x8e816b,18,6);
            if(j==4)continue;
            var points=new Vector3[11];
            for(int n=0;n<11;n++)
                points[n]=Leather(PI*.5f+k*(.424f-.0848f*n),t+.0106f*n,.0032f+k*.0006f);
            cord.Tube(points,.00172f,luxury?0xc1ac89u:0x807060u,7);
        }
    }

}
