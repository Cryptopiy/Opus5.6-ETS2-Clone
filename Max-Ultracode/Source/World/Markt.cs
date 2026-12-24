using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public static partial class Town
{
    static void MarketGoods(Materials mats,Instances items)
    {
        foreach(string name in new[]{"kalk","beaver"}){
            var surface=mats.Custom(name,"market",true);
            surface.SetShaderParameter("skin",mats.Tex(name+".png"));
            surface.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
            surface.SetShaderParameter("grain",mats.Tex((name=="beaver"?"shingle":"plaster")+"_nr.png"));
            surface.SetShaderParameter("roof",name=="beaver");
        }
        var print=mats.Custom("schrift","print");
        print.SetShaderParameter("ink",mats.Tex("schrift.png"));
        print.SetShaderParameter("dust",mats.Tex("noise.png"));
        var ivy=mats.Custom("rambler","laub");
        ivy.SetShaderParameter("crown",mats.Tex("fl2_efeu.res"));
        ivy.SetShaderParameter("relief",mats.Tex("fl2_efeu_d.res"));
        ivy.SetShaderParameter("balance",V(.52f,.53f,.40f));
        ivy.SetShaderParameter("gloss",.17f);ivy.SetShaderParameter("glow",.50f);
        ivy.SetShaderParameter("tiers",true);
        ivy.SetShaderParameter("burden",.36f);
        ivy.SetShaderParameter("horizon",new Vector2(160,214));
        for(int i=0;i<4;i++)items.Add("rambler"+i,Rambler(i),242,0,Shadow.On,1,.28f);
        var loaf=mats.Custom("loaf","bakery");
        loaf.SetShaderParameter("speck",mats.Tex("noise.png"));
        loaf.SetShaderParameter("board",mats.Tex("oak.jpg"));
        mats.Custom("boutique","shopwindow").SetShaderParameter("rain",mats.Tex("noise.png"));
        mats.Emit("edison",2.75f,.91f,.38f);
        items.Add("baguettes",BakeryBasket(),87,0,Shadow.On,VehicleArt.Fine);
        items.Add("bistro",Terrace(),161,0,Shadow.On,VehicleArt.Fine);
        items.Add("bentwood",Chair(),161,0,Shadow.On,VehicleArt.Fine);
    }
    // A carpet of ivy one unit wide and tall. The callers stretch it over a corner or
    // above a door, so the cards are drawn narrow here and come out square on the wall.
    // Two tiles are closed mats of 1.25 m, the other two are the loose ends of the vines.
    static Model Rambler(int key)
    {
        var m=new Model();
        var s=m["rambler"];
        var r=new Dice(key*65136+864215);
        bool hangs=key>1;
        float wide=hangs?2.5f:1.75f,tall=hangs?1.7f:4.2f;
        float phase=r.Next()*Tau;
        // Ragged outline: full at the root, fingers at the far end.
        float Reach(float t)=>hangs?
            (.50f-.22f*t)*(1+.20f*Sin(t*9+phase)):
            Lerp(.49f,.20f,Pow(t,1.2f))*(1+.24f*Sin(t*8.3f+phase)+.13f*Sin(t*21+phase*2));
        void Sheet(float cx,float cy,float size,float roll,bool mat,float lift)
        {
            var up=V(Sin(roll),Cos(roll),0);var side=V(Cos(roll),-Sin(roll),0);
            int cell=mat?r.Pick(2):2+r.Pick(2);
            bool flip=r.Coin();
            uint tint=Blend(0xc9d2b4,0xfffaea,r.Next());
            float tilt=r.Range(-.05f,.05f),sky=mat?.80f:.92f;
            for(int b=0;b<=2;b++)for(int a=0;a<=2;a++){
                float u=a*.5f-.5f,v=b*.5f-.5f;
                var at=V(cx*wide,cy*tall,lift)+side*(u*size)+up*(v*size);
                // The middle of a mat stands off the wall, its rim lies on it.
                at.Z+=.055f*(1-2*u*u-2*v*v)+tilt*u;
                if(!hangs&&at.Y<.0f)at.Y=0;
                var normal=V(u*.8f+at.X/wide*.6f,.20f+v*.4f,1).Normalized();
                float tu=cell%2*.5f+.004f+(flip?1-a*.5f:a*.5f)*.492f,tv=cell/2*.5f+.004f+(1-b*.5f)*.492f;
                int ix=s.Vert(V(at.X/wide,at.Y/tall,Max(.012f,at.Z)),normal,new(tu,tv),tint,new(sky*(.86f+.14f*b*.5f),.05f+.10f*b));
                s.Extra.AddRange([128,128,150,205]);
                if(a*b>0)s.Grid(ix-4,ix-3,ix,ix-1);
            }
        }
        int rows=hangs?2:6;
        for(int j=0;j<rows;j++){
            float t=(j+.38f)/rows;
            float edge=Reach(t)*wide;
            int across=Math.Max(1,(int)Round(edge*2/.78f));
            for(int i=0;i<across;i++){
                float x=((i+.5f)/across*2-1)*Max(.0f,edge-.36f)+r.Range(-.10f,.10f)+(hangs?0:.10f*Sin(t*5+phase)*wide);
                Sheet(x/wide,(hangs?-t:t)+r.Range(-.03f,.03f),r.Range(.92f,1.16f),r.Range(-.35f,.35f),true,r.Range(.0f,.05f));
            }
        }
        int ends=hangs?7:12;
        for(int i=0;i<ends;i++){
            float t=Pow((i+r.Next())/ends,.8f);
            float edge=Reach(t),x=(i%2==0?1:-1)*edge*r.Range(.72f,1.08f);
            if(!hangs&&i>ends-4)x=r.Range(-.7f,.7f)*edge;
            float roll=hangs?PI+x*r.Range(-.5f,.7f):Sign(x)*r.Range(.05f,.85f)*(1-.6f*t);
            Sheet(x+(hangs?0:.10f*Sin(t*5+phase)),hangs?-t:Min(.97f,t),r.Range(.80f,1.15f),roll,false,r.Range(.02f,.07f));
        }
        return m;
    }
    static void Fachwerk(Model m,Model detail,float span,int panels,bool side,Design plan)
    {
        var oak=m["oak"];var trim=detail["oak"];
        var h=plan.Eave;
        const uint brown=0x9a8673;
        foreach(float y in new[]{3.146f,3.319f,3.821f,5.755f,6.178f}){
            bool major=y<3.36f||y>6;
            oak.Box(V(0,y,.048f),V(span+.18f,major?.18f:.125f,.142f),brown,default,1.43f);
        }
        float dx=span/panels;
        for(int i=0;i<=panels;i++){
            float x=i*dx-span*.5f;
            bool end=i==0||i==panels;
            oak.Box(V(x,end?3.339f:4.71f,.03f),V(.19f,end?5.86f:3.039f,.174f),brown,default,1.341f);
            if(i==panels)continue;
            var centre=V(x+dx*.5f,0,.026f);
            bool braced=i%3!=1;
            for(int k=-1;k<=1;k+=2){
                float p=Min(.89f,.351f*dx)*k;
                oak.Box(centre+V(p,4.728f,.0f),V(.13f,2.693f,.133f),0x897562,default,1.316f);
                float step=k*(dx*.5f-.06f);
                if(Abs(p-step)>.302f){
                    float shoulder=braced?3.89f:5.627f;
                    float target=braced?5.657f:3.93f;
                    oak.Beam(centre+V(p,shoulder,.007f),centre+V(step,target,.007f),.124f,.139f,brown,Z,1.184f);
                }
                trim.Beam(centre+V(p*.92f,3.837f,.025f),centre+V(.039f*k,3.366f,.025f),.086f,.11f,brown,Z,1.11f);
                trim.Rod(centre+V(p,3.812f,.086f),centre+V(p,3.812f,.116f),.024f,0x64513c,7);
            }
        }
        if(!side)return;
        for(int i=-3;i<=3;i++){
            float x=i*span*.116f;
            float high=plan.Peak-Abs(x)*plan.Pitch;
            if(Abs(x)<.68f)continue;
            oak.Box(V(x,(h+high)*.5f,.033f),V(.15f,.05f+high-h,.135f),brown,default,2.08f);
        }
        for(int i=-1;i<=1;i+=2)
            oak.Beam(V(i*(span*.49f),h-.018f,.062f),V(0,plan.Peak,.062f),.196f,.189f,0x8c755e,Z,1.119f);
    }
    static void Arcade(Model m,Model trim,Design plan,int i,ref Dice r)
    {
        bool bakery=i==18;
        float half=plan.Breadth*.5f;
        var lime=m["kalk"];var trimStone=m["form"];
        const float low=.397f,high=3.283f;
        void Skin(float a,float b,float y,float end,float top){
            if(b<=a)return;
            int k=lime.Count;
            foreach(var pos in new[]{V(a,y,0),V(b,end,0),V(b,top,0),V(a,top,0)})
                lime.Vert(pos,Z,new(pos.X/plan.Tile+.163f,-pos.Y/plan.Tile+.76f),plan.Tone);
            lime.Grid(k,k+1,k+2,k+3);
        }
        int count=bakery?1:2;
        float edge=-half;
        for(int slot=-count;slot<=count;slot++){
            bool door=slot==0,storefront=bakery&&!door;
            float cx=slot*(bakery?2.611f:plan.Breadth/plan.Bays);
            float w=door?(bakery?1.342f:1.482f):storefront?2.337f:1.337f;
            float from=door?.462f:storefront?.867f:1.041f;
            float to=door?2.395f:storefront?2.036f:2.527f;
            float rise=door?.394f:storefront?.629f:0;
            float a=cx-w*.5f,b=a+w;
            Skin(edge,a,low,low,high);
            Skin(a,b,low,low,from);
            edge=b;
            var reveal=m["kalk"];
            uint detail=Tint(plan.Tone,.76f);
            const float depth=.227f;
            for(int k=-1;k<=1;k+=2){
                float x=cx+k*w*.5f;
                reveal.Quad(V(x,from,0),V(x,to,0),V(x,to,-depth),V(x,from,-depth),detail,-k*X,(to-from)/plan.Tile,depth/plan.Tile);
                if(door){
                    trimStone.Box(V(x+k*.094f,(from+to)*.5f,.02f),V(.178f,to-from,.191f),0xc7b192,default,1.237f);
                    trimStone.Box(V(x+k*.089f,to,.052f),V(.262f,.121f,.26f),0xcbbc9e,default,1.163f);
                }
            }
            if(rise>0){
                Arch(m,trim,V(cx,to,0),w,rise,door,storefront);
                for(int j=0;j<24;j++){
                    var t=PI-j*PI/24;
                    var u=PI-(j+1)*PI/24;
                    Skin(cx+Cos(t)*w*.5f,cx+Cos(u)*w*.5f,to+Sin(t)*rise,to+Sin(u)*rise,high);
                }
            }else Skin(a,b,to,to,high);
            var baseP=V(cx,from,-.173f);
            if(door){
                Entry(m,trim,baseP,w,to-from,bakery);
            }else if(storefront){
                ShowcaseWindow(m,trim,baseP,w,to-from,ref r);
                trimStone.Box(V(cx,from-.077f,-.044f),V(w+.318f,.158f,.413f),0xd6c4ac,default,1.44f);
                m["oak"].Box(V(cx,from-.069f,-.424f),V(w+.237f,.127f,.439f),0xb98451,default,1);
            }else Window(m,trim,baseP,w,to-from,plan.Frame,plan.Shutter,r.Next(),true);
        }
        Skin(edge,half,low,low,high);
        if(bakery){
            Awning(m,trim);
            m["schrift"].Rect(V(0,3.534f,.014f),X*5.369f,-Y*.788f,White,Z,1,.1494f);
        }
        TavernSign(m,trim,bakery);
        var ceiling=V(0,2.981f,-1.211f);
        m["planks"].Box(ceiling,V(2*half,.082f,2.39f),0xa19378,default,1.91f);
        m["oak"].Box(V(0,.387f,-1.274f),V(half*2,.09f,2.498f),0xbba084,default,1.748f);
    }
}
