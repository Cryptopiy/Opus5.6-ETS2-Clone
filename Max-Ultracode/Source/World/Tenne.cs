using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public static partial class Town
{
    internal static void MountainKit(Materials mats,Instances items)
    {
        for(int i=0;i<4;i++){
            var model=new Model();var trim=new Model();HayBarn(model,trim,i);
            items.Add("loft"+i,model,1480);
            items.Add("stable"+i,trim,266);
        }
        var cord=new Model();var rings=cord["oak"];var log=cord["bark"];
        Dice r=new(11327);
        for(int j=0;j<10;j++)for(int i=0;i<17;i++){
            float radius=r.Range(.066f,.101f);
            var p=V((i-8)*.173f+.022f*(j%2),j*.156f+.091f,r.Range(-.023f,.047f));
            var length=r.Range(.38f,.51f);
            log.Rod(p-length*Z,p+length*Z,radius,Blend(0x846e49,0xc3a079,r.Next()),8,false,radius*.98f,1);
            rings.Disk(p+length*Z,Z,radius,Blend(0xa28658,0xffddb1,r.Next()),8);
        }
        foreach(int sign in new[]{-1,1})cord["planks"].Box(V(1.52f*sign,.88f,0),V(.11f,1.77f,.94f),0x926646,default,1.3f);
        cord["metal"].Box(V(0,1.71f,0),V(3.43f,.079f,1.21f),0x817766,RX(.081f),1.2f);
        items.Add("timber",cord,112);
        var hay=new Model();
        hay["raw_straw"].Round(V(0,.61f,0),V(1.86f,1.22f,1.14f),.085f,0xd7b161,1,default,.82f);
        foreach(int s in new[]{-1,1})hay["plain"].Box(V(.61f*s,.61f,0),V(.033f,1.24f,1.16f),0x827351);
        items.Add("squareBale",hay,320);
        var fence=new Model();
        fence["oak"].Box(Y*.41f,V(.119f,1.418f,.144f),0x758087,default,1.35f);
        fence["plain"].Box(Y*1.13f,V(.123f,.019f,.142f),0xa99176,RX(.115f));
        items.Add("almPost",fence,635);
    }

    // Central origin, broad roof and a hay door above two sliding leaves.
    static void HayBarn(Model m,Model details,int kind)
    {
        bool annex=kind==1||kind==3;
        float w=kind==2?9.8f:kind==3?15.6f:12.41f,d=kind==1?11.33f:8.83f;
        float h=kind==0?6.14f:kind==3?5.93f:4.83f,hm=kind==3?3.16f:1.75f;
        var normal=kind==3?0xcf9363u:kind==2?0xa28565u:kind==1?0x997959u:0xb5875au;
        var coat=kind==1?0xdcad76u:kind==0?0xc9936cu:0x9c7951u;
        uint stone=kind==0?0xfff3dcu:0xa59c88u;
        var skin=m["siding"];var boards=m["planks"];var timber=details["planks"];
        float a=w*.5f,b=d*.5f;
        m["stones"].Box(V(0,-1.47f,0),V(w+.128f,3.54f,d+.119f),0xddd2b8,default,1.87f);
        m[kind==0?"plaster":"stones"].Box(V(0,hm*.5f,0),V(w,hm,d),stone,default,2.13f);
        skin.Box(V(0,(h+hm)*.5f,0),V(w+.13f,h-hm+.171f,d+.13f),normal,default,2.27f);
        float pitch=kind==2?.537f:.47f;
        float peak=h+b*pitch;
        Vector3 ridge=Y*peak;
        foreach(int s in new[]{-1,1}){
            float along=s*(a+.051f);
            Vector3 end=X*along;
            skin.Polygon([end+Z*b+Y*h,end-Z*b+Y*h,end+Y*peak],s*X,normal,1.78f);
            float eave=s<0?.59f:annex?2.36f:1.24f;
            var edge=V(0,h-eave*pitch,s*(b+eave));
            var tangent=(ridge-edge).Normalized();
            var n=V(0,1,pitch*s).Normalized();
            float half=a+.84f;
            float length=ridge.DistanceTo(edge);
            boards.Beam(ridge,edge,2*half,.207f,0xa18060,Y,1.96f);
            var left=edge+n*.115f;
            m[kind==0||kind==3?"redroof":"slate"].Quad(left-X*half,left+X*half,ridge+n*.115f+X*half,ridge+n*.115f-X*half,
                kind==3?0x996c49u:kind==0?0xad9884u:0x918579,n,2*half/1.76f,length/1.76f);
            for(int i=-1;i<=1;i+=2)
                boards.Beam(edge+i*X*half,ridge+i*X*half,.16f,.31f,coat,Y,.98f);
            boards.Box(edge,V(2*half,.31f,.193f),coat,default,1.73f);
            m["galva"].Rod(edge-X*half+s*.13f*Z,edge+X*half+s*.13f*Z,.095f,0x966d50,8);
            for(float x=-a+.19f;x<a+.12f;x+=1.21f){
                var pos=edge+X*x-Y*.199f;
                timber.Beam(pos,pos+3*tangent,.143f,.2f,coat,Y,1.47f);
            }
            if(s==1&&annex){
                for(int i=-1;i<=1;i+=2){
                    Vector3 pos=edge+X*i*(a-.48f)-Z*.47f;
                    boards.Beam(pos,V(pos.X,-.32f,pos.Z),.25f,.245f,coat,Z,1.58f);
                    boards.Beam(pos-Y*1.73f,pos+X*(-i*1.7f)-Y*.33f,.175f,.17f,coat,Z,1.74f);
                }
            }
            // Small ventilation slots under the gable and strapped lower shed windows.
            for(int j=-2;j<=2;j++){
                var foot=end+X*s*.05f+V(0,h+.403f,j*.904f);
                m["black"].Box(foot,V(.044f,.82f,.24f),0x161311);
            }
            for(int j=-1;j<=1;j++){
                Vector3 p=V(j*w*.273f,1.24f,-b-.072f);
                m["plain"].Box(p,V(1.64f,.66f,.11f),0x1d1b19);
                timber.Box(p-Z*.084f,V(.06f,.67f,.06f),coat);
            }
            if(kind==1&&s<0)Solar(m,edge,tangent,n,5,3);
        }
        var front=Z*(b+.13f);var rng=new Dice(kind+835706);
        boards.Box(front+Y*(h-.49f),V(w-.16f,.201f,.19f),coat,default,1.68f);
        for(float x=-a+.12f;x<a;x+=.278f){
            var mid=front+V(x,(h+hm)*.5f,.014f);
            timber.Box(mid,V(.038f,h-hm,.081f),Blend(0x645039,0x977559,rng.Next()),default,1.49f);
        }
        for(int s=-1;s<=1;s+=2){
            float z=s==1?.069f:.091f;
            Vector3 p=front+V(s*1.195f,1.936f,z);
            boards.Box(p,V(2.37f,3.83f,.18f),0xab8a69,default,2.05f);
            for(int i=-1;i<=1;i+=2){
                boards.Box(p+Y*1.61f*i+Z*.115f,V(2.36f,.15f,.12f),coat,default,1.32f);
                boards.Box(p+X*1.066f*i+Z*.105f,V(.16f,3.86f,.134f),coat,default,1.09f);
            }
            boards.Beam(p+V(-s*1.14f,-1.6f,.109f),p+V(s*1.14f,1.6f,.109f),.13f,.119f,0x7d5037,Z,1.64f);
            Vector3 top=front+V(s*(a-.71f),h*.5f,.12f);
            boards.Box(top,V(.26f,h+.16f,.26f),coat,default,1.42f);
        }
        m["iron"].Box(front+V(0,3.978f,.19f),V(w-.34f,.117f,.095f),0x473e36);
        if(h>5.4f)m["black"].Box(front+V(0,4.914f,.19f),V(1.93f,1.211f,.129f),0x1c1513);
    }

    static void Solar(Model model,Vector3 edge,Vector3 tangent,Vector3 n,int cols,int rows)
    {
        for(int i=0;i<cols;i++)for(int j=0;j<rows;j++){
            Vector3 center=edge+X*((i-(cols-1)*.5f)*1.779f)+tangent*(j*1.119f+1.032f)+.17f*n;
            model["steel"].Rect(center,1.77f*X,1.115f*tangent,0x8c9797,n);
            model["reflector"].Rect(center+n*.019f,1.731f*X,1.061f*tangent,0x20303f,n);
        }
    }
}
