using Godot;
using System;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

/// <summary>Tooling for a pressing of constant return width. The profile uses signed
/// inward distances, so a reveal follows a tapered side instead of scaling about a centre.</summary>
public readonly struct Die
{
    readonly Vector3 O,U,V;
    public readonly Vector3 Normal;
    public Die(Vector3 origin,Vector3 across,Vector3 rise,Vector3 normal)
    {
        O=origin;U=across;V=rise;Normal=normal;
    }
    public Vector3 At(float x,float y,float depth)=>O+U*x+V*y+Normal*depth;
    public Vector3 At(Vector2 p,float depth)=>At(p.X,p.Y,depth);

    // Input is wound counterclockwise. A shallow re-entrant turn needs a
    // negative fillet and the inward bisector on the other side. Always using
    // the outer bisector here can turn a 38 mm forging into a 760 mm spike.
    public Vector3[] Loop(ReadOnlySpan<Vector2> corners,float inset,float depth,float radius,int steps=4)
    {
        int count=corners.Length;
        var ring=new Vector3[(steps+1)*count];
        for(int i=0;i<count;i++){
            Vector2 a=corners[(i+count-1)%count],b=corners[i],c=corners[(i+1)%count];
            var left=(a-b).Normalized();var right=(c-b).Normalized();
            var inward=(left+right).Normalized();
            var normA=new Vector2(left.Y,-left.X);
            var normB=new Vector2(-right.Y,right.X);
            float arc=normA.AngleTo(normB);
            if(arc<0)inward=-inward;
            if(Abs(arc)<.00015f)inward=normA;
            float cos=Max(.05f,normA.Dot(inward));
            float r=Min(radius,.43f*Min(a.DistanceTo(b),c.DistanceTo(b))*cos/Max(.01f,Abs(left.Dot(inward))));
            if(arc<0)r=-r;
            Vector2 pivot=b+inward*((inset+r)/cos);
            for(int j=0;j<=steps;j++)
                ring[i*(steps+1)+j]=At(pivot-normA.Rotated(arc*j/steps)*r,depth);
        }
        return ring;
    }
    public void Fill(Surface dest,ReadOnlySpan<Vector2> corners,float inset,float depth,float radius,uint rgb,int steps=4)
    {
        dest.Polygon(Loop(corners,inset,depth,radius,steps),Normal,rgb);
    }
    public void Stop(Surface dest,ReadOnlySpan<Vector2> corners,float inset,float depth,float radius,float thick,uint rgb,int steps=4)
    {
        dest.Plate(Loop(corners,inset,depth,radius,steps),-Normal*thick,rgb);
    }
    public void Roll(Surface dest,ReadOnlySpan<Vector2> corners,uint rgb,
        ReadOnlySpan<(float inset,float height,float radius)> cut,int steps=4)
    {
        var before=Loop(corners,cut[0].inset,cut[0].height,cut[0].radius,steps);
        for(int i=1;i<cut.Length;i++){
            var now=Loop(corners,cut[i].inset,cut[i].height,cut[i].radius,steps);
            float lift=cut[i].height-cut[i-1].height;
            float narrow=cut[i].inset-cut[i-1].inset;
            float sign=Sign(Normal.Dot(U.Cross(V)));
            for(int j=0;j<now.Length;j++){
                int k=(j+1)%now.Length;
                var dir=(before[k]-before[j]).Normalized();
                var wish=dir.Cross(Normal)*(sign*lift)+Normal*narrow;
                dest.Quad(before[j],before[k],now[k],now[j],rgb,wish);
            }
            before=now;
        }
    }
    public static Vector2[] Rectangle(float x0,float y0,float x1,float y1)
        =>[new(x0,y0),new(x1,y0),new(x1,y1),new(x0,y1)];
}
