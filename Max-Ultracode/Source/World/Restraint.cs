using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // The highest creviced part of a cutting gets a restrained wire net. Project
    // the rock onto a tilted plane, solve the lifted mesh envelope, then tie the
    // perimeter ropes down with plates. Positions are local to the same section as
    // the underlying fault, independently of camera distance.
    static readonly (int first,int last,int rows,int side)[] Nets=[
        (287,322,24,1),(981,999,14,1),(1207,1229,26,1),(1542,1565,14,1),
        (2771,2788,21,1),(5046,5078,24,-1)
    ];
    static float NetKeep(float s,int side,Vector3 pt,in Section q)
    {
        foreach(var net in Nets){
            if(side!=net.side||s<net.first-2.33f||s>net.last+2.33f)continue;
            var plane=pt-q.P(side*(q.Half+4.17f),-.44f);
            float top=plane.Dot(q.U*.878f+q.R*(side*.478f));
            return S(-2.33f,-.21f,Min(s-net.first,net.last-s))*S(net.rows*.435f+2.27f,net.rows*.435f+.37f,top);
        }
        return 0;
    }
    void Restraint(Piece p,Surface face,int n,int first,int end,int side)
    {
        foreach(var net in Nets){
            if(side!=net.side||net.first<first||net.last>end)continue;
            int nx=(net.last-net.first)*2,ny=net.rows;
            var relief=new float[nx+1,ny+1];
            var tilt=new Vector3[nx+1];
            var up=new Vector3[nx+1];
            var baseP=new Vector3[nx+1];
            for(int i=0;i<=nx;i++){
                float s=net.first+i*.5f;
                Section q=route.Sample(s);
                int row=((net.first-first)*2+i)*n;
                var a=q.P(side*(q.Half+4.17f),-.44f);
                var axis=q.U*.878f+q.R*(side*.478f);
                var normal=q.U*.478f-q.R*(side*.878f);
                float rise=.37f+.26f*Sin(s*.32f);
                baseP[i]=a+axis*rise;
                up[i]=axis;tilt[i]=normal;
                for(int j=0;j<=ny;j++){
                    float y=rise+j*.435f;
                    var value=-47f;
                    float h=0,dist=0;
                    for(int t=0;t<n;t++){
                        var delta=face.Points[row+t]-a;
                        float next=axis.Dot(delta);
                        float away=normal.Dot(delta);
                        if(t>0&&(next-y)*(h-y)<=0&&Abs(next-h)>.001f){
                            float mix=(y-h)/(next-h);
                            value=Max(value,Lerp(dist,away,mix));
                        }
                        dist=away;h=next;
                    }
                    relief[i,j]=value< -20?(j>0?relief[i,j-1]:0):value+.166f;
                }
            }
            float[,] values=(float[,])relief.Clone();
            // The rope is taut across holes but stays in contact with knobs.
            for(int pass=0;pass<15;pass++)for(int x=0;x<=nx;x++){
                int i=pass%2==0?x:nx-x;
                for(int j=0;j<=ny;j++){
                    float avg=.25f*(values[Math.Max(0,i-1),j]+values[Math.Min(i+1,nx),j]+
                                    values[i,Math.Max(0,j-1)]+values[i,Math.Min(ny,j+1)]);
                    values[i,j]=Max(relief[i,j],Lerp(values[i,j],avg-.018f,.84f));
                }
            }
            Dice r=new(957+net.first);
            var wire=p.Near["galva"];var rod=p.Close["steel"];var cloth=p.Near["catchnet"];var plate=p.Close["poly"];
            Vector3 At(int u,int v)=>baseP[u]+up[u]*(v*.435f)+tilt[u]*values[u,v];
            for(int i=0;i<=nx;i++){
                for(int j=0;j<=ny;j++){
                    bool outer=i==0||j==0||i==nx||j==ny;
                    bool pin=(i%7==0||i==nx)&&(j%7==0||j==ny);
                    var centre=At(i,j);
                    var u=At(Math.Min(nx,i+1),j)-At(Math.Max(0,i-1),j);
                    var v=At(i,Math.Min(ny,j+1))-At(i,Math.Max(0,j-1));
                    var normal=(u.Cross(v)*-side).Normalized();
                    if(normal.Dot(tilt[i])<0)normal=-normal;
                    var uv=new Vector2(i*.5f,j*.435f)+new Vector2(r.Range(-.011f,.011f),r.Range(-.008f,.008f));
                    int k=cloth.Vert(centre,normal,uv,White);
                    if(i*j!=0)cloth.Grid(k-ny-2,k-ny-1,k,k-1,side<0);
                    if(i>0&&(j==0||j==ny))wire.Rod(At(i-1,j),centre,.0114f,0x93908au,7,false);
                    if(j>0&&(i==0||i==nx))wire.Rod(At(i,j-1),centre,.0114f,0x93908au,7,false);
                    if(!pin)continue;
                    var axes=new Basis(u.Normalized(),normal.Cross(u).Normalized(),normal)*Rot(0,0,r.Range(-1,1));
                    // Weathered zinc takes the tone of the wet rock. Bright plates read as litter.
                    uint zinc=Blend(0x4b4c47,0x64655e,r.Next());
                    wire.Rod(centre-normal*1.1f,centre+normal*.048f,.0135f,0x46463f,7,true);
                    plate.Box(centre+normal*.012f,V(.122f,.108f,.014f),zinc,axes);
                    plate.Rod(centre+normal*.019f,centre+normal*.025f,.034f,Tint(zinc,.72f),10,true);
                    plate.Rod(centre+normal*.025f,centre+normal*.043f,.0205f,Tint(zinc,1.12f),6,true);
                    if(outer)rod.Torus(centre+normal*.022f,normal,.046f,.0046f,0x51544b,12,4);
                }
            }
        }
    }
}
