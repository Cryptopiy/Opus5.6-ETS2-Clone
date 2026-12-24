using System;
using Godot;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;

public sealed partial class Streaming
{
    sealed partial class Piece
    {
        public Model Built=new(),Near=new(),Close=new(),Occluder=new();
        public readonly Scatter Group=new();
        public int First;
        public bool Contains(float s)=>s>=First&&s<First+Block;
    }
    static void RegisterEquipment(Materials mats)
    {
        RegisterDistance(mats);
        RegisterMedian(mats);
        // The rail beside the proving block has a program which can bend it.
        foreach(string rail in new[]{"zinc","zincbend"}){
            var zinc=mats.Custom(rail,rail=="zinc"?"zinc":"zincwreck",true);
            zinc.SetShaderParameter("zinc_map",mats.Tex("zinc.png"));
            zinc.SetShaderParameter("water",mats.Tex("beading.png"));
            zinc.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
            zinc.SetShaderParameter("specks",mats.Tex("pitted.png"));
            zinc.SetShaderParameter("tarnish",mats.Tex("oxidation.jpg"));
        }
        var post=mats.Custom("markerpost","markerpost");
        post.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        post.SetShaderParameter("spray",mats.Tex("slush.png"));
        var portal=mats.Custom("portal","portal",true);
        portal.SetShaderParameter("form",mats.Tex("form.jpg"));
        portal.SetShaderParameter("worn",mats.Tex("slab.jpg"));
        portal.SetShaderParameter("bump",mats.Tex("form_nr.png"));
        portal.SetShaderParameter("grime",mats.Tex("oxidation.jpg"));
        portal.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        foreach(string role in new[]{"form","slab"}){
            var vault=mats.Custom("tunnel"+role,"tunnel",true);
            vault.SetShaderParameter("roof",role=="form");
            vault.SetShaderParameter("paint",mats.Tex(role+".jpg"));
            vault.SetShaderParameter("bump",mats.Tex(role+"_nr.png"));
            vault.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
            vault.SetShaderParameter("ageing",mats.Tex("oxidation.jpg"));
        }
        var sign=mats.Custom("sign","sign");
        sign.SetShaderParameter("artwork",mats.Tex("signs.png"));
        sign.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
    }
    public static void Board(Model m,int type,Vector3 center,Vector3 right,Vector3 up,bool metal=true)
    {
        Vector3 normal=right.Cross(up).Normalized();
        float w=type<20?.25f:.125f;
        Vector2 uv=type<20?new(type%4*w,type/4*.125f):new((type-20)%8*w,(5+(type-20)/8)*.125f);
        m["sign"].Rect(center,right,-up,White,normal,w,.125f,uv);
        if(!metal)return;
        if(type>=20&&type<28||type==42){
            m["galva"].Rod(center-normal*.035f,center-normal*.005f,right.Length()*.484f,0x787c77,24);
        }else if(type<28||type>=32&&type!=41){
            m["galva"].Box(center-normal*.04f,V(right.Length()*.956f,up.Length()*.922f,.06f),0x6a7074,new Basis(right.Normalized(),up.Normalized(),normal));
        }else m["sign"].Rect(center-normal*.01f,-right,-up,0x848582,-normal,w,.125f,uv);
    }
    static readonly (int s,int primary,int next)[] Arches=[
        (1185,0,1),(1900,3,-1),(2860,1,-1),(16420,6,-1),(16766,6,9),(17588,18,-1),
        (18326,6,9),(19743,7,-1),(21417,7,11),(22740,7,-1),(29690,2,-1)];
    static readonly (int s,int code,int other)[] MajorSigns=[
        (220,34,24),(1300,29,25),(1530,24,-1),(1840,40,26),(2010,24,-1),
        (3110,30,23),(3530,32,-1),(3810,13,21),(4270,29,-1),(4510,30,-1),
        (5010,40,22),(5790,23,-1),(6080,30,-1),(6550,29,-1),(7140,4,-1),
        (7540,32,24),(7830,29,-1),(8230,30,-1),(8630,4,-1),(9630,40,22),
        (10580,32,-1),(11390,30,-1),(12220,5,21),(12680,14,-1),(13140,20,-1),
        (13780,16,-1),(14520,19,-1),(15085,16,-1),(15710,22,-1),(16140,35,-1),(16310,33,-1),
        (17120,25,-1),(17390,28,24),(17677,28,22),(18060,33,-1),(18780,25,-1),(19360,33,-1),
        (20870,25,-1),(22520,33,-1),(22865,23,-1),(23580,30,22),(24200,30,-1),
        (24786,12,21),(25040,36,-1),(25340,41,-1),(25734,22,-1),(26180,30,-1),
        (26542,13,21),(26910,41,-1),(27500,30,-1),(28110,29,-1),(28530,32,-1),(29260,35,-1)];
    void Signage(Piece p)
    {
        DistanceSigns(p);
        foreach(var (s,primary,next) in Arches){
            if(!p.Contains(s))continue;
            var q=route.Sample(s);
            float width=Max(q.Half,Spur.At(q).Outer)+.877f;
            var m=p.Built;var truss=m["steel"];var detail=p.Near["galva"];
            for(int sign=-1;sign<=1;sign+=2){
                float x=sign*width;
                m["form"].Box(q.P(x,.02f),V(.94f,1.08f,1.26f),0xc7c5be,q.Basis,2);
                truss.Box(q.P(x,3.98f),V(.43f,6.93f,.58f),0x959b9c,q.Basis);
                truss.Box(q.P(x,.6f),V(.79f,.09f,.95f),0x82858a,q.Basis);
                for(int i=0;i<5;i++){
                    detail.Box(q.P(x,.76f+i*1.48f),V(.48f,.093f,.64f),0x616668,q.Basis);
                    if(i==0)for(int j=0;j<4;j++){
                        var a=q.P(x+.33f*(j%2==0?1:-1),.64f,.4f*(j<2?1:-1));
                        detail.Rod(a,a+q.U*.07f,.04f,0x565756,6);
                    }
                }
            }
            int steps=(int)Round(width*1.68f);
            for(int z=-1;z<=1;z+=2){
                for(int t=0;t<2;t++)truss.Box(q.P(0,6.28f+1.26f*t,z*.36f),V(width*2+.4f,.18f,.15f),0xaeb4b6,q.Basis);
                for(int j=0;j<=steps;j++){
                    float a=width*(2f*j/steps-1);
                    if(j<steps){
                        float b=a+2*width/steps;
                        truss.Beam(q.P(a,6.36f,.36f*z),q.P(b,7.50f,.36f*z),.084f,.09f,0x898e91,q.F);
                        if(z>0)truss.Beam(q.P(a,6.36f,.36f*z),q.P(a,6.36f,-.36f*z),.12f,.1f,0xb6b8bf);
                    }
                    truss.Box(q.P(a,6.91f,.36f*z),V(.096f,1.26f,.11f),0x8e9497,q.Basis);
                }
            }
            // Signs are paired on both sides, with backing ribs and inspection rail.
            void Plate(int type,float pos,float w,int face){
                var r=q.R*face;
                var center=q.P(pos,6.89f,-.518f*face);
                float h=Min(w*.5f,3.08f);
                Board(m,type,center,r*w,q.U*h);
                for(int j=-2;j<=2;j++)truss.Box(center+q.U*(j*h*.19f)+q.F*(.106f*face),V(w*.944f,.057f,.095f),0x85898a,q.Basis);
                for(int j=-1;j<=1;j++)detail.Box(center+r*(j*w*.33f)+q.F*(.173f*face),V(.074f,h*.89f,.055f),0x70777b,q.Basis);
            }
            bool split=next>=0;
            Plate(primary,split?(q.Extra>.5f?4.18f:2.79f):(q.Line+q.Median)*.5f,split?(q.Extra>.5f?7.18f:5.34f):6.84f,1);
            if(split)Plate(next,q.Line-(q.Extra>.5f?1.32f:.38f),q.Extra>.5f?5.8f:5.06f,1);
            Plate(q.Area==Region.Alps?2:8,-q.Inner-2.6f,6.62f,-1);
        }
        foreach(var (s,t,b) in MajorSigns)if(p.Contains(s))RoadSign(p,s,t,b,1);
        for(int s=p.First;s<p.First+Block;s+=20){
            var q=route.Sample(s);
            if(Route.Depth(Route.Tunnels,s)>-15||Route.Depth(Route.Bridges,s)>0||q.Area==Region.Harbour)continue;
            if(Abs(route.Curve(s))>.0047f && q.Split<.25f)RoadSign(p,s,43,-1,route.Curve(s)<0?-1:1,true);
            if(s%400==0 && q.Split>.9f)RoadSign(p,s,q.Area==Region.Alps?34:33,-1,-1);
            if(s%1000==0 && q.Split>.92f)CallBox(p,q);
        }
    }
    void RoadSign(Piece p,int s,int top,int bottom,int direction,bool curve=false)
    {
        var q=route.Sample(s);
        var m=p.Built;
        float major=top<20?1:0;
        float w=major>0?(q.Area==Region.Village?2.45f:3.8f):curve?.76f:.98f;
        float h=major>0?w*.5f:w;
        float y=(bottom<0?1.84f:2.87f)+major*.33f;
        if(curve)y=1.3f;
        float x=(Max(q.Half,Spur.At(q).Outer)+.67f+major*w*.4f)*direction;
        if(q.Area==Region.Village)x+=.39f*direction;
        var r=q.R*(curve?1:direction);
        var n=q.F*(curve?1:direction);
        var pos=q.P(x,y);
        for(int j=0;j<=major;j++){
            float side=x+(j-.5f)*w*.62f*major;
              m["galva"].Rod(q.P(side,-1.7f),q.P(side,y+h*.37f),major>0?.068f:.042f,0x838688,16,true,-1,.27f);
            p.Near["form"].Box(q.P(side,-.11f),V(.25f,.31f,.29f),0xa4a293,q.Basis,.5f);
              var frame=new Basis(r,q.U,-n);
              var baseAt=q.P(side,y);
              var radius=major>0?.068f:.042f;
              for(int i=-1;i<=1;i+=2){
                  ClipBoard(p,baseAt+q.U*h*(i*.234f),frame,radius,curve?.118f:.113f);
                  if(bottom>=0)ClipBoard(p,baseAt-q.U*(h*.5f+.54f+i*.183f),frame,radius,.105f);
              }
        }
          if(curve)Chevron(p,q,pos-n*.138f,direction);
          else Board(m,top,pos-n*.138f,r*w,q.U*h);
        if(bottom>=0)Board(m,bottom,pos-n*.131f-q.U*(h*.5f+.54f),r*.93f,q.U*.93f);
    }
    void CallBox(Piece p,in Section q)
    {
        var a=q.P(q.Half+.61f);
        p.Built["slab"].Box(a,V(.78f,.21f,1.74f),0xacaba6,q.Basis,2);
        p.Built["enamel"].Box(a+q.U*.98f,V(.31f,1.85f,.25f),0xf17e15,q.Basis);
        Board(p.Near,39,a+q.U*1.64f-q.F*.13f,q.R*.225f,q.U*.215f,false);
        p.Near["black"].Box(a+q.U*1.27f-q.F*.143f,V(.19f,.32f,.048f),0x2d3031,q.Basis);
        for(int j=0;j<7;j++)p.Close["black"].Box(a+q.U*(1.008f-j*.0195f)-q.F*.126f,V(.184f,.012f,.004f),0x242527,q.Basis);
    }
}
