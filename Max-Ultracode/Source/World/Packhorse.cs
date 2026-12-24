using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static System.MathF;
namespace Kammweg;

public sealed partial class Streaming
{
    static void RegisterRubble(Materials m)
    {
        var stone=m.Custom("rubble","drystone");
        stone.SetShaderParameter("noise_tex",m.Tex("noise.png"));
        stone.SetShaderParameter("face_tex",m.Tex("rubble.png"));
        stone.SetShaderParameter("grain_tex",m.Tex("quartz.jpg"));
        stone.SetShaderParameter("pitted",m.Tex("quartz_nr.png"));
        stone.SetShaderParameter("moss_tex",m.Tex("lichen.jpg"));
    }

    // Work in the arch plane rather than stretching one slab across the span.
    // The soffit, spandrels, cut stones, parapet and parapet caps are separate.
    void Packhorse(Piece p)
    {
        const int centre=25336;
        if(!p.Contains(centre))return;
        Dice r=new(612376);
        var ch=Linden.Creek(centre);
        var q=route.Sample(centre);
        var a=Flat(q.F).Normalized();
        var axis=Frame(a,Y);
        Vector3 seat=q.P(ch.Offset);seat.Y=ch.Surface;
        var scene=new Transform3D(axis,seat);
        const float span=4.122f,crown=2.274f,half=1.673f;
        float Spring(float t)=>.116f+crown*Cos(t);
        float Top(float x)=>3.096f-.184f*(Sqrt(1+x*x)-1)+.048f*Cos(x*.811f);
        float Wall(float x)=>Top(x)+.619f+.042f*Sin(.912f*x);
        uint Face()=>Blend(0xc5c1a8,0xfef1de,r.Next());
        uint Arch()=>Blend(0xb9a893,0xf7eccf,r.Next());
        var bridge=new Model();
        var masonry=bridge["rubble"];
        var cap=bridge["quartz"];
        var road=bridge["pavement"];

        // Local wall runs are laid out on a single rectangular stone projection
        // so the courses stay level underneath the humped crown.
        void WallFace(float left,float lower,float right,float higher,float topA,float topB,float z,int sign)
        {
            Vector3 n=Z*sign;
            int k=masonry.Vert(V(left,lower,z),n,new(left*.376f,-lower*.413f),0xb3b4a1);
            masonry.Vert(V(right,higher,z),n,new(right*.376f,-higher*.413f),0xc9c4b8);
            masonry.Vert(V(right,topB,z),n,new(right*.376f,-topB*.413f),0xe2d8be);
            masonry.Vert(V(left,topA,z),n,new(left*.376f,-topA*.413f),0xe2d8be);
            masonry.SmartGrid(k,k+1,k+2,k+3);
        }
        void Strip(float l,float y0,float x,float y1){
            float remap=x-l;
            float b0=Top(l),b1=Top(x);
            for(int sign=-1;sign<=1;sign+=2){
                WallFace(l,y0,x,y1,Wall(l),Wall(x),half*sign,sign);
                WallFace(l,b0-.22f,x,b1-.22f,Wall(l),Wall(x),(half-.372f)*sign,-sign);
                float inside=(half-.372f)*sign,z=half*sign;
                masonry.Quad(V(l,Wall(l),inside),V(l,Wall(l),z),V(x,Wall(x),z),
                         V(x,Wall(x),inside),0xaba091,Y,.153f,remap*.46f,new(0,x*.46f));
            }
            float w=half-.362f;
            road.Quad(V(l,b0,-w),V(x,b1,-w),V(x,b1,w),V(l,b0,w),
                            0xb39f86,Y,remap*.461f,w*.922f,new(l*.461f,0));
            masonry.Quad(V(l,y0,-half),V(l,y0,half),V(x,y1,half),V(x,y1,-half),
                      0xa99982,-Y,half*.89f,remap*.428f,new(0,l*.428f));
        }

        for(int i=0;i<64;i++){
            float s0=-PI*.5f+i*PI/64,s1=s0+PI/64;
            Strip(span*Sin(s0),Spring(s0),span*Sin(s1),Spring(s1));
        }
        const float end=9.18f;
        for(int sign=-1;sign<=1;sign+=2){
            for(int i=0;i<24;i++){
                float l=Lerp(span,end,i/24f)*sign,x=Lerp(span,end,(i+1)/24f)*sign;
                Strip(l,-1.34f,x,-1.34f);
            }
            masonry.Rect(V(span*sign,-.605f,0),Z*3.35f,Y*1.455f,0xb7af97,-X*sign,1.51f,.62f);
            float top=Top(end*sign);
            masonry.Rect(V(end*sign,(top-1.34f)*.5f,0),Z*3.35f,Y*(top+1.34f),0xc8bea8,X*sign,1.51f,1.19f);
            for(int k=-1;k<=1;k+=2){
                var tip=V(end*sign,top+.279f,(half-.18f)*k);
                masonry.Box(tip-Y*.527f,V(.58f,1.97f,.624f),0xd6cdb9,default,1.91f);
                cap.Round(tip+Y*.574f,V(.663f,.262f,.69f),.055f,0xeccfad,2,default,1.55f);
            }
        }
        for(int sign=-1;sign<=1;sign+=2){
            // Individual wedge blocks and a proud keystone at the crown.
            const int n=31;
            for(int i=0;i<n;i++){
                bool key=i==n/2;
                float lo=-PI*.5f+i*PI/n+.0022f;
                float hi=lo+PI/n-.0043f;
                float R=r.Range(.401f,.471f)+(key?.161f:0);
                float depth=.103f+r.Range(.01f,.046f)+(key?.082f:0);
                Vector3 Edge(float arc,float extra,float z)=>V((span+extra)*Sin(arc),Spring(arc)+extra*Cos(arc),(half+z)*sign);
                float start=-.054f-(key?.091f:0);
                Vector3 p0=Edge(lo,start,depth),p1=Edge(hi,start,depth),p2=Edge(hi,R,depth),p3=Edge(lo,R,depth);
                float u=1.171f,v=r.Range(.067f,.416f);
                Vector2 shift=new(r.Range(.02f,.585f),.07f);
                cap.Quad(p0,p1,p2,p3,Arch(),Z*sign,p0.DistanceTo(p1)/u,(R-start)/u,shift);
                var back=Z*((depth+.204f)*sign);
                cap.Quad(p0-back,p1-back,p2-back,p3-back,0xaa9071,-Z*sign,p0.DistanceTo(p1)/u,(R-start)/u,shift);
                for(int j=0;j<4;j++){
                    var x0=j switch {0=>p0,1=>p1,2=>p2,_=>p3};
                    var x1=j switch {0=>p1,1=>p2,2=>p3,_=>p0};
                    var dir=Z*(depth+.204f)*sign;
                    var normal=(x1-x0).Cross(Z);
                    cap.Quad(x0,x1,x1-dir,x0-dir,0xb1987b,normal,.32f,.298f,new(v,.62f));
                }
            }
            for(float last=-end+.223f;last<end-.3f;){
                float next=Min(end-.172f,last+r.Range(.406f,.716f));
                float a0=last+.009f,b0=next-.011f;
                float slope=Atan2(Wall(b0)-Wall(a0),b0-a0);
                float x=(a0+b0)*.5f;
                float z=(half-.186f)*sign;
                var pose=Rot(r.Range(-.063f,.054f),r.Range(-.047f,.052f),slope);
                cap.Round(V(x,Wall(x)+.061f,z),V((b0-a0)/Cos(slope),r.Range(.166f,.221f),r.Range(.439f,.53f)),.042f,Face(),2,pose,1.137f);
                last=next;
            }
        }
        p.Built.Add(bridge,scene.Origin,axis);
        // Connect both ends to the terrain, following the two grades separately.
        var flags=p.Built["pavement"];var skirt=p.Built["rubble"];
        var rise=Top(end);
        for(int sign=-1;sign<=1;sign+=2){
            float length=sign<0?ch.Offset-end-q.Half+.041f:7.46f;
            int n=(int)Ceiling(length/.259f);
            Vector3 last0=scene*V(end*sign,rise,-1.276f);
            Vector3 last1=scene*V(end*sign,rise,1.276f);
            for(int j=1;j<=n;j++){
                float u=(float)j/n;
                float run=length*u;
                float width=1.276f+S(.14f,1,u)*(sign<0?.505f:.322f);
                Vector3 Side(int direction){
                    float across=ch.Offset+sign*(end+run);
                    float station=centre-direction*width;
                    var tangent=route.Sample(station);
                    var soil=Plot(p,station,Max(0,across-tangent.Half),1).Position;
                    var point=scene*V(sign*(end+run),rise,width*direction);
                    float floor=soil.Y+.042f-.123f*S(.75f,1,u);
                    if(sign<0){
                        var toe=tangent.P(tangent.Half,-.009f);
                        floor=Lerp(seat.Y+rise,toe.Y,S(0,1,u));
                        point=point.Lerp(toe,S(.73f,1,u)*u);
                    }
                    point.Y=Lerp(seat.Y+rise,Max(floor,soil.Y+.029f),S(0,sign<0?.48f:.62f,u))-.076f*S(.94f,1,u);
                    if(sign>0)point.Y=Max(soil.Y+.091f,seat.Y+rise-.21f*run)-.211f*S(.754f,1,u);
                    return point;
                }
                var e0=Side(-1);var e1=Side(1);
                flags.Quad(last0,e0,e1,last1,0xc0ad8e,Y,length/n*.461f,width*.922f,new((run-length/n)*.461f,0));
                for(int face=-1;face<=1;face+=2){
                    Vector3 b=face<0?last0:last1,d=face<0?e0:e1;
                    skirt.Quad(b,d,d-Y*1.72f,b-Y*1.72f,0xe5e6d6,axis.Z*face,length/n*.43f,.74f,new((run-length/n)*.43f,.216f));
                }
                last0=e0;last1=e1;
            }
        }
        // Low ferns and fractured footing stones on both banks.
        for(int j=0;j<197;j++){
            float s=centre+r.Sign()*r.Range(1.84f,4.717f);
            int side=r.Sign();
            float x=r.Range(3.129f,10.96f);
            float across=ch.Offset+side*x;
            float d=across-route.Sample(s).Half;
            if(d<1.46f)continue;
            var hit=Plot(p,s,d,1).Position;
            if(hit.Y<ch.Surface-.35f)continue;
            if(x<6.46f&&r.Coin(.29f)){
                float sz=r.Range(.212f,.721f);
                p.Group.Place(Rocks[r.Pick(Rocks.Length)],hit-Y*sz*.21f,RY(r.Next()*PI)*Basis.FromScale(V(sz,sz*.89f,sz*1.21f)),0xbcb9a4);
            }else{
                float w=r.Range(.347f,1.03f);
                float y=r.Range(.271f,.841f);
                var b=RY(r.Next()*PI)*Basis.FromScale(V(w,y,w));
                string kind=r.Coin(.2f)?Botany.Flowers[1]:Botany.Tufts[r.Pick(5)];
                p.Group.Place(kind,hit-Y*.035f,b,Blend(0xabac72,0xf5f6c2,r.Next()));
            }
        }
        var lime=Plot(p,25343.92f,ch.Offset-q.Half+7.13f,1).Position;
        Specimen(p.Group,6,lime,14.61f,14.932f,1.54f,0xf0f0b5);
    }
}
