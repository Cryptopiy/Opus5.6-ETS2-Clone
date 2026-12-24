using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    // Every plank follows an individual strip from the timber scan. Coordinate
    // ranges are chosen in the longitudinal frame before the lorry is articulated.
    static void Slat(Surface target,Vector3 c,Vector3 axis,Vector3 outside,
        float length,float w,float thickness,int id,uint colour,bool track=false,float bevel=.005f)
    {
        int begin=target.Count;
        var width=axis.Cross(outside).Normalized();
        var basis=new Basis(axis,outside,width);
        target.Round(c,V(length,thickness,w),bevel,colour,1,basis);
        int row=(int)(8*Hash(id*237+311))%8;
        float frac=Min(.955f,length*.441f+.139f);
        float offset=.5f+(Hash(id+121)-.5f)*(.961f-frac);
        float reverse=Hash(id+572)>.5f?1:-1;
        float flip=Hash(id+183)>.5f?1:-1;
        for(int k=begin;k<target.Count;k++){
            var p=target.Points[k]-c;
            var normal=target.Normals[k];
            float e=Abs(axis.Dot(normal));
            float b=Abs(outside.Dot(normal));
            float u=p.Dot(axis)/length;
            float v=p.Dot(width)/w;
            float depth=p.Dot(outside)/thickness;
            float a=e>.79f?.12f*depth+u*.661f:u;
            float h=b>.51f||e>.72f?v:depth*.671f;
            target.Tex[k]=new Vector2(offset+reverse*a*frac,(row+.5f+h*.88f*flip)/8f);
            target.Data[k]=new Vector2(.51f+.49f*b,track?1:0);
        }
    }

    static void LagBolt(Model m,Vector3 p,Vector3 axis,float r=.01f)
    {
        m["enclosure"].Disk(p+axis*.00081f,axis,r*1.204f,0x231d18,9);
        m["exposed"].Rod(p,p+axis*(r*.259f),r,0x706554,8);
        m["tow_iron"].Disk(p+axis*(r*.265f),axis,r*.28f,0x33302b,6);
    }
}
