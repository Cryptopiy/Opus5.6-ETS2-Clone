using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

public static partial class Town
{
    /// <summary>Open cart shed, 9.1 × 4.6 m. Two bays with firewood behind braced posts, a boarded store
    /// behind double doors, lime panels in the gable frames and a beaver-tail roof. Front on z=0.</summary>
    internal static void CartShed(Model m,Model near)
    {
        const float half=4.55f,depth=4.62f,eave=2.47f,ridge=4.16f,store=1.43f;
        var oak=m["oak"];var boards=m["planks"];var lime=m["kalk"];var stone=m["keuper"];
        var fine=near["oak"];var iron=near["iron"];
        // The oak scan is fresh and orange. A cool tint takes it to timber that has stood in the rain.
        const uint frame=0x93a9b6,dark=0x8ba0ac;
        // Rubble footing and a sill beam under the closed sides.
        stone.Box(V(0,-.16f,-depth+.11f),V(half*2+.1f,.86f,.33f),0xdccfb7,default,2.3f);
        for(int k=-1;k<=1;k+=2)stone.Box(V(k*(half-.09f),-.16f,-depth*.5f),V(.33f,.86f,depth+.05f),0xd6c8b0,default,2.3f);
        m["gravel"].Rect(V(0,.03f,-depth*.5f+.4f),X*(half*2),Z*(depth+.9f),0xc7b99f,Y,4.8f,2.7f);
        // Posts on pad stones with curved knees.
        foreach(float x in new[]{-half+.1f,-half+.1f+2.87f,store,half-.1f}){
            m["form"].Round(V(x,.045f,-.12f),V(.39f,.25f,.38f),.03f,0xb7ab95,1,default,.9f);
            oak.Box(V(x,.17f+(eave-.17f)*.5f,-.12f),V(.19f,eave-.17f,.186f),frame,default,1.2f);
            for(int k=-1;k<=1;k+=2){
                if(Abs(x+k*.7f)>half)continue;
                if(x>store-.1f&&(x>store+.1f||k>0))continue;
                Vector3 old=default;
                for(int j=0;j<=6;j++){
                    float t=j/6f;
                    var q=V(x+k*Lerp(.07f,.83f,t),eave-.9f+.83f*(1-(1-t)*(1-t))*.985f,-.12f);
                    if(j>0)oak.Beam(old,q,.115f,.137f,dark,Z,1.1f);
                    old=q;
                }
            }
            for(int k=-1;k<=1;k+=2)near["iron"].Rod(V(x+k*.055f,eave-.13f,-.022f),V(x+k*.055f,eave-.13f,-.012f),.017f,0x54483d,7);
        }
        oak.Box(V(0,eave,-.12f),V(half*2+.34f,.211f,.195f),frame,default,1.36f);
        oak.Box(V(0,eave,-depth+.12f),V(half*2+.34f,.2f,.19f),frame,default,1.36f);
        // Weatherboards at the back, dark from inside through the open bays.
        boards.Box(V(0,1.33f,-depth+.09f),V(half*2-.1f,2.17f,.061f),0xb3a08b,default,1.55f);
        boards.Box(V(-half+.09f,1.33f,-depth*.5f),V(.061f,2.17f,depth-.2f),0xb09c86,default,1.55f);
        boards.Box(V(store+.01f,1.24f,-depth*.5f),V(.058f,2.31f,depth-.3f),0x8c7a67,default,1.55f);
        // Panelled frame on the gable towards the yard and on both triangles.
        for(int k=-1;k<=1;k+=2){
            float x=k*(half-.075f);
            var outward=X*k;
            void Panel(float z0,float z1,float y0,float y1,float y2){
                int at=lime.Count;
                foreach(var q in new[]{V(x,y0,z0),V(x,y0,z1),V(x,y2,z1),V(x,y1,z0)})lime.Vert(q,outward,new(q.Z/2.9f+k*.31f,-q.Y/2.9f),0xf6efe1);
                lime.SmartGrid(at,at+1,at+2,at+3);
            }
            if(k>0){Panel(-.15f,-depth*.5f,.27f,eave,eave);Panel(-depth*.5f,-depth+.12f,.27f,eave,eave);}
            float mid=-depth*.5f;
            float rise=(ridge-eave-.09f);
            Panel(-.12f,mid,eave,eave,eave+rise);Panel(mid,-depth+.12f,eave,eave+rise,eave);
            float o=x+k*.031f;
            void Timber(float y0,float z0,float y1,float z1,float wide=.147f)=>oak.Beam(V(o,y0,z0),V(o,y1,z1),.093f,wide,frame,X,1.2f);
            Timber(eave,-.05f,eave,-depth+.05f,.19f);
            Timber(eave,mid,eave+rise-.05f,mid);
            Timber(eave+.05f,mid+1.03f,eave+rise*.62f,mid+.46f,.12f);Timber(eave+.05f,mid-1.03f,eave+rise*.62f,mid-.46f,.12f);
            Timber(eave+.76f,mid+1.17f,eave+.76f,mid-1.17f,.12f);
            if(k>0){
                Timber(.33f,-.05f,.33f,-depth+.05f,.18f);Timber(1.41f,-.12f,1.41f,-depth+.12f,.128f);
                Timber(.33f,-.12f,eave,-.12f,.18f);Timber(.33f,mid,eave,mid);Timber(.33f,-depth+.12f,eave,-depth+.12f,.18f);
                Timber(1.45f,-.3f,2.36f,mid+.2f,.118f);Timber(1.45f,-depth+.3f,2.36f,mid-.2f,.118f);
            }
            else for(int j=0;j<4;j++)Timber(.31f,-.12f-j*1.46f,eave,-.12f-j*1.46f);
        }
        // Store front: ledged doors, one leaf left open on long strap hinges.
        lime.Rect(V(store+.24f,1.27f,-.142f),X*.42f,-Y*2.03f,0xefe7d6,Z,.15f,.7f);
        float left=store+.47f,right=half-.21f,wide=(right-left)*.5f;
        lime.Rect(V((left+right)*.5f,eave-.17f,-.142f),X*(right-left),-Y*.17f,0xefe7d6,Z,.8f,.06f);
        for(int k=0;k<2;k++){
            var pivot=V(k==0?left:right,.17f,-.075f);
            var turn=RY(k==0?-1.17f:0);
            float dir=k==0?1:-1;
            int planks=7;
            for(int j=0;j<planks;j++){
                float q=Hash(j*31+k*7);
                oak.Box(pivot+turn*V(dir*(j+.5f)*wide/planks,1.045f+.012f*q,.004f*q),V(wide/planks-.008f,2.07f+.02f*q,.036f),Blend(0x64727a,0x86949c,q),turn,1.05f);
            }
            foreach(float y in new[]{.29f,1.02f,1.77f}){
                oak.Box(pivot+turn*V(dir*wide*.5f,y,-.034f),V(wide*.95f,.127f,.029f),0x6f7d85,turn,1);
                if(y>1&&y<1.1f)continue;
                iron.Box(pivot+turn*V(dir*wide*.36f,y,.029f),V(wide*.72f,.051f,.008f),0x3c342d,turn);
                iron.Rod(pivot+turn*V(dir*.01f,y-.05f,.025f),pivot+turn*V(dir*.01f,y+.05f,.025f),.017f,0x3a332c,8);
                for(int j=0;j<4;j++)iron.Rod(pivot+turn*V(dir*wide*(.12f+j*.17f),y,.032f),pivot+turn*V(dir*wide*(.12f+j*.17f),y,.043f),.011f,0x4b4037,6);
            }
            if(k==1)iron.Torus(pivot+turn*V(dir*(wide-.11f),1.06f,.045f),turn.Z,.041f,.006f,0x4a4038,16,5);
        }
        m["black"].Rect(V((left+right)*.5f,1.2f,-.62f),X*(right-left),-Y*2.1f,0x15130f,Z);
        // Roof with sprocketed eaves, rafter feet, barge boards and a half-round gutter.
        var cover=m["beaver"];
        const float over=.57f,verge=.43f;
        float pitch=(ridge-eave)/(depth*.5f);
        var top=V(0,ridge+.1f,-depth*.5f);
        for(int side=-1;side<=1;side+=2){
            var low=V(0,eave+.1f-over*pitch*.86f,side>0?over:-depth-over);
            var kink=V(0,eave+.17f,side>0?-.02f:-depth+.02f);
            Vector3 a=top;float path=0;
            foreach(var b in new[]{kink,low}){
                var along=(b-a).Normalized();
                var normal=X.Cross(along)*(side>0?-1:1);if(normal.Y<0)normal=-normal;
                float run=a.DistanceTo(b);
                var h=X*(half+verge);
                const int waves=9;
                // The old battens have sagged between the trusses.
                for(int j=0;j<waves;j++){
                    float u0=j/(float)waves,u1=(j+1f)/waves;
                    float Sag(float u)=>-.034f*Pow(Sin(u*PI*3),2);
                    Vector3 P(Vector3 v,float u,float up)=>v+h*(u*2-1)+Y*Sag(u)*(v==low?.4f:1)+normal*up;
                    cover.Quad(P(a,u0,.074f),P(a,u1,.074f),P(b,u1,.074f),P(b,u0,.074f),0xe7dccb,normal,(u1-u0)*(half+verge)*2/2.36f,run/2.36f,new(u0*(half+verge)*2/2.36f,path/2.36f));
                    boards.Quad(P(a,u0,0),P(a,u1,0),P(b,u1,0),P(b,u0,0),0x7a6a59,-normal,1.1f,run/1.5f);
                }
                path+=run;
                for(int k=-1;k<=1;k+=2){
                    oak.Beam(a+X*k*(half+verge)-normal*.05f,b+X*k*(half+verge)-normal*.05f,.036f,.215f,0x7f919b,X,1.2f);
                    cover.Quad(a+X*k*(half+verge)+normal*.074f,b+X*k*(half+verge)+normal*.074f,b+X*k*(half+verge)-normal*.012f,a+X*k*(half+verge)-normal*.012f,0xbfae9b,X*k,run/2.36f,.04f);
                }
                for(int j=0;j<=12;j++){
                    float x=(j/6f-1)*(half+.16f);
                    if(b==low)fine.Beam(a.Lerp(b,-.35f)+X*x-normal*.055f,b+X*x-normal*.052f,.082f,.107f,0x94a8b4,normal,1.1f);
                    else if(x<store)fine.Beam(a+X*x-normal*.055f,b+X*x-normal*.055f,.082f,.107f,0x6f7f89,normal,1.1f);
                }
                a=b;
            }
            cover.Quad(low-X*(half+verge)+Y*.06f,low+X*(half+verge)+Y*.06f,low+X*(half+verge)-Y*.012f,low-X*(half+verge)-Y*.012f,0xc7b5a0,Z*side,(half+verge)*2/2.36f,.035f);
            near["galva"].Rod(low+V(-half-verge,-.035f,side*.062f),low+V(half+verge,-.055f,side*.062f),.055f,0x7f8583,9);
        }
        for(int j=0;j<27;j++){
            float x=(j/26f*2-1)*(half+verge-.15f);
            float sag=-.034f*Pow(Sin((j+.5f)/27*PI*3),2);
            m["form"].Rod(top+V(x-.2f,.075f+sag,0),top+V(x+.2f,.083f+sag,0),.121f,Blend(0xb0684a,0x94523b,Hash(j*5)),9,true,.108f,.8f);
        }
        // Down pipe into the water butt, a wheel and a plough on the yard wall, tools by the post.
        near["galva"].Rod(V(-half-.03f,eave-.12f,.42f),V(-half-.03f,.95f,.1f),.036f,0x7f8583,9);
        var hub=V(half+.075f,1.02f,-3.28f);
        near["oak"].Torus(hub,X,.49f,.037f,0x8b745c,40,8);
        near["iron"].Torus(hub,X,.527f,.011f,0x5a4333,40,6);
        near["oak"].Rod(hub-X*.05f,hub+X*.13f,.081f,0x7b6550,14,true,.062f);
        for(int j=0;j<12;j++){
            var spoke=RX(Tau*j/12)*Y;
            near["oak"].Rod(hub+X*.03f+spoke*.07f,hub+spoke*.47f,.017f,0x8f7961,6,false,.021f);
        }
        near["oak"].Rod(V(-half+.36f,.06f,.16f),V(-half+.17f,1.73f,-.01f),.0145f,0xb59a78,7);
        for(int j=-1;j<=1;j++)near["iron"].Rod(V(-half+.17f+j*.05f,1.71f,-.01f),V(-half+.13f+j*.055f,2.03f,-.03f),.0055f,0x6a6660,5,true,.002f);
        near["oak"].Rod(V(store-.24f,.05f,.19f),V(store-.17f,1.56f,0),.0145f,0xac9170,7);
        near["steel"].Box(V(store-.243f,.16f,.19f),V(.19f,.25f,.012f),0x6d6b66,RX(-.12f));
    }
}
