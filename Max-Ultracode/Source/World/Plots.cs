using System;
using Godot;
using static Kammweg.M;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Interpolate the actual two triangles, not the continuous heightfield. This prevents
    // bushes and trees hovering where the distant mesh is sampled at a coarser step.
    Ground Plot(Piece p,float s,float beyond,int side)
    {
        int band=beyond<=112?0:beyond<=850?1:2;
        int stride=Step(p.First/Block,band);
        var field=band==0?p.Soil["earth"]:(band==1?foothills:outer)[p.First/Block];
        float f=Math.Clamp((s-p.First)/stride,0,Block/stride-.0002f);
        int i=(int)f;f-=i;
        var edge=Ring(p.First/Block,band);
        int j=edge.Length-2;
        while(j>0&&edge[j]>beyond)j--;
        float u=Sat((beyond-edge[j])/(edge[j+1]-edge[j]));
        int first=((side<0?0:Block/stride+1)+i)*edge.Length+j;
        int last=first+edge.Length+1;
        int mid=first+(f>u?edge.Length:1);
        float start=1-Max(u,f),end=Min(u,f),other=Abs(u-f);
        var col=field.Tints[first]*start+field.Tints[last]*end+field.Tints[mid]*other;
        var v=field.Points[first]*start+field.Points[last]*end+field.Points[mid]*other;
        return new(v,col.R,col.G,col.B,col.A);
    }
}
