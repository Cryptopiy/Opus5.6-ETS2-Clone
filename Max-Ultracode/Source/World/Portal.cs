using Godot;
using static Kammweg.M;
using static System.MathF;
namespace Kammweg;
public sealed partial class Streaming
{
    void Portal(Piece p,Section q,float center,float radius,int sense)
    {
        Vector3 outside=-q.F*sense;
        var m=p.Built;
        var slab=m["portal"];
        int begins=slab.Count;
        const float height=9.74f;
        const float lip=.493f;
        Vector3 Point(float x,float y,float off=0)=>q.P(x,y,-off*sense);
        Vector3 Edge(int j,float r,float along)=>Arch(q,center,radius,j,r,-along*sense);
        float Width(int k)=>(center==0||k*center>0)?3.84f:.5f;
        float start=center-radius-Width(-1),end=center+radius+Width(1);
        for(int k=-1;k<=1;k+=2){
            float w=Width(k);
            float x=center+k*radius;
            slab.Box(Point(x+k*w*.5f,(height-1)*.5f,-.89f),V(w,height+1,2.1f),0xd6d0bc,q.Basis,4.2f);
            slab.Box(Point(x+k*lip*.5f,1.35f,.31f),V(lip,3.54f,.59f),0xfff8ec,q.Basis,3.3f);
            slab.Box(Point(x+k*(w+.07f),4.8f,-.5f),V(.23f,9.78f,1.7f),0xbab9ad,q.Basis,2);
            if(w>1){
                var edge=Point(x+k*w,4.75f,.15f);
                var wing=Point(x+k*(w+6.39f),2.95f,3.48f);
                float depth=q.S>9000&&k>0?33.6f:10.4f;
                slab.Quad(edge+q.U*4.86f,wing+q.U*3.99f,wing-q.U*depth,edge-q.U*(depth+1.8f),0xb9b5b0,outside,2,depth*.29f+1.12f);
                var heel=wing-outside*12.6f;
                slab.Quad(wing+q.U*3.99f,heel+q.U*3.47f,heel-q.U*depth,wing-q.U*depth,0xaaa79f,k*q.R,3.8f,depth*.29f+1.12f);
                slab.Beam(wing+q.U*3.99f,heel+q.U*3.47f,.44f,.24f,0xa4a09a,q.U,3.2f);
                slab.Beam(wing+q.U*4f,wing-q.U*depth,.51f,.46f,0x9e9c95,q.R,2.4f);
                PortalBank(p,q,sense,k,Abs(x)+w);
                Fixtures(p,q,sense,k,x);
                slab.Beam(edge+q.U*4.79f,wing+q.U*4,.41f,.26f,0xcac9b9,q.F,3);
                m["galva"].Rod(Point(x+k*.93f,0,.37f),Point(x+k*.93f,height,.37f),.085f,0x67696b,9);
            }
            for(int j=0;j<=2;j++){
                if(j==0)continue;
                m["steel"].Box(Point(x+k*.20f,j*1.41f,.65f),V(.046f,.047f,.045f),0x6a6b69,q.Basis);
            }
        }
        for(int j=0;j<WallSteps;j++){
            float x0=Sin(PI*(j/(float)WallSteps-.5f))*radius;
            float x1=Sin(PI*((j+1)/(float)WallSteps-.5f))*radius;
            Vector3 a=Edge(j,0,.16f),b=Edge(j+1,0,.16f);
            Vector3 ah=Point(center+x0,height,.16f),bh=Point(center+x1,height,.16f);
            float tile=4.2f;
            int k=slab.Count;
            slab.Vert(a,outside,new(x0/tile,ah.DistanceTo(a)/tile),0xd6d0bc);
            slab.Vert(b,outside,new(x1/tile,bh.DistanceTo(b)/tile),0xd6d0bc);
            slab.Vert(bh,outside,new(x1/tile,0),0xd6d0bc);
            slab.Vert(ah,outside,new(x0/tile,0),0xd6d0bc);
            slab.SmartGrid(k,k+1,k+2,k+3);
            var d=Point(center,Spring)-a;
            slab.Quad(Edge(j,0,.61f),Edge(j+1,0,.61f),Edge(j+1,0,-.12f),Edge(j,0,-.12f),0xc9c5b7,d,.17f,.25f);
            slab.Quad(Edge(j,0,.61f),Edge(j+1,0,.61f),Edge(j+1,lip,.61f),Edge(j,lip,.61f),j%3==0?0xeee7dbu:0xfff9edu,outside,.29f,.22f);
            slab.Quad(Edge(j,lip,.61f),Edge(j+1,lip,.61f),Edge(j+1,lip,.15f),Edge(j,lip,.15f),0xe2ddd1,-d,.17f,.25f);
            p.Near["iron"].Beam(Edge(j,0,.611f),Edge(j,lip,.611f),.012f,.014f,0x696963,q.F);
        }
        var xMid=(start+end)*.5f;
        slab.Box(Point(xMid,height,-.61f),V(end-start+.31f,.29f,2.31f),0xb1b1aa,q.Basis,3);
        for(int k=-1;k<=1;k+=2){
            var v=Point(center+1.79f*k,6.11f,-.48f);
            m["black"].Box(v,V(.58f,.52f,.27f),0x181915,q.Basis);
            m["steel"].Rod(v,v+1.29f*q.U,.046f,0x383937,7);
            var c=v+outside*.14f;
            m["tunnel_lamp"].Box(c,V(.05f,.28f,.04f),0x2dff7e,q.Basis);
            m["tunnel_lamp"].Beam(c-q.U*.15f,c+q.R*.155f-q.U*.04f,.04f,.052f,0x2dff7e,q.F);
            m["tunnel_lamp"].Beam(c-q.U*.15f,c-q.R*.155f-q.U*.04f,.04f,.052f,0x2dff7e,q.F);
        }
        Board(m,26,Point(center+sense*3.72f,7.66f,.71f),q.R*sense*1.12f,q.U*1.12f);
        PortalArrows(p,q,sense,center);
        for(int i=begins;i<slab.Count;i++){
            Vector3 local=q.Basis.Transposed()*(slab.Points[i]-q.O);
            slab.Data[i]=new Vector2(local.X,local.Y);
        }
        // Cover the liner with a short haunch of riprap, buried where it enters the hillside.
        Dice r=new((int)q.S*417+(int)(center*19));
        for(int j=0;j<12;j++){
            float a=Lerp(start,end,j/12f),b=Lerp(start,end,(j+1)/12f);
            Vector3 Prev(float x,float u){
                float ridge=Sin(PI*u);
                return Point(x,9.44f+ridge*(3.92f+Noise(x*.48f,q.S)*1.8f)+u*.28f,-.5f-16*u);
            }
            for(int i=1;i<=5;i++){
                float l=(i-1)*.2f,h=i*.2f;
                m["quartz"].Quad(Prev(a,l),Prev(b,l),Prev(b,h),Prev(a,h),0xa4a79a,
                            outside*(1-l)+q.U,(b-a)*.22f,.64f,new(a*.22f,l*3.2f));
            }
            if(j%2==0){
                float scale=r.Range(1.13f,2.4f);
                var frame=RY(Yaw(-outside)+r.Range(-.24f,.24f))*Basis.FromScale(V(scale,scale*r.Range(.65f,1.04f),scale));
                p.Group.Place("cliff",Point(a,9.52f,-6.27f),frame,0xc3c6b8);
                var bough=Point(a,12.88f,-r.Range(6.7f,9.3f));
                if(r.Coin(.64f)){
                    float tall=r.Range(4.44f,11.3f);
                    Specimen(p.Group,r.Pick(4),bough-Y*.36f,tall,tall,r.Range(0,Tau),0xc0c6ad);
                }
                for(int l=0;l<(j*23+(int)q.S)%5;l++){
                    var cover=RY(Tau*r.Next())*Basis.FromScale(Vector3.One*r.Range(.63f,1.94f));
                    p.Group.Place(r.Coin()?"briar":"hedge",Point(a+r.Range(-1,1),10.22f,-r.Range(1.24f,3.91f)),cover,0xa6b184);
                }
            }
        }
    }
}
