using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    const uint WebOrange=0xe6752d,WebGray=0x9b9082;
    static void TieSet(Model m,Vector3 c,float rise,float half,float strap,float anchor,bool girders=false)
    {
        Surface web=m["webbing"];
        uint tint=girders?WebGray:WebOrange;
        for(int j=-1;j<=1;j+=2){
            float along=j*strap;
            var p=c+V(0,rise,along);
            float reach=half-.037f;
            Tape(web,p-X*reach,p+X*reach,Z,Z,tint);
            for(int i=-1;i<=1;i+=2){
                var n=X*i;
                var bottom=c+V(i*1.262f,girders?.143f:.059f,j*anchor);
                var arc=p+n*reach-Y*.037f;
                var prev=arc+Y*.037f;
                var prior=Y;
                float roll=0;
                for(int s=1;s<=10;s++){
                    float a=PI*.5f*s/10;
                    var normal=n*Sin(a)+Y*Cos(a);
                    var now=arc+.037f*normal;
                    Tape(web,prev,now,Z*i,Z*i,tint,prior,normal,roll);
                    roll+=prev.DistanceTo(now);
                    prev=now;prior=normal;
                }
                var axis=(prev-bottom).Normalized();
                var across=axis.Cross(n).Normalized();
                var outward=across.Cross(axis);
                var basis=new Basis(across,axis,outward);
                var unit=bottom+axis*(girders?.274f:.453f);
                var topPin=unit+axis*.012f;
                var start=bottom+outward*.016f;
                var link=unit-axis*.061f;
                Tape(web,start,link,across,across,tint);
                Tape(web,topPin+outward*.014f,prev,across,-Z*i,tint,outward,n);
                // Fold back over the crossbar of the D-ring.
                var last=start;
                prior=-outward;roll=0;
                for(int t=1;t<=9;t++){
                    float a=t*PI/9;
                    var next=bottom+.016f*(outward*Cos(a)-axis*Sin(a));
                    var normal=axis*Sin(a)-outward*Cos(a);
                    Tape(web,last,next,across,across,tint,prior,normal,roll);
                    roll+=last.DistanceTo(next);
                    last=next;prior=normal;
                }
                Tape(web,last,start+axis*.093f-outward*.011f,across,across,tint);
                // Lock stitch and twin stitched returns.
                var joint=start+axis*.016f+outward*.0033f;
                foreach(int s in new[]{-1,1}){
                    var toe=joint+across*(s*.021f);
                    var other=joint-across*(s*.021f)+axis*.064f;
                    m["ribs"].Rod(toe,other,.00115f,0x806344,5);
                    m["ribs"].Rod(toe,toe+.064f*axis,.00112f,0x966841,5);
                    m["ribs"].Rod(toe,joint-across*(s*.021f),.00104f,0x806344,5);
                }
                Ratchet(m,unit,basis,tint);
            }
        }
    }

    static void Tape(Surface web,Vector3 a,Vector3 b,Vector3 widthA,Vector3 widthB,uint tint,
        Vector3 normalA=default,Vector3 normalB=default,float offset=0)
    {
        const float h=.0029f,half=.029f;
        Vector3 l=a-widthA*half,r=a+widthA*half;
        Vector3 q=b-widthB*half,s=b+widthB*half;
        var n=normalA==default?widthA.Cross(b-a).Normalized():normalA;
        var e=normalB==default?widthB.Cross(b-a).Normalized():normalB;
        float length=a.DistanceTo(b);
        var h0=n*h;var h1=e*h;
        // One normal frame and a continuous longitudinal UV at each
        // cross section. This keeps the lockstitch intact around the bend.
        for(int i=-1;i<=1;i+=2){
            int id=web.Vert(l+i*h0,n*i,new Vector2(0,offset),tint);
            web.Vert(r+i*h0,n*i,new Vector2(1,offset),tint);
            web.Vert(s+i*h1,e*i,new Vector2(1,offset+length),tint);
            web.Vert(q+i*h1,e*i,new Vector2(0,offset+length),tint);
            web.SmartGrid(id,id+1,id+2,id+3);
        }
        web.Quad(l-h0,l+h0,q+h1,q-h1,Tint(tint,.78f),-widthA,.128f,length);
        web.Quad(r-h0,r+h0,s+h1,s-h1,Tint(tint,.78f),widthA,.128f,length);
    }

    static void Ratchet(Model m,Vector3 p,Basis b,uint tone)
    {
        var zinc=m["exposed"];var hub=m["alloy"];
        var iron=m["tow_iron"];
        const uint brass=0xb69864,edges=0x856842;
        Vector3 Loc(float x,float y,float z)=>p+b*V(x,y,z);
        var spool=p+b.Y*.012f;
        zinc.Rod(spool-b.X*.051f,spool+b.X*.051f,.011f,0x94825e,15);
        zinc.Rod(Loc(-.044f,-.062f,0),Loc(.044f,-.062f,0),.011f,0xa48450,11);
        m["webbing"].Rod(spool-b.X*.032f,spool+b.X*.032f,.024f,tone,17);
        m["webbing"].Rod(Loc(-.031f,-.062f,0),Loc(.031f,-.062f,0),.013f,tone,13);
        foreach(int i in new[]{-1,1}){
            var n=b.X*i;
            var baseTool=new Die(p+n*.034f,b.Y,b.Z,n);
            Vector2[] baseEdge=[new(-.078f,-.009f),new(-.065f,-.019f),new(.028f,-.021f),
                new(.038f,-.008f),new(.035f,.011f),new(.011f,.021f),new(-.063f,.014f)];
            baseTool.Stop(zinc,baseEdge,0,.005f,.006f,.006f,edges,2);
            var side=new Die(p+n*.042f,b.Y,b.Z,n);
            Vector2[] edge=[new(-.004f,-.012f),new(.028f,-.016f),new(.147f,.036f),new(.151f,.049f),
                new(.142f,.057f),new(.069f,.044f),new(.019f,.029f),new(-.004f,.021f)];
            side.Stop(zinc,edge,0,.004f,.006f,.005f,brass,2);
            side.Roll(hub,edge,0xc0ad87,[(0,.0036f,.006f),(.002f,.0051f,.004f),(.003f,.0051f,.003f)],2);
            zinc.Rod(spool+n*.033f,spool+n*.039f,.023f,0x736047,17);
            for(int j=0;j<12;j++){
                float a=j*Tau/12;
                var point=spool+n*.037f+.025f*(b.Z*Sin(a)+b.Y*Cos(a));
                iron.Box(point,V(.007f,.009f,.007f),0x6a5941,b*RX(a-.27f));
            }
            var crown=spool+n*.049f;
            zinc.Rod(crown,crown+n*.004f,.014f,0xa38153,14);
            hub.Disk(crown+n*.0042f,n,.009f,0xa4977a,13);
            Rivet(m,Loc(.048f*i,-.063f,0),n,.0071f,0x9e8e75);
            Rivet(m,Loc(.047f*i,.064f,.028f),n,.0067f,0xa28e68);
        }
        zinc.Round(Loc(0,.141f,.045f),V(.091f,.025f,.021f),.004f,brass,2,b*RX(.31f));
        m["enclosure"].Round(Loc(0,.141f,.052f),V(.078f,.027f,.017f),.005f,0x393834,2,b*RX(.31f));
        zinc.Round(Loc(0,.058f,.031f),V(.082f,.014f,.011f),.003f,0x908168,1,b);
        zinc.Round(Loc(0,.063f,.04f),V(.064f,.022f,.005f),.002f,0xafa384,1,b);
        iron.Round(Loc(0,-.021f,.017f),V(.083f,.013f,.009f),.003f,0x5e5b53,1,b);
    }
}
