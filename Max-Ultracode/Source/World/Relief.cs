using System;
using System.Buffers.Binary;
using Godot;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

/// <summary>Horizon geometry from swissALTI3D, vertex-registered to the SWISSIMAGE orthophoto.
/// Original survey by the Federal Office of Topography © swisstopo. The arrangement,
/// scale and foothill transitions are fictional.</summary>
public sealed partial class Landscape
{
    static readonly (float x,float z,float yaw,float scale,float baseLevel,float amplitude,int stride)[] Chains=[
        (3550,-7560,136,.72f,1610,.8f,2), (7600,-1020,63,.56f,1360,.42f,3),
        (-645,-9370,121,.79f,1610,.748f,2), (-6570,-5150,214,.65f,1550,.45f,3),
        (212,-368,305,.443f,1110,.517f,2), (6180,3820,37,.55f,1315,.193f,3),
        (-3500,-8770,149,.69f,1830,.74f,2), (1898,-762,99,.323f,1040,.469f,2)];
    public static int Ranges=>Chains.Length;
    public static string Survey(int n)=>n switch{4 or 5=>"glarus",6=>"mischabel",7=>"alpstein",_=>"mountain"};
    public static Model MountainRange(int n,byte[] field)
    {
        Model model=new();
        var surf=model[Survey(n)];
        var (x,z,angle,scale,low,stretch,step)=Chains[n];
        Basis rotation=RY(Deg*angle);
        int row=750/step+1;
        var center=V(x,0,z);
        var remap=new Color(Cos(angle*Deg)*.5f+.5f,Sin(angle*Deg)*.5f+.5f,scale,stretch);
        for(int j=0;j<=750;j+=step){
            float v=j/750f;
            for(int i=0;i<=750;i+=step){
                float u=i/750f;
                int index=2*(j*751+i);
                float y=BinaryPrimitives.ReadUInt16LittleEndian(field.AsSpan(index,2))*.125f;
                var p=center+rotation*V(u-.5f,0,v-.5f)*(12000*scale);
                float radius=p.Length();
                float edge=S(0,.142f,Min(Min(1-u,1-v),Min(u,v)));
                float pad=1260*Band(Atan2(-p.Z,p.X),1.56f,2.44f,.42f);
                float notch=n==0?S(-4400,-5590,p.Z)*S(89,1650,p.X):0;
                float mask=edge*(n switch{
                    4=>S(3330,2210,radius)*S(2210,570,p.Z),
                    7=>S(3605,2935,radius)*S(2130,975,p.Z),
                    _=>S(5060+pad-600*notch,6300+pad-800*notch,radius)});
                p.Y=Lerp(-240,Max(-160,(y-low)*stretch),mask);
                int k=surf.Vert(p,Y,new(u,v),remap,new(Sat((y-1240)/(n is 4 or 5?1896:n==6?3308:2920)),mask));
                if(j>0 && i>0)surf.Grid(k-row-1,k-row,k,k-1,true);
            }
        }
        surf.SmoothNormals();
        return model;
    }

    // Subdivide only after smoothing. Every shared crest retains its original
    // normal and UV. Terrain entirely below the sea bed cannot break the skyline.
    public static Model[] Alps(int range,byte[] field)
    {
        var tag=Survey(range);
        var source=MountainRange(range,field)[tag];
        const int rows=5;
        int span=750/Chains[range].stride;
        int pitch=span+1,part=span/rows;
        var areas=new Model[rows*rows];
        var remap=new int[source.Count];
        var last=new sbyte[source.Count];
        Array.Fill(last,(sbyte)-1);
        for(sbyte tile=0;tile<rows*rows;tile++){
            var model=new Model();var panel=model[tag];
            int x=tile%rows*part,z=tile/rows*part;
            int Take(int n){
                if(last[n]==tile)return remap[n];
                last[n]=tile;
                return remap[n]=panel.Vert(source.Points[n],source.Normals[n],source.Tex[n],source.Tints[n],source.Data[n]);
            }
            for(int j=z;j<z+part;j++){
                int k=j*pitch+x;
                for(int i=0;i<part;i++,k++){
                    if(source.Points[k].Y< -29&&source.Points[k+1].Y< -29&&
                       source.Points[k+pitch].Y< -29&&source.Points[k+pitch+1].Y< -29)continue;
                    panel.Grid(Take(k),Take(k+1),Take(k+pitch+1),Take(k+pitch),true);
                }
            }
            if(panel.Count!=0)areas[tile]=model;
        }
        return areas;
    }
}
