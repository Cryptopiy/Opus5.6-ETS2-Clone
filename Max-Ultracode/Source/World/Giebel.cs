using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;
public static partial class Town
{
    // Painted plaster or the two sides of the metal bear sign. Each piece
    // has an independent UV island with breathing room for the mip chain.
    static void Mural(Model m,int index,Vector3 c,Vector3 right,Vector3 up)
    {
        (float x,float y,float w,float h)=index switch{
            0=>(.002f,.092f,.489f,.443f),
            1=>(.499f,.066f,.488f,.461f),
            2=>(.0001f,.648f,.492f,.19f),
            _=>(.497f,.573f,.503f,.314f)};
        m["malerei"].Rect(c,right,-up,0xe9e6d9,right.Cross(up).Normalized(),w,h,new(x,y));
    }

    static void Giebel(Model m,Model detail,Design plan,int i)
    {
        var oak=m["oak"];var stone=m["stucco"];var top=m[plan.Cover];var iron=m["metal"];
        var wood=detail["oak"];
        float w=plan.Breadth,d=plan.Length,h=plan.Eave,hw=w*.5f;
        float ledge=i>=24?.449f:i==13?2.45f:i is 14 or 17?1.073f:1.817f;
        float crown=plan.Peak+.118f,over=i>=24?.491f:.805f;
        float length=d+.76f+ledge;
        var ridge=V(0,crown,ledge);
        var tint=i==13?0x918479u:i==14?0xcdc0a9u:i==15?0x8f8c85u:0xa69b88u;
        uint dark=0x5c5145u,edge=0x9e8e7bu;
        var mid=ridge-Z*length*.5f;
        for(int s=-1;s<=1;s+=2){
            var foot=V(s*(hw+over),h-plan.Pitch*over+.118f,ledge);
            float run=ridge.DistanceTo(foot);
            var slope=(foot-ridge)/run;
            var up=(Y+X*plan.Pitch*s).Normalized();
            var center=mid+.5f*run*slope;
            var face=new Basis(slope*s,up,Z);
            var gravel=iron;
            oak.Box(center,V(run+.115f,.174f,length),dark,face,1.58f);
            top.Box(center+up*.103f,V(run+.19f,.065f,length+.17f),tint,face,1.803f);
            oak.Box(center+Z*.5f*length,V(run+.17f,.336f,.132f),edge,face,1.046f);
            var down=foot-Z*(ledge+.23f)-Y*.3f-X*((over-.065f)*s);
            var spout=foot+slope*.145f-Z*(ledge+.23f);
            iron.Rod(foot+slope*.118f,foot+slope*.118f-Z*length,.088f,0x959b99,9);
            iron.Rod(spout,down,.062f,0x756963,9);
            var end=V(down.X,.26f,down.Z);
            iron.Rod(down,end,.062f,0x756963,10);
            iron.Rod(end,end+V(.277f*s,-.13f,0),.063f,0x756963,8);
            for(float q=.257f;q<length;q+=.77f){
                var tip=foot-Z*q-Y*.116f;
                wood.Beam(tip,tip-slope*1.13f,.106f,.137f,edge,Y,.79f);
                if(q<ledge)wood.Beam(tip-slope*1.04f,tip-slope*run,.097f,.118f,dark,Y,1.34f);
                detail["galva"].Box(spout+Z*(ledge+.23f-q)-Y*.07f,V(.18f,.128f,.029f),0x6a665b,face);
            }
            int n=(int)(run/.269f);
            for(int j=0;j<=n;j++){
                var a=ridge.Lerp(foot,(float)j/n)-Y*.219f+Z*.08f;
                float r=j%3==0?.096f:.058f;
                wood.Rod(a,a-Y*r,.097f,edge,6,false,r*.55f);
                if(j%3!=0||i>=24)continue;
                wood.Rod(a-Y*r,a-Y*r*2.39f,.026f,edge,7,false,.047f);
                wood.Rod(a-Y*r*2.39f,a-Y*r*2.78f,.047f,edge,7,true,.005f);
            }
            for(int j=0;j<3;j++){
                var centre=ridge.Lerp(foot,(j+.25f)/3)-Y*.297f;
                oak.Box(centre-Z*ledge*.457f,V(.202f,.251f,ledge+.43f),edge,default,1.754f);
                if(i<24)wood.Beam(centre-Z*.345f,centre-Z*(ledge-.011f)-Y*.628f,.105f,.131f,dark,Y,1.16f);
            }
            if(i==14||i==17){
                for(float a=.656f;a<h-.336f;a+=.39f){
                    float l=((int)(a*2.57f))%2==0?.511f:.388f;
                    var corner=V(s*(hw-l*.39f),a,-l*.39f);
                    detail["slab"].Box(corner,V(l,.338f,l),0xe2dac3,default,2.1f);
                }
            }
        }
        m["slab"].Rod(ridge+Y*.133f+Z*.144f,ridge+Y*.133f-Z*(length+.144f),.134f,i==14?0xaa6c4cu:0x848582u,11);
        var vent=Chimney(plan,1);
        stone.Box(vent-Y*1.686f,V(.728f,2.677f,.69f),0xbab5a5,default,1.144f);
        m["form"].Box(vent-Y*.356f,V(.819f,.096f,.813f),0x989480,default,1.11f);
        for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2){
            var ridgePole=vent+V(a*.239f,0,b*.25f);
            detail["iron"].Rod(ridgePole,ridgePole-Y*.311f,.03f,0x423e37,6);
        }
        m["black"].Box(vent-Y*.283f,V(.517f,.058f,.544f),0x383125);
        m["metal"].Rod(vent-Y*.111f,vent+Y*.212f,.718f,0x675c51,4,true,.013f);
    }
}
