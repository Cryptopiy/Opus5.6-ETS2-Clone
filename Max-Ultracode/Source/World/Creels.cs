using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public static partial class Nautical
{
    static void Fender(Model m,Model fine,Vector3 centre,Vector3 tied,bool ball,uint color,float lean)
    {
        var line=fine["layrope"];var plastic=m["rubber"];
        var axis=(tied-centre).Normalized();
        var e=centre+axis*(ball?.381f:.431f);
        if(ball){
            m["worn_paint"].Ellipsoid(centre,V(.218f,.323f,.218f),color,11,8,Frame(axis.Cross(X),axis)*RY(lean));
            plastic.Rod(centre+axis*.246f,centre+axis*.35f,.131f,0x263243,9,true,.043f);
        }else{
            plastic.Lathe(centre,axis,[(-.39f,0),(-.376f,.066f),(-.335f,.121f),(-.28f,.154f),(-.206f,.162f),(.232f,.162f),(.304f,.141f),(.341f,.112f),(.381f,.051f)],color,11);
            fine["rubber"].Torus(centre-axis*.288f,axis,.151f,.009f,0x2d2726,11,4);
        }
        var normal=axis.Cross(X).Normalized();
        fine["rubber"].Torus(e,normal,.038f,.025f,0x202431,8,5);
        var p=tied+Y*.037f;
        line.Tube([e-Z*.04f,e-Y*.013f,e+Z*.047f,e.Lerp(p,.439f)+Z*.036f,p+X*.02f,p-Y*.099f-X*.063f],.014f,0xb09d77,6);
        for(int i=0;i<2;i++)line.Torus(tied+Y*(.039f+i*.028f),Y,.048f,.014f,0x968363,9,5);
    }
    static void PotBoat(SheerPlan plan,Model m,Model fine)
    {
        Dice r=new(331*plan.Type+341);
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<4;j++){
                float u=j switch{0=>.278f,1=>.379f,2=>.691f,_=>.847f};
                bool ball=j==1||j==3;
                float size=ball?.234f:.181f;
                var p=plan.Edge(u,0,side,-.052f);
                var body=p+X*(side*size)-Y*(ball?.511f:.576f)+Z*r.Range(-.041f,.041f);
                uint c=ball?(r.Coin()?0xe46c3cu:0xe37841u):0x2d2b2bu;
                Fender(m,fine,body,p,ball,c,r.Range(-.14f,.181f));
            }
        }
        for(int j=0;j<5;j++){
            float z=.958f+1.068f*(j%3);
            float x=j>=3?.577f:-.482f;
            float y=plan.Sole(plan.At(z));
            bool extra=j<2&&plan.Type!=1;
            for(int i=0;i<=(extra?1:0);i++){
                float baseAt=y+.706f*i;
                var loc=V(x,baseAt,z);
                var rot=RY(r.Range(-.048f,.048f));
                uint web=r.Coin()?0x245345u:0x2e5e58u;
                fine.Add(Creel(web,289*j+i),loc,rot);
            }
        }
        Flemish(fine,V(.574f,.853f,3.171f),.329f,.019f,0xb78a52,6);
        var thick=fine["layrope"];
        for(int j=-1;j<2;j+=2){
            float z=1.437f+j*.745f;
            thick.Tube([plan.Edge(plan.At(z),0,-1),V(-1.06f,1.97f,z-.086f),
                V(-.832f,2.273f,z-.091f),V(-.212f,2.283f,z),V(.132f,1.698f,z),
                V(1.047f,1.561f,z-.095f),plan.Edge(plan.At(z),0,1)],.014f,0xb9a272,6);
        }
    }
    // Tapered arched pot with full hoops and a suspended funnel inside.
    static Model Creel(uint web,int seed)
    {
        Model m=new();
        var net=m["potnet"];
        var rod=m["ironwork"];
        var line=m["layrope"];
        Dice r=new(71*seed+9);
        uint bronze=r.Coin()?0x957052u:0xbb9769u;
        uint cord=r.Coin()?0x877051u:0xaf9264u;
        Vector3[] end=[V(-.452f,.022f,0),V(-.419f,.389f,0),V(-.379f,.564f,0),
            V(-.322f,.643f,0),V(-.246f,.684f,0),V(0,.697f,0),V(.246f,.684f,0),
            V(.322f,.643f,0),V(.379f,.564f,0),V(.419f,.389f,0),V(.452f,.022f,0),V(-.452f,.022f,0)];
        var strip=new Vector3[end.Length];
        const float dz=.515f;
        for(int i=-2;i<=2;i++){
            int n=i==-2||i==2?7:5;
            for(int j=0;j<end.Length;j++)strip[j]=end[j]+Z*(i*dz*.5f);
            rod.Tube(strip,n==7?.015f:.009f,bronze,n);
        }
        float travel=0;
        var centre=Y*.344f;
        for(int j=0;j<end.Length-1;j++){
            var a=end[j];var b=end[j+1];
            float length=a.DistanceTo(b);
            net.Quad(a-Z*dz,a+Z*dz,b+Z*dz,b-Z*dz,web,(a+b)*.5f-centre,2*dz,length,new(0,travel));
            if(j%2==0)rod.Rod(a-Z*dz,a+Z*dz,.011f,bronze,6);
            for(int k=-1;k<=1;k+=2){
                var p0=a+Z*k*dz;
                var p1=b+Z*k*dz;
                var q0=centre+(a-centre)*.35f+Z*k*.292f;
                var q1=centre+(b-centre)*.35f+Z*k*.292f;
                net.Quad(p0,p1,q1,q0,Tint(web,.903f),Z*k,length,.347f,new(travel,0));
                line.Rod(q0,q1,.009f,cord,5,false);
            }
            travel+=length;
        }
        for(int sign=-1;sign<=1;sign+=2){
            line.Tube([V(sign*.374f,.59f,-dz),V(sign*.379f,.568f,-.21f),
                 V(sign*.386f,.501f,0),V(sign*.381f,.563f,.345f),V(sign*.371f,.585f,dz)],.011f,cord,5);
            for(int j=-1;j<=1;j++){
                var p=V(.424f*sign,.364f,dz*j);
                line.Torus(p,Y,.032f,.008f,cord,8,4);
            }
        }
        return m;
    }
}
