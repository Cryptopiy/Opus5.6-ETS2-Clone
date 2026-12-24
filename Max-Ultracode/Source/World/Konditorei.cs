using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
namespace Kammweg;
public static partial class Town
{
    static void Arch(Model m,Model trim,Vector3 c,float width,float rise,bool doorway,bool display)
    {
        var stone=m["form"];var oak=m["oak"];var iron=trim["iron"];
        float half=width*.5f;
        Vector3 Arc(float t,float pad,float z)=>c+V((half+pad)*Cos(t),(rise+pad)*Sin(t),z);
        const uint wood=0xb2967a;
        int n=24;
        for(int j=0;j<n;j++){
            float a=PI*j/n,b=PI*(j+1)/n;
            var p=Arc(a,0,0);var q=Arc(b,0,0);
            stone.Quad(p,q,q-Z*.21f,p-Z*.21f,0xb69771,c-(p+q)*.5f,.19f,.17f);
            if(doorway){
                uint tint=j%4==0?0xb7ac94u:0xcbbaa4u;
                var pad=j==11||j==12?.264f:.174f;
                var outline=new[]{p+Z*.114f,Arc(a,pad,.114f),Arc(b,pad,.114f),q+Z*.114f};
                stone.Plate(outline,-Z*.166f,tint,1.173f);
            }
            oak.Quad(Arc(a,.02f,-.076f),Arc(b,.02f,-.076f),Arc(b,-.098f,-.076f),Arc(a,-.098f,-.076f),wood,Z,.19f,.073f);
            trim["steel"].Rod(Arc(a,-.081f,-.066f),Arc(b,-.081f,-.066f),.009f,0x806344,6,false);
            var glass=m[display?"boutique":"window"];
            glass.FlatTri(c-Z*.138f,Arc(a,0,-.138f),Arc(b,0,-.138f),0x6a7371,Z);
        }
        oak.Box(c-Z*.083f,V(width,.093f,.143f),wood,default,1.04f);
        if(doorway){
            for(int j=1;j<=7;j++){
                float angle=PI*j/8;
                iron.Rod(c-Z*.102f,Arc(angle,-.061f,-.102f),.016f,0x7d6953,7,false);
            }
        }else for(int j=-1;j<=1;j++){
            float t=Acos(j*.48f);
            oak.Box(c+V(j*.48f*half,rise*Sin(t)*.5f,-.082f),V(.038f,rise*Sin(t),.082f),wood,default,.82f);
        }
    }

    static void Entry(Model m,Model trim,Vector3 baseP,float w,float h,bool bakery)
    {
        var oak=m["oak"];var brass=trim["polished"];
        var wood=bakery?0xa38c71u:0x887567u;
        var centre=baseP+Y*h*.5f;
        for(int sign=-1;sign<=1;sign+=2){
            oak.Box(centre+X*sign*(w*.5f-.048f)+Z*.066f,V(.105f,h,.139f),wood,default,1.17f);
            oak.Box(centre+Y*sign*(h*.5f-.064f)+Z*.044f,V(w,.123f,.114f),wood,default,1.14f);
        }
        var slab=new Model();
        var timber=slab["oak"];var metal=slab["iron"];
        float panelWidth=w-.187f;
        timber.Box(V(0,h*.5f,0),V(panelWidth,h,.064f),wood,default,1);
        for(int s=-1;s<=1;s+=2){
            timber.Box(V((panelWidth*.5f-.041f)*s,h*.5f,.066f),V(.096f,h,.081f),wood,default,.76f);
            for(int k=0;k<2;k++){
                var orb=V(s*panelWidth*.222f,k==0?.482f:1.393f,.062f);
                timber.Box(orb,V(panelWidth*.387f,k==0?.691f:.841f,.039f),0xab8b6a,default,.76f);
                timber.Box(orb+Z*.029f,V(panelWidth*.331f,k==0?.62f:.776f,.022f),0x80624d,default,.66f);
                var pane=orb+Z*.042f;
                if(k==1){
                    slab["pane"].Rect(pane,X*panelWidth*.29f,-Y*.72f,0xab8762,Z);
                    for(int l=-1;l<=1;l++)metal.Box(pane+Y*l*.178f+Z*.01f,V(panelWidth*.286f,.018f,.024f),0x745740);
                }else timber.Box(pane,V(panelWidth*.276f,.54f,.037f),wood,default,.796f);
            }
            metal.Box(V(0,h*.5f+s*.693f,.098f),V(.03f,.113f,.018f),0x8c704a);
        }
        Vector3 latch=V(panelWidth*.407f,.926f,.114f);
        metal.Box(latch,V(.071f,.238f,.021f),0x806847);
        slab["polished"].Rod(latch,latch+Z*.081f,.024f,0x987944,12);
        slab["polished"].Rod(latch+Z*.067f,latch+Z*.077f-X*.159f,.021f,0xb9a777,11);
        var pivot=baseP-X*(panelWidth*.5f)+Z*.073f;
        Basis swing=RY(bakery?1.09f:0);
        m.Add(slab,pivot+swing.X*(panelWidth*.5f),swing);
        var step=m["slab"];
        for(int k=0;k<3;k++){
            float z=.99f-k*.361f;
            float y=.146f-k*.006f-(2-k)*.124f;
            step.Box(baseP+V(0,y-.338f,z),V(1.979f-k*.109f,.368f,.407f),0xac9379,default,.864f);
            step.Round(baseP+V(0,y-.186f,z+.015f),V(2.011f-k*.107f,.082f,.431f),.018f,0xc0ad8e,2,default,1.195f);
        }
        for(int j=0;j<=4;j++){
            var nail=baseP+V((j-2)*.214f,.019f,.319f);
            brass.Disk(nail,Y,.011f,0x956f4e,9);
        }
        if(!bakery)return;
        foreach(int sign in new[]{-1,1}){
            m["planks"].Box(V(sign*4.043f,1.71f,-1.182f),V(.11f,2.54f,2.421f),0x926a47,default,1.169f);
            m["planks"].Box(V(sign*1.166f,1.74f,-.187f),V(.224f,2.26f,.321f),0x865337,default,.95f);
        }
        // The near rack, rear rack and open door occlude one another as the truck passes.
        var back=m["loaf"];
        back.Box(V(0,1.68f,-2.36f),V(9.83f,2.52f,.066f),0x6e5138,default,1.35f);
        var r=new Dice(39391);
        for(int k=0;k<4;k++){
            var shelf=V(0,.691f+k*.415f,-1.908f);
            back.Box(shelf,V(8.522f,.051f,.603f),0x987c65);
            for(int l=-4;l<=4;l++)Loaf(trim,shelf+V(l*.367f,.022f,r.Range(-.056f,.104f)),r.Range(.243f,.318f),r.Next(),ref r);
        }
        for(int k=-3;k<=3;k++)back.Box(V(k*1.231f,1.403f,-2.21f),V(.074f,2.05f,.616f),0xa0846d);
        Pendant(m,trim,V(0,2.379f,-1.227f),.181f);
    }

    static void ShowcaseWindow(Model m,Model trim,Vector3 foot,float w,float h,ref Dice r)
    {
        var wood=m["oak"];var shelves=m["loaf"];
        var centre=foot+Y*h*.5f;
        uint casing=0xa28565;
        for(int j=-2;j<=2;j++){
            var x=j*(w*.5f-.041f)*.5f;
            wood.Box(centre+V(x,0,.097f),V(Abs(j)==2?.089f:.054f,h,.094f),casing,default,.844f);
            trim["steel"].Box(centre+V(x,0,.147f),V(.013f,h-.087f,.011f),0x6e5231);
        }
        m["boutique"].Rect(centre+Z*.034f,X*w,-Y*h,White,Z);
        for(int j=0;j<3;j++){
            var y=j*h/3+.046f;
            wood.Box(foot+V(0,y,.092f),V(w,j==0?.084f:.044f,.117f),casing,default,.724f);
            var ledge=foot+V(0,y,-.398f);
            shelves.Box(ledge,V(w,.042f,.522f),0xb59578);
            for(int k=-3;k<=3;k++){
                if(r.Coin(.091f))continue;
                var pos=ledge+V(k*.307f,.021f,r.Range(-.112f,.113f));
                Loaf(trim,pos,r.Range(.202f,.304f),r.Range(-.37f,.238f),ref r);
            }
            for(int k=-1;k<=1;k+=2)shelves.Box(ledge+X*(w*.5f-.059f)*k+Y*.194f,V(.046f,.39f,.39f),0x987764);
        }
        for(int j=-1;j<=1;j+=2)Pendant(m,trim,foot+V(j*.535f,h+.094f,-.42f),.147f);
    }
    static void Loaf(Model trim,Vector3 centre,float width,float angle,ref Dice r)
    {
        var b=trim["loaf"];
        var tilt=RY(angle);
        float h=width*r.Range(.26f,.345f);
        centre+=Y*(h*.841f);
        trim["contact_foot"].Rect(centre-Y*(h*.836f),tilt.X*width*2.1f,tilt.Z*width*1.572f,White,Y);
        uint toast=Blend(0x964d21,0xc8924f,r.Next());
        b.Ellipsoid(centre,V(width*.5f,h,width*.364f),toast,11,7,tilt);
        for(int j=-1;j<=1;j++){
            var cross=centre+tilt.X*(j*width*.187f)+Y*(h*(1-.074f*Abs(j)));
            b.Ellipsoid(cross,V(width*.039f,.006f,width*(.246f-.059f*Abs(j))),0xd3a569,7,4,tilt*RY(.372f)*RZ(-j*.327f));
        }
    }
    static void Pendant(Model m,Model trim,Vector3 p,float r)
    {
        var copper=m["steel"];var wire=trim["iron"];
        copper.Lathe(p,Y,[(-.036f,r),(-.012f,r*.976f),(.025f,r*.904f),(.073f,r*.684f),(.095f,.042f),(.171f,.038f)],0xaa6c42,16);
        wire.Rod(p+Y*.142f,p+Y*(2.977f-p.Y),.007f,0x393631,7);
        trim["polished"].Torus(p-Y*.032f,Y,r,.008f,0xb28949,20,6);
        m["edison"].Disk(p-Y*.034f,-Y,r*.969f,0xffdb91,18);
        trim["edison"].Ellipsoid(p-Y*.039f,V(.038f,.041f,.038f),0xffcf70,9,6);
    }

    static void Awning(Model m,Model detail)
    {
        const int strips=33;
        const float breadth=8.774f;
        var steel=m["iron"];var tube=detail["iron"];
        var cloth=m["cloth"];
        float panel=breadth/strips;
        Vector3 Canopy(float x,float t)=>V(x,3.126f-.48f*t-.088f*Sin(t*PI)+.013f*Cos(x*PI*2/panel),.104f+1.543f*t);
        for(int i=0;i<strips;i++){
            float x0=panel*(i-strips*.5f);
            uint dye=i%2==0?0x9c4a3bu:0xe9dcc9u;
            for(int u=0;u<5;u++){
                float left=x0+panel*u*.2f,right=left+panel*.2f;
                for(int v=0;v<7;v++){
                    Vector3 a=Canopy(left,v/7f),b=Canopy(right,v/7f),c=Canopy(right,(v+1)/7f),d=Canopy(left,(v+1)/7f);
                    cloth.Quad(a,b,c,d,dye,Y);
                    cloth.Quad(a,b,c,d,Tint(dye,.777f),-Y);
                }
                Vector3 p=Canopy(left,1),q=Canopy(right,1);
                Vector3 Fringe(Vector3 t)=>t-Y*(.193f+.025f*Sin(PI*(t.X+4.374f)/panel))+Z*.016f;
                cloth.Quad(p,q,Fringe(q),Fringe(p),dye,Z);
                cloth.Quad(p,q,Fringe(q),Fringe(p),Tint(dye,.75f),-Z);
                detail["plain"].Rod(Fringe(p),Fringe(q),.006f,0xd4bf9e,5,false);
            }
        }
        for(int s=-1;s<=1;s+=2){
            float x=s*(breadth*.5f-.075f);
            steel.Rod(V(x,2.11f,0),Canopy(x,1),.026f,0x443b33,8);
            tube.Rod(V(x,2.629f,0),Canopy(x,.873f),.014f,0x393633,6);
            tube.Rod(V(x,2.089f,.011f),V(x,2.796f,.011f),.037f,0x453837,8);
        }
        steel.Rod(V(-breadth*.5f,3.124f,.118f),V(breadth*.5f,3.124f,.118f),.047f,0x4b372d,10);
        steel.Rod(Canopy(-breadth*.5f,1),Canopy(breadth*.5f,1),.03f,0x4b3931,9);
    }
}
