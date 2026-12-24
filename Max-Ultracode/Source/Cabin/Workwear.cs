using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{

    static Vector3 Shoulder(int i)=>V(i*.191f,-.214f,.087f);
    uint Jacket=>classic?0x625d45u:luxury?0xc0ad95u:0x23252bu;
    uint ZipThread=>classic?0x4b4734u:luxury?0xd4bb92u:0x17181cu;
    uint Jeans=>classic?0xb6aca6u:luxury?0xbaadafu:0xe9eff5u;
    // A garment is cut on the displaced surface itself. No planar projection 
    // of the fabric on folds, no free-floating trim at a joint.
    delegate Vector3 Pattern(float angle,float t,float lift=0);
    static void Sew(Surface cloth,Pattern p,int nx,int ny,float width,float height,uint c,Func<float,float,float> patina=null)
    {
        float da=.0025f;
        float dt=.00086f;
        for(int j=0;j<=ny;j++){
            float t=j/(float)ny;
            for(int i=0;i<=nx;i++){
                float a=i*Tau/nx;
                var point=p(a,t);
                var along=p(a,Min(1,t+dt))-p(a,Max(0,t-dt));
                var across=p(a+da,t)-p(a-da,t);
                var normal=across.Cross(along).Normalized();
                if(normal.LengthSquared()<.04f)normal=Y;
                int index=cloth.Vert(point,normal,new(a*width,t*height),
                    patina==null?c:Tint(c,patina(a,t)),new(1,0));
                if(i*j>0)cloth.SmartGrid(index-nx-2,index-1,index,index-nx-1);
            }
        }
    }
    static void Stitch(Surface filler,Func<float,Vector3> path,int n,uint shade,float width=.00056f)
    {
        var p=path(0);
        for(int i=1;i<=n;i++){
            var q=path(i/(float)n);
            filler.Rod(p,p.Lerp(q,.794f),width,shade,5,false);
            p=q;
        }
    }
    static float Flute(float a,float phase,float t)
    {
        float turn=Sin(phase+2*a)*.43f+Sin(phase-a)*.53f;
        float ridge=.037f*turn+.084f*Cos(a+.8f*phase);
        float box=Bell(t-ridge,.041f);
        return (box-.832f*Bell(t-ridge-.053f,.031f))*(.7f+.3f*Cos(4*a+phase));
    }
    Model Bicep(int side)
    {
        var m=new Model();
        var cloth=m[luxury||classic?"canvas":"suit"];
        float seam=side<0?.33f:2.912f;
        Vector3 Pos(float a,float t,float lift=0){
            float pleat=0;
            for(int j=0;j<5;j++)pleat+=.0089f*Flute(a,3.98f*j+side*1.1f,t-.329f-j*.128f);
            float loc=a-seam-.051f*Sin(t*8.15f);
            float ridge=.0028f*Bell(Rad(loc),.139f)-.0018f*Bell(Abs(Rad(loc))-.107f,.06f);
            float swell=.0022f*Sin(7*a-4*t)+.0027f*Cos(9*a+3.46f*t)+.00144f*Sin(14*a-4*t+side);
            float radius=.0785f-.0095f*t+.007f*Bell(t-.22f,.174f);
            float cap=Min(1,Sqrt(Max(.0001f,1-Pow(Max(0,.177f-t)/.177f,2))));
            cap*=Sqrt(Max(.0003f,1-Pow(Max(0,t-.86f)/.14f,2)));
            radius=(radius+pleat+ridge+swell+lift)*cap;
            return V(radius*Cos(a),radius*Sin(a),t*.522f-.083f);
        }
        Sew(cloth,Pos,54,78,.073f,.51f,Jacket,(a,t)=>.84f+.18f*Bell(t-.74f,.272f));
        for(int j=0;j<2;j++)
            Stitch(m["suit"],u=>{
                float t=.15f+u*.653f;
                return Pos(seam+.051f*Sin(8.15f*t)+j*.118f-.059f,t,.00052f);
            },76,ZipThread);
        return m;
    }
    Model DriverGear()
    {
        var m=Leg(false);
        var fabric=m[luxury||classic?"canvas":"suit"];var silk=m["suit"];
        var trim=m["machined"];
        float Pinch(float t)=>.179f+.031f*Bell(t-.169f,.175f)+.022f*S(.427f,.8f,t)-.061f*S(.86f,1,t);
        Vector3 Pos(float a,float t,float lift=0){
            float flutter=.0089f*Flute(a,3.76f,t-.198f)+.0095f*Flute(a,5.1f,t-.323f)
                 +.0048f*Cos(7*a+t*3.98f)+.0019f*Sin(13*a+t*3)+.0014f*Sin(24*a-4*t);
            float shape=Pinch(t);
            float zip=Rad(a-PI*.5f);
            flutter*=.33f+.67f*S(.0225f,.171f,Abs(zip));
            float depth=.153f+.018f*Bell(t-.22f,.197f)-.068f*S(.636f,1,t);
            float seam=.003f*Bell(Abs(zip)-.088f,.061f)+.0024f*Bell(t-.136f,.007f);
            float rise=lift+flutter+seam;
            return V((shape+rise)*Cos(a),Lerp(-.627f,-.151f,t),.064f+.038f*S(.416f,.879f,t)-(depth+rise)*Sin(a));
        }
        Sew(fabric,Pos,84,66,.164f,.529f,Jacket,(a,t)=>.763f+.207f*S(.087f,.32f,t));
        // The fall of the jacket over the waist and the shirt under the collar.
        var hem=Pos(0,1);
        // Roll the facing into the neck hole. The inside of the jacket stays
        // closed when looking down past the zipper, including at the most oblique angle.
        Vector3 Collar(float a,float t,float lift=0){
            var v=Pos(a,1);
            var centre=V(0,-.157f,.102f);
            var q=v.Lerp(centre,t);
            q.Y+=.0042f*Sin(t*PI)+.0027f*Bell(t-.071f,.043f)+lift;
            return q;
        }
        Sew(fabric,Collar,84,11,.109f,.108f,Tint(Jacket,.78f));
        var loop=new Vector3[84];
        for(int j=0;j<84;j++)loop[j]=Collar(j*Tau/84,.031f);
        fabric.Tube(loop,.003f,Jacket,8);
        Seam(silk,loop,.004f,.00051f,ZipThread);
        silk.Ellipsoid(V(.0f,hem.Y-.022f,.099f),V(.146f,.059f,.074f),luxury?0x363335u:0x1d1e23u,32,14);
        var teeth=new Vector3[68];
        for(int i=0;i<teeth.Length;i++){
            float t=.106f+.725f*i/(teeth.Length-1);
            var p=teeth[i]=Pos(PI*.5f,t,.0009f);
            trim.Box(p-Z*.00265f,V(.0089f,.0027f,.0028f),classic?0x917455u:0xa49b85u);
        }
        silk.Tube(teeth,.0041f,0x211d19,7);
        foreach(int i in new[]{-1,1}){
            var rail=new Vector3[45];
            for(int k=0;k<rail.Length;k++){
                float t=.066f+k*.9f/44;
                rail[k]=Pos(PI*.5f+i*(.064f+.37f*S(.804f,.97f,t)),t,.0009f);
            }
            fabric.Tube(rail,.0037f,Jacket,8);
            Stitch(silk,v=>Pos(PI*.5f+i*(.108f+.387f*S(.804f,.97f,.13f+.839f*v)),.13f+.839f*v,.0007f),86,ZipThread);
            var cell=new Vector3[39];
            for(int j=0;j<cell.Length;j++){
                float f=j/38f;
                cell[j]=Pos(PI*.5f+i*(.214f+.69f*f),classic?.401f:.527f+.06f*f,.0014f);
            }
            fabric.Tube(cell,.0047f,Tint(Jacket,.78f),9);
            Stitch(silk,v=>Pos(PI*.5f+i*(.214f+.69f*v),classic?.413f:.54f+.06f*v,.0009f),32,ZipThread);
            if(classic){
                // Brace with a stamped sliding buckle.
                Vector3 Brace(float f,float g,float delta=0){
                    float t=.171f+.700f*f;
                    float a=PI*.5f+i*(.57f+.13f*t)+.104f*g;
                    return Pos(a,t,.0031f+delta+.0008f*Cos(g*3.1f));
                }
                for(int v=0;v<=57;v++)for(int u=0;u<=8;u++){
                    float f=v/57f,g=(u-4)*.25f;
                    var p=Brace(f,g);
                    var du=Brace(f,g+.01f)-Brace(f,g-.01f);
                    var dv=Brace(f+.001f,g)-Brace(f-.001f,g);
                    var norm=du.Cross(dv).Normalized();
                    int point=fabric.Vert(p,norm,new(.021f*g,.391f*f),Tint(Jacket,.62f),new(1,0));
                    if(v*u!=0)fabric.SmartGrid(point-10,point-1,point,point-9);
                }
                foreach(int edge in new[]{-1,1}){
                    var welt=new Vector3[34];
                    for(int j=0;j<34;j++)welt[j]=Brace(j/33f,edge);
                    silk.Tube(welt,.0018f,0x33271e,6);
                    Stitch(silk,v=>Brace(v,.817f*edge,.00089f),88,ZipThread);
                }
                var clasp=Brace(.52f,0,.0021f);
                var z=(Brace(.52f,0,.0036f)-clasp).Normalized();
                var x=Y.Cross(z).Normalized();var y=z.Cross(x);
                Border(trim,clasp,.055f,.041f,.008f,0xb29778,[(0,-.013f),(.001f,-.002f),(.004f,.0f),(.007f,-.001f)],new Basis(x,y,z));
                trim.Rod(clasp-x*.024f,clasp+x*.024f,.0029f,0xad875b,10);
            }
        }
        var tab=teeth[^1];
        trim.Torus(tab-Z*.002f,-Z,.007f,.0014f,0xb3986e,18,6);
        trim.Round(tab+V(-.003f,-.014f,-.006f),V(.01f,.019f,.004f),.0018f,0xb7a385,3,RZ(-.168f));
        return m;
    }

}
