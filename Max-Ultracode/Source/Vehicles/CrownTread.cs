using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;

public sealed partial class RunningGear
{
    const uint Face=0x393a3b;
    // The inflated diameter exceeds the rolling diameter. The contact patch is
    // resolved after wheel rotation in the vertex program, in the axle frame.
    static void Moulded(Surface tyre,Axle type,float center,float half,int lod)
    {
        bool drive=type==Axle.Power;
        int begin=tyre.Count;
        int rings=lod==0?96:lod==1?56:32;
        float edge=half-.034f;
        List<(float,float)> cheek=[
            (-half+.033f,.286f),(-half+.026f,.303f),(-half+.018f,.313f),
            (-half+.006f,.357f),(-half,.396f),(-half+.001f,.426f),
            (-half+.003f,.457f),(-half+.009f,.478f),(-half+.015f,.49f)];
        if(lod==0)cheek.InsertRange(3,[(-half+.017f,.319f),(-half+.013f,.32f),(-half+.012f,.323f),
            (-half+.013f,.329f),(-half+.009f,.343f)]);
        List<(float,float)> line=[..cheek];
        if(!drive){
            line.Add((-half+.018f,.508f));line.Add((-half+.023f,.521f));
            line.Add((-edge,.528f));line.Add((-edge+.009f,.53f));
            int ribs=type==Axle.Semi?6:5;
            for(int j=1;j<ribs;j++){
                float x=(2f*j/ribs-1)*edge;
                float r=.533f-.004f*Pow(x/edge,2);
                if(lod==0)line.Add((x-.011f,r));
                line.Add((x-.008f,r-.0008f));
                line.Add((x-.0065f,r-.0042f));
                line.Add((x-.0045f,r-.0157f));
                line.Add((x+.0045f,r-.0157f));
                line.Add((x+.0065f,r-.0042f));
                line.Add((x+.008f,r-.0008f));
                if(lod==0)line.Add((x+.011f,r));
            }
            line.Add((edge-.009f,.53f));line.Add((edge,.528f));
            line.Add((half-.023f,.521f));line.Add((half-.018f,.508f));
        }else{
            line.Add((-edge-.014f,.503f));
            line.Add((-edge,.509f));line.Add((0,.512f));
            line.Add((edge,.509f));line.Add((edge+.014f,.503f));
        }
        for(int i=cheek.Count-1;i>=0;i--)line.Add((-cheek[i].Item1,cheek[i].Item2));
        tyre.Lathe(X*center,X,CollectionsMarshal.AsSpan(line),Face,rings);
        if(drive)Blocks(tyre,center,edge,lod);
        if(lod==0){
            int grooves=type==Axle.Semi?6:5;
            for(int i=1;i<=17;i++){
                float angle=i*32.19f+Sin(i*13.701f)*4.46f+center*3.13f;
                float k=(i*17.586f+Cos(i*3.231f))*1.41f;
                float x=(2f*(1+((int)k)%(grooves-1))/grooves-1)*edge;
                if(drive)x=CopySign(.423f*edge,Cos(k));
                var n=Y*Cos(angle)+Z*Sin(angle);
                var p=X*(center+x)+n*(drive?.5165f:.521f);
                tyre.Ellipsoid(p,V(.0059f,.0062f,.0083f)*(1+.267f*Cos(k)),
                    i%2==0?0x96897fu:0x736d5bu,6,4,RX(angle)*RZ(.628f*Sin(k)));
            }
        }
        if(lod==0){
            for(int sign=-1;sign<=1;sign+=2){
                if(sign<0&&center==0&&drive)continue;
                // Raised beads and narrow kerb protector.
                tyre.Torus(X*(center+sign*(half-.002f)),X,.449f,.0028f,0x353639,84,6);
                tyre.Torus(X*(center+sign*(half-.009f)),X,.343f,.0028f,0x383939,84,6);
            }
        }
        for(int i=begin;i<tyre.Count;i++)
            tyre.Data[i]=new Vector2((int)type,center);
    }

    // Three staggered rows. The shoulder teeth turn down the side of the crown.
    static void Blocks(Surface rubber,float center,float edge,int lod)
    {
        const int pitch=44;
        ReadOnlySpan<Vector2> rib=[new(-.394f,-.41f),new(.21f,-.326f),new(.374f,-.424f),
            new(.477f,-.272f),new(.423f,-.024f),new(.255f,.037f),new(.365f,.128f),
            new(.398f,.429f),new(-.217f,.359f),new(-.422f,.428f),new(-.466f,.16f),new(-.278f,.053f),
            new(-.46f,-.13f)];
        ReadOnlySpan<Vector2> side=[new(.498f,-.417f),new(1.012f,-.286f),new(1.144f,-.17f),
            new(1.181f,.252f),new(1.104f,.43f),new(.685f,.318f),new(.632f,.417f),
            new(.457f,.359f),new(.481f,.135f),new(.42f,.031f),new(.519f,-.156f)];
        ReadOnlySpan<Vector2> far=[new(-.419f,-.41f),new(.38f,-.35f),new(.399f,.423f),new(-.391f,.36f)];
        ReadOnlySpan<Vector2> away=[new(.461f,-.402f),new(1.119f,-.25f),new(1.125f,.419f),new(.467f,.336f)];
        for(int i=0;i<pitch;i++){
            float a=(i+(center==0?0:.274f))*Tau/pitch;
            for(int j=-1;j<=1;j++){
                var outline=j==0?(lod==0?rib:far):(lod==0?side:away);
                float mid=a+Tau/pitch*(j==0?0:j<0?.342f:.532f);
                var centerX=j*.813f;
                int count=outline.Length;
                int at=rubber.Count;
                int top=lod==0?2:1;
                float scale=lod==0?.962f:1;
                for(int h=0;h<=top;h++){
                    for(int t=0;t<count;t++){
                        Vector2 uv=outline[t];
                        float x=j==0?uv.X*.854f:uv.X*j;
                        float ang=uv.Y*1.046f;
                        float broad=h==0?1.071f:h==1?1.024f:scale;
                        float across=Lerp(centerX,x,broad);
                        float radius=h==0?.507f:h==top?.533f:.53f;
                        float roll=S(.939f,1.195f,Abs(across));
                        radius-=.0038f*across*across+roll*.018f;
                        float theta=mid+Tau/pitch*ang*broad;
                        var radial=V(0,Cos(theta),Sin(theta));
                        var tangent=V(0,-Sin(theta),Cos(theta));
                        var dir=outline[(t+1)%count]-outline[(t+count-1)%count];
                        var norm=(X*(dir.Y*(j<0?-1:1))-tangent*(dir.X*1.52f)).Normalized();
                        var crown=(radial+X*(across*.042f+j*roll*.806f)).Normalized();
                        if(h==top)norm=(crown+norm*.115f).Normalized();
                        else norm=(norm+crown*(h==0?.071f:.271f)).Normalized();
                        int v=rubber.Vert(X*(center+across*edge)+radial*radius,norm,uv,h==top?Face:h==0?0x1d1d1du:0x363638u);
                        if(h>0&&t>0)rubber.SmartGrid(v-count-1,v-count,v,v-1);
                    }
                    if(h>0){
                        int end=rubber.Count-1,begin=end-count+1;
                        rubber.SmartGrid(end-count,begin-count,begin,end);
                    }
                }
                var up=V(0,Cos(mid),Sin(mid));
                int pivot=rubber.Vert(X*(center+centerX*edge)+up*(.533f-.004f*centerX*centerX),up,Vector2.Zero,Face);
                for(int t=0;t<count;t++){
                    int p=at+top*count+t,q=at+top*count+(t+1)%count;
                    if(j<0)rubber.Tri(p,q,pivot);
                    else rubber.Tri(q,p,pivot);
                }
            }
        }
    }
}
