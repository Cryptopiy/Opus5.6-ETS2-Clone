using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    // The deformation pass in Tools/Tarpaulin runs only in the workshop.
    // These are unrolled cloth coordinates, so the weave follows the folds.
    static void Shroud(Model m,Vector3 c,float hx,float hz,float rise,float belt,int number)
    {
        using var r=new System.IO.BinaryReader(new System.IO.MemoryStream(
            FileAccess.GetFileAsBytes($"res://Textures/fabric{number}.dat")));
        int nx=r.ReadInt32(),nz=r.ReadInt32();
        float h=r.ReadSingle();
        foreach(var value in new[]{hx,hz,rise,belt}){
            if(Abs(value-r.ReadSingle())>.0001f)throw new System.IO.InvalidDataException("Stale fabric pattern");
        }
        var cloth=new Surface();
        float anchor=number==51?1.12f:1.095f;
        uint tint=number==51?0xc7d7c0u:0xbfc6b7u;
        uint edge=number==51?0xcedeccu:0xbbcac7u;
        for(int j=0;j<nz;j++)for(int i=0;i<nx;i++){
            Vector3 p=V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            float water=r.ReadSingle();
            float hem=Min(Min(i,nx-1-i),Min(j,nz-1-j))*h;
            float drop=rise-p.Y;
            float v=Sat((drop-.026f)/(rise-.085f));
            float loose=S(.064f,.205f,Abs(Abs(p.Z)-Lerp(belt,anchor,v)));
            float flex=S(.13f,.61f,drop)*loose*S(.071f,.17f,hem);
            var data=new Vector2(Min(.45f,hem)+water*10f,flex);
            cloth.Vert(p,Y,new Vector2(i*h,j*h),hem<.037f?edge:tint,data);
        }
        for(int j=0;j<nz-1;j++)for(int i=0;i<nx-1;i++){
            int a=j*nx+i;
            if((i+j)%2==0)cloth.Grid(a,a+nx,a+nx+1,a+1);
            else cloth.Grid(a+1,a,a+nx,a+nx+1);
        }
        cloth.SmoothNormals();
        m["oilcloth"].Append(cloth,new Transform3D(Basis.Identity,c),Colors.White);
        for(int s=0;s<4;s++){
            bool lateral=s%2==1;
            int first=s switch{0=>0,1=>nx-1,2=>nx*nz-1,_=>(nz-1)*nx};
            int stride=s switch{0=>1,1=>nx,2=>-1,_=>-nx};
            int inward=s switch{0=>nx,1=>-1,2=>-nx,_=>1};
            int steps=lateral?nz:nx;
            var hem=new Vector3[steps];
            for(int k=0;k<steps;k++)hem[k]=cloth.Points[first+k*stride]+c;
            m["cloth"].Tube(hem,.0043f,0x645d46,6);
            int holes=lateral?12:10;
            for(int k=0;k<holes;k++){
                int a=(int)Round(Lerp(2,steps-3,k/(float)holes));
                int pivot=first+stride*a+2*inward;
                var point=c+cloth.Points[pivot];
                var normal=cloth.Normals[pivot];
                if(normal.LengthSquared()<.99f)continue;
                Eyelet(m,point,normal);
                if(!lateral&&(k==3||k==holes-3)){
                    var front=s==0?-Z:Z;
                    var tack=c+front*(hz-.016f)+X*(point.X*.76f)+Y*.269f;
                    var loop=tack+front*.031f;
                    var tie=point+normal*.011f;
                    Vector3 grip=tie.Lerp(loop,.49f)+front*.014f-Y*.018f;
                    m["ribs"].Tube([tie,grip,loop],.0053f,0x51412e,7);
                    m["tow_iron"].Rod(tack-front*.011f,loop,.0075f,0x746e58,9);
                    m["alloy"].Torus(loop,Y,.013f,.004f,0x6e6354,13,6);
                }
            }
        }
    }

    static void Eyelet(Model m,Vector3 p,Vector3 n)
    {
        var metal=m["alloy"];
        m["exposed"].Rod(p-n*.006f,p+n*.0045f,.024f,0x6d5f3d,13);
        metal.Torus(p+n*.005f,n,.017f,.005f,0xb99b62,17,6);
        m["enclosure"].Disk(p+n*.0056f,n,.014f,0x1d1b14,13);
        metal.Disk(p+n*.006f,n,.014f,0x9c8356,13,.012f);
    }

}
