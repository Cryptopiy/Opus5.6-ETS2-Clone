using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

public static partial class Town
{
    static void Window(Model m,Model detail,Vector3 foot,float w,float h,uint frame,uint shutter,float seed,bool close,bool arched=false)
    {
        var trim=m["pineframe"];var s=m["form"];
        var c=foot+Y*h*.5f;
        trim.Box(c-Z*.046f,V(w+.002f,h,.113f),0x554937);
        var tint=new Color(seed>.48f?seed:.008f,seed*.67f+.23f,.51f);
        var glazing=m["pane"];
        glazing.Rect(c+Z*.018f,X*(w-.071f),-Y*(h-.107f),Pack(tint),Z);
        for(int i=glazing.Count-4;i<glazing.Count;i++)glazing.Data[i]=new Vector2(w-.071f,h-.107f);
        for(int i=-1;i<=1;i+=2){
            trim.Box(c+X*i*(w*.5f-.048f)+Z*.048f,V(.091f,h,.091f),frame);
            trim.Box(c+Y*i*(h*.5f-.048f)+Z*.045f,V(w,.101f,.092f),frame);
        }
        trim.Box(c+Z*.049f,V(.053f,h,.075f),frame);
        if(!arched)s.Box(foot+Y*(h+.102f)+Z*.104f,V(w+.288f,.201f,.226f),0xd2c3a9,default,1.3f);
        s.Box(foot-Y*.061f+Z*.127f,V(w+.281f,.138f,.332f),0xdad1c3,default,1.5f);
        if(!close)return;
        var painted=detail["pineframe"];
        for(int j=1;j<=3;j++)painted.Box(foot+Y*(j*h*.25f)+Z*.062f,V(w-.093f,.029f,.034f),frame);
        if(w>1.17f)for(int j=-1;j<=1;j+=2)painted.Box(c+X*j*(.221f*w)+Z*.067f,V(.023f,h-.15f,.033f),frame);
        detail["galva"].Box(c+V(.058f,.01f,.077f),V(.022f,.134f,.053f),0x877466);
        if(shutter==0)return;
        float half=w*.378f;
        for(int i=-1;i<=1;i+=2){
            var post=c+Z*.236f+X*(w*.5f+half*.5f+.062f)*i;
            m["oak"].Box(post,V(half,h,.071f),shutter,default,1.45f);
            for(int j=0;j<=4;j++)painted.Box(post+X*(j-2)*(half/5)+Z*.036f,V(.014f,h,.016f),Tint(shutter,.75f));
            for(int j=-1;j<=1;j+=2){
                var edge=post+Y*j*h*.32f+Z*.041f;
                painted.Box(edge,V(half,.093f,.04f),shutter);
                detail["iron"].Box(edge-X*i*(half*.33f)+Z*.035f,V(.177f,.047f,.025f),0x37342f);
            }
            painted.Beam(post-Y*h*.326f+Z*.048f-X*half*.39f*i,post+Y*h*.326f+X*half*.39f*i+Z*.048f,.069f,.038f,shutter,Z);
        }
    }
    static void Door(Model m,Model detail,Vector3 foot,float w,float h,Design plan,int i)
    {
        var plank=m["oak"];var iron=m["iron"];var s=m["form"];
        uint door=i%4==0?0x355146u:i%4==1?0x76513cu:0x475159u;
        uint frame=plan.Frame;
        var c=foot+Y*h*.5f;
        plank.Box(c,V(w,h,.116f),door,default,2.1f);
        for(int j=-1;j<=1;j+=2){
            s.Box(c+X*j*(w*.5f+.067f)+Z*.113f,V(.119f,h,.253f),frame,default,1.25f);
            m["plain"].Box(c+X*j*(w*.5f-.065f)+Z*.053f,V(.094f,h,.072f),frame);
            plank.Box(c+Y*j*(h*.5f-.059f)+Z*.056f,V(w,.119f,.072f),frame,default,1.31f);
            for(int l=0;l<=2;l++){
                var a=foot+X*j*.25f+Y*(l==2?1.64f:.446f+l*.572f);
                plank.Box(a+Z*.061f,V(.418f,l==2?.727f:.482f,.061f),Tint(door,1.23f),default,.7f);
                if(l==2)m["pane"].Rect(a+Z*.097f,.318f*X,-Y*.621f,0x829278,Z);
                else plank.Box(a+Z*.094f,V(.342f,.404f,.062f),door,default,.7f);
            }
        }
        s.Box(c+Y*(h*.5f+.104f)+Z*.119f,V(w+.32f,.212f,.26f),frame,default,1.2f);
        iron.Box(c+V(0,.088f,.112f),V(.323f,.072f,.041f),0x75633d);
        iron.Box(c+V(.482f,0,.126f),V(.048f,.23f,.069f),0x887444);
        detail["steel"].Rod(c+V(.482f,.04f,.172f),c+V(.324f,.04f,.172f),.02f,0x997d54,9);
        for(int j=0;j<2;j++){
            float z=.763f-.303f*j;
            s.Box(foot+V(0,-.331f+j*.148f,z),V(1.69f,.31f,.631f),0xafa695,default,1.12f);
            detail["stones"].Box(foot+V(0,-.17f+j*.154f,z+.12f),V(1.79f,.049f,.522f),0xe0d5c6,default,1.43f);
        }
        if(i!=5&&i!=2&&i!=27&&!plan.Lodge){
            var top=foot+V(0,2.903f,1.37f);
            for(int j=-1;j<=1;j+=2){
                var low=top+V(j*1.08f,-.591f,0);
                plank.Beam(top,low,.123f,.127f,0xc3b291,Z,.94f);
                m[plan.Cover].Beam(top-Z*.593f,low-Z*.593f,1.39f,.143f,0xf4eddf,Y,1.42f);
                plank.Beam(low-X*j*.12f,low-X*j*.12f-Z*1.171f,.136f,.131f,0xbdaf8e,Y,1.27f);
                plank.Beam(low-X*j*.121f-Z*.084f,low-X*j*.121f-Z*1.143f-Y*.996f,.136f,.135f,0xbca887,X,1);
                if((i%3)==1)plank.Beam(low-X*j*.12f,low-X*j*.12f-Y*2.675f,.124f,.126f,0xc1b499,Z,1.47f);
            }
            plank.Box(top+V(0,-.351f,0),V(.099f,.623f,.117f),0xa7947a);
        }
        var lamp=foot+V(-.965f,1.741f,.434f);
        iron.Rod(lamp+Y*.212f,lamp+Y*.212f-Z*.294f,.023f,0x3c3934,6);
        iron.Rod(lamp+Y*.117f,lamp+Y*.224f,.148f,0x403d36,6,true,.024f);
        iron.Rod(lamp-Y*.181f,lamp-Y*.124f,.117f,0x403d36,6,true,.159f);
        m["street_lamp"].Rod(lamp-Y*.12f,lamp+Y*.124f,.109f,0xffd5a4,6);
        for(int j=0;j<4;j++)iron.Box(lamp+Heading(j*PI*.5f)*.111f,V(.027f,.271f,.024f),0x514b44);
        if(plan.Lodge)Label(m,16+i%16,foot+V(1,1.68f,.187f),.784f*X,Y*.276f);
    }
    static void Balcony(Model m,Model parts,float width)
    {
        var wood=m["oak"];var iron=m["iron"];
        const uint brown=0x9e7660;
        var center=V(0,3.349f,.838f);
        wood.Box(center,V(width,.202f,1.824f),brown,default,1.4f);
        wood.Box(center+V(0,.995f,.823f),V(width,.137f,.137f),brown,default,.9f);
        wood.Box(center+V(0,.185f,.824f),V(width,.156f,.163f),brown,default,.9f);
        for(int i=-1;i<=1;i+=2)wood.Box(center+V(i*(width*.5f-.06f),1.04f,0),V(.115f,.123f,1.68f),brown,default,1.42f);
        int n=(int)(width*5.36f);
        for(int j=0;j<=n;j++){
            float x=(width-.2f)*(j/(float)n-.5f);
            wood.Box(center+V(x,.58f,.791f),V(.147f,.913f,.086f),brown,default,.9f);
            parts["oak"].Box(center+V(x,.423f,.823f),V(.18f,.31f,.062f),0xc09061,default,.4f);
            if(j%8==0){
                wood.Beam(center+V(x,-.069f,.634f),center+V(x,-1.62f,-.83f),.182f,.176f,brown,X,1.1f);
                iron.Box(center+V(x,.16f,.917f),V(.173f,.17f,.037f),0x62615e);
            }
        }
    }
}
