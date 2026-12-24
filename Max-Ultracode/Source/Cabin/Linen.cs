using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{

    // The ticking and the raised welt share the same four rounded corners.
    // The width at the seam is greatest. Both faces gather toward the centre.
    void Bolster(Model m,Vector3 c,Basis r,float halfWidth,float halfDepth,float height,bool square=false)
    {
        var soft=m["checked"];var edge=m["canvas"];
        uint shade=square?0xdfbc9du:classic?0xb7af9eu:luxury?0xeee1cdu:0xd9cbb4u;
        uint piping=classic?0x8e8071u:luxury?0xd4bea1u:0xc2b7a3u;
        Vector3 Pos(float x,float z,int k){
            float d=Max(0,(1-x*x)*(1-z*z));
            float corner=x*x*z*z;
            float sag=Pow(d,.407f);
            float kink=Sin(14*x+4*z)+.46f*Cos(25*z-x*3)+.21f*Sin(35*x+12*z);
            float pinch=Bell(z-.638f,.044f)*Pow(Abs(x),4)+Bell(x+.471f,.061f)*Pow(Abs(z),4);
            float y=Max(.00068f,height*sag+kink*.0044f-pinch*.006f);
            float boost=Bell(d,.052f);
            var p=V(x*halfWidth*(1-corner*.126f),k*y*(1-boost*.945f)+.008f*Sin(9*x+z*2)*boost,
                z*halfDepth*(1-corner*.143f));
            return c+r*p;
        }
        const int W=56,H=34;
        Vector3 At(int i,int j,int k)=>Pos(-Cos(PI*i/W),-Cos(PI*j/H),k);
        Vector3[] border=new Vector3[(W+H)*2+1];
        for(int k=-1;k<=1;k+=2){
            for(int j=0;j<=H;j++)for(int i=0;i<=W;i++){
                var v=At(i,j,k);
                Vector3 tng=At(Math.Min(i+1,W),j,k)-At(Math.Max(0,i-1),j,k);
                Vector3 rise=At(i,Math.Min(H,j+1),k)-At(i,Math.Max(0,j-1),k);
                Vector3 n=k*rise.Cross(tng).Normalized();
                float x=-Cos(PI*i/W),z=-Cos(PI*j/H);
                int ix=soft.Vert(v,n,new(halfWidth*x+.024f*z,halfDepth*z+.009f*x),shade,new(1,square?1:.0f));
                if(i*j>0)soft.SmartGrid(ix-W-2,ix-1,ix,ix-W-1);
                if(k==1){
                    if(j==0)border[i]=v;
                    if(i==W)border[W+j]=v;
                    if(j==H)border[W+H+(W-i)]=v;
                    if(i==0)border[W+H+W+(H-j)]=v;
                }
            }
        }
        border[0]=border[^1];
        edge.Tube(border,.0042f,piping,9);
        Seam(m["suit"],border.AsSpan(0,border.Length-1),.0052f,.0009f,piping);
    }
    void Blanket(Model m,Vector3 c)
    {
        var yarn=m["purl"];var binding=m["canvas"];
        uint colour=classic?0x343435u:luxury?0xc2a37au:0x2d3949u;
        float start=classic?-.862f:-1.044f;
        float end=classic?.376f:luxury?.262f:.29f;
        float breadth=end-start;
        Vector3 Drape(float u,float v)
        {
            float x=start+u*breadth;
            float s=v*.786f-.26f;
            float wave=.021f*Sin(33*x+3*v)+.013f*Cos(17*x-5.31f*v);
            float fold=Bell(x-end+.113f+.068f*Sin(v*7+.32f),.038f);
            float tail=.036f*Sin(x*4.52f)+.015f*Cos(x*9.67f)+.028f*Bell(x+.13f,.106f);
            float edge=EdgeRoll(u);
            float bend=S(-.038f,.032f,s);
            float z=.412f+bend*s+.073f*S(.023f,.341f,s)-wave*.796f*(1-bend);
            float y=-.391f+(1-bend)*(s+tail);
            float drape=Sin((x+wave)*16.88f+v*1.73f)+.47f*Sin(27*x-7*v)+.253f*Cos(69*x+7*v);
            float lift=.03f*(drape+1.32f)+.042f*fold;
            float sag=Bell(x+.03f,.216f)*.026f;
            y+=bend*(lift+sag-.018f);
            y+=.005f*Sin(67*v+13*x)*Sin(31*x-12*v)+.011f*edge;
            z+=.008f*Cos(11*x+2*v)+.007f*Sin(18*x+v)*Bell(v,.176f);
            x+=u*u*(.04f*Sin(v*6.034f)-.025f*v+.024f*fold)+.014f*Sin(v*13-x*4);
            return c+V(x,y,z);
        }
        float EdgeRoll(float u)=>Bell((u-.983f)*breadth,.018f);
        const int W=194,H=87;
        Vector3[] bottom=new Vector3[W+1],side=new Vector3[H+1];
        for(int j=0;j<=H;j++)for(int k=0;k<=W;k++){
            float u=k/(float)W,v=j/(float)H;
            var p=Drape(u,v);
            var tangent=Drape(u+.00081f,v)-Drape(u-.00081f,v);
            var across=Drape(u,v+.001f)-Drape(u,v-.001f);
            var n=across.Cross(tangent).Normalized();
            float t=(1-u)*breadth;
            float stroke=Bell(t-.034f,.0095f)+.55f*Bell(t-.061f,.0047f);
            uint rgb=classic?Blend(colour,0xb28949,Sat(stroke)):colour;
            int last=yarn.Vert(p,n,new(u*breadth,.81f*v+.004f*Sin(23*u+4*v)),rgb,new(1,0));
            if(k*j!=0)yarn.SmartGrid(last-W-2,last-1,last,last-W-1);
            if(j==0)bottom[k]=p;
            if(k==W)side[j]=p;
        }
        // The flipped edge wraps back onto the mattress without exposing
        // the one-sided interior of the fabric to an oblique camera.
        uint inner=Tint(colour,.776f);
        for(int j=0;j<H;j++){
            var lower=V(.003f,-.076f,.027f);
            binding.Quad(side[j],side[j+1],side[j+1]+lower,side[j]+lower,inner,X);
        }
        binding.Tube(bottom,.008f,inner,9);
        binding.Tube(side,.0068f,inner,10);
        if(luxury)for(int j=0;j<=W;j++){
            var p=bottom[j];
            float a=Sin(j*18.31f);
            binding.Tube([p,p+V(.004f*a,-.024f,-.001f),p+V(.012f*a,-.056f+.008f*Cos(j*9),.005f)],.0024f,colour,6);
        }
    }
    void Bedding(Model m)
    {
        var cushion=m["suit"];
        var bed=V(center,-.524f,.727f);
        cushion.Round(bed,V(2.162f,.174f,.524f),.068f,luxury?0xbead97u:0x787777u,7);
        foreach(int i in new[]{-1,1}){
            cushion.Rod(bed+V(-1.014f,i*.052f,-.258f),bed+V(1.014f,i*.052f,-.258f),.003f,luxury?0x706459u:0x5b5751u,13);
        }
        Blanket(m,X*center);
        Bolster(m,V(center+.681f,-.336f,.764f),RX(-.233f)*RY(-.208f),.323f,.195f,.105f);
        if(!classic)Bolster(m,V(center+.491f,-.246f,.702f),RY(.196f)*RZ(.194f)*RX(.207f),.267f,.169f,.083f,luxury);
    }

}
