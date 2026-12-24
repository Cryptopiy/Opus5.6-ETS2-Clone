using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Collects soft lines and round joints and hands them to the canvas as one triangle list.
/// The canvas makes nine primitives out of every soft line and two buffers out of every disc, and the
/// road on the map consists of some seven hundred lines and a hundred and fifty discs.</summary>
public sealed class Quill
{
    const float Soft=1.25f;
    const int Rim=48;
    static readonly Vector2[] spokes=new Vector2[Rim];
    static Quill(){for(int i=0;i<Rim;i++)spokes[i]=Vector2.FromAngle(Tau*i/Rim);}
    Vector2[] points=new Vector2[8192];
    Color[] tints=new Color[8192];
    int[] order=new int[24576];
    int n,f,filled;
    void Room(int vertices,int indices)
    {
        if(n+vertices>points.Length){Array.Resize(ref points,points.Length+8192);Array.Resize(ref tints,points.Length);}
        if(f+indices>order.Length)Array.Resize(ref order,order.Length+24576);
    }
    void Put(Vector2 p,Color c){points[n]=p;tints[n++]=c;}
    void Quad(int a,int b,int c,int d)
    {
        order[f++]=a;order[f++]=b;order[f++]=c;
        order[f++]=a;order[f++]=c;order[f++]=d;
    }
    /// <summary>The same shape as DrawLine with antialiasing: a full body and a rim that fades out.</summary>
    public void Line(Vector2 a,Vector2 b,Color color,float width)
    {
        Room(16,54);
        var along=(a-b).Normalized();
        float soft=width<1?Soft*width:Soft;
        var edge=new Vector2(along.Y,-along.X)*(width*.5f);var fade=new Vector2(along.Y,-along.X)*soft;var cap=along*soft;
        var clear=new Color(color,0);
        int at=n;
        // Four points across the line in four rows along it, the opaque ones inside.
        for(int j=0;j<4;j++){
            var o=j==0?a+cap:j==1?a:j==2?b:b-cap;
            var ink=j is 1 or 2?color:clear;
            Put(o+edge+fade,clear);Put(o+edge,ink);Put(o-edge,ink);Put(o-edge-fade,clear);
        }
        // The diagonal of every corner starts at its opaque point.
        for(int j=0;j<3;j++)for(int i=0;i<3;i++){
            int k=at+j*4+i;
            if(i+j==2&&i!=1)Quad(k+1,k,k+4,k+5);
            else Quad(k,k+1,k+5,k+4);
        }
    }
    public void Face(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
    {
        Room(4,6);
        int at=n;
        Put(a,color);Put(b,color);Put(c,color);Put(d,color);Quad(at,at+1,at+2,at+3);
    }
    public void Disc(Vector2 centre,float radius,Color color)
    {
        int step=radius<4.5f?3:radius<10?2:1,count=Rim/step;
        Room(count,(count-2)*3);
        int at=n;
        for(int i=0;i<Rim;i+=step)Put(centre+spokes[i]*radius,color);
        for(int i=2;i<count;i++){order[f++]=at;order[f++]=at+i-1;order[f++]=at+i;}
    }
    public void Flush(CanvasItem sheet)
    {
        // The arrays keep their length, so nothing is left to the collector. Triangles of the last
        // picture beyond the end collapse into a point.
        if(filled>f)Array.Clear(order,f,filled-f);
        filled=f;
        if(f>0)RenderingServer.CanvasItemAddTriangleArray(sheet.GetCanvasItem(),order,points,tints);
        n=f=0;
    }
}
