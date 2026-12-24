using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;
public sealed partial class Streaming
{
    // Match the triangular pavement profile at this station. Both bridge ends,
    // including the end coincident with a streaming boundary, have one joint.
    static void FingerPlate(Piece p,Section q,int s)
    {
        float w=q.Half+.016f;
        const int half=ContactPatch.HalfRows;
        var heights=new Vector3[2*half+1];
        for(int i=-half;i<=half;i++)heights[i+half]=ContactPatch.Ribbon(q,i,s);

        Vector3 Pos(float x,float along,float y){
            float j=x*half/q.Half+half;
            int k=Math.Clamp((int)Floor(j),0,half*2-1);
            return heights[k].Lerp(heights[k+1],j-k)+q.F*along+q.U*y;
        }
        // The finger tips and the seating flange use exactly the same material
        // and visibility as the roadway. Cast shadows are left to the vehicle.
        var metal=p.Road["splice"];
        var small=p.Close["splice"];
        uint seed=Mix((uint)s);
        float shift=(seed&511)*.03749f;
        const uint baseCol=0x9b9792,polish=0xbeb9b5,dull=0x383736;
        int Point(Surface dest,float x,float z,float y,Vector3 n,int key,uint rgb)
            =>dest.Vert(Pos(x,z,y),n,new(x,z),rgb,new(key,shift));
        void Strip(float l0,float l1,float rise,float peak,int key,uint tint){
            for(int j=0;j<=half*2;j++){
                float x=(j-half)*q.Half/half;
                if(j==0)x=-w;if(j==half*2)x=w;
                int a=Point(metal,x,l0,rise,q.U,key,tint);
                Point(metal,x,l1,peak,q.U,key,tint);
                if(j>0)metal.SmartGrid(a-2,a,a+1,a-1);
            }
        }

        Strip(-.237f,.237f,-.027f,-.027f,0,0x19191b);
        int blocks=(int)Round(w*2/.28f);
        float size=w*2/blocks;
        int teeth=blocks*3;
        float pitch=size/3;
        foreach(int sign in new[]{-1,1}){
            float outer=.217f*sign,inner=.091f*sign;
            Strip(outer,.227f*sign,.001f,.002f,0,0x2a2927);
            Strip(.227f*sign,.302f*sign,.002f,.0009f,1,0x787777);
            Strip(.302f*sign,.317f*sign,.0009f,-.002f,1,0x7d7a75);
            Strip(.215f*sign,.217f*sign,.0036f,.001f,3,polish);
            Strip(.091f*sign,.0911f*sign,-.028f,.0035f,4,dull);
            // Counterbored holes. The upper ring belongs to the flange and is
            // modelled through the plate, including the shadowed inner sleeve.
            for(int j=0;j<blocks;j++){
                float x=-w+(j+.5f)*size;
                const int n=12;
                float z0=.153f*sign;
                for(int l=0;l<=n;l++){
                    float a=l*Tau/n+PI*.25f;
                    float u=Cos(a),v=Sin(a);
                    float b=1/Max(Abs(u),Abs(v));
                    float dx=.5f*size*u*b;
                    float dz=.062f*v*b;
                    var inward=-(q.R*u+q.F*v);
                    var rim=(q.U+inward).Normalized();
                    int b0=Point(metal,x+dx,z0+dz,.0036f,q.U,2,baseCol);
                    Point(metal,x+.0175f*u,z0+.0175f*v,.0036f,q.U,2,baseCol);
                    Point(metal,x+.0149f*u,z0+.0149f*v,.0013f,rim,3,polish);
                    Point(metal,x+.0149f*u,z0+.0149f*v,-.014f,inward,4,dull);
                    if(l==0)continue;
                    for(int t=0;t<3;t++)
                        metal.SmartGrid(b0+t-4,b0+t-3,b0+t+1,b0+t);
                }
                var head=Pos(x,z0,0);
                int first=small.Count;
                small.Rod(head-q.U*.013f,head+q.U*.0008f,.01164f,0x56514e,10);
                small.Disk(head+q.U*.0014f,q.U,.0058f,0x242323,6);
                for(int v=first;v<small.Count;v++)small.Data[v]=new(5,shift);
            }
            // Stagger alternating fingers by half a pitch. Round tips and the
            // bevels catch different highlights as the approaching truck passes.
            ReadOnlySpan<(float w,float s)> nodes=[
                (.241f,.091f),(.212f,.061f),(.181f,-.056f),(.154f,-.067f),(.092f,-.071f)
            ];
            for(int j=0;j<teeth;j++){
                float x=-w+(j+(sign>0?.25f:.75f))*pitch;
                for(int k=0;k<nodes.Length;k++){
                    var row=nodes[k];
                    float width=row.w*pitch;
                    float along=row.s*sign;
                    float turn=k==4?1:k==3?.6f:k==2?.09f:0;
                    for(int i=-1;i<=1;i+=2){
                        float u=x+i*width;
                        Vector3 dir=(q.R*(i*(1-turn))-q.F*(sign*turn)).Normalized();
                        var normal=(q.U+dir*.77f).Normalized();
                        Point(metal,u,along,-.026f,dir,4,0x413934);
                        Point(metal,u,along,.0016f,normal,3,baseCol);
                        int idx=Point(metal,u-i*.00175f,along+turn*sign*.002f,.0036f,q.U,2,baseCol);
                        if(k>0){
                            metal.SmartGrid(idx-8,idx-7,idx-1,idx-2);
                            metal.SmartGrid(idx-7,idx-6,idx,idx-1);
                            if(i==1)metal.SmartGrid(idx-9,idx-6,idx,idx-3);
                        }
                        if(k==nodes.Length-1&&i==1){
                            metal.SmartGrid(idx-5,idx-2,idx-1,idx-4);
                            metal.SmartGrid(idx-4,idx-1,idx,idx-3);
                        }
                    }
                }
            }
        }
        // The flange transitions across strip samples. The overlaps at the
        // outer edges are hidden by the concrete upstands on the verge.
    }
}
