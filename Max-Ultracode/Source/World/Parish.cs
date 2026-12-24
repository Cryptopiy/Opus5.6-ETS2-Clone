using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

public static partial class Town
{
    // West end in the origin, local +Z faces the street. Nave and entrance use the same arch radii.
    static void Parish(Materials mats,Instances items)
    {
        mats.ShaderMat("dial").SetShaderParameter("rough",.591f);
        Model m=new();
        var ashlar=m["sandstone"];var coping=m["slab"];var iron=m["iron"];var roof=m["slate"];
        const uint grey=0xeedbc0, border=0xc4b49f;
        void Buttress(Vector3 p,Basis axes,float height,float width){
            for(int j=0;j<3;j++){
                float h=height/3,depth=1.05f-.23f*j;
                ashlar.Box(p+axes.Z*(depth*.5f-.14f)+Y*((j+.5f)*h-.12f),V(width,h+.384f,depth),grey,axes,1.836f);
                coping.Box(p+axes.Z*(depth*.5f-.14f)+Y*((j+1)*h+.018f),V(width+.096f,.218f,depth+.164f),border,axes*RX(.253f),1.48f);
            }
        }
        void Arch(Vector3 foot,Basis frame,float w,float jamb,int type){
            var kit=new Model();var trim=kit["plaster"];var edges=kit["slab"];
            var mullion=kit["form"];var inset=kit["black"];
            float r=w*.5f,peak=w*.786f;
            float Profile(float x)=>jamb+peak*Sqrt(Max(0,1-Pow(.705f*Abs(x)+.295f,2)))/.9555f;
            for(int i=-1;i<=1;i+=2){
                trim.Box(V(i*(r+.095f),jamb*.5f,.054f),V(.23f,jamb,.436f),0xcabea7,default,1.56f);
                edges.Box(V(i*r,jamb*.5f,.151f),V(.088f,jamb,.239f),border,default,1);
                for(int j=0;j<10;j++){
                    float a=PI*.5f*j/10,b=PI*.5f*(j+1)/10;
                    float x0=Cos(a),x1=Cos(b);
                    var p=V(x0*r*i,Profile(x0),.061f);var q=V(x1*r*i,Profile(x1),.061f);
                    trim.Beam(p,q,.382f,.232f,j%2==0?0xcabea7u:0xbdb6a2u,Z,1.38f);
                    edges.Rod(p+Z*.143f,q+Z*.143f,.084f,border,7);
                    foreach(var (mat,z,tint) in new (string,float,uint)[]{("black",.016f,0x141519u),(type==1?"lancet":type==2?"planks":"black",.026f,type==2?0x985e43u:0xf1dfd0u)}){
                        var sf=kit[mat];
                        int t=sf.Count;
                        foreach(var pt in new[]{V(p.X,0,z),V(q.X,0,z),q,p})
                            sf.Vert(V(pt.X,pt.Y,z),Z,new(pt.X/w+.5f,-pt.Y/w),tint);
                        sf.SmartGrid(t,t+1,t+2,t+3);
                    }
                }
            }
            if(type==0){
                for(float h=.189f;h<jamb+peak-.15f;h+=.263f){
                    float wid=h<jamb?w:w*Sat((Sqrt(Max(0,1-Pow((h-jamb)/peak*.9555f,2)))-.295f)/.705f);
                    kit["black"].Box(V(0,h,.145f),V(wid,.089f,.219f),0x4c4941,RX(.55f));
                }
            }else if(type==1){
                mullion.Box(V(0,jamb*.55f,.109f),V(.087f,jamb*1.1f,.146f),0xd6c6ab,default,1.66f);
                for(int s=-1;s<=1;s+=2){
                    for(int j=0;j<10;j++){
                        Vector3 Point(float u)=>V((1+Cos(u))*r*.5f*s,jamb*.934f+Sin(u)*r*.683f,.114f);
                        edges.Rod(Point(PI*j/10),Point(PI*(j+1)/10),.063f,0xcac0ad,7);
                    }
                }
                edges.Torus(V(0,jamb+peak*.59f,.128f),Z,w*.136f,.045f,border,24,7);
                for(int j=1;j<=4;j++)inset.Box(V(0,jamb*j/4,.049f),V(w,.036f,.04f),0x2a2a27);
            }else{
                for(int j=-4;j<=4;j++){
                    float h=Profile(j*.2f);
                    inset.Box(V(j*w*.1f,h*.5f,.064f),V(.024f,h,.034f),0x3f3c35);
                }
                for(int s=-1;s<=1;s+=2)for(int j=0;j<2;j++)
                    kit["iron"].Box(V(s*w*.298f,.536f+j*1.391f,.092f),V(w*.404f,.084f,.09f),0x312f2d);
                kit["iron"].Torus(V(.22f,1.32f,.102f),Z,.135f,.021f,0x6e6245);
            }
            edges.Box(V(0,.01f,.023f),V(w+.731f,.169f,.562f),border,default,.983f);
            m.Add(kit,foot,frame);
        }
        Vector3 nave=V(14.21f,0,0);
        ashlar.Box(nave+Y*4.29f,V(22.8f,9.697f,11.67f),grey,default,1.796f);
        m["stones"].Box(nave-Y*.51f,V(23.13f,3.54f,12.05f),0xf3edda,default,1.969f);
        coping.Box(nave+Y*1.38f,V(23.21f,.31f,12.14f),border,default,1.41f);
        coping.Box(nave+Y*8.985f,V(23.053f,.344f,12.17f),border,default,2.067f);
        for(int s=-1;s<=1;s+=2){
            var side=s==1?Basis.Identity:RY(PI);
            for(int j=0;j<6;j++){
                float x=3.466f+4.255f*j;
                Buttress(V(x,0,5.855f*s),side,7.44f,.846f);
                if(j<5)Arch(V(x+2.128f,2.417f,5.864f*s),side,2.16f,3.576f,1);
            }
            roof.Box(nave+V(0,11.552f,3.089f*s),V(23.672f,.302f,8.568f),0xe8ecf1,RX(.728f*s),1.923f);
            var ridge=nave+V(s*11.407f,9,0);
            ashlar.Polygon([ridge-Z*5.829f,ridge+Z*5.829f,ridge+Y*5.23f],X*s,grey,1.85f);
            for(int k=-1;k<=1;k+=2)coping.Beam(ridge+Z*6.266f*k,ridge+Y*5.677f,.357f,.41f,border,X,1.3f);
        }
        m["slab"].Rod(nave+V(-11.913f,14.427f,0),nave+V(11.913f,14.427f,0),.188f,0x99978c,10);
        var east=nave+X*11.46f;
        for(int i=-1;i<=1;i++)Arch(east+V(0,2.404f,i*3.426f),RY(PI*.5f),2.231f,4.189f,1);
        m["lancet"].Disk(east+V(.049f,10.106f,0),X,1.267f,0xffffff,40);
        coping.Torus(east+V(.071f,10.106f,0),X,1.27f,.17f,0xb7ac94,32,8);
        var steeple=V(0,0,1.271f);
        ashlar.Box(steeple+Y*10.79f,V(7.352f,23.364f,7.352f),0xe1d1bb,default,1.86f);
        foreach(var h in new[]{1.14f,6.03f,10.746f,15.890f,21.338f,21.903f,22.399f}){
            float extent=h>21?8.053f:7.77f;
            coping.Box(steeple+Y*h,V(extent,.218f,extent),h>21?0xb0a899u:border,default,1.07f);
            coping.Box(steeple+Y*(h-.189f),V(extent-.13f,.238f,extent-.13f),0x998e81,default,1.88f);
        }
        for(int i=0;i<4;i++){
            Basis side=RY(i*.5f*PI);
            var center=steeple+side.Z*3.689f;
            if(i!=1){
                for(int j=-1;j<=1;j+=2)Buttress(center+side.X*3.169f*j,side,10.174f,.917f);
                Arch(center+Y*.326f,side,2.547f,2.625f,2);
                for(int k=0;k<3;k++)coping.Box(center+Y*(.106f*(2-k))+side.Z*(.435f+k*.456f),V(3.757f+k*.379f,.221f,.597f),0xa39a8b,side,1.28f);
                Arch(center+Y*6.912f,side,1.098f,1.72f,1);
            }
            for(int k=-1;k<=1;k+=2)Arch(center+side.X*1.159f*k+Y*16.722f,side,1.652f,2.253f,0);
            var axis=side.Z;
            var hub=center+Y*13.386f+axis*.191f;
            coping.Rod(hub-axis*.24f,hub,1.981f,border,48);
            coping.Torus(hub,axis,1.767f,.125f,0xb3a38b,36,9);
            m["dial"].Disk(hub+axis*.012f,axis,1.73f,White,56);
            Hands(m,hub,side,1.732f,0xf6d691);
            // Square eaves flare into a steep eight-sided, lead-capped spire.
            var corner=steeple+axis*4.524f+Y*22.48f;
            var high=steeple+axis*3.185f+Y*24.801f;
            var top=steeple+Y*36.047f;
            var right=side.X;
            roof.Quad(corner-right*4.524f,corner+right*4.524f,high+right*1.324f,high-right*1.324f,0xd4d3d5,axis,4.31f,1.69f);
            var b=steeple+(right*3.185f+axis*1.324f)+Y*24.801f;
            roof.Polygon([corner+right*4.524f,b,high+right*1.324f],(right+axis+Y).Normalized(),0xe2ddd6,1.439f);
            roof.Polygon([high-right*1.324f,high+right*1.324f,top],(axis+Y*.286f).Normalized(),0xdbdce4,1.642f);
            roof.Polygon([high+right*1.324f,b,top],(axis+right+Y*.415f).Normalized(),0xdad7d5,1.642f);
            for(int j=-1;j<=1;j+=2)iron.Rod(high+right*(1.324f*j),top,.059f,Lead,6);
        }
        var finial=steeple+Y*36.04f;
        iron.Rod(finial-Y*.41f,finial+Y*2.452f,.072f,0x524f45,8);
        iron.Rod(finial-X*.742f+Y*1.754f,finial+X*.742f+Y*1.754f,.069f,0x554d42,8);
        iron.Torus(finial+Y*1.754f,Z,.481f,.042f,0xb7a166,18,6);
        m["alloy"].Ellipsoid(finial+Y*.293f,Y*.286f+V(.313f,0,.313f),0xc8a170);
        items.Add("belfry",m,2000);
    }
}
