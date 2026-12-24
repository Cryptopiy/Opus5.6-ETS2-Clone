using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
namespace Kammweg;
public static partial class Town
{
    internal static Vector3 Chimney(Design d,int sign)=>
        d.End?V(sign*1.217f,d.Peak+1.454f,-d.Length*.42f+1.39f*sign):
        V(sign*(d.Breadth*.5f-.84f),d.Peak+1.55f,-d.Length*.5f+.48f*sign);
    static void Roof(Model m,Model detail,Design plan,int i,ref Dice r)
    {
        float w=plan.Breadth,d=plan.Length,h=plan.Eave,hw=w*.5f;
        var stone=m["kiln"];var slates=m[plan.Cover];var plain=m["plain"];var batten=m["planks"];var metal=m["galva"];
        var ridge=V(0,plan.Peak+.053f,-d*.5f);
        float over=plan.Lodge?.916f:.36f,side=plan.Lodge?.756f:.272f;
        float half=hw+side;
        uint tile=plan.Cover=="beaver"?0xe1d7c6u:plan.Cover=="redroof"?0xccb8a5u:plan.Cover=="slate"?0x9da1a7u:0x9f9993u;
        uint fascia=plan.Lodge?0x916945:0xa69b85u;
        foreach(int sign in new[]{-1,1}){
            var low=V(0,h-over*plan.Pitch+.054f,sign==1?over:-d-over);
            var toward=low-ridge;
            var slope=toward.Normalized();
            var outwards=sign*Z;
            var normal=(Y+outwards*plan.Pitch).Normalized();
            float t=plan.Cover=="beaver"?3.16f:plan.Cover=="redroof"?2.48f:1.9f;
            batten.Beam(ridge,low,half*2,.213f,0x897d6c,Y,2.4f);
            var a=ridge+normal*.114f;var b=low+normal*.114f;
            if(plan.Cover=="redroof")
                slates.Quad(a-X*half,b-X*half,b+X*half,a+X*half,tile,normal,toward.Length()/t,2*half/t);
            else slates.Quad(a-X*half,a+X*half,b+X*half,b-X*half,tile,normal,2*half/t,toward.Length()/t);
            batten.Box(low,V(2*half,.273f,.156f),fascia,default,1.08f);
            for(int j=-1;j<=1;j+=2){
                batten.Beam(ridge+X*j*half,low+X*j*half,.123f,.276f,fascia,Y,1.21f);
                if(sign>0){
                    var e=low+X*j*(hw-.264f);
                    var joint=e-Y*.316f-outwards*(over-.1f);
                    metal.Rod(e,joint,.062f,Lead,8);
                    metal.Rod(joint,V(joint.X,.198f,joint.Z),.071f,Lead,9);
                    for(int l=0;l<4;l++)detail["steel"].Box(V(joint.X,.445f+l*(h-.996f)/3,joint.Z),V(.174f,.053f,.172f),0x6a6d6c);
                }
            }
            var spout=low+outwards*.082f-Y*.063f;
            metal.Rod(spout-X*half,spout+X*half,.094f,0x4d5152,9);
            for(float q=-half+.11f;q<half;q+=.591f){
                var tip=low+X*q-Y*.081f;
                detail["oak"].Beam(tip,tip-slope*(over*1.17f),.1f,.133f,0xb7ac94,Y,.98f);
            }
            if(sign<0)continue;
            if(plan.Dormers){
                for(int j=-1;j<=1;j+=2){
                    Vector3 c=V(j*w*.271f,h+.24f,-.161f);
                    CottageDormer(m,detail,c,plan);
                }
            }
        }
        m["slab"].Rod(ridge-X*half+Y*.154f,ridge+X*half+Y*.154f,.137f,plan.Cover is "redroof" or "beaver"?0xbd7051u:0x878a8du,10,true,.137f,.9f);
        for(int sign=-1;sign<=1;sign+=2){
            if(i%3==1&&sign<0)continue;
            var top=Chimney(plan,sign);
            stone.Box(top-Y*1.851f,V(.936f,2.85f,.658f),0xd6c6bd,default,2.26f);
            stone.Box(top-Y*.61f,V(1.03f,.282f,.77f),0xe2d1bd,default,2.26f);
            m["form"].Box(top-Y*.432f,V(1.126f,.113f,.836f),0xb6b5b1,default,1.13f);
            for(int j=-1;j<=1;j+=2){
                var v=top+X*j*.235f;
                plain.Rod(v-Y*.407f,v,.15f,0x795346,10,true,.118f);
                plain.Rod(v-Y*.069f,v,.151f,0x624837,10);
                m["black"].Disk(v+Y*.002f,Y,.106f,0x1d1b19,10);
            }
        }
        if(i%4!=3){
            var p=ridge+X*(w*.198f)+Z*.46f;
            var antenna=detail["iron"];
            antenna.Rod(p-Y*.61f,p+Y*2.174f,.027f,0x706961,7);
            var head=p+Y*2.102f;
            antenna.Rod(head-X*1.12f,head+X*.57f,.017f,0x555955,6);
            for(int k=0;k<8;k++){
                var a=head+X*(k*.212f-1.11f);
                var b=Z*(.264f+k*.024f);
                antenna.Rod(a-b,a+b,.014f,0x656961,5);
            }
            var z=p+X*.031f;
            detail["black"].Tube([z+Y*2.06f,z+V(.041f,.83f,.07f),z+V(.046f,-.051f,.1f),z+V(-.71f,-.68f,.171f)],.011f,0x363732,5);
        }
    }
    static void CottageDormer(Model m,Model parts,Vector3 c,Design d)
    {
        const float h=1.572f,tip=2.216f;
        const float w=.766f;
        var s=m["siding"];
        s.Box(c+Y*(h*.5f)-Z*.96f,V(2*w,h+.28f,2.06f),0x978572,default,1.56f);
        s.Polygon([c+V(-w,h,.071f),c+V(w,h,.071f),c+V(0,tip,.071f)],Z,0xa29980,1.56f);
        Window(m,parts,c+V(0,.132f,.091f),1.136f,1.258f,d.Frame,0,.248f,true);
        for(int i=-1;i<=1;i+=2){
            var ridge=c+V(0,tip,.263f);
            var edge=c+V(.953f*i,h,.263f);
            m["planks"].Beam(ridge,edge,.077f,.153f,0x9f957b,Y,.91f);
            m[d.Cover].Beam(ridge-Z*1.42f,edge-Z*1.42f,2.836f,.127f,0xcac8c2,Y,1.64f);
            s.Box(c+V(i*w,.87f,.11f),V(.116f,h+.12f,.117f),0xbaada4,default,1.31f);
        }
    }
}
