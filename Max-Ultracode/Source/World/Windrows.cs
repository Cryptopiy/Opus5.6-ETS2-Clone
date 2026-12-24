using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public static partial class Botany
{
    internal static readonly string[] Rake=["rake0","rake1","rake2"];
    internal static readonly string[] CutGrass=["goldfoot","knotweed","germ"];

    static void Gather(Materials mats,Instances items)
    {
        foreach(string key in new[]{"freshcut","windrow","haulm"}){
            var m=mats.Custom(key,"windrow");
            m.SetShaderParameter("stalks",mats.Tex("mahd.png"));
            m.SetShaderParameter("stubble",mats.Tex("ernte.png"));
            m.SetShaderParameter("cut_grass",mats.Tex("stubble.png"));
            m.SetShaderParameter("loose",key=="haulm");
            m.SetShaderParameter("heap",key=="windrow");
        }
        for(int i=0;i<3;i++){
            // A strip of stalks typically 10–22 cm high on the road scale.
            Model patch=new();Dice r=new(808146+i*8027);
            var fan=patch["freshcut"];
            for(int j=0;j<102;j++){
                float h=r.Range(.084f,.221f);
                float w=r.Range(.253f,.587f);
                var stalk=V(r.Range(-1.118f,1.128f),-.022f,r.Range(-1.237f,1.224f));
                var angle=RY(r.Range(0,PI));
                int cell=r.Coin(.043f+i*.059f)?3:r.Pick(2);
                if(j%7!=0&&cell<2){
                    float lo=r.Range(.011f,.246f);
                    float hi=Min(.994f,lo+w*1.73f);
                    float bend=r.Range(-.096f,.104f);
                    float lift=r.Range(.738f,1.08f);
                    var straw=Blend(0xc5ac86,0xfff8ea,r.Next());
                    Card(fan,stalk,Y*(h+.054f)+angle.Z*bend,angle.X*w,(Y+angle.Z*.81f).Normalized(),
                         straw,lo+1,.092f,hi+1,.838f,r.Range(.429f,.574f),lift,h*1.78f);
                    continue;
                }
                h*=.749f;
                w*=.792f;
                if(j%7==0){cell=2;h*=.517f;w*=1.32f;}
                float a=cell%2*.5f,b=cell/2*.5f;
                var colour=Blend(0xcab298,0xfffcf6,r.Next());
                Card(fan,stalk,Y*(h+.034f)+angle.Z*.04f,angle.X*w,(Y+angle.Z*.64f).Normalized(),
                     colour,a+.009f,b+.042f,a+.487f,b+.457f,.51f,.959f,h*1.52f);
            }
            items.Add(CutGrass[i],patch,162,0,Shadow.Off,VehicleArt.Fine,.348f);
            // Interlocking lengths of straw. The outside wisps are free to flicker
            // in the breeze, the heavier volume follows the furrow.
            var hay=new Model();
            var wisps=hay["haulm"];
            var comb=hay["freshcut"];
            for(int j=0;j<436;j++){
                float x=r.Range(-.507f,.506f),z=r.Range(-1.09f,1.071f);
                float peak=Max(0,1-Abs(x*1.97f));
                float above=.084f+peak*(.21f+.037f*Cos(z*1.7f+i));
                Vector3 p=V(x,above*r.Range(.74f,1.127f)-.025f,z);
                var n=(Y*1.28f+X*(2.1f*x)).Normalized();
                var a=RY(r.Range(-1.64f,1.65f));
                if(j%5==1){
                    var h=r.Range(.114f,.279f);
                    var w=r.Range(.271f,.536f);
                    Card(comb,p-Y*(h*.475f),Y*h+a.X*.054f,a.Z*w,n,Blend(0xb9a892,0xf5ebd2,r.Next()),
                       .008f,.524f,.483f,.958f,.46f,1.018f,.2f);
                }
                var start=p-a.Z*r.Range(.013f,.18f);
                var bend=p+a.Z*r.Range(.036f,.105f)+Y*r.Range(.008f,.094f);
                var end=bend+a.Z*r.Range(.048f,.177f)-Y*r.Range(.034f,.121f);
                var cross=(a.X+Y*.354f)*r.Range(.001f,.0047f);
                uint c=Blend(0x916038,0xffde9d,r.Next());
                int k=wisps.Vert(start-cross,n,Vector2.Zero,c);
                wisps.Vert(start+cross,n,Vector2.Right,c);
                wisps.Vert(bend+cross,n,Vector2.One,c);
                wisps.Vert(bend-cross,n,Vector2.Down,c);
                wisps.Vert(end,n,Vector2.One,c);
                wisps.Grid(k,k+1,k+2,k+3);
                wisps.Tri(k+2,k+3,k+4);
            }
            items.Add(Rake[i],hay,123,0,Shadow.Off,VehicleArt.Fine,.27f);
        }
    }
}

public sealed partial class Streaming
{
    const float Cutter=5.873f;
    static float StrawRow(float s,int i,int side)
        =>13.63f+i*Cutter+Swerving(s-26000)*side+.053f*Sin(s*.518f+i*.85f);

    void AfterHarvest(Piece p)
    {
        if(p.First<23400||p.First>=28000)return;
        var r=new Dice(p.First*791+27984);
        var hay=p.Near["windrow"];
        for(int side=-1;side<=1;side+=2){
            for(int row=0;row<20;row++){
                int previous=-1;
                float edit=0;
                for(int j=0;j<=250;j++){
                    float s=p.First+j*.8f;
                    var q=route.Sample(s);
                    float d=StrawRow(s,row,side);
                    float n=Noise(s*.0365f+213.7f*side,row*.819f);
                    float m=Noise(s*.077f,d*.841f);
                    if(Linden.Field(s,d*side)!=2){previous=-1;continue;}
                    float edge=Linden.Edge(s,d*side);
                    if(edge<1){previous=-1;continue;}
                    float wind=S(.246f,.574f,n)*(.63f+.638f*m)*S(1.03f,5.6f,edge);
                    var point=Plot(p,s,d-q.Half,side).Position;
                    var across=q.R*side;
                    float h=wind*.226f;
                    int first=hay.Count;
                    for(int i=-3;i<=3;i++){
                        float f=i/3f;
                        float dx=f*(.39f+.18f*wind)+.092f*(Noise(s*3.614f+i*.813f,row*8.371f)-.5f);
                        float level=(.159f+h*.921f)*S(.0f,.215f,wind);
                        float y=-.086f+level*(1-Abs(f)*.928f)*(.741f+.274f*Noise(s*2.414f+i*.871f,row*7.751f));
                        var vertex=Plot(p,s,d+dx-q.Half,side).Position+Y*y;
                        var outward=(Y+across*f*1.53f).Normalized();
                        var colour=Tint(0xfff1de,r.Range(.79f,1.073f));
                        var id=hay.Vert(vertex,outward,new(dx*.833f,(s-26000)*.512f),colour,new(y,1-Abs(f)));
                        if(i>-3&&previous>=0&&wind+edit>.045f)hay.SmartGrid(id-8,id-7,id,id-1);
                    }
                    previous=first;edit=wind;
                    if(wind<.209f||d>94||j%2!=1)continue;
                    float b=StrawRow(s+.66f,row,side),a=StrawRow(s-.66f,row,side);
                    var delta=Plot(p,s+.66f,b-q.Half,side).Position-Plot(p,s-.66f,a-q.Half,side).Position;
                    var v=Plot(p,s,d+.68f-q.Half,side).Position-Plot(p,s,d-.68f-q.Half,side).Position;
                    var up=(v*side).Cross(delta).Normalized();
                    var spin=Frame(delta.Normalized(),up);
                    float slope=delta.Length()/1.32f;
                    var basis=spin*Basis.FromScale(V(.69f+.389f*wind,.291f+.777f*wind,Math.Clamp(slope*1.129f,.869f,1.49f)));
                    p.Group.Place(Botany.Rake[r.Pick(3)],point,basis,Blend(0xb5a88a,0xfffcf3,r.Range(.18f,.953f)));
                }
            }
        }
    }
}
