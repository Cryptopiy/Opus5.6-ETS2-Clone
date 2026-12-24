using Godot;
using static Kammweg.Palette;
using static Kammweg.M;
using static System.MathF;
namespace Kammweg;
public sealed partial class Railway
{
    static Model Haul()
    {
        Model m=new();
        var body=m["enamel"];var stack=m["steel"];var iron=m["iron"];var window=m["window"];
        const uint crimson=0xce3026,roof=0x5b5b59;
        uint[] freight=[0x656c71,0x923629,0x455b65,0x61332a,0xcac8b5,0x24414b,0x5e645e,0x925439,0x25445d,0x9d8a79];
        Dice r=new(398334);
        for(int j=0;j<=freight.Length;j++){
            bool engine=j==0;
            float z=j*18.62f;
            Vector3 p=Z*z;
            stack.Box(p+Y*.94f,V(2.94f,.38f,18.16f),0x433f3c);
            iron.Box(p+Y*.74f,V(1.34f,.49f,18.73f),0x303234);
            for(int i=-1;i<=1;i+=2){
                var bogie=p+Z*(i*6.38f);
                stack.Box(bogie+Y*.52f,V(2.57f,.54f,3.8f),0x34383b);
                for(int k=-1;k<=1;k+=2){
                    Vector3 ax=bogie+Z*k*1.22f+Y*.395f;
                    iron.Rod(ax-X*.95f,ax+X*.95f,.408f,0x242627,8);
                    stack.Box(bogie+Y*.61f+X*1.2f*k,V(.21f,.31f,3.64f),0x484742);
                    iron.Box(ax+X*1.288f*k,V(.23f,.27f,.76f),0x80776e);
                }
                stack.Box(p+Z*i*9.04f+Y,V(2.8f,.3f,.31f),0x2a2927);
            }
            if(engine){
                body.Round(V(0,2.38f,0),V(3.13f,2.81f,17.79f),.245f,crimson,1);
                stack.Round(V(0,3.94f,0),V(2.89f,.52f,16.76f),.17f,roof,1);
                for(int i=-1;i<=1;i+=2){
                    body.Box(V(1.567f*i,1.58f,0),V(.028f,.155f,17.29f),0xd6c6a9);
                    body.Box(V(1.567f*i,1.322f,0),V(.028f,.038f,17.29f),0xe2d6c6);
                    body.Box(V(0,1.81f,8.88f*i),V(2.66f,.22f,.09f),0xddd4c4);
                    body.Box(V(0,1.21f,8.94f*i),V(3.08f,.48f,.28f),0x454749);
                    for(int k=-1;k<=1;k+=2){
                        window.Box(V(.69f*k,3.06f,8.86f*i),V(1.24f,.86f,.13f),0x273337);
                        window.Box(V(1.565f*k,3.06f,i*7.68f),V(.085f,.78f,1.64f),0x222e35);
                        body.Box(V(1.558f*k,2.35f,i*5.87f),V(.06f,2.18f,.87f),0xad3027);
                        window.Box(V(1.582f*k,3.06f,i*5.87f),V(.05f,.735f,.698f),0x242628);
                        m[i<0?"white":"red"].Box(V(k*1.05f,2.14f,i*8.92f),V(.281f,.224f,.083f),i<0?0xffefceu:0xdf4312u);
                        for(int l=-3;l<=3;l++)
                            stack.Box(V(1.564f*i,3.13f+.09f*l,3.36f*k),V(.072f,.055f,2.76f),0x333333);
                    }
                    body.Box(V(1.568f*i,2.568f,0),V(.018f,.58f,1.526f),0xf0f0ed);
                    iron.Box(V(0,4.27f,i*5.28f),V(2.17f,.27f,2.55f),0x302a29);
                    for(int k=-1;k<=1;k+=2)for(int n=-1;n<=1;n+=2){
                        var t=V(.65f*n,4.85f,i*5.28f+k*.91f);
                        iron.Beam(V(.65f*n,4.41f,i*5.28f),t,.08f,.09f,0x8c4a31);
                        iron.Beam(t,V(.65f*n,5.203f,i*5.28f),.07f,.084f,0x635653);
                    }
                    stack.Box(V(0,5.21f,i*5.28f),V(2.1f,.07f,.17f),0x616664);
                }
            }else{
                uint rgb=freight[j-1];
                float high=r.Range(2.13f,2.86f);
                if(j%5==1){
                    iron.Rod(p+Y*2.52f-Z*7.77f,p+Y*2.52f+Z*7.77f,1.387f,0xb7b5ab,16);
                    for(int i=-2;i<=2;i++)
                        stack.Rod(p+Y*2.52f+Z*i*3.13f,p+Y*2.52f+Z*(i*3.13f+.156f),1.462f,0x726f66,16,false);
                    body.Box(p+Y*3.988f,V(1.11f,.3f,4.41f),0x746e64);
                    continue;
                }
                body.Box(p+Y*(1.135f+high*.5f),V(2.61f,high,16.99f),rgb);
                for(int k=-1;k<=1;k+=2){
                    body.Box(p+Y*(1.135f+high)+X*1.29f*k,V(.12f,.135f,17.02f),Tint(rgb,.76f));
                    for(int l=-13;l<=13;l++)
                        body.Box(p+Y*(1.15f+high*.5f)+X*1.295f*k+Z*(l*.62f),V(.116f,high-.15f,.17f),Tint(rgb,.91f));
                    body.Box(p+Y*(.77f+high)+X*1.355f*k+Z*6.58f,V(.03f,.38f,2.36f),0xcbc8aa);
                }
            }
        }
        return m;
    }
}
