using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    const float TarpFront=-1.582f,TarpBase=1.311f,TarpTop=3.904f;
    const int TarpBelts=24;
    // The lines along which the horizontal tension changes direction originate at
    // individual fasteners. The centre of the webbing bears against a flatter section.
    static float Pleat(float u,float h,int side)
    {
        float v=(h-TarpBase)/(TarpTop-TarpBase),s=u*13.437f+side*2.186f;
        float k=u*TarpBelts;
        float fraction=k-Floor(k);
        float sideSpace=Abs(fraction-.5f);
        float fast=S(.14f,.011f,sideSpace)*S(.208f,.069f,v);
        float dist=.278f*(1-Cos(fraction*Tau+PI))*.5f;
        float corner=Min(1-u,u);
        float lift=Sin(PI*v);
        float warp=Sin(3.13f*s+v*1.65f)+.52f*Sin(7.245f*s-v*3.097f)+.39f*Sin(15.763f*s-v*5.39f);
        float baseFold=.0092f*warp+.0039f*Sin(24.913f*s+v*7-.573f*warp);
        float channel=s-.107f*Sin(1.87f*s-2.008f*v)+.774f*(1-v)+v*.063f*Sin(8.82f*s+v*4.09f);
        float diagonal=Sin(7.44f*channel-.733f*warp)+.319f*Sin(15.162f*channel+.9f*v)+.32f*Sin(19.114f*channel);
        float lean=baseFold*(.34f+.66f*v)+diagonal*(.0079f+.0037f*Sin(5.217f*s))*S(.017f,.199f,v);
        float fan=.00135f*Sin(42*s+.2f*warp-26*v)+.00158f*Sin(36.54f*s+3.44f*warp+8*v);
        float edge=Sin(231*u+.61f*warp-2*v)*.0074f*Exp((v-1)*11.5f);
        float throwoff=dist*(.14f+.049f*Sin(.486f*s))+.032f*Sin(2.875f*s)+.024f*warp;
        float ridgeY=h-TarpBase+throwoff*S(.24f,.033f,v);
        float folds=Sin(43*ridgeY)+.58f*Sin(62*ridgeY+.782f*warp)+.32f*Sin(86*ridgeY-1.42f*warp);
        float pull=Sin(PI*fraction);
        float hem=(.0097f*folds+.011f*(.67f-pull*pull)+.0032f*Sin(28*s+.442f*warp+59.382f*v))*S(.197f,.018f,v);
        float bulge=.007f*lift+.0027f*Sin(39.74f*u-1.337f*v);
        float free=1.231f+bulge+S(0,.01f,corner)*S(0,.041f,v)*S(1,.971f,v)*(lean+fan+edge+hem);
        float baseRoll=.008f*S(0,.024f,v)*S(.036f,.014f,v);
        free=Lerp(1.234f,free,S(0,.0066f,v))+baseRoll;
        return Lerp(free,1.238f+.0017f*Sin(15*v),fast);
    }
    internal static void CanvasSheet(Model m,float end,int i,bool stand=false)
    {
        int nx=(stand?5:24)*TarpBelts,ny=stand?14:74;
        var tarp=m[stand?"storedcanvas":"curtain"];
        int start=tarp.Count;
        for(int j=0;j<=nx;j++){
            float u=(float)j/nx;
            float s=Lerp(TarpFront,end,u);
            float fast=Pow(.5f-.5f*Cos(Tau*u*TarpBelts),5);
            for(int k=0;k<=ny;k++){
                float v=(float)k/ny;
                // More samples go to the tension wrinkles near the lower weld.
                v=Lerp(v,v*v,.681f);
                float y=Lerp(TarpBase,TarpTop,v);
                float x=Pleat(u,y,i);
                float sag=.0083f*(.5f+.5f*Cos(Tau*u*TarpBelts))*(1-S(.006f,.16f,v));
                var p=V(i*x,y-sag,s);
                float shade=1-.126f*fast*S(.223f,.056f,v)-.065f*S(.146f,.005f,v)-.079f*S(.958f,1,v);
                int n=tarp.Vert(p,X*i,new(s,y),Tint(stand?0xb7b4aau:0xaaaba7u,shade),new(u,v));
                if(j*k!=0)tarp.Grid(n-ny-2,n-ny-1,n,n-1,i<0);
            }
        }
        int At(int j,int k)=>start+Math.Clamp(j,0,nx)*(ny+1)+Math.Clamp(k,0,ny);
        for(int j=0;j<=nx;j++)for(int k=0;k<=ny;k++){
            var vertical=tarp.Points[At(j,k+1)]-tarp.Points[At(j,k-1)];
            var lengthwise=tarp.Points[At(j+1,k)]-tarp.Points[At(j-1,k)];
            tarp.Normals[At(j,k)]=(vertical.Cross(lengthwise)*i).Normalized();
        }
    }
}
