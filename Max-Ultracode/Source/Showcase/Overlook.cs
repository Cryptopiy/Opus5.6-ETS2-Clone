using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

public sealed partial class Backlot
{
    void Overlook()
    {
        Panorama();
        var asphalt=mats.Custom("pass_stop","lot",true);
        asphalt.SetShaderParameter("base_tex",mats.Tex("bitumen.jpg"));
        asphalt.SetShaderParameter("bump",mats.Tex("bitumen_nr.png"));
        asphalt.SetShaderParameter("grit",mats.Tex("grit.jpg"));
        asphalt.SetShaderParameter("patch",mats.Tex("repair.png"));
        asphalt.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        var m=new Model();var r=new Dice(716235);
        var scatter=new Scatter();
        m["pass_stop"].Rect(V(0,-.015f,4),X*28,Z*51,White,Y,28,51);
        m["slab"].Box(V(7.25f,.044f,4),V(4.5f,.116f,51),0xb9b7a4,default,3.1f);
        for(int i=0;i<50;i++){
            float z=i-21.42f;
            m["slab"].Round(V(5.017f,.065f,z),V(.169f,.16f,.994f),.014f,Tint(0xb7b5b1,r.Range(.81f,1.03f)),2,default,1.05f);
        }
        var wall=m["stones"];
        for(int i=0;i<43;i++){
            Vector3 p=V(8.765f,.336f,-21+i*1.2f);
            wall.Round(p,V(.78f,.51f,1.197f),.021f,Tint(0xcfd4d9,r.Range(.81f,1.22f)),2,RY(.002f*r.Sign()),1.82f);
            m["slab"].Round(p+Y*.29f,V(.807f,.089f,1.197f),.01f,0xb7b3b0,2,default,1.28f);
            if(i%2==0){
                var t=p+Y*.32f;
                m["steel"].Round(t,V(.183f,.027f,.185f),.012f,0x535550);
                m["rail"].Rod(t,t+Y*.46f,.036f,0x414341);
                foreach(int dir in new[]{-1,1})m["steel"].Rod(t+Z*(dir*.063f),t+Z*(dir*.063f)+Y*.027f,.014f,0xbdb6a9,6);
            }
        }
        m["rail"].Rod(V(8.765f,1.131f,-21),V(8.765f,1.131f,29.4f),.052f,0x484c4e,18);
        for(int n=0;n<3;n++)Furniture(m,V(6.76f,.113f,-11.65f+9.36f*n));
        for(int i=0;i<146;i++){
            float a=r.Range(0,Tau);
            float x=r.Range(9.92f,46f)*r.Sign();
            float z=r.Range(-14.63f,54);
            float h=r.Range(12.1f,27.5f),w=h*r.Range(.65f,1.16f);
            float y= -3.4f;
            if(x>0) y-=r.Range(13.8f,26.8f);
            if(z<-8 && x>0)y+=11;
            if(x<0&&z<21.5f&&z>6) y+=r.Range(-1,4);
            y-=(Abs(x)-9)*.39f+Max(0,z-26)*.46f;
            int k=r.Pick(4);
            var b=RY(a)*Basis.FromScale(V(w,h,w)*(1f/16));
            uint tint=Blend(0x929e8e,0xeaf0db,r.Next());
            Botany.Exhibit(scatter,k,V(x,y,z),b,tint);
        }
        // Isolated crowns frame the valley, leaving its snow peaks unobstructed.
        for(int i=0;i<9;i++){
            int species=i%3;
            float z=-4+i*4.22f;
            float y=i switch {0=>-7,1=>-8,2=>-11,3=>-10,4=>-8,5=>-7,6=>-5,_=>-4};
            var p=V(10+r.Range(1.39f,10.05f),y,z);
            var b=RY(r.Range(0,Tau))*Basis.FromScale(Vector3.One*.72f);
            Botany.Exhibit(scatter,species,p,b,0xd3cdaf);
        }
        // Reflection-side canopy and far corner of the rest area.
        for(int i=0;i<31;i++){
            int species=r.Pick(4);
            var p=i<19?V(r.Range(-3.2f,19),-3.1f,r.Range(-35.6f,-21.58f)):
                V(r.Range(-11.5f,6.1f),-1.42f,r.Range(28.1f,38.5f));
            float h=i<19?r.Range(.85f,1.34f):r.Range(.843f,1.273f);
            var b=RY(r.Range(0,Tau))*Basis.FromScale(V(h*.92f,h,h*.92f));
            Botany.Exhibit(scatter,species,p,b,0xe1dfd3);
        }
        for(int i=0;i<476;i++){
            float x=r.Range(4.5f,5.1f),z=r.Range(-15,20);
            m["granite"].Ellipsoid(V(x,-.011f,z),V(.018f,.006f,.012f)*r.Range(.36f,1.72f),
                Tint(0xc7c0aa,r.Range(.4f,.95f)),6,3,RY(r.Next()*Tau));
        }
        m.Put(terrace,mats,"Belvedere");
        models.Put(terrace,scatter);
    }
    // The title camera looks at a second, more distant slope, using the same real
    // topography and colour registration as the pass. It can be seen in the glass.
    void Panorama()
    {
        byte[] field=FileAccess.GetFileAsBytes("res://Textures/oberland.dat");
        var m=new Model();var face=m["mountain"];
        Vector3 fore=V(.738f,0,.675f),across=V(-.675f,0,.738f);
        const int n=376;
        for(int j=0;j<n;j++)
        for(int i=0;i<n;i++){
            float u=i/375f,v=j/375f;
            float y=System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(
                System.MemoryExtensions.AsSpan(field,4*(j*751+i),2))*.125f;
            float smooth=S(0,.093f,Min(Min(1-u,1-v),Min(u,v)));
            Vector3 p=fore*(4060+(u-.4f)*4660)+across*((v-.536f)*4660);
            p.Y=Lerp(-315,(y-1370)*.331f,smooth);
            int k=face.Vert(p,Y,new(u,v),White,new(Sat((y-1240)/2920),smooth));
            if(i*j>0)face.Grid(k-n-1,k-n,k,k-1,true);
        }
        face.SmoothNormals();
        var mesh=m.Put(terrace,mats,"Eisgrat",default,16);
        mesh.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
    }
    static void Furniture(Model m,Vector3 start)
    {
        uint timber=0xe6bf8c;
        var plank=m["oak"];var concrete=m["slab"];var steel=m["steel"];
        for(int j=0;j<5;j++){
            float across=(j-2)*.111f;
            plank.Round(start+V(across,.391f,0),V(.103f,.061f,2.114f),.009f,timber,2,default,.77f);
            if(j>0)plank.Round(start+V(.226f+.015f*j,.657f+across,0),V(.056f,.094f,2.109f),.009f,timber,2,RZ(-.113f),1.27f);
            foreach(int i in new[]{-1,1}){
                if(j==0){
                    concrete.Round(start+V(0,.189f,i*.797f),V(.577f,.373f,.127f),.015f,0xddd8ca,2,default,.754f);
                    steel.Beam(start+V(.21f,.33f,i*.792f),start+V(.31f,.911f,i*.792f),.051f,.047f,0x4a4741);
                }
                steel.Rod(start+V(across,.417f,i*.793f),start+V(across,.423f,i*.793f),.013f,0x4f4c47,8);
            }
        }
        var p=start+V(.455f,0,1.594f);
        m["poly"].Rod(p,p+Y*.842f,.254f,0x282e2c,32);
        for(int j=0;j<26;j++){
            var b=RY(Tau*j/26);
            plank.Round(p+b.Z*.258f+Y*.428f,V(.055f,.73f,.028f),.006f,timber,1,b,.59f);
        }
        steel.Lathe(p,Y,[(.023f,.27f),(.059f,.28f),(.089f,.28f),(.095f,.267f)],0x3e4543);
        steel.Lathe(p,Y,[(.791f,.277f),(.811f,.288f),(.848f,.287f),(.867f,.214f),(.865f,.18f)],0x6a6e68);
        steel.Lathe(p,Y,[(.952f,.299f),(.97f,.3f),(.999f,.24f),(1.016f,.1f),(1.018f,0)],0x545e5d);
        for(int s=-1;s<=1;s+=2)steel.Rod(p+Y*.826f+Z*(.232f*s),p+Y*.987f+Z*(.232f*s),.024f,0x484e4d);
    }
}
