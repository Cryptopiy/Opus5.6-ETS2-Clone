using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    const float BarrelFront=-1.477f,DrumHeight=2.492f,Horizontal=1.169f,Vertical=1.064f,Shoulder=.355f;
    static float CapOffset(float unit)
    {
        float s=Sat((unit-.851f)/.149f);
        return .131f*unit*unit+.049f*Pow(unit,8)+.175f*(1-Sqrt(Max(0,1-s*s)));
    }
    static Vector3 TankFace(float x,float y,float end,float rise=0)
    {
        float a=x/Horizontal,b=(y-DrumHeight)/Vertical;
        return V(x,y,end-CapOffset(Sqrt(a*a+b*b))+rise);
    }
    static Vector3 Contour(float a,float z,float lift=0)
        =>V((Horizontal+lift)*Cos(a),DrumHeight+(Vertical+lift)*Sin(a),z);
    static Vector3 Diagonal(float a)=>V(Cos(a)/Horizontal,Sin(a)/Vertical,0).Normalized();
    static void Barrel(Model m,float end)
    {
        var drum=m["silo"];var steel=m["brushed"];var iron=m["tow_iron"];
        var bright=m["alloy"];var rubber=m["enclosure"];var deck=m["deck"];
        const uint baseTone=0xd4d3ce;
        const int circle=160,rings=29;
        // Front and rear have the same tangent around the cylindrical seam.
        foreach(int i in new[]{-1,1}){
            float cap=i<0?BarrelFront:end;
            for(int j=0;j<=rings;j++){
                float r=j<16?.85f*(j+.004f)/16:.851f+.149f*Sin((j-16f)/(rings-16f)*PI*.5f);
                float diff=CapOffset(r);
                float slope=(CapOffset(Min(1,r+.001f))-CapOffset(Max(0,r-.001f)))/.002f;
                for(int k=0;k<=circle;k++){
                    float a=Tau*k/circle,tx=Cos(a),ty=Sin(a);
                    var pos=V(tx*Horizontal*r,DrumHeight+ty*Vertical*r,cap-i*diff);
                    var n=j==rings?Diagonal(a):V(tx*slope/Horizontal,ty*slope/Vertical,i).Normalized();
                    int id=drum.Vert(pos,n,new(.5f+tx*r*.5f,.5f+ty*r*.5f),baseTone);
                    if(k*j!=0)drum.SmartGrid(id-circle-2,id-circle-1,id,id-1);
                }
            }
        }
        // Thin roll lines at the backing rings, tiny non-periodic dents in the four sheets.
        const int count=106;
        for(int j=0;j<=count;j++){
            float z=Lerp(BarrelFront+Shoulder,end-Shoulder,j/(float)count);
            for(int k=0;k<=circle;k++){
                float a=Tau*k/circle;
                float dent=(.0016f*Sin(1.748f*z-a*3)+.00071f*Sin(4.23f*z+5*a))*Sin(PI*j/count);
                var p=Contour(a,z,dent);
                var n=(Diagonal(a)+Z*Sin(PI*j/count)*(-.0028f*Cos(1.748f*z-3*a)-.003f*Cos(4.23f*z+5*a))).Normalized();
                int id=drum.Vert(p,n,new(k/(float)circle,z),baseTone);
                if(k*j!=0)drum.SmartGrid(id-circle-2,id-circle-1,id,id-1);
            }
        }
        const int ties=7;
        for(int j=0;j<=ties;j++){
            float s=Lerp(BarrelFront+.421f,end-.421f,j/(float)ties);
            bool anchor=j==1||j==3||j==5||j==6;
            // Folded hems on both sides of each steel band.
            float extent=anchor?.043f:.024f;
            void Strip(Surface cloth,float z0,float h0,float z1,float h1,uint rgb)
            {
                const int segments=88;
                for(int k=0;k<=segments;k++){
                    float a=k*Tau/segments;
                    var norm=(Diagonal(a)*(z1-z0)+Z*(h0-h1)).Normalized();
                    int q=cloth.Vert(Contour(a,s+z0,h0),norm,new(k*.05f,0),rgb);
                    cloth.Vert(Contour(a,s+z1,h1),norm,new(k*.05f,1),rgb);
                    if(k>0)cloth.SmartGrid(q-2,q-1,q+1,q);
                }
            }
            Strip(rubber,-extent-.005f,.006f,extent+.005f,.006f,0x353330);
            Strip(steel,-extent,.005f,-extent+.004f,.014f,0x858277);
            Strip(bright,-extent+.004f,.014f,-extent+.01f,.012f,0xb3b2a7);
            Strip(steel,-extent+.01f,.012f,extent-.01f,.012f,0xa09f96);
            Strip(bright,extent-.01f,.012f,extent-.004f,.014f,0xb3b2a7);
            Strip(steel,extent-.004f,.014f,extent,.005f,0x8c8a83);
            foreach(int i in new[]{-1,1}){
                if(anchor){
                    var n=X*i;
                    var yoke=new Die(V(0,0,s),n,Y,Z);
                    const uint maroon=0x6e2826;
                    // Upper contour of the saddle follows the elliptical lower surface.
                    for(int t=0;t<14;t++){
                        float x0=.216f+.728f*t/14f,x1=x0+.728f/14f;
                        float At(float x)=>DrumHeight-(Vertical+.02f)*Sqrt(1-x*x/((Horizontal+.017f)*(Horizontal+.017f)));
                        float y0=At(x0),y1=At(x1);
                        deck.Quad(yoke.At(x0,y0,-.076f),yoke.At(x1,y1,-.076f),yoke.At(x1,y1,.076f),
                            yoke.At(x0,y0,.076f),maroon,Y);
                        for(int k=-1;k<=1;k+=2){
                            float foot(float x)=>1.263f+S(.58f,1.08f,x)*.183f;
                            deck.Quad(yoke.At(x0,y0,.076f*k),yoke.At(x1,y1,.076f*k),
                                yoke.At(x1,foot(x1),.076f*k),yoke.At(x0,foot(x0),.076f*k),maroon,Z*k);
                        }
                        var start=yoke.At(x0,y0+.003f,0);var finish=yoke.At(x1,y1+.003f,0);
                        rubber.Beam(start,finish,.023f,.161f,0x292a28,Z);
                    }
                    deck.Box(yoke.At(.217f,1.353f,0),V(.019f,.198f,.152f),maroon);
                    deck.Box(yoke.At(.943f,1.626f,0),V(.026f,.439f,.169f),maroon);
                    deck.Round(yoke.At(.437f,1.268f,0),V(.522f,.041f,.309f),.012f,maroon,2);
                    deck.Beam(yoke.At(.544f,1.24f,0),yoke.At(.958f,1.455f,0),.065f,.165f,maroon,Z);
                    for(int t=-1;t<=1;t+=2)
                        for(int k=-1;k<=1;k+=2)Rivet(m,yoke.At(.446f+t*.176f,1.289f,k*.113f),Y,.014f);
                }
                var support=V(i*.446f,3.535f,s);
                iron.Round(support,V(.051f,.158f,.095f),.009f,0x686967,2);
                steel.Round(support-Y*.041f,V(.11f,.039f,.134f),.007f,0x888a82,2,RZ(i*-.372f));
                Rivet(m,support+X*(.026f*i),X*i,.013f);
            }
        }
    }
}
