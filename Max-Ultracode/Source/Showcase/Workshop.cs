using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;
namespace Kammweg;

public sealed partial class Backlot
{
    const uint Wash=0xb6b6b1,Deep=0x335778,Chrome=0x9b9d98,Glare=0xfffaf3,
               Ochre=0xe8a317,Carmine=0xbc3330,Bronze=0x735d43,Anvil=0x303335;
    static void Label(Model shop,int index,Vector3 position,Vector3 right,float height=0)
    {
        float h=height==0?right.Length()*.5f:height;
        shop["depotInk"].Rect(position,right,-Y*h,White,right.Cross(Y).Normalized(),.249f,.248f,
            new Vector2(index%4*.25f+.0005f,index/4*.25f+.001f));
    }
    void WorkshopMaterials()
    {
        var ink=mats.Custom("depotInk","print");
        ink.SetShaderParameter(Word.Of("ink"),mats.Tex("depot.png"));
        ink.SetShaderParameter(Word.Of("dust"),mats.Tex("noise.png"));
        mats.Emit("phosphor",6.32f,1);
        mats.SurfaceMap("coating","slab",1.35f,.31f,1.19f);
        mats.SurfaceMap("cladding","slab",.956f,.34f,.78f);
        mats.Finish("powdercoat",.394f,.38f,.25f,.245f,.34f);
        mats.Finish("machine",.3f,.45f,.34f,.117f,.62f);
        mats.Standard("pane_shop",.194f,.15f,true,.142f);
    }
    partial void Workshop()
    {
        WorkshopMaterials();
        var shop=new Model();
        var frame=shop["powdercoat"];var plating=shop["cladding"];var face=shop["coating"];
        const float span=18.45f,front=-19.56f,rear=28.44f;
        plating.Box(V(0,10.82f,4.44f),V(37.32f,.22f,48.76f),0xaba9a4,default,3.54f);
        for(int i=0;i<76;i++)
            frame.Box(V(i*.488f-18.33f,10.677f,4.44f),V(.098f,.08f,48.22f),0xb9b7ac);
        foreach(int s in new[]{-1,1}){
            float x=span*s;
            face.Box(V(x,.91f,4.44f),V(.41f,1.9f,48.18f),Deep,default,4.7f);
            face.Box(V(x,2.833f,4.44f),V(.41f,1.946f,48.18f),Wash,default,5.6f);
            plating.Box(V(x,9.638f,4.44f),V(.41f,2.15f,48.18f),Wash,default,4.37f);
            // Apertures are real. Daylight passes through the clerestory.
            for(int j=0;j<=32;j++){
                float z=front+1.5f*j;
                frame.Box(V(x,6.185f,z),V(.169f,4.865f,.067f),0x474f54);
            }
            for(int j=0;j<=3;j++)frame.Box(V(x,3.81f+j*1.589f,4.44f),V(.212f,j==0?.168f:.061f,48.22f),0x39464d);
            for(int j=0;j<8;j++){
                float z=front+6*j+3;
                shop["pane_shop"].Rect(V(x,6.183f,z),Z*5.96f,-Y*4.77f,0xcee2ef,X*s);
            }
            float end=s<0?front:rear;
            face.Box(V(0,1.1f,end),V(37,2.26f,.36f),Deep,default,5);
            face.Box(V(0,3.208f,end),V(37,1.95f,.36f),Wash,default,4);
            plating.Box(V(0,9.446f,end),V(37,2.58f,.35f),Wash,default,4);
            for(int j=0;j<=24;j++){
                float across=(j-12)*1.532f;
                frame.Box(V(across,6.133f,end),V(.058f,4.13f,.164f),0x485153);
            }
            for(int j=0;j<=3;j++)frame.Box(V(0,4.168f+j*1.325f,end),V(37f,.063f,.15f),0x445363);
            for(int i=-1;i<=1;i++)Shutter(shop,new(RY(s<0?0:PI),V(i*12,0,end-s*.229f)),i+1);
            Label(shop,11,V(6.11f,3.192f,end-s*.188f),-s*X*3.58f);
            var tube=shop["steel"];
            foreach(float h in new[]{2.19f,3.681f,8.666f}){
                tube.Rod(V(x-s*.376f,h,front+.16f),V(x-s*.376f,h,rear-.16f),.048f,h>8?Carmine:0x85867f,9);
            }
        }
        for(int j=0;j<=8;j++){
            float z=front+j*6;
            for(int i=-3;i<=3;i+=2){
                float x=i*6;
                if(Abs(i)==1&&j!=0&&j!=6&&j!=7&&j!=8)continue;
                Column(shop,V(x,0,z));
            }
            Truss(shop,z);
        }
        var meadow=new Scatter();
        var r=new Dice(1248);
        for(int j=0;j<193;j++){
            var theta=r.Range(-PI,PI);
            float rim=r.Range(33,79);
            var p=V(Sin(theta)*rim,r.Range(-9.5f,.5f),Cos(theta)*rim+4.4f);
            int k=r.Pick(7);
            var b=RY(r.Range(0,Tau))*Basis.FromScale(Vector3.One*r.Range(.87f,1.43f));
            uint tint=Blend(0x9bac98,0xf5ebca,r.Next());
            Botany.Exhibit(meadow,k,p,b,tint);
        }
        models.Put(bay,meadow);
        BridgeCrane(shop);
        Furnish(shop);
        shop.Put(bay,mats,"Assembly");
        FitLights();
        Polish();
    }
    static void Shutter(Model m,Transform3D tr,int index)
    {
        var paint=m["powdercoat"];var hardware=m["steel"];var lining=m["cladding"];
        var ax=tr.Basis;
        for(int j=0;j<9;j++){
            float h=.326f+j*.649f;
            lining.Box(tr*V(0,h,0),V(5.545f,.641f,.111f),0x969da0,ax,1.747f);
            paint.Box(tr*V(0,h+.305f,.073f),V(5.54f,.045f,.058f),0x656e6e,ax);
            for(int i=-3;i<=3;i+=2){
                var p=tr*V(i*.83f,h,0);
                if(j==3||j==4){
                    paint.Round(p+ax.Z*.069f,V(1.02f,.448f,.058f),.021f,0x202323,1,ax);
                    m["window"].Round(p+ax.Z*.085f,V(.964f,.396f,.059f),.021f,0x718189,1,ax);
                }
                hardware.Box(p+Y*.31f+ax.Z*.11f,V(.098f,.162f,.035f),0x626664,ax);
            }
        }
        foreach(int sign in new[]{-1,1}){
            hardware.Box(tr*V(sign*2.841f,2.92f,0),V(.144f,5.84f,.22f),0x323838,ax);
            var p=tr*V(sign*3.119f,0,.368f);
            paint.Rod(p,p+1.052f*Y,.093f,Ochre,16);
            for(int j=1;j<=3;j++)
                m["black"].Rod(p+Y*(.284f*j),p+Y*(.284f*j+.093f),.095f,0x201f1e,16);
        }
        paint.Box(tr*V(0,5.932f,0),V(6.08f,.48f,.439f),Deep,ax);
        Label(m,index,tr*V(0,6.546f,.17f),ax.X*1.59f);
        Label(m,15,tr*V(0,5.915f,.224f),ax.X*.81f);
    }
    partial void BridgeCrane(Model m);
    partial void Furnish(Model shop);
    partial void FitLights();
    partial void Polish();
}
