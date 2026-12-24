using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    static bool GapForSlip(float s)
    {
        return Spur.Mouth(s);
    }
    static bool RailAt(float s,bool divider,int sign)
    {
        if(Route.Depth(Route.Tunnels,s)>-2)return false;
        if(divider)return Route.Divide(s)>.76f;
        if(sign>0&&GapForSlip(s))return false;
        if(Route.Depth(Route.Bridges,s)>-20)return true;
        if(Route.Depth(Route.Streets,s)>-22||s>12360&&s<16180)return false;
        if(s>23300&&s<28200)return s>23950&&s<24120||s>26040&&s<26280||s>27520&&s<27720;
        if(s>=3774&&s<=3906)return false;
        if(s>3480&&s<6730)return (s%1340>330||sign<0)&&s%2060>210;
        return true;
    }
    static float RailX(in Section q,int sign,bool middle)=>sign*(middle?.27f+.22f*q.Extra:q.Half-.245f);
    static void Barrier(Piece p,Section a,Section b,int sign,bool median,bool reveal,bool closing)
    {
        float x=RailX(a,sign,median),u=RailX(b,sign,median);
        int face=sign*(median?1:-1);
        Vector3 outside=a.R*face;
        ReadOnlySpan<(float w,float h)> profile=[(-.071f,.826f),(-.012f,.787f),(.0f,.759f),(-.011f,.735f),
            (-.079f,.676f),(-.079f,.642f),(-.011f,.582f),(.0f,.553f),(-.01f,.528f),(-.07f,.494f)];
        bool bends=Math.Abs(a.S-Route.Impact)<34;
        var strip=p.Built[bends?"zincbend":"zinc"];
        float phase=a.S%64;
        const float fall=0,last=0;
        uint tint=Blend(0x767d7b,0x959b99,Hash((int)(a.S/4)));
        Span<Vector2> slopes=stackalloc Vector2[profile.Length];
        for(int i=1;i<profile.Length;i++)
            slopes[i]=new Vector2(profile[i-1].h-profile[i].h,profile[i].w-profile[i-1].w).Normalized();
        Vector3 Radius(Section q,Vector2 c)=>q.R*(c.X*face)+q.U*c.Y;
        for(int i=1;i<profile.Length;i++){
            var (ds,y)=profile[i-1];var (d2,y2)=profile[i];
            // Roll-formed bend with a little flat between bends. The normals
            // turn through each crest and carry sunlight down the length of the rail.
            Vector2 s0=i==1?slopes[i]:slopes[i].Lerp(slopes[i-1],.369f).Normalized();
            Vector2 s1=i==profile.Length-1?slopes[i]:slopes[i].Lerp(slopes[i+1],.369f).Normalized();
            int start=strip.Vert(a.P(x+face*ds,y-fall),Radius(a,s0),new(phase,.826f-y),tint);
            strip.Vert(b.P(u+face*ds,y-last),Radius(b,s0),new(phase+2,.826f-y),tint);
            strip.Vert(b.P(u+face*d2,y2-last),Radius(b,s1),new(phase+2,.826f-y2),tint);
            strip.Vert(a.P(x+face*d2,y2-fall),Radius(a,s1),new(phase,.826f-y2),tint);
            strip.SmartGrid(start,start+1,start+2,start+3);
            // The reverse is an inward offset of the rolled steel, not a
            // closing plane. Use the same offset at every shared edge, even
            // where the shading normals split sharply across the fold.
            const float thick=.0043f;
            Vector3 Behind(Section q,float sx,float w,float h,Vector2 c)=>
                q.P(sx+face*(w-thick),h-thick*c.Y);
            Vector2 v0=i==1?slopes[i]:(slopes[i]+slopes[i-1]).Normalized();
            Vector2 v1=i==profile.Length-1?slopes[i]:(slopes[i]+slopes[i+1]).Normalized();
            var aa=Behind(a,x,ds,y,v0);var ab=Behind(b,u,ds,y,v0);
            var bb=Behind(b,u,d2,y2,v1);var ba=Behind(a,x,d2,y2,v1);
            uint backshade=Tint(tint,.928f);
            int k=strip.Vert(aa,-Radius(a,s0),new(phase,.826f-y),backshade);
            strip.Vert(ab,-Radius(b,s0),new(phase+2,.826f-y),backshade);
            strip.Vert(bb,-Radius(b,s1),new(phase+2,.826f-y2),backshade);
            strip.Vert(ba,-Radius(a,s1),new(phase,.826f-y2),backshade);
            strip.SmartGrid(k,k+1,k+2,k+3);
            // Hemmed upper lip and lower drip edge, folded towards the post.
            if(i==1||i==profile.Length-1){
                bool top=i==1;
                float z=top?.826f:.494f;
                float signEdge=top?1:-1;
                var ra=top?aa:ba;var rb=top?ab:bb;
                var sa=strip.Points[start+(top?0:3)];var sb=strip.Points[start+(top?1:2)];
                var a1=sa-outside*.014f+a.U*(signEdge*.0016f);
                var b1=sb-b.R*(face*.014f)+b.U*(signEdge*.0016f);
                var a2=a1-outside*.002f-a.U*(signEdge*.006f);
                var b2=b1-b.R*(face*.002f)-b.U*(signEdge*.006f);
                strip.Quad(sa,sb,b1,a1,tint,a.U*signEdge,2,.014f,new(phase,.826f-z));
                strip.Quad(a1,b1,b2,a2,backshade,-outside,2,.006f,new(phase,.826f-z));
                strip.Quad(a2,b2,rb,ra,backshade,-a.U*signEdge,2,.014f,new(phase,.826f-z));
            }
            if((int)a.S%4==0&&!reveal&&!bends){
                var pos=a.P(x+face*ds,y,.132f);
                var other=a.P(x+face*d2,y2,.132f);
                p.Near["zinc"].Quad(pos+outside*.003f,other+outside*.003f,other-outside*.004f,pos-outside*.004f,0x835d3c,
                    a.F,y-y2,.007f,new(phase+.132f,.826f-y));
            }
        }
        if((int)a.S%4==0&&!reveal){
            float along=x-face*.168f;
            var postFrame=a.Basis*(face<0?RY(PI):Basis.Identity);
            var centre=a.P(along,0);
            if(bends)Stake(p,centre,postFrame);else{
            p.Group.Place("anchor",centre,postFrame,Tint(White,.81f+Hash((int)a.S+319)*.19f));
            p.Group.Place("anchor_nuts",centre,postFrame);
            for(int t=-1;t<=1;t+=2)for(int j=-1;j<=1;j+=2){
                var pos=a.P(x-face*.046f,.660f+.05f*t,.092f*j);
                p.Close["iron"].Rod(pos-outside*.015f,pos+outside*.012f,.026f,0x695343,13);
                p.Close["galva"].Rod(pos+outside*.01f,pos+outside*.016f,.0215f,0x8c8d89,12);
                p.Close["steel"].Rod(pos+outside*.015f,pos+outside*.028f,.016f,0x979998,6);
            }
            if((int)a.S%20==0){
                Vector3 point=a.P(x+face*.033f,.659f);
                var frame=a.Basis*RY(.213f*face*sign);
                var steel=p.Near["galva"];
                steel.Box(point-outside*.072f,V(.117f,.031f,.036f),0x6a6561,a.Basis);
                steel.Box(point,V(.115f,.102f,.032f),0x777977,frame);
                var dir=frame.Z*sign;
                p.Near["reflector"].Rect(point+dir*.018f,frame.X*.097f,frame.Y*.083f,median?0xf78e24u:0xfff9e3u,dir);
                p.Close["iron"].Box(point-outside*.067f,V(.027f,.063f,.09f),0x645951,a.Basis);
                p.Close["steel"].Rod(point+dir*.024f-outside*.046f,point+dir*.029f-outside*.046f,.008f,0x535454,8);
            }
            }
        }
        if(reveal)Nose(p,a,x,face,-1,profile);
        if(closing)Nose(p,b,u,face,1,profile);
    }
    // A post which can lean: steel in the program of the rail, without the small fittings.
    static readonly Lazy<Surface> leaning=new(()=>{
        var s=new Surface();
        s.Round(V(0,.044f,0),V(.257f,.031f,.309f),.004f,0x959995,1);
        s.Box(V(.067f,.419f,0),V(.012f,.724f,.126f),0x969b9a);
        for(int i=-1;i<=1;i+=2){
            s.Box(V(.001f,.419f,.067f*i),V(.145f,.724f,.012f),0x8c9394);
            s.Box(V(-.066f,.419f,.053f*i),V(.011f,.724f,.027f),0x747a7b);
        }
        s.Box(V(.088f,.674f,0),V(.05f,.172f,.111f),0x797e7a);
        s.Round(V(.080f,.659f,0),V(.019f,.241f,.263f),.006f,0x959b99,1);
        for(int k=0;k<s.Count;k++){
            s.Tex[k]=new(1.2f+.5f*s.Tex[k].X,.09f+.14f*s.Tex[k].Y);
            s.Data[k]=new(1+Math.Clamp(s.Points[k].Y/.66f,0,1.3f),0);
        }
        return s;
    });
    static void Stake(Piece p,Vector3 centre,Basis frame)
    {
        p.Built["zincbend"].Append(leaning.Value,new(frame,centre),Colors.White);
        p.Built["form"].Round(centre-frame.Y*.045f,V(.317f,.147f,.368f),.012f,0xaeaca1,1,frame,1.2f);
    }
    static void Delineator(Piece p,Section q,int side)
    {
        float x=side*(q.Half+.194f);
        var parts=p.Built["markerpost"];
        var b=q.Basis;
        float angle=Hash((int)q.S*side)*.074f-.037f;
        Vector3 P(float dx,float y,float z)=>q.P(x+dx+angle*y,y,-z);
        int start=parts.Count;
        void Collar(float bottom,float top,float r,float a,float c,uint colour,float width)
        {
            float cut=.008f;
            parts.Plate([P(-r,bottom-a,-width),P(r,bottom+a,-width),
                P(r,top+c-cut,-width),P(r-cut,top+c,-width),
                P(-r+cut,top-c,-width),P(-r,top-c-cut,-width)],b.Z*(width*2),colour);
        }
        float k=.034f*side;
        Collar(-.246f,1.123f,.071f,0,k*.73f,0xdbdad1,.053f);
        Collar(.723f,1.037f,.073f,k,k,0x20201f,.056f);
        Collar(1.114f,1.147f,.073f,k*.73f,k*.73f,0xcccac4,.056f);
        var base0=P(0,.026f,0);
        parts.Box(base0,V(.174f,.189f,.161f),0x444646,b);
        parts.Box(base0+q.U*.07f,V(.181f,.031f,.17f),0x504f4a,b);
        for(int n=start;n<parts.Count;n++)parts.Data[n]=new((parts.Points[n]-base0).Dot(q.U),Hash((int)q.S*side));
        var edge=p.Near["black"];
        var bead=p.Near["reflector"];
        foreach(int sign in new[]{-1,1}){
            var n=b.Z*sign;
            if(side==sign){
                Vector3 at=P(0,.878f,.062f*sign);
                edge.Box(at,V(.101f,.20f,.018f),0x2b2c2f,b);
                bead.Rect(at+n*.011f,b.X*.081f,q.U*.174f,0xfff3d9,n);
                p.Close["galva"].Box(at+n*.0089f,V(.09f,.179f,.002f),0x6d6c6a,b);
            }else{
                for(int t=-1;t<=1;t+=2){
                    Vector3 at=P(0,.884f+.061f*t,.064f*sign);
                    edge.Rod(at-n*.009f,at+n*.003f,.041f,0x343233,9);
                    bead.Disk(at+n*.0046f,n,.034f,0xffdfae,10);
                }
            }
            for(int t=-1;t<=1;t+=2){
                var head=P(.041f*side*t,.736f+.287f*(t+1)*.5f,.054f*sign);
                p.Close["galva"].Rod(head,head+n*.007f,.007f,0x56595c,6);
            }
            p.Near["black"].Rect(P(0,.632f,.0545f*sign),b.X*.062f,q.U*.013f,0x363736,n);
        }
    }
    void Rails(Piece p)
    {
        for(int s=p.First;s<p.First+Block;s+=2){
            var a=route.Sample(s);var b=route.Sample(s+2);
            for(int sign=-1;sign<=1;sign+=2){
                for(int j=0;j<2;j++){
                    bool mid=j!=0;
                    if(!RailAt(s+1,mid,sign))continue;
                    float before=Route.Mod(s-1),after=Route.Mod(s+3);
                    bool reveal=!RailAt(before,mid,sign),closing=!RailAt(after,mid,sign);
                    if(mid&&Precast(s+1)){
                        if(sign>0)Median(p,a,b,s,reveal||!Precast(before),closing||!Precast(after));
                    }else Barrier(p,a,b,sign,mid,reveal,closing);
                }
                if(s%50==0&&Route.Depth(Route.Tunnels,s)<-12&&a.Area!=Region.Harbour&&Route.Depth(Route.Streets,s)<0&&!GapForSlip(s)
                    &&RailAt(Route.Mod(s-2),false,sign)==RailAt(Route.Mod(s+2),false,sign))Delineator(p,a,sign);
            }
        }
    }
}
