using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
namespace Kammweg;

public sealed partial class Streaming
{
    static bool RestOpen(float s,int side)=>s>21738&&s<22058&&side>0;
    void Sideways(Piece p)
    {
        if(p.First>22400||p.First<18200)return;
        for(int s=p.First;s<p.First+Block;s+=2){
            var q=route.Sample(s);
            var b=route.Sample(s+2);
            var r=Spur.At(q);var t=Spur.At(b);
            if(!r.Active&&!t.Active||r.Number==0||t.Number==0)continue;
            bool shared=Min(r.Depth,t.Depth)<Spur.Nose;
            float inner=shared?q.Half:r.Center-Spur.Width;
            float exit=shared?b.Half:t.Center-Spur.Width;
            float camber=r.Lift;
            var ramp=p.Road["road"];
            int n=6;
            for(int j=0;j<=1;j++){
                var a=j==0?q:b;var l=j==0?r:t;float from=j==0?inner:exit;
                for(int i=0;i<=n;i++){
                    float x=Lerp(from,l.Outer,i/(float)n);
                    int k=ramp.Vert(ContactPatch.Slip(a,x,l.Center,l.Lift),a.U,new(x,a.S),new Color(0,0,0,1),new(l.Center,-l.Outer));
                    if(j*i>0)ramp.Grid(k-n-2,k-n-1,k,k-1);
                }
            }
            Vector3 a0=q.P(inner,camber-.018f),a1=q.P(r.Outer,camber-.018f),b0=b.P(exit,t.Lift-.018f),b1=b.P(t.Outer,t.Lift-.018f);
            var under=p.Built["slab"];
            bool deck=r.Number==1&&Min(r.Depth,t.Depth)>=156;
            if(deck){
                under.Quad(a0-Y*.842f,b0-Y*.842f,b1-Y*.842f,a1-Y*.842f,0x737371,-Y,.972f,3.54f);
                var a=(a1+a0)*.5f-Y*.912f;var last=(b0+b1)*.5f-Y*.912f;
                p.Built["form"].Beam(a,last,4.788f,.59f,0x8d8986,Y,2.4f);
                if(s%36==0||r.Depth==156){
                    var basep=Spur.Position(q,r.Center)-Y*(camber+1.317f);
                    var head=a-Y*.584f;
                    under.Box(head,V(5.788f,.918f,1.8f),0xb8b4ad,q.Basis,1.904f);
                    under.Rod(basep,head,1.174f,0xcac0b9,12,true,1.378f,1.926f);
                    under.Box(basep+Y*1.03f,V(3.83f,.691f,3.107f),0x928f8e,q.Basis,1.58f);
                    p.Built["plain"].Beam(a0+Y*.018f,a1+Y*.018f,.074f,.014f,0x4b4c49,Y);
                }
            }
            foreach(int side in new[]{-1,1}){
                if(side==-1&&shared)continue;
                var start=side<0?a0:a1;var last=side<0?b0:b1;
                Vector3 normal=q.R*side;
                under.Quad(start,last,last-Y*.837f,start-Y*.837f,0xaaa79c,normal,1.295f,.613f);
                if(!deck&&!RestOpen(s,side)){
                    float da=.54f+camber*1.36f,db=.54f+t.Lift*1.36f;
                    float left=side==-1?q.Half:0;
                    var outerA=q.P(Max(left,(side<0?inner:r.Outer)+da*side),-.799f);
                    var outerB=b.P(Max(left,(side<0?exit:t.Outer)+db*side),-.799f);
                    p.Built["meadow"].Quad(start-Y*.28f,last-Y*.28f,outerB,outerA,0x9ca57e,Y,.782f,da/2.731f);
                    if(Min(r.Depth,t.Depth)==154)
                        under.Beam(start-Y*2.86f,last-Y*2.86f,.91f,5.664f,0xc5c0b9,Y,1.48f);
                }
                if(RestOpen(s,side))continue;
                if(r.Depth< -146)continue;
                Vector3 row=start-normal*.197f,tail=last-b.R*(side*.197f);
                var steel=p.Built["rail"];
                if(deck)under.Beam(row+Y*.113f,tail+Y*.113f,.471f,.369f,0xc4bdb4,Y,1.936f);
                if(s%4==0){
                    steel.Box(row+Y*.373f,V(.113f,.953f,.143f),0x737878,q.Basis);
                    p.Near["steel"].Box(row-normal*.081f+Y*.662f,V(.153f,.223f,.172f),0xaeb4b6,q.Basis);
                    if(s%20==0)p.Near["reflector"].Box(row+Y*.68f-normal*.243f,V(.091f,.091f,.03f),0xffebc3,q.Basis);
                }
                for(int j=0;j<2;j++){
                    var a=row+Y*(.579f+j*.14f)-normal*.161f;
                    var u=tail+Y*(.579f+j*.14f)-b.R*(side*.161f);
                    steel.Beam(a,u,.102f,.136f,j==0?0x858784u:0xa1a3a0u, V(0,.965f,0)+normal*.21f);
                }
            }
            if(r.Depth==Spur.Nose){
                float x=(q.Half+r.Center-Spur.Width)*.5f;
                var center=q.P(x,.01f);
                var dark=p.Built["black"];
                var face=q.P(x,.47f,-1.59f);
                var galva=p.Built["galva"];
                dark.Round(center+q.U*.479f,V(.958f,.711f,3.943f),.099f,0x423e33,2,q.Basis);
                for(int j=0;j<8;j++){
                    float z=j*.451f-1.42f;
                    for(int sign=-1;sign<=1;sign+=2){
                        galva.Box(q.P(x+sign*.471f,.466f,z),V(.137f,.651f,.246f),0xaaaca7,q.Basis);
                        p.Near["iron"].Box(q.P(x+sign*.483f,.465f,z-.173f),V(.068f,.529f,.182f),0x777979,q.Basis);
                    }
                }
                for(int sign=-1;sign<=1;sign+=2){
                    for(int j=0;j<2;j++){
                        var c=face+q.U*(j*.31f)-q.F*.409f;
                        p.Built["reflector"].Beam(c,c+q.R*(sign*.504f)-q.U*.267f,.014f,.157f,0xffcb22,q.U);
                    }
                }
                var head=center+q.U*1.68f;
                galva.Box(head-q.U*.53f,V(.117f,1.712f,.105f),0x6a716c,q.Basis);
                galva.Box(head,V(.827f,1.261f,.083f),0xb9b7ac,q.Basis);
                for(int j=0;j<2;j++)for(int sign=-1;sign<=1;sign+=2){
                    var c=head+q.U*(.423f-j*.58f)-q.F*.074f;
                    p.Built["reflector"].Beam(c,c+q.R*(sign*.397f)-q.U*.339f,.027f,.243f,0xbb3227,q.U);
                }
            }
        }
        foreach(var turn in Route.Interchanges){
            foreach(int side in new[]{-1,1}){
                int station=side==1?turn.A+91:turn.B-138;
                if(!p.Contains(station))continue;
                var q=route.Sample(station);var r=Spur.At(q);
                var angle=Frame(Flat(q.F+q.R*side*.17f).Normalized(),Y);
                var pos=q.P(r.Outer+.849f,r.Lift);
                Board(p.Built,turn.Id==0?23:22,pos+Y*2.167f,angle.X*.94f,Y*.94f);
                p.Built["steel"].Rod(pos-Y*1.431f,pos+Y*2.41f,.046f,0x92999b,9);
            }
        }
    }
}
