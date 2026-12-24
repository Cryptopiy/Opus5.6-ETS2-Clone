using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;
public static partial class Town
{
    internal static readonly Vector2[] BarnSize=[new(11.624f,7.901f),new(14.975f,8.48f),new(8.765f,6.557f)];
    // Origin at the masonry front, right-handed shop coordinates.
    static void Washhouse(Model m,Model detail,int kind)
    {
        var r=new Dice(7491638+kind*63361);
        float w=BarnSize[kind].X,d=BarnSize[kind].Y;
        float half=w*.5f;
        bool loft=kind==1,lean=kind==2;
        float height=loft?5.39f:lean?3.606f:4.181f;
        float pitch=loft?.812f:lean?.684f:.876f;
        var peak=V(0,height+pitch*d*.5f,-d*.5f);
        var skin=m["keuper"];
        string roof=lean?"slate":"beaver";
        var wood=m["oak"];var dark=m["planks"];var metal=m["iron"];
        var tile=m[roof];var block=detail["keuper"];
        uint hue=kind==2?0xdbd1beu:0xf2e5cfu;
        uint clay=lean?0xa9aea9u:kind==0?0xd4c0aeu:0xac9986u;
        const uint heart=0x9b8270,weathered=0xb6aaa0;
        var back=V(0,0,-d);
        // Long, mossy eaves. The barn on the hill has a hay store over a stone ground floor.
        for(int s=-1;s<=1;s+=2){
            float lip=loft?.691f:.447f;
            float x=half+.31f;
            var edge=V(0,height-pitch*lip,s>0?lip:-d-lip);
            var ridge=peak-edge;
            var normal=(Y+Z*s*pitch).Normalized();
            var a=peak+normal*.149f;
            var b=edge+normal*.149f;
            dark.Beam(peak,edge,x*2,.259f,weathered,Y,1.86f);
            tile.Quad(a-X*x,a+X*x,b+X*x,b-X*x,clay,normal,2*x/3.18f,ridge.Length()/3.18f);
            var fascia=edge-Y*.008f;
            wood.Box(fascia,V(2*x,.231f,.139f),heart,default,1.638f);
            var spout=fascia+Z*(.086f*s);
            metal.Rod(spout-X*x,spout+X*x,.081f,0x645c54,9);
            for(int j=-1;j<=1;j+=2){
                wood.Beam(peak+X*x*j,edge+X*x*j,.142f,.28f,0x786355,Y,1.156f);
                var elbow=edge+X*j*(half-.21f);
                var knee=elbow+V(0,-.353f,s*(.092f-lip));
                metal.Rod(elbow,knee,.064f,0x695950,8);
                metal.Rod(knee,knee with{Y=-.16f},.069f,0x564f46,8);
            }
            var side=V(s*half,0,-d*.5f);
            var face=loft?dark:skin;
            skin.Box(side+V(-.129f*s,(height-1.6f)*.5f,0),V(.26f,height+1.6f,d),hue,default,3.257f);
            face.Polygon([side+V(0,height,d*.5f),peak+X*s*half,side+V(0,height,-d*.5f)],X*s,weathered,2.1f);
            wood.Box(side+V(0,height,0),V(.176f,.198f,d+.293f),heart,default,1.432f);
            int steps=(int)(d/.221f);
            for(int j=0;j<steps;j++){
                float z=((j+.5f)/steps-.5f)*d;
                float high=(d*.5f-Abs(z))*pitch;
                detail["planks"].Box(side+V(.049f*s,height+high*.5f,z),V(.075f,high,d/steps-.012f),
                    Tint(weathered,r.Range(.719f,1.06f)),default,1.52f);
            }
            for(int j=0;j<2;j++){
                float z=(j-.5f)*d*.411f;
                var vent=side+V(.012f*s,2.413f,z);
                m["black"].Box(vent,V(.038f,.648f,.318f),0x212119);
                wood.Box(vent+Y*.354f,V(.134f,.091f,.603f),heart,default,.77f);
                for(int l=-1;l<=1;l++)metal.Box(vent+V(.052f*s,0,.09f*l),V(.019f,.644f,.02f),0x4e4b46);
            }
            if(s==1){
                for(float f=-half;f<=half;f+=.631f){
                    var tip=edge+X*f;
                    detail["oak"].Beam(tip-Y*.128f,tip-Z*lip,.112f,.149f,weathered,Y,1.052f);
                }
            }
        }
        m["slab"].Rod(peak-X*(half+.338f)+Y*.17f,peak+X*(half+.338f)+Y*.17f,.133f,lean?0x887e6au:0xa66c4au,12,true,.132f,.921f);
        skin.Box(back+V(0,(height-.971f)*.5f,.142f),V(w-.32f,height+.975f,.284f),hue,default,3.273f);
        m["black"].Box(V(0,height*.442f,-1.244f),V(w-.43f,height*1.03f,1.287f),0x1d1b14);
        var c=V(lean?-.87f:loft?-2.147f:-1.913f,lean?1.941f:2.361f,0);
        float radius=lean?1.331f:loft?1.832f:1.739f;
        float rise=lean?.844f:loft?.892f:1.057f;
        float y1=loft?3.578f:height+.021f;
        float left=c.X-radius,right=c.X+radius;
        float t=3.176f;
        void Skin(float x,float h,float x1,float h1){
            int i=skin.Count;
            foreach(var p in new[]{V(x,h,0),V(x1,h1,0),V(x1,y1,0),V(x,y1,0)})
                skin.Vert(p,Z,new(p.X/t,-p.Y/t),hue);
            skin.Grid(i,i+1,i+2,i+3);
        }
        Skin(-half,-1.35f,left,-1.35f);Skin(right,-1.35f,half,-1.35f);
        Vector3 Rim(float a,float pad=0,float z=0)=>c+V(Cos(a)*(radius+pad),Sin(a)*(rise+pad),z);
        const int stones=17;
        for(int j=0;j<stones;j++){
            float a=j*PI/stones,b=(j+1)*PI/stones;
            var pa=Rim(a);var pb=Rim(b);
            Skin(pb.X,pb.Y,pa.X,pa.Y);
            skin.Quad(pa,pb,pb-Z*.437f,pa-Z*.437f,0xa58563,c-(pa+pb)*.5f,.131f,.19f);
            float pad=(j==8?.365f:.279f)+r.Range(-.011f,.017f);
            uint face=Blend(0xc6917b,0xfce6cb,r.Next());
            var u=Rim(a+.001f,0,.11f);var v=Rim(b-.001f,0,.11f);
            m["slab"].Plate([u,Rim(a+.001f,pad,.11f),Rim(b-.001f,pad,.11f),v],-Z*.16f,face,1.53f);
        }
        for(int sign=-1;sign<=1;sign+=2){
            var post=V(c.X+sign*radius,0,-.154f);
            skin.Box(post+V(.063f*sign,c.Y*.5f-.391f,.0f),V(.152f,c.Y+.782f,.479f),hue,default,2.58f);
            for(int i=0;i<7;i++){
                float gap=c.Y/7;
                block.Box(post+V(.129f*sign,gap*(i+.5f),.144f),V(.291f,gap-.008f,.254f),0xd9c4aa,default,1.44f);
            }
            var hinge=post+V(0,0,-.163f);
            const int n=10;
            var gate=new Model();
            var plank=gate["oak"];
            float dx=radius/n;
            for(int i=0;i<n;i++){
                float u=(i+.5f)/n;
                float high=c.Y+.047f+rise*Sqrt(1-(1-u)*(1-u));
                float x=-radius*sign*u;
                var woodHue=Blend(0x746d67,0xb9b8b2,r.Next());
                plank.Box(V(x,(high-.485f)*.5f,0),V(dx-.006f,high+.485f,.106f),woodHue,default,2.12f);
            }
            foreach(float y in new[]{.383f,c.Y*.82f}){
                gate["oak"].Box(V(-sign*radius*.5f,y,.071f),V(radius,.146f,.078f),0x8e8477,default,1.386f);
                gate["iron"].Box(V(-sign*.33f,y,.114f),V(.655f,.068f,.026f),0x554937);
            }
            gate["oak"].Beam(V(-sign*.081f,.446f,.087f),V(-sign*(radius-.093f),c.Y*.79f,.087f),.116f,.071f,heart,Z,1.778f);
            gate["iron"].Torus(V(-sign*(radius-.146f),1.133f,.074f),Z,.074f,.013f,0x372d20,13,5);
            m.Add(gate,hinge,RY(kind==1?-sign*.126f:0));
        }
        if(loft){
            dark.Box(V(0,(height+y1)*.5f,-.163f),V(w,height-y1+.116f,.33f),weathered,default,1.776f);
            wood.Box(V(0,y1,.072f),V(w,.224f,.213f),heart,default,1.575f);
            for(int i=-3;i<=3;i++)
                wood.Box(V(2.37f*i,(height+y1)*.5f,.058f),V(.13f,height-y1,.162f),heart,default,1.078f);
            var door=V(1.37f,y1+.74f,.096f);
            m["black"].Box(door,V(1.487f,1.184f,.183f),0x14120c);
            dark.Box(door+X*1.288f+Z*.19f,V(1.522f,1.211f,.114f),0xa89781,default,1.34f);
            wood.Box(door-Y*.591f+Z*.14f,V(2.096f,.119f,.451f),0x736855,default,.75f);
            wood.Box(door+Y*.553f+Z*.558f,V(.155f,.172f,1.729f),heart,default,1.045f);
            detail["iron"].Torus(door+Y*.364f+Z*1.239f,X,.158f,.026f,0x514536,13,6);
        }
        var sideDoor=V(half-1.568f,1.173f,.078f);
        wood.Box(sideDoor,V(1.451f,2.487f,.145f),0xaf9b8a,default,1.666f);
        for(int s=-1;s<=1;s+=2){
            wood.Box(sideDoor+V(.752f*s,0,.075f),V(.113f,2.639f,.209f),0x756257,default,1.27f);
            wood.Box(sideDoor+V(0,.758f*s,.097f),V(1.431f,.116f,.095f),heart,default,1.22f);
        }
        wood.Box(sideDoor+V(0,1.281f,.064f),V(1.92f,.22f,.33f),heart,default,1.41f);
        wood.Beam(sideDoor+V(-.687f,-.761f,.1f),sideDoor+V(.682f,.755f,.1f),.106f,.094f,0xa19888,Z,1.637f);
    }
}
