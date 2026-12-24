using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;
public static partial class Town
{
    static void Hinterland(Materials mats,Instances items)
    {
        var face=mats.Custom("keuper","market",true);
        face.SetShaderParameter("skin",mats.Tex("keuper.png"));
        face.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        face.SetShaderParameter("grain",mats.Tex("sandstone_nr.png"));
        face.SetShaderParameter("roof",false);
        mats.Custom("linen","linen").SetShaderParameter("weft",mats.Tex("noise.png"));
        mats.Custom("spring","spring").SetShaderParameter("silt",mats.Tex("noise.png"));
        items.Add("spring",Spout(),316);
        items.Add("bank",Bench(),251);
        for(int i=0;i<3;i++){
            var house=new Model();var trim=new Model();
            Washhouse(house,trim,i);
            Cladding(house,mats);Cladding(trim,mats);
            items.Add("loftStable"+i,house,1210);
            items.Add("loftDetails"+i,trim,163,0,Shadow.On,VehicleArt.Fine);
            items.Add("drying"+i,Windwash(i),261,0,Shadow.On,1,.6f);
        }
    }

    static Model Spout()
    {
        var m=new Model();
        var stone=m["slab"];
        var plinth=m["keuper"];
        var iron=m["steel"];
        var water=m["spring"];
        var v=V(-.941f,0,0);
        const uint trim=0xcfc0a7,shade=0x9c947e;
        int n=36;
        Vector3 Rim(int i,float a,float y,float k=.0f){
            float phi=Tau*i/n+k;
            return V(Cos(phi)*a*1.41f,y,Sin(phi)*a);
        }
        var r=new Dice(527917);
        plinth.Box(V(0,-.116f,0),V(3.017f,.358f,2.218f),0xeedbc0,default,1.58f);
        for(int i=0;i<n;i++){
            float s0=-.155f;
            var col=Blend(0xc5c1a8,0xf5ecd1,r.Next());
            plinth.Quad(Rim(i,.876f,.581f),Rim(i+1,.876f,.581f),Rim(i+1,.876f,s0),Rim(i,.876f,s0),
                col,Rim(i,.876f,.0f),.096f,.373f,new(i*.096f,.172f));
            var a=Rim(i,.943f,.698f,.001f);
            var b=Rim(i+1,.943f,.698f,-.001f);
            var c=Rim(i+1,.717f,.698f,-.001f);
            var d=Rim(i,.717f,.698f,.001f);
            stone.Plate([a,b,c,d],-Y*.136f,Blend(shade,trim,r.Next()),.879f);
            stone.Quad(d,c,c-Y*.229f,d-Y*.229f,shade,-d,.211f,.221f);
            var p=Rim(i,.963f,.618f);
            stone.Beam(p,Rim(i+1,.963f,.618f),.057f,.079f,shade,Y,.771f);
            water.FlatTri(Y*.596f,Rim(i,.742f,.596f),Rim(i+1,.742f,.596f),White,Y);
        }
        plinth.Box(v+.761f*Y,V(.413f,1.516f,.495f),0xfcebd6,default,1.545f);
        for(int i=0;i<2;i++)stone.Round(v+Y*(1.343f+.16f*i),V(.536f,.128f,.613f),.03f,0xc0ad98,2,default,.617f);
        stone.Rod(v+Y*1.53f,v+Y*1.718f,.385f,trim,4,true,.144f,.828f);
        stone.Ellipsoid(v+Y*1.805f,V(.113f,.124f,.113f),0xb9a687,12,8);
        var baseP=v+Y*1.14f+X*.215f;
        iron.Rod(baseP-X*.056f,baseP+X*.048f,.124f,0x514334,13,true,.091f);
        iron.Tube([baseP,baseP+X*.177f,baseP+X*.294f-Y*.006f,baseP+X*.362f-Y*.033f,baseP+X*.384f-Y*.114f],.039f,0x695335,9,true);
        var mouth=baseP+X*.384f-Y*.104f;
        iron.Torus(mouth,Y,.042f,.012f,0xa37941,16,6);
        for(int i=0;i<11;i++){
            Vector3 Stream(int j)=>mouth+V(j*.006f,-.014f*j-.0032f*j*j,0);
            water.Rod(Stream(i),Stream(i+1),.021f-.00067f*i,0x98b1ac,10,false,.0204f-.00067f*i);
        }
        m["contact_foot"].Rect(Y*.09f,X*4.77f,Z*3.556f,White,Y);
        return m;
    }
    static Model Bench()
    {
        var m=new Model();
        var stone=m["slab"];var wood=m["oak"];var iron=m["steel"];
        for(int j=0;j<6;j++){
            bool lower=j<4;
            wood.Round(lower?V(0,.468f,(j-1.45f)*.134f):V(0,.671f+(j-4)*.153f,-.273f-(j-4)*.031f),
                V(1.947f,lower?.066f:.136f,lower?.123f:.048f),.012f,Tint(0xbfaf9b,.89f+.064f*(j%3)),1,lower?Basis.Identity:RX(-.196f),1.296f);
        }
        foreach(int sign in new[]{-1,1}){
            float x=sign*.71f;
            stone.Box(V(x,.154f,0),V(.186f,.528f,.476f),0xa99f8c,default,.947f);
            iron.Box(V(x,.422f,0),V(.089f,.036f,.551f),0x554937);
            iron.Beam(V(x,.295f,-.18f),V(x,.89f,-.353f),.059f,.031f,0x3e392d,X);
            for(int j=0;j<4;j++)iron.Disk(V(x,.502f,(j-1.45f)*.134f),Y,.016f,0x564738,8);
        }
        m["contact_foot"].Rect(Y*.042f,X*3.056f,Z*1.718f,White,Y);
        return m;
    }
    static Model Windwash(int key)
    {
        Model m=new();
        var pole=m["iron"];var cord=m["plain"];var linen=m["linen"];
        var r=new Dice(key*22864+74677);
        for(int side=-1;side<=1;side+=2){
            var v=X*2.821f*side;
            pole.Rod(v-Y*.534f,v+Y*2.34f,.038f,0x4e5e47,8);
            pole.Rod(v+Y*2.317f,v+Y*2.376f,.054f,0x767962,7);
            pole.Rod(v+Y*1.61f,v+Y*1.932f+X*(side*.274f),.016f,0x586752,6);
        }
        float Sag(float x)=>1.935f+x*x*.035f;
        for(int j=0;j<26;j++){
            float left=(j-13)*5.671f/26,right=(j-12)*5.671f/26;
            cord.Rod(V(left,Sag(left),0),V(right,Sag(right),0),.007f,0x81796a,5,false);
        }
        uint[] shades=[0xc4b596,0xcccbc0,0xe1e0d6,0xb3bcbe,0xccb8a8,0xbcc3b5,0xe1ded6];
        float offset=-2.695f;
        for(int j=0;j<7;j++){
            bool sheet=(key+j)%4==0;
            float w=sheet?1.781f:r.Range(.514f,.884f);
            float h=sheet?1.172f:r.Range(.727f,1.247f);
            if(offset+w>2.726f)break;
            uint tint=shades[r.Pick(shades.Length)];
            const int steps=12;
            for(int a=0;a<=steps;a++)for(int b=0;b<=6;b++){
                float u=(float)a/steps,v=b/6f;
                float x=offset+u*w;
                float y=Sag(x)-h*v+.034f+.027f*Sin(u*13.4f)*v-.046f*Sin(u*PI);
                float z=.026f*Sin(u*19.2f+.71f*v+.16f*key);
                int ix=linen.Vert(V(x,y,z),Z,new(u,v),b==5&&!sheet?Tint(tint,.81f):tint);
                if(a>0&&b>0)linen.SmartGrid(ix-8,ix-7,ix,ix-1);
            }
            foreach(float x in new[]{offset+.051f,offset+w-.051f})pole.Box(V(x,Sag(x),0),V(.026f,.113f,.047f),0xb8905a);
            offset+=w+r.Range(.086f,.242f);
        }
        return m;
    }
}
