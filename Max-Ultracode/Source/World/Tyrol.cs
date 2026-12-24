using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;
public static partial class Town
{
    internal static (float start,float end,float depth,int levels) Balusters(int id,float w)
    {
        float a=w*.5f;
        return id switch{
            10=>(-a+.61f,a-.68f,1.66f,1),
            11=>(-a+.71f,.79f,1.31f,1),
            12=>(.476f,a-.379f,1.53f,1),
            13=>(-a+1.071f,a-1.071f,1.72f,2),
            15=>(-a+.229f,a-.229f,1.41f,1),
            17=>(-a+.86f,a-.86f,1.337f,1),
            _=>(0,0,0,0)
        };
    }

    static void Tyrol(Model m,Model detail,Design plan,int i)
    {
        float w=plan.Breadth;
        var (start,end,depth,levels)=Balusters(i,w);
        float centre=(start+end)*.5f,span=end-start;
        var oak=m["oak"];var iron=m["iron"];var wood=detail["oak"];
        var brown=i==13?0x897467u:i==15?0x796858u:i==10?0x9e8d7cu:i==11?0x8e7768u:0x9e8374u;
        uint sun=Tint(brown,1.21f);
        for(int j=0;j<levels;j++){
            float y=3.271f+j*2.886f;
            Vector3 foot=V(centre,y,depth*.5f);
            oak.Box(foot,V(span,.226f,depth+.065f),brown,default,1.81f);
            Vector3 front=foot+Z*.498f*depth;
            foreach(float h in new[]{.189f,.975f,1.071f}){
                oak.Box(front+Y*h,V(span+.169f,.097f,.185f),h>1?sun:brown,default,1.42f);
                for(int sign=-1;sign<=1;sign+=2)
                    oak.Box(foot+X*span*.496f*sign+Y*h,V(.128f,.103f,depth+.023f),brown,default,.82f);
            }
            int bars=(int)(span*4.426f);
            float step=span/bars;
            // Each post is a tapered board, with a diamond-shaped opening to the next.
            for(int k=0;k<bars;k++){
                var a=V(start+(k+.5f)*step,y,depth);
                float r=.497f*step;
                uint shade=Tint(brown,.92f+.166f*Hash(5461*k+i));
                Vector3 P(float x,float h)=>a+X*(r*x)+Y*h;
                // Low-frequency carcass is visible in the mirrors and from the road.
                oak.Box(a+Y*.583f,V(step*.361f,.85f,.081f),shade,default,1.04f);
                for(int s=-1;s<=1;s+=2){
                    Vector3[] board=[P(0,.222f),P(s*.93f,.222f),P(s*.991f,.343f),P(s*.448f,.484f),P(s*.49f,.541f),
                        P(s*.943f,.573f),P(s*.896f,.661f),P(s*.56f,.713f),P(s*.65f,.789f),P(s*.971f,.886f),P(s*.96f,.966f),P(0,.964f)];
                    // small transition quads avoid triangulating a concave silhouette as a fan
                    for(int t=1;t<10;t++)
                        wood.Quad(board[t]+Z*.047f,board[t+1]+Z*.047f,P(0,board[t+1].Y-y)+Z*.047f,
                            P(0,board[t].Y-y)+Z*.047f,shade,Z,.14f,.22f);
                }
                if(k%2==0){
                    detail["iron"].Rod(a+V(0,.299f,.043f),a+V(0,.299f,.063f),.019f,0x443630,7);
                    wood.Box(a+V(0,.624f,.057f),V(.086f,.086f,.022f),sun,RZ(.785f));
                }
            }
            for(int s=-1;s<=1;s+=2){
                for(float a=.062f;a<depth;a+=.198f)
                    oak.Box(foot+V(s*(span*.5f-.054f),.572f,a-depth*.5f),V(.083f,.882f,.131f),brown,default,1.431f);
            }
            int n=(int)Round(span/1.803f);
            for(int k=0;k<=n;k++){
                var v=front+X*(span-.41f)*((float)k/n-.5f);
                oak.Box(v+V(0,-.196f,-depth*.424f),V(.188f,.173f,depth*1.168f),brown,default,1.07f);
                oak.Beam(v+V(0,-.244f,-.21f),v+V(0,-1.03f,-depth+.047f),.149f,.161f,brown,X,.91f);
                iron.Box(v+V(0,-.205f,.162f),V(.207f,.126f,.029f),0x554843);
                oak.Box(v+V(0,1.002f,-.014f),V(.145f,.346f,.197f),sun,default,.594f);
                if(k>0)oak.Box(v+V(-span/(2*n),.955f,.189f),V((span-.22f)/n-.056f,.282f,.24f),Tint(brown,.83f),default,.938f);
            }
        }
        if(i==13){
            // Iron silhouette hung from a reinforced wall bracket, visible from either approach.
            Vector3 anchor=V(w*.5f-.54f,5.668f,.06f);
            var beam=anchor+Z*2.104f;
            iron.Box(anchor-Y*.349f,V(.143f,1.62f,.195f),0x312c29);
            iron.Rod(anchor,beam,.038f,0x342b24,8);
            iron.Rod(anchor-Y*.653f,anchor+Z*.918f,.032f,0x312a27,8);
            m["alloy"].Ellipsoid(beam,V(.069f,.069f,.069f),0x94692a,10,7);
            iron.Torus(anchor+V(0,-.286f,.362f),X,.253f,.025f,0x58442e,15,5);
            var signCentre=anchor+V(0,-.439f,1.084f);
            for(int side=-1;side<=1;side+=2)
                Mural(m,1,signCentre+X*.031f*side,-Z*2.086f,Y*1.884f);
            m["alloy"].Torus(anchor+V(0,-.927f,1.21f),X,.628f,.023f,0x936b39,25,5);
        }
        if(i==14||i==16){
            var lean=V(-w*.5f-1.06f,0,-plan.Length*.5f);
            oak.Box(lean+V(0,2.52f,0),V(2.444f,.158f,plan.Length*.697f),0x736b55,RZ(.217f),1.69f);
            m[plan.Cover].Box(lean+V(0,2.62f,0),V(2.53f,.07f,plan.Length*.717f),0xa89b80,RZ(.217f),1.23f);
            for(int s=-1;s<=1;s+=2){
                var pos=lean+V(-.786f,1.17f,s*plan.Length*.306f);
                oak.Box(pos,V(.153f,2.66f,.15f),0x95816d,default,1.054f);
                oak.Beam(pos+Y*.416f,pos+V(0,1.031f,-s*.594f),.084f,.083f,0x705f50,X,.86f);
                m["stones"].Box(lean+V(-.786f,.058f,s*plan.Length*.306f),V(.361f,.542f,.37f),0xd6c6b8,default,1.14f);
            }
        }
    }
}
