using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

/// <summary>Masonry that belongs to an opening or a gable. The same curve drives the hole in
/// the wall, the joinery behind it and the ring of voussoirs, so they cannot drift apart.</summary>
public static partial class Town
{
    const int HeadSteps=12;
    const float Reveal=.224f;
    internal static bool ArchedHead(int plan)=>plan is 0 or 4 or 6 or 9 or 22 or 24 or 25 or 27;
    // Segmental head, relative to the middle of the springing line. pad grows outwards.
    static Vector2 Head(float t,float width,float pad=0)
    {
        float half=width*.5f,rise=width*.132f;
        float radius=(half*half+rise*rise)/(2*rise);
        float open=Asin(half/radius);
        float a=Lerp(-open,open,t);
        return new(Sin(a)*(radius+pad),Cos(a)*(radius+pad)-(radius-rise));
    }

    // Wall above an arched opening. Replaces the flat panel and the flat upper reveal.
    static void HeadPanel(Surface skin,float left,float right,float springing,float high,float tile,uint tone)
    {
        float width=right-left,cx=(left+right)*.5f;
        uint deep=Tint(tone,.8f);
        for(int j=0;j<HeadSteps;j++){
            var a=Head((float)j/HeadSteps,width)+new Vector2(cx,springing);
            var b=Head((j+1f)/HeadSteps,width)+new Vector2(cx,springing);
            int t=skin.Count;
            foreach(var p in new[]{a,b,new Vector2(b.X,high),new Vector2(a.X,high)})
                skin.Vert(V(p.X,p.Y,0),Z,new(p.X/tile,-p.Y/tile),tone);
            skin.Grid(t,t+1,t+2,t+3);
            skin.Quad(V(a.X,a.Y,0),V(b.X,b.Y,0),V(b.X,b.Y,-Reveal),V(a.X,a.Y,-Reveal),deep,-Y,(b.X-a.X)/tile,Reveal/tile);
        }
    }

    /// <summary>Arched head of a window: the closing piece of the frame, a brick-on-edge or
    /// dressed stone ring with mortar, and toothed bricks down both sides of the opening.
    /// foot is the sill line at the depth of the frame, exactly as passed to Window.</summary>
    static void Architrave(Model m,Model detail,Vector3 foot,float w,float h,uint frame,bool stone,int seed)
    {
        var wood=m["pineframe"];var ring=m["form"];var close=detail["form"];
        var spring=foot+Y*h;
        Vector3 At(float t,float pad,float z){var q=Head(t,w,pad);return V(spring.X+q.X,spring.Y+q.Y,z);}
        // Timber head of the frame follows the curve and laps the soffit by a few millimetres.
        float face=foot.Z+.094f;
        for(int j=0;j<HeadSteps;j++){
            float t0=(float)j/HeadSteps,t1=(j+1f)/HeadSteps;
            var a=At(t0,.004f,face);var b=At(t1,.004f,face);
            var c=V(b.X,spring.Y-.004f,face);var d=V(a.X,spring.Y-.004f,face);
            wood.Quad(d,c,b,a,frame,Z,(b.X-a.X)*1.3f,.2f,new(a.X*1.3f,.31f));
            // A shallow bead makes the edge read against the masonry.
            wood.Quad(At(t0,.003f,face+.019f),At(t1,.003f,face+.019f),At(t1,-.037f,face+.019f),At(t0,-.037f,face+.019f),frame,Z,.1f,.04f);
            wood.Quad(At(t0,-.037f,face+.019f),At(t1,-.037f,face+.019f),At(t1,-.037f,face),At(t0,-.037f,face),Tint(frame,.78f),-Y,.1f,.02f);
        }
        const float skin=.013f;
        float depth=stone?.268f:.236f;
        float arc=w*1.045f;
        int n=Math.Max(5,(int)Round(arc/(stone?.176f:.0815f)))|1;
        float gap=(stone?.009f:.0125f)/arc;
        uint mortar=stone?0xb9ac95u:0xc6b59cu;
        // Bedding behind the ring keeps the joints pale instead of showing the wall pattern.
        for(int j=0;j<HeadSteps;j++){
            float t0=(float)j/HeadSteps,t1=(j+1f)/HeadSteps;
            ring.Quad(At(t0,-.001f,.005f),At(t1,-.001f,.005f),At(t1,depth+.012f,.005f),At(t0,depth+.012f,.005f),mortar,Z,.12f,.2f,new(t0*.7f,.13f));
        }
        for(int j=0;j<n;j++){
            float t0=(j+0f)/n+gap*.5f,t1=(j+1f)/n-gap*.5f;
            float r=Hash(seed*53+j*7),q=Hash(seed*31+j*13+5);
            bool key=stone&&j==n/2;
            float top=depth*(key?1.17f:1)-(.012f*q);
            float lift=skin+(key?.021f:.007f*r);
            uint col=stone?Blend(0xe6d3b4,0xc7b395,r):r>.86f?0xd9a878u:r<.12f?0x7d4635u:Blend(0xc76f4c,0xa4553c,q);
            var a=At(t0,-.002f,lift);var b=At(t1,-.002f,lift);var c=At(t1,top,lift);var d=At(t0,top,lift);
            var uv=new Vector2(r*3.1f,q*2.7f);
            ring.Quad(a,b,c,d,col,Z,.081f,depth,uv);
            var back=-Z*(lift-.004f);
            uint shade=Tint(col,.74f);
            ring.Quad(a,d,d+back,a+back,shade,a-b,.05f,depth,uv);
            ring.Quad(b,c,c+back,b+back,shade,b-a,.05f,depth,uv);
            ring.Quad(d,c,c+back,d+back,shade,d-a,.05f,.08f,uv);
            // The reveal side of each voussoir turns under the arch.
            ring.Quad(a,b,b-Z*(Reveal-.09f),a-Z*(Reveal-.09f),shade,-Y,.08f,.12f,uv);
        }
        // Toothed jambs. A header alternates with a stretcher, as laid by the bricklayer.
        float course=stone?.279f:.0772f;
        int rows=(int)Round(h/course);
        float pitch=h/rows;
        for(int side=-1;side<=1;side+=2)for(int j=0;j<rows;j++){
            float r=Hash(seed*17+j*29+side*911),q=Hash(seed*71+j*3+side*57);
            float wide=stone?(j%2==0?.31f:.19f):(j%2==0?.232f:.113f);
            uint col=stone?Blend(0xe2cfb0,0xc4b093,r):r>.83f?0xd4a375u:r<.1f?0x824b39u:Blend(0xc2704e,0xa65b41,q);
            var at=V(foot.X+side*(w*.5f+wide*.5f),foot.Y+(j+.5f)*pitch,.0055f+.003f*q);
            close.Rect(at,X*(wide-.011f),-Y*(pitch-.0115f),col,Z,wide,.077f,new(r*2.9f,q*3.7f));
        }
    }

    /// <summary>Ledged back door of the bakery: tarred boards with four small panes, dressed quoins,
    /// a worn lintel, three hollowed steps and a wrought lantern bracket.</summary>
    static void YardDoor(Model m,Model detail,Vector3 foot,float w,float h)
    {
        var stone=m["form"];var oak=m["oak"];var iron=detail["iron"];
        float half=w*.5f;
        int rows=7;
        for(int side=-1;side<=1;side+=2)for(int j=0;j<rows;j++){
            float q=Hash(j*37+side);float wide=j%2==0?.33f:.2f;
            stone.Round(V(foot.X+side*(half+wide*.5f-.012f),foot.Y+(j+.5f)*h/rows,-.071f+.007f*q),V(wide,h/rows-.011f,.213f),.013f,Blend(0xf6e8cb,0xcfc0a4,q),1,default,.71f);
        }
        stone.Round(foot+V(0,h+.132f,.105f),V(w+.71f,.268f,.225f),.017f,0xe4d6bb,2,RZ(-.004f),.9f);
        float leaf=w-.05f;
        for(int j=0;j<6;j++){
            float q=Hash(j*13+3),x=(j-2.5f)*leaf/6;
            oak.Box(foot+V(x,h*.5f,.021f+.003f*q),V(leaf/6-.007f,h-.03f,.045f),Blend(0x5e6a71,0x7d8b93,q),default,.97f);
        }
        // Glazed upper light set into the boards.
        var pane=foot+V(0,1.66f,.061f);
        m["window"].Rect(pane-Z*.006f,X*.56f,-Y*.6f,0x39444a,Z);
        for(int k=-1;k<=1;k++){
            oak.Box(pane+X*k*.285f,V(k==0?.035f:.062f,.66f,.045f),0x7b8991,default,.6f);
            oak.Box(pane+Y*k*.305f,V(.63f,k==0?.033f:.062f,.043f),0x7b8991,default,.6f);
        }
        foreach(float y in new[]{.33f,1.17f})oak.Box(foot+V(0,y,.057f),V(leaf*.97f,.133f,.031f),0x707e86,default,.9f);
        foreach(float y in new[]{.33f,1.17f}){
            iron.Box(foot+V(-leaf*.21f,y,.077f),V(leaf*.56f,.043f,.009f),0x37302a);
            iron.Rod(foot+V(leaf*.075f,y,.075f),foot+V(leaf*.075f,y,.083f),.033f,0x37302a,12);
            iron.Rod(foot+V(-leaf*.49f,y-.06f,.079f),foot+V(-leaf*.49f,y+.06f,.079f),.016f,0x37302a,8);
            for(int j=0;j<4;j++)iron.Rod(foot+V(-leaf*(.43f-.13f*j),y,.079f),foot+V(-leaf*(.43f-.13f*j),y,.088f),.0095f,0x51463b,6);
        }
        iron.Box(foot+V(leaf*.4f,1.02f,.052f),V(.052f,.21f,.012f),0x3a332c);
        iron.Tube([foot+V(leaf*.4f,1.09f,.056f),foot+V(leaf*.4f,1.075f,.104f),foot+V(leaf*.4f,.985f,.107f),foot+V(leaf*.4f,.955f,.058f)],.0085f,0x4a4138,7);
        // Steps hollowed by use. The middle of each nosing sits lower than its ends.
        for(int k=0;k<3;k++){
            float y=foot.Y-.027f-k*.137f,z=.17f+k*.317f;
            const int cuts=8;
            float wide=1.71f+k*.17f;
            for(int j=0;j<cuts;j++){
                float a=(j+.5f)/cuts*2-1;
                float sag=-.021f*(1-a*a);
                stone.Round(V(foot.X+a*wide*.5f,y-.16f+sag,z-.17f),V(wide/cuts+.004f,.33f,.52f),.021f,Blend(0xe5d9c2,0xbdb19a,Hash(k*5+j*3)),1,default,.83f);
            }
        }
        var arm=foot+V(half+.47f,1.98f,.168f);
        iron.Tube([arm-Y*.22f,arm+V(0,-.05f,.09f),arm+V(0,.09f,.21f),arm+V(0,.1f,.33f),arm+V(0,.03f,.36f)],.011f,0x352f29,7);
        iron.Box(arm-Y*.08f+Z*.004f,V(.045f,.34f,.012f),0x352f29);
        var lamp=arm+V(0,-.13f,.36f);
        iron.Rod(lamp+Y*.115f,lamp+Y*.2f,.108f,0x352f29,6,true,.021f);
        iron.Rod(lamp-Y*.15f,lamp-Y*.115f,.074f,0x352f29,6,true,.09f);
        m["street_lamp"].Rod(lamp-Y*.112f,lamp+Y*.112f,.066f,0xffd29a,6,true,.083f);
        for(int j=0;j<6;j++)iron.Rod(lamp-Y*.115f+Heading(j*Tau/6)*.073f,lamp+Y*.117f+Heading(j*Tau/6)*.092f,.0055f,0x352f29,5);
    }

    /// <summary>Gable above the eaves with a real opening, a loft window or a pair of slits, a
    /// date stone, a corbelled verge under the roof and an iron vent near the apex.</summary>
    static void Attic(Model m,Model detail,Surface skin,float span,float h,Design plan,float tile,uint tone,float seed,int i)
    {
        float s=span*.5f,low=h-.016f,peak=plan.Peak+.019f;
        float slope=(peak-low)/s;
        float Edge(float x)=>peak-Abs(x)*slope;
        void Fill(params Vector2[] p){
            int t=skin.Count;
            foreach(var q in p)skin.Vert(V(q.X,q.Y,0),Z,new(q.X/tile,-q.Y/tile),tone);
            for(int k=2;k<p.Length;k++)skin.Tri(t,t+k-1,t+k);
        }
        float room=peak-low;
        // Low, wide gables get a pair of small lights. Tall ones get one window and a slit above it.
        bool twin=i%5==3&&room>3.1f;
        float w=twin?.553f:i%4==2?.702f:.846f;
        float tall=twin?.758f:i%3==0?1.196f:1.044f;
        bool arch=ArchedHead(i)&&!twin;
        float sill=low+(twin?.688f:.536f);
        float over=arch?w*.132f+.31f:.34f;
        float axis=twin?.692f:0;
        while(sill+tall+over>Edge(axis+w*.5f)&&tall>.55f)tall-=.06f;
        float top=sill+tall;
        // Vertical bays between the openings. Every edge is shared, there are no T-junction cracks.
        float[] cuts=twin?[-axis-w*.5f,-axis+w*.5f,axis-w*.5f,axis+w*.5f]:[-w*.5f,w*.5f];
        Fill(new(-s,low),new(cuts[0],low),new(cuts[0],Edge(cuts[0])));
        Fill(new(cuts[^1],low),new(s,low),new(cuts[^1],Edge(cuts[^1])));
        if(twin)Fill(new(cuts[1],low),new(cuts[2],low),new(cuts[2],Edge(cuts[2])),new(0,peak),new(cuts[1],Edge(cuts[1])));
        for(int k=0;k<cuts.Length;k+=2){
            float a=cuts[k],b=cuts[k+1],cx=(a+b)*.5f;
            Fill(new(a,low),new(b,low),new(b,sill),new(a,sill));
            if(arch){
                float brow=top+w*.132f+.02f;
                HeadPanel(skin,a,b,top,brow,tile,tone);
                Fill(new(a,brow),new(b,brow),new(b,Edge(b)),new(0,peak),new(a,Edge(a)));
            }
            else if(twin)Fill(new(a,top),new(b,top),new(b,Edge(b)),new(a,Edge(a)));
            else Fill(new(a,top),new(b,top),new(b,Edge(b)),new(0,peak),new(a,Edge(a)));
            uint deep=Tint(tone,.8f);
            for(int side=-1;side<=1;side+=2){
                float x=side<0?a:b;
                skin.Quad(V(x,sill,0),V(x,top,0),V(x,top,-Reveal),V(x,sill,-Reveal),deep,-X*side,tall/tile,Reveal/tile);
            }
            skin.Quad(V(a,sill,0),V(b,sill,0),V(b,sill,-Reveal),V(a,sill,-Reveal),deep,Y,w/tile,Reveal/tile);
            if(!arch)skin.Quad(V(a,top,0),V(b,top,0),V(b,top,-Reveal),V(a,top,-Reveal),deep,-Y,w/tile,Reveal/tile);
            var foot=V(cx,sill,-.168f);
            Window(m,detail,foot,w,tall,plan.Frame,0,Wrap(seed+k*.37f,1),true,arch);
            if(arch)Architrave(m,detail,foot,w,tall,plan.Frame,plan.Wall=="keuper",i*911+k);
        }
        var stone=m["form"];var iron=detail["iron"];
        // The verge steps out in two courses below the boards. It hides the raking cut of the wall.
        float run=new Vector2(s,peak-low).Length();
        for(int side=-1;side<=1;side+=2){
            var eave=V(side*s,low,0);var crest=V(0,peak,0);
            var dir=(crest-eave)/run;
            var normal=V(-dir.Y*side,dir.X*side,0)*-1;
            if(normal.Y>0)normal=-normal;
            for(int c=0;c<2;c++){
                var shift=normal*(.128f+c*.077f)+Z*(.019f-.0095f*c);
                stone.Beam(eave+shift+dir*.07f,crest+shift-dir*(.05f+c*.03f),.072f,.05f,c==0?0xcaa585u:0xb58c6eu,Z,.61f);
            }
            // Corner stones carry the thrust of the verge.
            stone.Box(eave+V(-side*.152f,.09f,.021f),V(.334f,.231f,.069f),0xd8c8ab,default,1.13f);
        }
        float vent=peak-.74f;
        if(vent>top+(arch?.58f:.42f)&&Edge(.17f)>vent+.21f){
            m["black"].Box(V(0,vent,.004f),V(.116f,.303f,.012f),0x1b1915);
            stone.Box(V(0,vent-.188f,.017f),V(.264f,.067f,.071f),0xcdbda2,default,1.2f);
            for(int k=0;k<4;k++)iron.Box(V(0,vent-.108f+k*.073f,.016f),V(.139f,.013f,.021f),0x4c443a,RX(-.61f));
        }
        else if(i%2==0&&!twin){
            // Date stone between the loft floor and the sill.
            stone.Box(V(0,low+.236f,.019f),V(.61f,.267f,.063f),0xd9cab1,default,1.02f);
            detail["form"].Box(V(0,low+.236f,.055f),V(.511f,.183f,.014f),0xb7a78d,default,1.02f);
        }
    }

    /// <summary>Wall ties at the floors. A rod runs through the joist and is held by a plate on
    /// the outer face. They sit between the openings and stand clear of the masonry.</summary>
    static void WallIrons(Model detail,Design plan,int i,int side,int windows)
    {
        // Timber-framed walls carry their loads through the posts, there is nothing to tie.
        if(i==19)return;
        float span=plan.Length,cell=span/windows;
        const float off=.034f;
        var iron=detail["iron"];
        Span<float> bays=stackalloc float[4];
        Span<Vector3> path=stackalloc Vector3[17];
        int count=0;
        if(windows==1){bays[count++]=-span*.292f;bays[count++]=span*.292f;}
        else{
            bays[count++]=-span*.5f+.473f;bays[count++]=0;bays[count++]=span*.5f-.473f;
        }
        for(int story=1;story<=plan.Levels;story++){
            bool eave=story==plan.Levels;
            float y=eave?plan.Eave-.187f:.397f+2.886f*story+.057f;
            for(int k=0;k<count;k++){
                if(eave&&k!=0&&k!=count-1)continue;
                float r=Hash(i*317+side*41+story*13+k);
                if(r<.09f)continue;
                var c=V(bays[k],y,off);
                uint col=Blend(0x4a423a,0x5d3b28,r);
                float turn=(r-.5f)*.16f;
                switch(i%4){
                    case 0:
                    case 3 when !eave:
                        // Saltire of two forged bars, one lies over the other.
                        for(int a=-1;a<=1;a+=2)
                            iron.Box(c+Z*(a*.0055f),V(.047f,.527f,.012f),col,RZ(a*.785f+turn));
                        break;
                    case 1:
                        iron.Box(c,V(.058f,.641f,.014f),col,RZ(turn));
                        iron.Box(c+Z*.017f,V(.171f,.033f,.021f),Tint(col,1.17f),RZ(turn+.09f));
                        for(int a=-1;a<=1;a+=2)iron.Ellipsoid(c+RZ(turn)*V(0,a*.324f,0),V(.043f,.036f,.011f),col,9,5);
                        break;
                    case 2:
                        // S-shaped plate, drawn as a flattened bar along two half circles.

                        for(int l=0;l<17;l++){
                            float t=l/16f*2-1;
                            float bend=Sin(t*PI)*.131f;
                            path[l]=c+RZ(turn)*V(bend,t*.271f,0);
                        }
                        for(int l=1;l<17;l++)iron.Beam(path[l-1],path[l],.012f,.044f,col,X);
                        break;
                    default:
                        iron.Rod(c-Z*.011f,c+Z*.009f,.132f,col,18);
                        iron.Torus(c+Z*.009f,Z,.117f,.0135f,Tint(col,1.14f),18,6);
                        break;
                }
                iron.Rod(c-Z*off,c+Z*.031f,.0145f,0x5b5046,8);
                iron.Rod(c+Z*.008f,c+Z*.029f,.031f,0x645546,6);
            }
        }
    }
}
