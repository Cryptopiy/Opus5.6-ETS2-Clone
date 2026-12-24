using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

public static partial class Town
{
    const uint Kalk=0xf5ebd6, Ocker=0xefcb98, Grau=0xb3a893, Bronze=0xa98b4a;
    // The local X axis is parallel to the street. The choir is at the left.
    static void Stift(Instances items)
    {
        Model kit=new(),low=new();
        var stucco=kit["stucco"];var lime=kit["slab"];
        var stone=kit["slab"];var cap=kit["form"];
        var metal=kit["metal"];var roof=kit["slate"];
        const float h=8.24f,half=5.21f;
        const uint wood=0x5c4c39,cover=0xbfb8ab;
        void Base(float x,float z,float w,float d,float height){
            stucco.Box(V(x,height*.5f-.245f,z),V(w,height+.49f,d),Ocker,default,3.16f);
            stone.Box(V(x,-.01f,z),V(w+.182f,2.067f,d+.182f),0xcac1b2,default,1.56f);
            cap.Box(V(x,.985f,z),V(w+.311f,.166f,d+.311f),Grau,default,1.74f);
            lime.Box(V(x,height-.36f,z),V(w+.171f,.58f,d+.171f),Kalk,default,2.76f);
            cap.Box(V(x,height-.094f,z),V(w+.466f,.327f,d+.467f),0xe2d6be,default,2.1f);
            kit["oak"].Box(V(x,height+.032f,z),V(w+.66f,.175f,d+.665f),wood,default,1.72f);
            for(int sign=-1;sign<=1;sign+=2)for(int other=-1;other<=1;other+=2){
                var p=V(x+sign*(w*.5f-.222f),0,z+other*(d*.5f-.222f));
                lime.Box(p+Y*height*.505f,V(.565f,height*.976f,.565f),Kalk,default,2.232f);
                for(float y=1.4f;y<height-.6f;y+=1.037f)
                    low["plaster"].Box(p+V(-sign*.09f,y,-other*.09f),V(.776f,.456f,.776f),Kalk,default,2.5f);
            }
        }
        void Shade(Vector3 centre,float z,float radius,float height,float rise,float width){
            // Ridge across X, continuous soffit and planked inset gable.
            Vector3 ridge=centre+V(0,height+rise,z);
            for(int sign=-1;sign<=1;sign+=2){
                Vector3 edge=centre+V(0,height,z+radius*sign);
                var along=(edge-ridge).Normalized();
                var up=along.Cross(X)*sign;
                var b=new Basis(X,up,along*sign);
                var mid=(ridge+edge)*.5f;
                roof.Box(mid,V(width,.255f,edge.DistanceTo(ridge)+.31f),cover,b,1.26f);
                low["oak"].Box(mid-up*.162f,V(width-.26f,.13f,edge.DistanceTo(ridge)+.173f),0x6a5341,b,1.37f);
                metal.Rod(edge-X*width*.5f,edge+X*width*.5f,.14f,0x776b5a,10);
                var u=X*sign*(width*.5f-.401f);
                stucco.Polygon([edge+u,ridge+u,ridge+u-Y*rise],X*sign,Ocker,2.37f);
                stucco.Polygon([edge-u,ridge-u,ridge-u-Y*rise],-X*sign,Ocker,2.37f);
            }
            metal.Rod(ridge-X*width*.515f,ridge+X*width*.515f,.219f,0x6d6150,10);
        }
        Base(-1.36f,-half,15.46f,half*2,h);
        Shade(V(-1.36f,0,0),-half,half+.445f,h+.167f,4.14f,16.33f);
        Base(-10.31f,-half,3.3f,7.63f,h-1.42f);
        Shade(V(-10.31f,0,0),-half,4.16f,h-1.25f,3.18f,4.17f);
        for(int sign=-1;sign<=1;sign+=2){
            var b=sign>0?Basis.Identity:RY(PI);
            float z=sign>0?0:-half*2;
            for(int j=0;j<4;j++)ArchWindow(kit,low,V(-1.36f+(j<2?-1:1)*(j==0||j==3?6.173f:3.524f),2.17f,z),b,1.568f,3.62f);
            for(int j=0;j<2;j++){
                var foot=V(-9.09f+j*15.46f,0,z+sign*.168f);
                var top=foot+Y*8.01f;
                var bend=top+V(0,.29f,sign*.285f);
                var pipe=low["metal"];
                pipe.Rod(foot,top,.079f,0x786c58,9);
                pipe.Rod(top,bend,.085f,0x786c58,9);
                for(int l=1;l<8;l+=2)pipe.Rod(foot+Y*l,foot+Y*(l+.07f),.096f,0x685340,8);
            }
            ArchWindow(kit,low,V(-10.3f,2.056f,-half+3.815f*sign),b,1.31f,2.996f);
        }
        for(int j=-1;j<=1;j++)
            ArchWindow(kit,low,V(-11.96f,1.708f,-half+2.204f*j),RY(-PI*.5f),1.366f,3.296f);

        // Projecting porch with a high door and a stone stair.
        Vector3 porch=V(-1.36f,0,1.137f);
        stucco.Box(porch+V(0,2.132f,-.661f),V(3.802f,4.346f,1.31f),0xefcf9f,default,2.37f);
        for(int j=0;j<4;j++){
            float s=1-j*.25f;
            cap.Box(porch+V(0,-.2515f+j*.14f,s*.773f-.074f),V(3.57f+s*.43f,.927f,.744f),Grau,default,.983f);
        }
        for(int side=-1;side<=1;side+=2){
            lime.Box(porch+V(1.741f*side,2.073f,-.06f),V(.384f,4.146f,.184f),Kalk,default,1.4f);
            var ridge=porch+V(0,5.668f,.253f);
            var brim=porch+V(2.251f*side,4.172f,.253f);
            stucco.Polygon([ridge,brim,ridge-Y*1.6f],Z,Ocker,1.66f);
            var back=Z*1.73f;
            roof.Quad(ridge,brim,brim-back,ridge-back,cover,Y,2,1.35f);
            cap.Beam(ridge,brim,.36f,.247f,Kalk,Z,1.66f);
        }
        lime.Box(porch+V(0,4.155f,.11f),V(4.392f,.199f,.395f),Kalk,default,1.34f);
        ArchWindow(kit,low,porch+Y*.643f,Basis.Identity,2.096f,2.076f,2);
        cap.Rod(porch+V(0,4.641f,.256f),porch+V(0,4.641f,.322f),.355f,0xe6dfc7,16);
        metal.Box(porch+V(0,4.651f,.357f),V(.058f,.494f,.061f),0x756b48);
        metal.Box(porch+V(0,4.738f,.357f),V(.321f,.058f,.062f),0x756b48);

        var centre=V(8.173f,0,-4.71f);
        Base(centre.X,centre.Z,5.466f,5.466f,17.42f);
        cap.Box(centre+Y*13.14f,V(5.631f,.235f,5.631f),Kalk,default,2.313f);
        for(int i=0;i<4;i++){
            var frame=RY(i*PI*.5f);
            var anchor=centre+frame.Z*2.733f;
            var hub=anchor+Y*11.535f+frame.Z*.119f;
            lime.Rod(hub-frame.Z*.13f,hub,1.377f,Kalk,38);
            metal.Torus(hub,frame.Z,1.301f,.086f,Bronze,36,7);
            kit["kaiser"].Disk(hub+frame.Z*.026f,frame.Z,1.255f,White,52);
            Hands(kit,hub,frame,1.224f,0x231e18u);
            ArchWindow(kit,low,anchor+Y*13.738f,frame,1.906f,1.849f,1);
            if(i==3)continue;
            for(int j=0;j<3;j++)
                ArchWindow(kit,low,anchor+Y*(1.894f+j*2.934f),frame,.551f,1.231f,j%2==0?1:0);
        }
        // Curved lead roof in 16 standing-seam segments over an octagonal drum.
        Vector3 drum=centre+Y*17.517f;
        for(int i=0;i<4;i++){
            var f=RY(i*PI*.5f);
            roof.Quad(drum+f*V(-3.17f,0,3.17f),drum+f*V(3.17f,0,3.17f),
                drum+f*V(1.69f,.931f,1.69f),drum+f*V(-1.69f,.931f,1.69f),0x8e8d80,Y,3.126f,1.944f);
        }
        metal.Rod(drum+Y*.785f,drum+Y*1.428f,2.126f,0x564f42,16);
        metal.Torus(drum+Y*1.263f,Y,2.128f,.109f,0x534d43,36,7);
        ReadOnlySpan<(float d,float r)> bulb=[(1.16f,1.98f),(1.44f,2.294f),(1.813f,2.52f),(2.18f,2.671f),
            (2.577f,2.697f),(3.029f,2.612f),(3.351f,2.482f),(3.661f,2.286f),(4.1f,1.88f),
            (4.454f,1.446f),(4.78f,1.071f),(5.16f,.655f),(5.5f,.368f),(5.932f,.191f),(6.3f,.166f)];
        metal.Lathe(drum,Y,bulb,0x738b86,64);
        for(int j=0;j<16;j++){
            var normal=Heading(j*Tau/16f);
            var seam=new Vector3[bulb.Length];
            for(int i=0;i<seam.Length;i++)seam[i]=drum+normal*bulb[i].r+Y*bulb[i].d;
            kit["iron"].Tube(seam,.039f,0x5d6964,6);
        }
        Vector3 cross=drum+Y*6.37f;
        kit["alloy"].Ellipsoid(cross,V(.391f,.358f,.391f),0xe1b342,17,11);
        kit["alloy"].Rod(cross,cross+Y*2.36f,.069f,0xe6b845,9);
        kit["alloy"].Rod(cross+Y*1.691f-X*.641f,cross+Y*1.691f+X*.641f,.061f,0xe0b14b,8);
        kit["alloy"].Torus(cross+Y*1.691f,Z,.29f,.031f,0xdfb749,18,6);
        items.Add("zwiebel",kit,1600);
        items.Add("zwiebelFein",low,395);
    }

    static void ArchWindow(Model kit,Model fine,Vector3 c,Basis b,float width,float height,int type=0)
    {
        var glass=kit[type==2?"oak":type==1?"black":"lancet"];
        var stones=kit["stucco"];
        var lead=fine["iron"];
        float r=.5f*width;
        float border=type==2?.297f:width<1?.112f:.229f;
        uint tint=type==1?0x292620u:type==2?0x675757u:0x676455u;
        uint lime=type==2?0xb4a897u:Kalk;
        Vector3 Pt(float x,float y,float z)=>c+b*V(x,y,z);
        void Pillar(float x,float y,float z,float w,float h,float d)
            =>stones.Box(Pt(x,y,z),V(w,h,d),lime,b,1.675f);
        Pillar(-r-border*.46f,height*.5f,.069f,border,height,.196f);
        Pillar(r+border*.46f,height*.5f,.069f,border,height,.196f);
        kit["form"].Box(Pt(0,.021f,.076f),V(width+border*2.68f,.19f,.403f),0xd6c6b4,b,.94f);
        for(int i=0;i<20;i++){
            float a=PI*i/20,d=PI*(i+1)/20;
            var p=V(Cos(a)*r,height+Sin(a)*r,.042f);
            var q=V(Cos(d)*r,height+Sin(d)*r,.042f);
            int k=glass.Count;
            foreach(var pos in new[]{V(p.X,0,.042f),V(q.X,0,.042f),q,p})
                glass.Vert(c+b*pos,b.Z,new(.5f+pos.X/width,1-pos.Y/(height+r)),tint);
            glass.SmartGrid(k,k+1,k+2,k+3);
            float side=border*.465f;
            Vector3 Outer(float theta)=>Pt((r+side)*Cos(theta),height+(r+side)*Sin(theta),.075f);
            stones.Beam(Outer(a),Outer(d),.212f,border,lime,b.Z,1.456f);
        }
        if(type==2){
            for(int d=-1;d<=1;d+=2){
                for(int i=0;i<2;i++){
                    var p=Pt(d*.721f,.37f+1.236f*i,.098f);
                    lead.Box(p,V(.734f,.107f,.06f),0x433934,b);
                    lead.Rod(p-b.X*d*.355f-b.Y*.051f,p-b.X*d*.355f+b.Y*.051f,.054f,0x645337,7);
                }
                lead.Torus(Pt(d*.178f,1.166f,.106f),b.Z,.096f,.019f,Bronze,13,6);
            }
            for(int i=-5;i<=5;i++){
                float h=height+r*Sqrt(1-Pow(i/5.5f,2));
                fine["black"].Box(Pt(r*i/5.5f,h*.5f,.061f),V(i==0?.043f:.012f,h,.018f),0x321f18,b);
            }
        }else if(type==1){
            for(float y=.18f;y<height+r-.063f;y+=.156f){
                float half=y>height?Sqrt(Max(0,r*r-(y-height)*(y-height))):r;
                fine["oak"].Box(Pt(0,y,.102f),V(half*2,.054f,.166f),0x44332b,b*RX(.393f),1.26f);
            }
        }else{
            for(int j=-2;j<=2;j++){
                float x=j*r*.333f,h=height+Sqrt(Max(0,r*r-x*x));
                lead.Box(Pt(x,h*.5f,.081f),V(.039f,h,.046f),0x5b5040,b);
            }
            for(float y=.46f;y<height+r;y+=.479f){
                float half=y>height?Sqrt(Max(0,r*r-(y-height)*(y-height))):r;
                lead.Box(Pt(0,y,.082f),V(half*2,.046f,.047f),0x5b5040,b);
            }
        }
    }
}
