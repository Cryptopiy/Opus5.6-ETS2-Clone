using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;
public sealed partial class MotorWorks
{
    // Водитель собран тем же генератором, что и прохожие: лицо из общего атласа, одежда цветом вершин
    static byte[] roster;
    void Motorist(Vector3 head,int variant,int level=0)
    {
        roster??=Godot.FileAccess.FileExists("res://Textures/folk_motorist.dat")?Godot.FileAccess.GetFileAsBytes("res://Textures/folk_motorist.dat"):[];
        if(roster.Length<16)return;
        int at=0;int Int(){int v=BitConverter.ToInt32(roster,at);at+=4;return v;}
        int people=Int(),levels=Int(),want=(variant%people)*levels+Math.Min(level,levels-1);
        var eye=head-Z*.055f;
        for(int i=0;i<=want;i++)for(int part=0;part<2;part++){
            if(at+8>roster.Length)return;
            int n=Int(),f=Int(),size=n*44+f*12;if(at+size>roster.Length)return;
            if(i<want){at+=size;continue;}
            var v=System.Runtime.InteropServices.MemoryMarshal.Cast<byte,float>(roster.AsSpan(at,n*44));var t=System.Runtime.InteropServices.MemoryMarshal.Cast<byte,int>(roster.AsSpan(at+n*44,f*12));at+=size;
            var to=part==0?pieces["head"]:Trim;int first=to.Count;
            for(int k=0;k<n;k++){int q=k*11;to.Vert(eye+V(v[q],v[q+1],v[q+2]),V(v[q+3],v[q+4],v[q+5]),new Vector2(v[q+6],v[q+7]),new Color(v[q+8],v[q+9],v[q+10]),new Vector2(part==0?14:0,0));}
            for(int k=0;k<t.Length;k+=3)to.Tri(first+t[k],first+t[k+1],first+t[k+2]);
        }
    }
    readonly record struct Cut(float U,float Lower,float Upper);

    // Every section is evaluated on the same perimeter as the body skin. The
    // radius and depth can therefore continue into the wrap on the fender.
    void Rib(Surface sheet,int end,int side,ReadOnlySpan<Cut> loft,float rise,uint tint,
        float wall=-1,int along=0,bool light=false)
    {
        if(loft.Length<2)return;
        var section=new Surface();
        int n=along==0?(close?4:far?1:2):along;
        int rows=n+1;
        int count=0;
        for(int i=1;i<loft.Length;i++){
            var a=loft[i-1];var b=loft[i];
            int div=Math.Clamp((int)Ceiling(Abs(b.U-a.U)/(close?.036f:far?.171f:.087f)),1,42);
            for(int j=i==1?0:1;j<=div;j++){
                float s=j/(float)div;
                float u=Lerp(a.U,b.U,s),low=Lerp(a.Lower,b.Lower,s),high=Lerp(a.Upper,b.Upper,s);
                for(int k=0;k<=n;k++){
                    float v=k/(float)n,y=Lerp(low,high,v);
                    float step=S(.573f,Tangent,u);
                    Vector3 aim=V(side*step,0,end*(1-step));
                    int idx=section.Vert(Face(end,u*side,y,rise),aim,new(u,v),tint);
                    if(count>0&&k>0)section.SmartGrid(idx-rows-1,idx-rows,idx,idx-1);
                    if(wall<0||far)continue;
                    if((k==0||k==n)&&count>0){
                        var e=section.Points[idx];var f=section.Points[idx-rows];
                        float prev=section.Tex[idx-rows].X;
                        sheet.Quad(e,f,Face(end,prev*side,f.Y,wall),Face(end,u*side,y,wall),tint,k==0?-Y:Y);
                    }
                    if(k>0&&(count==0&&u>.006f||i==loft.Length-1&&j==div)){
                        var e=section.Points[idx];var f=section.Points[idx-1];
                        var pos=(Face(end,(u+.001f)*side,y,rise)-e)*(count==0?-1:1);
                        sheet.Quad(f,e,Face(end,u*side,e.Y,wall),Face(end,u*side,f.Y,wall),tint,pos);
                    }
                }
                count++;
            }
        }
        section.SmoothNormals();
        for(int i=0;i<section.Count;i++){
            var p=section.Points[i];var norm=section.Normals[i];
            if(Abs(p.X)<.001f){
                norm.X=0;
                norm=norm.Normalized();
            }
            if(norm.LengthSquared()<.1f)norm=end*Z;
            if(light)norm=norm.Lerp(V(side*.29f,.22f,end),.158f).Normalized();
            section.Normals[i]=norm;
        }
        sheet.Append(section,Transform3D.Identity,Colors.White);
    }
    void WrapLine(Surface dest,int end,int side,ReadOnlySpan<Vector2> line,float rise,uint tint,float diameter)
    {
        var path=new List<Vector3>();
        for(int j=1;j<line.Length;j++){
            var a=line[j-1];var b=line[j];
            int count=Math.Clamp((int)Ceiling(Abs(b.X-a.X)/(close?.032f:far?.124f:.061f)),1,40);
            for(int i=j==1?0:1;i<=count;i++){
                var c=a.Lerp(b,i/(float)count);
                path.Add(Face(end,side*c.X,c.Y,rise));
            }
        }
        dest.Tube(path.ToArray(),diameter*.5f,tint,far?4:close?7:5);
    }
    void Sculpt()
    {
        if(far)return;
        if(!Van&&!Saloon){
            var arc=new List<Vector3>();
            for(int j=0;j<=10;j++)arc.Add(Screen(1,Lerp(-.087f,.652f,j*.1f),.174f)+Z*.026f);
            Gasket.Tube(arc.ToArray(),.012f,0x15181b,6);
            Gasket.Rod(Screen(1,.052f,.114f)+Z*.016f,arc[6],.015f,0x242729,7);
            var boss=Screen(1,.051f,.115f);
            Trim.Rod(boss,boss+Z*.038f,.024f,0x202426,8);
            if(close)for(int j=0;j<7;j++){
                float height=.243f+j*.094f;
                var wire=new List<Vector3>();
                for(int k=-10;k<=10;k++)wire.Add(Screen(1,.084f*k,height)+Z*.003f);
                Trim.Tube(wire.ToArray(),.0009f,0x4c3f36,4);
            }
        }
        if(!close||Van)return;
        var circle=new List<Vector3>();
        for(int i=0;i<=24;i++){
            float a=i*Tau/24;
            float z=B+.093f+.075f*Cos(a);
            float y=Elbow(B)-.149f+.071f*Sin(a);
            circle.Add(Side(1,z,y,.003f));
        }
        Gasket.Tube(circle.ToArray(),.0027f,0x242728,5);
    }
}
