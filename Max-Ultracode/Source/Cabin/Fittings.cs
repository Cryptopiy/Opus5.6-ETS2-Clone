using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public sealed partial class Cabin
{
    static void Icon(Model m,int index,Vector3 p,Vector3 right,Vector3 down,uint color)
    {
        if(index<0)return;
        m["glyph"].Rect(p,right,down,color,default,.125f,.125f,new((index%8)*.125f,(index/8)*.125f));
    }
    static void Display(Model m,int id,Vector3 p,Vector3 right,Vector3 down)
    {
        (float x,float y,float w,float h)=id switch{
            0=>(1,2,1278,492),1=>(1,497,698,398),2=>(713,513,546,144),4=>(402,8,476,480),5=>(402,82,476,316),
            6=>(9,13,258,123),7=>(1013,13,258,123),
            8=>(9,151,258,230),9=>(1013,151,258,230),10=>(277,16,120,248),11=>(715,907,545,108),_=>(726,696,506,160)};
        m["lcd"].Rect(p,right,down,White,default,w/Instruments.Width,h/Instruments.Height,new(x/Instruments.Width,y/Instruments.Height));
    }
    // Section through a rounded rectangle: positive inset moves inward, z faces the driver.
    static void Border(Surface mesh,Vector3 center,float width,float height,float curve,uint tint,
                       ReadOnlySpan<(float inset,float z)> contour,Basis b=default,int segments=9)
    {
        if(b==default)b=Basis.Identity;
        int n=(segments+1)*4;
        for(int j=0;j<contour.Length;j++){
            var (offset,d)=contour[j];
            var (d0,h0)=contour[Math.Max(0,j-1)];var (d1,h1)=contour[Math.Min(j+1,contour.Length-1)];
            Vector3 slope=V(h1-h0,0,d1-d0).Normalized();
            float rad=Max(.0001f,curve-offset);
            for(int i=0;i<4;i++){
                var corner=V((i is 0 or 3?1:-1)*(.5f*width-offset-rad),(i<2?1:-1)*(.5f*height-offset-rad),d);
                for(int s=0;s<=segments;s++){
                    float a=PI*.5f*(i+s/(float)segments);
                    Vector3 dir=V(Cos(a),Sin(a),0);
                    var pos=corner+dir*rad;
                    Vector3 normal=dir*slope.X+Z*slope.Z;
                    int k=mesh.Vert(center+b*pos,b*normal,new(pos.X*4,pos.Y*4),tint);
                    if(j>0&&(i>0||s>0))mesh.SmartGrid(k-n-1,k-n,k,k-1);
                }
            }
            int last=mesh.Count-1;
            if(j>0)mesh.SmartGrid(last-n,last-2*n+1,last-n+1,last);
        }
    }
    void Key(Model m,Vector3 p,float w,float h,int icon,bool red=false,Basis b=default,float magnify=1)
    {
        if(b==default)b=Basis.Identity;
        var cap=m["keycap"];
        cap.Round(p,V(w,h,.015f),.0041f,0x151619,2,b);
        cap.Round(p+b.Z*.0058f,V(w-.002f,h-.002f,.011f),.003f,red?0x91261fu:0x303235u,2,b);
        float ih=Min(w,h)*.688f*magnify;
        float iw=Min(w*.93f,ih*(icon<24?1:1.75f));
        Icon(m,icon,p+b.Z*.0128f,b.X*iw,-b.Y*ih,red?0xffefe6u:switches);
    }
    void Knob(Model m,Vector3 p,float radius,int icon=-1,float indicator=-1.87f)
    {
        var bezel=m["cabmetal"];var knob=m["keycap"];
        knob.Rod(p-Z*.024f,p+Z*.009f,radius*1.17f,0x0e1013,34);
        bezel.Torus(p+Z*.009f,Z,radius*1.06f,.0026f,accent,38,7);
        knob.Lathe(p,Z,[(-.003f,radius),(.012f,radius),(.019f,radius-.0009f),(.021f,radius-.0035f),(.0218f,.0001f)],0x212428,34);
        for(int i=0;i<31;i++){
            float a=Tau*i/31;
            Vector3 pos=p+V(Cos(a)*radius,Sin(a)*radius,.011f);
            knob.Box(pos,V(.0018f,.0021f,.013f),0x111215,RZ(a));
        }
        var dir=V(Cos(indicator),Sin(indicator),0);
        if(icon<0)bezel.Box(p+Z*.022f+dir*(radius*.68f),V(.29f*radius,.0022f,.0024f),0xe0ded2,RZ(indicator));
        else Icon(m,icon,p+Z*.0227f,X*(radius*1.23f),-Y*(radius*1.23f),switches);
    }
    void Vent(Model m,Vector3 p,Basis basis,float width,float height,bool round=false)
    {
        var g=new Model();var plastic=g["keycap"];var material=g["cabmetal"];
        if(!round){
            float rad=Min(width,height)*.177f;
            plastic.Round(-Z*.032f,V(width,height,.054f),rad,0x0b0c0e,4);
            Border(material,default,width,height,rad,accent,[(0,-.013f),(.0005f,.003f),(.0032f,.0047f),(.0061f,.0039f),(.0069f,-.009f)]);
            Border(plastic,default,width-.0141f,height-.014f,rad-.007f,0x17191b,[(0,-.006f),(.001f,.0022f),(.005f,0),(.009f,-.022f)]);
            float innerW=width-.027f;
            for(int j=0;j<4;j++)plastic.Box(V((j-1.5f)*innerW*.229f,0,-.006f),V(.003f,height-.025f,.012f),0x0a0a0b);
            int n=(int)Round((height-.024f)/.019f);
            for(int j=0;j<n;j++){
                float h=(height-.024f)*((j+.5f)/n-.5f);
                var b=RX(.245f);
                plastic.Round(V(0,h,-.0012f),V(innerW,.0037f,.021f),.0014f,0x1c1e20,1,b);
                plastic.Box(V(0,h-.0011f,.0095f),V(innerW-.002f,.0013f,.0011f),0x414347);
            }
            plastic.Round(V(.006f,.009f,.012f),V(.042f,.012f,.026f),.005f,0x191b1e,3);
            material.Round(V(.006f,.01f,.025f),V(.037f,.006f,.008f),.002f,0xafafaa,3);
        }else Turbine(g,default,width);
        m.Add(g,p,basis);
    }
    void Channel(Model m,Vector3 p,Basis b,float w,float h,int count)
    {
        var edge=m["tpe"];
        edge.Round(p,V(w,h,.042f),.012f,0x101112,3,b);
        for(int j=0;j<count;j++){
            var slot=p+b.Y*(h*((j+.5f)/count-.5f)*.86f)+b.Z*.021f;
            edge.Box(slot,V(w*.86f,.002f,.003f),0x343538,b);
        }
    }
    static void Thread(Model m,Vector3 a,Vector3 b,uint col,float pitch=.0062f,float r=.0006f)
    {
        var line=m["suit"];
        int n=(int)Max(1,Round(a.DistanceTo(b)/pitch));
        for(int i=0;i<n;i++)
            line.Rod(a.Lerp(b,i/(float)n),a.Lerp(b,(i+.67f)/n),r,col,4,false);
    }
}
