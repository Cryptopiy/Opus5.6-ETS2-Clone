using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public static partial class Botany
{
    static Model Tuft(int kind)
    {
        Model kit=new();
        Dice r=new(14478+kind);
        var blade=kit["culms"];
        bool fine=kind>=3;
        int n=fine?28:kind==1?28:21;
        for(int j=0;j<n;j++){
            var yaw=r.Range(-PI,PI);
            var outwards=Heading(yaw);var cross=outwards.Cross(Y).Normalized();
            float t=Sqrt(r.Next());
            var foot=outwards*(t*(fine?.297f:.237f))-Y*.079f;
            float w=r.Range(.00278f,.00661f)*(kind==1?.918f:1);
            float h=r.Range(.28f,.86f)*(1.12f-.347f*t)+(j%8==0?.23f:0);
            float bow=r.Range(.13f,.623f)*h;
            if(fine){
                h*=1.24f;
                bow*=.48f;
                w*=.61f;
            }
            Vector3 nrm=(outwards*.617f+Y*.811f).Normalized();
            Vector3 side=cross.Rotated(Y,r.Range(-1,1))*w;
            uint green=kind==0?Blend(0x677535,0xcebb61,r.Next()):kind==1?Blend(0xb38245,0xf5c77a,r.Next()):Blend(0x435f30,0x939d40,r.Next());
            if(fine)green=kind==3?Blend(0x5b6528,0xabad52,r.Next()):
                kind==4?Blend(0x52632b,0x9ca24a,r.Next()):Blend(0x7d803b,0xd4b267,r.Next());
            bool head=j%(fine?13:8)==0;
            float sag=head?0:h*(.04f+.339f*Hash(j*11+kind*151));
            var flick=side.Rotated(Y,Sin(j*17f)*.723f);
            float turn=Sin(j*327.13f)*.837f;
            float lean=Sin(j*8.331f+kind)*.142f;
            var top=foot+outwards*bow+Y*(h-sag);
            int steps=fine?4:5;
            for(int q=0;q<steps;q++){
                float s=q/(float)steps;
                var point=foot+Y*((1.246f-.246f*s)*h*s-sag*s*s*s)+
                    outwards*bow*(.073f+.927f*s)*s+cross*lean*bow*s*(1-s);
                var flap=side.Rotated(Y,turn*s)*(1-.861f*s*s);
                var shade=nrm.Lerp(Y,.31f*s).Normalized();
                int a=blade.Vert(point-flap,shade,new(0,s),Tint(green,.926f));
                blade.Vert(point+flap,shade,new(1,s),green);
                if(q>0)blade.Grid(a-2,a-1,a+1,a);
            }
            int high=blade.Vert(top,nrm.Lerp(Y,.25f),new(.5f,1),Blend(green,0xccad61,.15f));
            blade.Tri(high-2,high-1,high);
            if(head){
                var tip=top+outwards*bow*.381f+Y*.131f;
                uint grain=fine?Blend(0xa58c65,0xc0ad66,r.Next()):Blend(0xd0a763,0xefd294,r.Next());
                for(int q=0;q<4;q++){
                    var ear=top.Lerp(tip,q*.227f);
                    var lateral=flick*(q%2==1?-1.167f:1.167f);
                    int k=blade.Vert(ear,nrm,new(.5f,1),green);
                    blade.Vert(ear+(tip-top)*.194f+lateral*.85f,nrm,new(1,1),grain);
                    blade.Vert(ear+(tip-top)*.393f+lateral*1.11f,nrm,new(.5f,1),grain);
                    blade.Vert(ear+(tip-top)*.23f-lateral*.23f,nrm,new(0,1),grain);
                    blade.Grid(k,k+1,k+2,k+3);
                }
            }
        }
        return kit;
    }
    static Model Litter(int kind)
    {
        var kit=new Model();Dice r=new(8709+kind*542);
        for(int j=0;j<7;j++){
            Vector3 point=V(r.Range(-.204f,.205f),.002f,r.Range(-.25f,.25f));
            float size=r.Range(.021f,.064f);
            if(kind==0){
                var blade=kit["double"];
                Vector3 v=Heading(r.Range(0,Tau))*size,x=v.Cross(Y);
                var a=point-v*.81f;var b=point+v;
                uint tone=Blend(0x493d26,0xc8933a,r.Range(.23f,1));
                for(int sign=-1;sign<=1;sign+=2){
                    Vector3 middle=point+x*(.57f*sign)+Y*.008f;
                    Vector3 hinge=a+v*.49f+x*(.41f*sign)+Y*.012f;
                    blade.FlatTri(a,hinge,middle,tone,Y);
                    blade.FlatTri(a,middle,b,tone,Y);
                }
                blade.FlatTri(point-x*.043f,point+x*.041f,point-v*1.37f,0x493827,Y);
            }else{
                float w=size*.48f;
                Vector3 peak=point+V(0,w*.71f,.24f*w);
                uint tone=Blend(0x4e493e,0x948682,r.Next());
                for(int k=0;k<5;k++)kit["plain"].FlatTri(peak,point+Heading(1.25663f*k)*w,point+Heading(1.25663f*(k+1))*w,tone,Y);
            }
        }
        return kit;
    }
    internal static void Sward(Materials mats,Instances items)
    {
        mats.Custom("culms","sward");
        items.Add("rye",Tuft(1),195,0,Shadow.Off,VehicleArt.Fine,.34f);
        items.Add("tuft",Tuft(0),195,0,Shadow.Off,VehicleArt.Fine,.34f);
        items.Add("tuftG",Tuft(2),195,0,Shadow.Off,VehicleArt.Fine,.34f);
        items.Add("filament",Tuft(3),110,0,Shadow.Off,VehicleArt.Fine,.332f);
        items.Add("fescue",Tuft(4),110,0,Shadow.Off,VehicleArt.Fine,.332f);
        items.Add("oat",Tuft(5),110,0,Shadow.Off,VehicleArt.Fine,.332f);
        items.Add("autumn",Litter(0),156,0,Shadow.Off,VehicleArt.Fine);
        items.Add("chips",Litter(1),145,0,Shadow.Off,VehicleArt.Fine);
    }
}
public sealed partial class Streaming
{
    void Roadside(Piece p)
    {
        if(p.First>=12400&&p.First<16000)return;
        WeedyBanks(p);
        var r=new Dice(19431+p.First);
        for(int side=-1;side<=1;side+=2){
            Ravel(p,side);
            Margin(p,side);
            bool rural=p.First>=23400&&p.First<28200;
            for(int j=0;j<(rural?4030:2124);j++){
                float s=p.First+r.Range(.01f,199.99f);
                if(Route.Depth(Route.Bridges,s)>-7||Route.Depth(Route.Tunnels,s)>-14||side>0&&GapForSlip(s))continue;
                bool town=Route.Depth(Route.Streets,s)>0;
                bool paved=town&&Paved(s,side);
                float t=r.Next();
                float d=town?(paved?r.Range(2.719f,23.7f):.31f+t*t*7.26f):.44f+t*t*(rural?7.22f:4.08f);
                if(paved&&d<14.64f)continue;
                if(rural&&(GateRun((int)s,side)||Linden.Field(s,side*(d+route.Sample(s).Half))==1))continue;
                var g=Plot(p,s,d,side);
                float f=Noise(s*.036f,d*.413f);
                if(g.Position.Y<.5f||g.Crop>.45f||!r.Coin(.26f+1.01f*f))continue;
                bool wheat=g.Crop>.13f||rural&&side>0&&d>3.64f;
                float ht=r.Range(.131f,.592f)*S(.23f,1.32f,d)*(.51f+f);
                if(wheat)ht=r.Range(.431f,.961f)*(.63f+.68f*f);
                if(ht<.11f)continue;
                float w=r.Range(.51f,1.21f);
                string name=wheat?"rye":r.Coin(rural?.56f:.38f)?"tuft":"tuftG";
                var orientation=RY(r.Next()*Tau);
                if(!town||rural)orientation=RootPlane(p,s,d,side,g.Position)*orientation;
                if(rural&&d>3.64f){
                    float distance=route.Sample(s).Half+d;
                    float over=side<0?0:Linden.CattleTrail(s,distance);
                    if(wheat&&g.Crop<.18f){
                        float area=Noise(.052f*s+35,.19f*distance);
                        if(area<.614f)name=area<.48f?"fescue":"tuftG";
                        ht*=Lerp(.333f,.785f,S(.327f,.85f,area));
                        w*=.854f;
                    }
                    ht*=1-.79f*over;
                }
                if(name!="rye"&&Sown(s,d))continue;
                p.Group.Place(name,g.Position-Y*.007f,orientation*Basis.FromScale(V(w,ht,w)),Blend(0x979976,0xf3efd6,r.Next()));
            }
        }
    }
}
