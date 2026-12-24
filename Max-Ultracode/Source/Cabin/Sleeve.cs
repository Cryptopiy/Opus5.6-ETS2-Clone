using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    // Cloth coordinates are circumferential millimetres and distance up
    // the forearm. The cuff and folded seam follow the same displaced form.
    float CuffDepth(int side)=>side<0&&!classic?.052f:classic?.005f:.011f;
    void Articulation(Model hand,int side)
    {
        Model m=new();
        var skin=m["tpe"];
        float reach=CuffDepth(side);
        uint wrist=luxury?0x885237u:classic?0x25231fu:0x83533cu;
        // Keep the hand, wrist and bracelet on one transform. The jacket
        // is the loose part, with a folded return concealing the seam.
        skin.Lathe(default,Z,[(-.007f,.028f),(-.0038f,.0317f),(.003f,.03255f),(.026f,.03266f),
            (.036f,.033f),(.051f,.0338f),(.077f,.0286f)],wrist,64);
        for(int i=0;i<skin.Count;i++){
            var p=skin.Points[i];p.Y*=.801f;
            float t=Atan2(p.Y,p.X);
            float ridge=.00041f*Sin(t*8.01f+69*p.Z)+.00031f*Sin(t*3-65*p.Z);
            p.Z=Min(reach+.019f,p.Z);
            skin.Points[i]=p+skin.Normals[i]*ridge;
        }
        if(side<0&&!classic)Wristwatch(m);
        var xf=Bend(side);
        hand.Add(m,xf);
    }
    static Transform3D Bend(int side)=>new(Frame(-Handed(ArmLine,side),Handed(Dorsal,side)),Handed(Carpus,side));
    Model Sleeve(int side)
    {
        Model work=new();
        float start=0;
        // A dark jersey with a rib cuff, an olive field jacket or pale linen, as on the reference photographs.
        var cloth=work[luxury||classic?"canvas":"suit"];
        var silk=work["suit"];
        uint ground=classic?0x625d45u:luxury?0xc0ad95u:0x23252bu;
        uint thread=classic?0x4b4734u:luxury?0xd4bb92u:0x17181cu;
        float seamAngle=1.57f+side*(classic?.49f:luxury?.34f:.76f);
        float btm=luxury?.061f:classic?.069f:.049f;
        float phase=side<0?1.32f:-.3f;
        Vector3 Pos(float a,float z,float ext=0)
        {
            float d=z-btm;
            float t=S(-.012f,.093f,d);
            float fore=S(.032f,.251f,d);
            float width=.0392f+.018f*t+.008f*fore+.0085f*S(.28f,.418f,z);
            float cb=Sin(phase+z*13+3*a);
            float creases=0;
            for(int i=0;i<6;i++){
                float angle=(i*2.52f+phase)+.47f*Sin(5*a+2*i);
                float point=.021f+i*.052f+.019f*Cos(a+angle)+.008f*Sin(3*a-phase+i);
                float ridge=Bell(d-point,.0144f);
                float tuck=Bell(d-point+.0154f,.0109f);
                creases+=(.0031f+.0037f*(1+Sin(2*a+angle))*.5f)*(ridge-.864f*tuck);
            }
            creases+=.0013f*Sin(a*5+5*z)+.00102f*Sin(a*13-8*z+.2f*cb);
            creases+=.0015f*Cos(a*7-z*11)*Bell(d-.044f,.054f);
            float cuff=1-S(-.008f,.009f,d);
            float root=Bell(d,.0042f);
            float lip=Bell(z-.003f,.0029f);
            float attach=S(.0f,.031f,d);
            float border=.00313f*root+.00198f*lip;
            float seam=Rad(a-seamAngle-.097f*Sin(phase+z*8));
            float piping=(.00177f*Bell(seam,.104f)-.00117f*Bell(seam-.138f,.054f))*attach;
            float r0=width+ext+border+piping;
            float radial=r0+(1-cuff)*creases+.00083f*cb+.0015f*Sin(2*a+phase)*t;
            float ww=radial-.0032f*Sin(a)*S(.147f,.31f,d);
            float hh=radial-.0069f+.0053f*t;
            if(!luxury&&!classic&&z<=btm-.002f){
                ww-=.00135f;hh-=.00169f;
            }
            float stop=start+z+.0025f*Sin(a*3+phase)+.00113f*Sin(a+19*z);
            return V(ww*Cos(a),hh*Sin(a),stop);
        }
        Vector3 Normal(float a,float z)
        {
            return (Pos(a+.002f,z)-Pos(a-.002f,z)).Cross(Pos(a,z+.00041f)-Pos(a,z-.00041f)).Normalized();
        }
        const int seg=76;
        // Rolled hem, gathered fabric at the wrist, flaring forearm.
        for(int j=0;j<=141;j++){
            float z=j<38?j*btm/38:j<117?btm+.00286f*(j-38):btm+.22594f+.00916f*(j-117);
            for(int i=0;i<=seg;i++){
                float a=Tau*i/seg;
                float inset=j==0?.0126f:j==1?.0019f:0;
                var p=Pos(a,z,-inset);var n=Normal(a,z);
                if(j<=1)n=n.Lerp(-Z,j==0?.964f:.61f).Normalized();
                uint rgb=Tint(ground,j==0?.46f:!luxury&&!classic&&z<btm?.795f:1f);
                int ix=cloth.Vert(p,n,new(a*.049f,z),rgb,new(1,0));
                if(i*j>0)cloth.SmartGrid(ix-seg-2,ix-1,ix,ix-seg-1);
            }
        }
        void Hem(float z,float r,uint col){
            var loop=new Vector3[seg];
            for(int k=0;k<seg;k++)loop[k]=Pos(Tau*k/seg,z,.00046f);
            Seam(silk,loop,.00381f,r,col);
        }
        if(!luxury&&!classic){
            // Rib knit on the driver facing side of the elastic.
            for(int j=0;j<93;j++){
                float a=Tau*j/93;
                Vector3[] cord=new Vector3[9];
                for(int i=0;i<cord.Length;i++)cord[i]=Pos(a,.003f+(btm-.007f)*i/8,.000033f);
                silk.Tube(cord,.000692f,0x24262c,5);
            }
            Hem(btm-.001f,.00051f,thread);
        }else{
            Hem(.005f,.000477f,thread);
            Hem(.0084f,.000415f,thread);
            Hem(btm,.000536f,thread);
            Hem(btm-.0036f,.000433f,thread);
            // Fastening strap and snap. The wrap is fitted to the arm section.
            for(int i=0;i<=44;i++){
                float a=-.329f+i*.047f,corner=S(39,44,i);
                for(int j=0;j<=7;j++){
                    float y=btm*(.246f+j*.0719f)+corner*(3.5f-j)*.00124f;
                    var p=Pos(a,y,.00279f);
                    int ix=cloth.Vert(p,Normal(a,y),new(a*.041f,y),ground,new(1,0));
                    if(i*j>0)cloth.SmartGrid(ix-9,ix-1,ix,ix-8);
                }
            }
            for(int j=0;j<2;j++){
                Vector3[] edge=new Vector3[45];
                for(int i=0;i<45;i++)
                    edge[i]=Pos(-.329f+i*.047f,btm*(.246f+.5033f*j)+S(39,44,i)*(.00434f-.00868f*j),.00158f);
                cloth.Tube(edge,.00162f,Tint(ground,.884f),7);
                for(int i=1;i<45;i++){
                    var a=edge[i-1]+V(0,.00173f,j==0?.0029f:-.0029f);
                    var b=edge[i]+V(0,.00173f,j==0?.0029f:-.0029f);
                    if((i&1)==1)silk.Rod(a,b,.000526f,thread,5,false);
                }
            }
            Vector3 p0=Pos(1.364f,btm*.51f,.00325f);
            var dir=Normal(1.364f,btm*.51f);
            work["machined"].Lathe(p0,dir,[(-.002f,.0083f),(.001f,.00856f),(.002f,.00782f),
                (.0022f,.00714f),(.0017f,.00645f),(.0026f,.0047f),(.0031f,.00007f)],
                classic?0xaa987au:0xa58961u,35);
        }
        for(int j=0;j<2;j++){
            Vector3 last=default;
            for(int i=0;i<78;i++){
                float z=btm+.00334f+i*.0048f;
                float a=seamAngle+.097f*Sin(phase+z*8)+(.062f-.123f*j);
                var p=Pos(a,z,.00052f);
                if(i>0)silk.Rod(last.Lerp(p,.18f),p,.00048f,thread,5,false);
                last=p;
            }
        }
        return work;
    }
}
