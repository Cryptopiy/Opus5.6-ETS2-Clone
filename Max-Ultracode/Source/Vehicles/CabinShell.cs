using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;

public static partial class VehicleArt
{
    // Cab space uses the front axle as its longitudinal origin. Heights are road-relative.
    public static Model Shell(TruckSpec t,Garage spec)
    {
        var m=new Model();
        var body=m["coach"];var gaps=m["black"];var seals=m["rubber"];
        float f=-t.Tip;
        bool a=spec.Tractor==Tractor.Veldra,b=spec.Tractor==Tractor.Rovant,c=spec.Tractor==Tractor.Brannar;
        float half=a?1.224f:b?1.207f:1.215f;
        float foot=c?1.918f:b?1.96f:2.012f;
        float glassTop=c?2.968f:b?3.04f:3.127f;
        // Stepped lower shell. Open contour above the front wheel travel.
        Loft(m["enclosure"],[
            new(.816f,.95f,f+.057f,-.574f,.165f),
            new(.922f,.957f,f+.025f,-.518f,.146f),
            new(1.165f,.949f,f+.022f,-.208f,.15f),
            new(1.219f,.954f,f+.037f,-.089f,.15f)],0x262727);
        for(int i=-1;i<=1;i+=2){
            ArchCover(m,c?"poly":"coach",V(1.036f*i,Radius,0),i,.417f,.588f,c?0x555354u:White,-.245f,3.349f,.119f);
            var trim=m["poly"];
            var outer=V(1.242f*i,Radius,0);
            for(int j=0;j<2;j++)
                m["black"].Torus(outer,X*i,.681f+.011f*j,.0056f,0x151b1e,38,5,.134f,2.879f);
            body.Round(V(1.009f*i,.847f,.774f),V(.402f,.722f,.491f),.078f,White,3);
            body.Round(V(1.037f*i,1.128f,.443f),V(.292f,.189f,.374f),.072f,White,4);
            trim.Box(V(1.183f*i,.455f,.741f),V(.091f,.1f,.26f),0x2d3130);
            m["sides"].Round(V(1.232f*i,.873f,.861f),V(.022f,.075f,.155f),.009f,0xff8421,2);
            Well(m,t,spec.Tractor,i);
        }
        // Uninterrupted door-height belt line and rounded back half of sleeper.
        Loft(body,[new(1.137f,half-.079f,f+.042f,1.012f,.114f),
            new(1.196f,half-.021f,f+.019f,1.053f,.143f),
            new(1.221f,half,f+.009f,1.063f,.158f),
            new(foot-.159f,half,f+.036f,1.054f,.163f),
            new(foot-.029f,half-.004f,f+.067f,1.044f,.19f),
            new(foot+.015f,half-.018f,f+.093f,1.03f,.204f)],White,7,top:false);
        float upper=half-.024f;
        Loft(body,[new(foot-.018f,half-.02f,.116f,1.037f,.105f),
            new(foot+.045f,half-.004f,.116f,1.042f,.106f),
            new(glassTop-.11f,upper,.166f,1.039f,.124f),
            new(glassTop+.052f,upper-.028f,.174f,1.011f,.113f)],White,6);
        Windshield(m,t,foot,glassTop,half,spec.Tractor);
        Roof(m,t,glassTop,spec);
        SideTrim(m,t,foot,glassTop,half,spec.Tractor);
        return m;
    }
    static void Windshield(Model m,TruckSpec t,float foot,float top,float half,Tractor type)
    {
        var seal=m["rubber"];var dark=m["black"];var surface=m["windscreen"];
        var body=m["coach"];var trim=m["poly"];
        float f=-t.Tip;
        float lean=type==Tractor.Brannar?.109f:type==Tractor.Veldra?.231f:.166f;
        uint glass=0x456372;
        Vector3 Pane(float u,float v)
        {
            float height=Lerp(foot,top,v);
            float width=Lerp(half-.084f,half-.142f,v);
            float z=f+.015f+lean*v+.061f*u*u+.035f*Pow(Abs(u),10);
            return V(width*u,height,z);
        }
        int count=36;
        for(int j=0;j<count;j++){
            float u=2f*j/count-1,w=2f*(j+1)/count-1;
            var a=Pane(u,0);var b=Pane(w,0);var c=Pane(w,1);var d=Pane(u,1);
            Vector3 Angle(float x){
                float slope=(.122f*x+.35f*Sign(x)*Pow(Abs(x),9))/(half-.113f);
                return V(slope,(lean+.058f*x*slope)/(top-foot),-1).Normalized();
            }
            int start=surface.Vert(a,Angle(u),new(j/(float)count,0),glass);
            surface.Vert(b,Angle(w),new((j+1)/(float)count,0),glass);
            surface.Vert(c,Angle(w),new((j+1)/(float)count,1),glass);
            surface.Vert(d,Angle(u),new(j/(float)count,1),glass);
            surface.Grid(start,start+1,start+2,start+3,true);
            seal.Beam(a,b,.055f,.08f,0x171b1c);
            seal.Beam(d,c,.068f,.099f,0x161b1f);
            var a0=Pane(u,.88f)+Z*.008f;var b0=Pane(w,.88f)+Z*.008f;
            dark.Quad(a0,b0,c,d,0x151c1c,-Z);
            trim.Quad(a-Z*.009f,b-Z*.009f,b-Y*.135f+Z*.048f,a-Y*.135f+Z*.048f,0x292c2d,-Z);
        }
        for(int sign=-1;sign<=1;sign+=2){
            Vector3 bottom=Pane(sign,0),head=Pane(sign,1);
            dark.Beam(bottom,head,.153f,.098f,0x101212,X);
            body.Beam(bottom+V(.037f*sign,0,.052f),head+V(.057f*sign,0,.062f),.125f,.096f,White,X);
            trim.Beam(bottom-Z*.012f,head-Z*.012f,.051f,.029f,0x202327,X);
        }
    }
}
