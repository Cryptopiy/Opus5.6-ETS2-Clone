using System;
using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

public sealed partial class Streaming
{
    static void RegisterBridge(Materials m)
    {
        var slab=m.Custom("boardcast","boardcast");
        slab.SetShaderParameter("concrete",m.Tex("form.jpg"));
        slab.SetShaderParameter("smoothcast",m.Tex("slab.jpg"));
        slab.SetShaderParameter("concrete_nr",m.Tex("slab_nr.png"));
        slab.SetShaderParameter("stain",m.Tex("oxidation.jpg"));
        slab.SetShaderParameter("noise_tex",m.Tex("noise.png"));
    }

    // One cast-in-place wishbone below each of the two box girders.
    // The bearing levels follow the camber and grade, the stem stays plumb.
    void ArchPier(Piece p,Section q,float mid)
    {
        var m=p.Soil;
        var stone=m["boardcast"];
        var bearing=m["iron"];
        var b=RY(Yaw(q.F));
        var origin=q.P(mid);
        float ground=Lerp(Land.Sample(q,q.Half,-1).Position.Y,Land.Sample(q,q.Half,1).Position.Y,.5f+mid/(2*q.Half));
        float height=Max(7.5f,origin.Y-ground);
        float split=Min(18.5f,height*.56f);
        float stride=Min(8.7f,split*.48f);
        float rise=split+2.16f;
        Vector3 pad=origin-Y*(height+1.66f);
        stone.Box(pad-5*Y,V(7.47f,15.25f,8.52f),0x837f74,b,6.1f);
        stone.Box(pad+Y*2.35f,V(6.6f,1.58f,7.53f),0x878379,b,3.8f);
        // Longitudinal reveals cast in the stem outline.
        ReadOnlySpan<(float x,float z)> edge=[
            (-1.88f,1.69f),(-1.68f,1.98f),(-.98f,1.98f),(-.87f,1.82f),(.87f,1.82f),(.98f,1.98f),(1.68f,1.98f),(1.88f,1.69f),
            (1.88f,.76f),(1.71f,.58f),(1.71f,-.58f),(1.88f,-.76f),
            (1.88f,-1.69f),(1.68f,-1.98f),(.98f,-1.98f),(.87f,-1.82f),(-.87f,-1.82f),(-.98f,-1.98f),(-1.68f,-1.98f),(-1.88f,-1.69f),
            (-1.88f,-.76f),(-1.71f,-.58f),(-1.71f,.58f),(-1.88f,.76f)];
        for(int i=0;i<edge.Length;i++){
            int next=(i+1)%edge.Length;
            Vector3 a=b.X*edge[i].x+b.Z*edge[i].z,d=b.X*edge[next].x+b.Z*edge[next].z;
            bool rib=i%12==3||i%12==9;
            var col=rib?0xaaa799u:0xc2bdb2u;
            stone.Quad(pad+1.18f*a,pad+1.18f*d,origin+d-Y*rise,origin+a-Y*rise,col,(a+d).Normalized(),1,3);
        }
        stone.Round(origin-Y*(rise-.14f),V(3.88f,1.29f,4.26f),.1f,0xb7b4a9,2,b,4);
        for(int side=-1;side<=1;side+=2){
            var crown=route.Sample(q.S+side*stride);
            var head=crown.P(mid,-2.61f);
            var low=origin-Y*rise-b.Z*(.92f*side);
            for(int j=0;j<=16;j++){
                float f=j/16f;
                Vector3 centre=low.Lerp(head,f)+b.Z*(side*3.4f*f*(1-f));
                float rate=.3f+S(.73f,1,f);
                float r=1.89f-.31f*S(0,.68f,f)+.29f*rate;
                float z=1.09f+.67f*f+rate*.22f;
                Vector3 edge0=centre-b.Z*z,edge1=centre+b.Z*z;
                for(int sign=-1;sign<=1;sign+=2){
                    Vector3 point=sign<0?edge0:edge1;
                    int k=stone.Vert(point-b.X*r,b.Z*sign,new(.05f,f),0xbcb9ac);
                    stone.Vert(point+b.X*r,b.Z*sign,new(.93f,f),0xbcb9ac);
                    if(j>0)stone.SmartGrid(k-8,k-7,k+1,k);
                }
                for(int sign=-1;sign<=1;sign+=2){
                    int k=stone.Vert(edge0+b.X*sign*r,b.X*sign,new(.04f,f),0xc7c5b7);
                    stone.Vert(edge1+b.X*sign*r,b.X*sign,new(.79f,f),0xc7c5b7);
                    if(j>0)stone.SmartGrid(k-8,k-7,k+1,k);
                }
            }
            stone.Round(head-Y*.26f,V(4.79f,.84f,4.74f),.117f,0xb2b1a6,2,b,4.73f);
            for(int i=-1;i<=1;i+=2){
                var pos=crown.P(mid+1.25f*i,-2.295f);
                bearing.Box(pos,V(1.19f,.43f,1.7f),0x3e4444,crown.Basis);
                for(int j=-1;j<=1;j+=2)
                    m["steel"].Box(pos+crown.U*(.149f*j),V(1.36f,.076f,1.92f),0x87877e,crown.Basis);
            }
        }
        var outer=m["steel"];
        Vector3 pipe=origin+b.X*2.24f;
        outer.Rod(pipe-Y*2.48f,pipe-Y*height,.149f,0x737b77,12);
        for(float level=4;level<height-1;level+=2.69f){
            Vector3 a=pipe-Y*level;
            bearing.Beam(a,a-b.X*.59f,.087f,.08f,0x3f4543);
            outer.Rod(a,a-Y*.083f,.183f,0xa0a29b,12);
        }
        outer.Rod(pipe-Y*2.48f,origin-Y*1.67f,.149f,0x787c77,10);
    }
}
