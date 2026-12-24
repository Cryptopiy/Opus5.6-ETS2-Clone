using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public static partial class Nautical
{
    static void Piles(Model m,Model near,Model close,float l,float w,int seed,bool far)
    {
        var pile=m["pile"];
        var iron=near["ironwork"];
        float depth=l*.5f+2.35f;
        float half=w*.5f+1.94f;
        float stern=-l*.5f+.19f;
        float pitch=(depth-.31f-stern)*.25f;
        float span=(half-.24f)*.46f;
        Dice r=new(3587*seed);
        if(!far){
            var old=near["pile"];
            for(int j=0;j<2;j++){
                float h=.121f+.212f*j;
                old.Box(V(0,-h,depth),V(half*2+.047f,.206f,.058f),0xb4a38c,RY(0),2.68f);
                for(int s=-1;s<2;s+=2){
                    old.Box(V(half*s,-h,1.173f),V(.068f,.206f,l+2.456f),0xb4a38c,default,2.38f);
                }
            }
        }
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<=4;j++){
                float z=stern+j*pitch;
                var b=V((half-.21f)*s,0,z);
                pile.Rod(b-Y*6.86f,b+Y*.24f,.191f,0x998e7a,far?8:11,true,.163f,1.59f);
                if(far)continue;
                if(j<4){
                    var baseAt=b+Z*pitch-Y*1.673f;
                    var top=b-Y*.313f;
                    near["pile"].Beam(top,baseAt,.148f,.224f,0x847b71,X,1.91f);
                    iron.Rod(top-X*.202f,top+X*.207f,.027f,0x6a4838,7);
                }
                iron.Rod(b+Y*.197f,b+Y*.217f,.171f,0x645546,11);
                iron.Rod(b+Y*.132f,b+Y*.168f,.177f,0x413731,11);
                if(close!=null){
                    var at=V(half*s,-.257f,z+.31f);
                    close["ironwork"].Box(at,V(.031f,.319f,.124f),0x6a4834);
                    for(int i=-1;i<2;i+=2){
                        var bolt=at+Y*.086f*i;
                        close["steel"].Rod(bolt,bolt+X*.037f*s,.026f,0x776b5a,7);
                    }
                }
            }
        }
        for(int j=-2;j<=2;j++){
            float x=j*span;
            var b=V(x,0,depth-.31f);
            float h=(Abs(j)>1?.688f:.467f)+r.Range(-.045f,.084f);
            pile.Rod(b-Y*6.18f,b+Y*h,.161f,0x958672,far?9:14,true,.137f,1.27f);
            if(far)continue;
            iron.Rod(b+Y*(h-.139f),b+Y*(h-.068f),.154f,0x695447,13);
            iron.Torus(b+Y*(h-.127f),Y,.155f,.016f,0x49382f,12,5);
            if(j<2){
                int s=j<0?1:-1;
                var bg=s>0?b:b+X*span;
                near["pile"].Beam(bg-Y*.313f,bg+X*(s*span)-Y*1.526f,.134f,.188f,0xc0ad94,Z,2.01f);
            }
            if(j%2==0){
                var hub=b+Z*.421f-Y*.613f;
                near["rubber"].Torus(hub,Z,.31f,.092f,0x373837,19,7);
                if(close!=null){
                    var rubber=close["rubber"];
                    for(int k=-1;k<=1;k+=2){
                        rubber.Torus(hub+Z*(.068f*k),Z,.267f,.022f,0x454947,21,6);
                        rubber.Torus(hub+Z*(.072f*k),Z,.343f,.017f,0x3e4140,21,6);
                    }
                    for(int i=0;i<38;i++){
                        var a=i*Tau/38;
                        rubber.Box(hub+V(.395f*Cos(a),.395f*Sin(a),0),V(.013f,.024f,.115f),0x303133,RZ(a)*RX(.292f*(i%2*2-1)));
                    }
                }
                near["layrope"].Tube([b+Y*.293f-X*.159f,b+Y*.059f+Z*.329f-X*.058f,
                    hub+Y*.214f-Z*.127f,hub+Y*.201f,hub+Y*.219f+Z*.114f,
                    b+Y*.074f+Z*.417f+X*.066f,b+Y*.291f+X*.166f],.024f,0x937956,7);
            }
            var line=near["layrope"];
            int n=(j%2==0?4:2);
            var coils=new Vector3[14*n+1];
            for(int i=0;i<coils.Length;i++){
                float f=Tau*i/14f;
                coils[i]=b+V(.164f*Cos(f),.221f+.041f*i/14f+.011f*Sin(f),.166f*Sin(f));
            }
            line.Tube(coils,.021f,0xbc905b,6);
        }
    }
    static void LandingStage(Model m,Model close,float w,float l,int seed)
    {
        float half=w*.5f+1.94f,edge=l*.5f+2.35f;
        var post=m["ironwork"];
        var o=V(.968f,0,edge+.165f);
        for(int j=-1;j<=1;j+=2){
            float x=.328f*j;
            var at=o+X*x;
            post.Tube([at-Y*2.35f,at+Y*.518f,at+V(0,.614f,-.02f),at+V(0,.674f,-.086f),
                at+V(0,.705f,-.161f),at+V(0,.703f,-.25f),at+V(0,.659f,-.342f),
                at+V(0,.556f,-.395f),at+V(0,.016f,-.395f)],.032f,0xc0c2b9,8,true);
            post.Rod(at+V(0,-.013f,-.395f),at+V(0,.04f,-.395f),.101f,0x67635e,9);
            post.Rod(at-Y*.282f,at-Y*.282f-Z*.184f,.031f,0x6a5a4a,8);
        }
        for(int j=0;j<9;j++){
            var rung=o-Y*(.11f+.267f*j);
            post.Rod(rung-X*.328f,rung+X*.328f,.033f,0x929186,7);
        }
        if(close==null)return;
        DockGoods(close,w,l,seed);
        var metal=close["ironwork"];
        var pile=close["pile"];
        var wear=close["worn_paint"];
        Dice r=new(291*seed+14631);
        int pots=seed==12188?5:1+(int)(Mix((uint)seed)%6);
        for(int i=0;i<pots;i++){
            int n=i%3;
            float x=-half+1.154f+n*1.061f;
            float y=i>2?.722f:.017f;
            var b=V(x,y,edge-1.189f+r.Range(-.082f,.094f));
            close.Add(Creel(r.Coin()?0x294b3eu:0x305143u,seed+i),b,RY(r.Range(-.142f,.17f)));
        }
        var coil=V(-half+4.267f,.014f,edge-1.291f);
        Flemish(close,coil,.376f,.023f,0xa48258,6);
        wear.Ellipsoid(coil+V(.17f,.174f,.483f),V(.186f,.181f,.203f),0xdc6927,12,8);
        metal.Rod(coil+V(.18f,.18f,.636f),coil+V(.18f,.193f,.725f),.058f,0x513627,8);
        // Open fish boxes and a low stack of slatted pallets.
        int crates=seed==12188?3:r.Pick(3)+1;
        for(int i=0;i<crates;i++){
            float z=.918f*i-1.672f;
            var at=V(half-1.02f,.071f+Max(0,i-1)*.517f,z-(i>1?.819f:0));
            Basis turn=RY(r.Range(-.25f,.23f));
            uint paint=i==1?0x9ca892u:0xd9ccb7u;
            pile.Box(at,V(.971f,.107f,.764f),0xb2a293,turn,2);
            for(int j=-1;j<=1;j+=2){
                for(int k=0;k<3;k++){
                    var row=at+Y*(.103f+.142f*k);
                    wear.Box(row+turn.Z*(.372f*j),V(1.002f,.134f,.044f),paint,turn);
                    wear.Box(row+turn.X*(.48f*j),V(.043f,.134f,.731f),paint,turn);
                    for(int t=-1;t<=1;t+=2)
                        metal.Box(row+turn.X*(.486f*j)+turn.Z*(t*.363f),V(.051f,.142f,.076f),0x6f4a35,turn);
                }
                metal.Torus(at+turn.X*(.505f*j)+Y*.348f,turn.X,.067f,.012f,0x49301e,9,5);
            }
            if(i==0){
                wear.Ellipsoid(at+Y*.273f,V(.257f,.249f,.247f),0xabab96,11,7);
                metal.Rod(at+Y*.452f,at+Y*.566f,.058f,0xa55038,8);
            }
        }
        int slats=r.Pick(5)+1;
        for(int i=0;i<slats;i++){
            Basis turn=RY(r.Range(-.109f,.115f));
            var p=V(half-1.121f,.091f+.169f*i,edge-1.951f);
            for(int j=-1;j<=1;j++)
                pile.Box(p+turn.X*(.488f*j),V(.093f,.105f,1.016f),0x978977,turn,1.8f);
            for(int j=-3;j<=3;j++)
                pile.Box(p+turn.Z*(.149f*j)+Y*.071f,V(1.184f,.041f,.124f),0xbda891,turn,1.3f);
        }
        Flemish(close,V(half-1.101f,.015f+slats*.169f,edge-1.881f),.285f,.013f,0x8c714a,7);
    }
    // A continuous folded sheet with a downhill texture, in roof space.
    // UV2 holds the mean world normal for specular filtering at distance.
    static void Galvanized(Model m,Model fittings,Transform3D site,float x,float high,float ridge,float l,int sign,int seed)
    {
        var fall=V(x,high-ridge-.228f,0).Normalized();
        var outwards=(Y-fall*fall.Y).Normalized();
        float start=-l*.5f-.428f,end=l*.5f+.429f;
        int waves=(int)Round((end-start)/.119f);
        float pitch=(end-start)/waves;
        float len=x/fall.X+.033f;
        var centre=Y*(ridge+.221f)+X*(-.024f*sign);
        var normal=site.Basis*outwards;
        Vector2 world=new(normal.X/normal.Y,normal.Z/normal.Y);
        Dice r=new(seed*29+sign);
        int steps=waves*7;
        float amp=.0165f;
        var zinc=m["quay_zinc"];
        float dx=r.Range(.3f,1.871f);
        uint baseTone=r.Coin(.5f)?0xe4e4e0u:0xbac1c4u;
        uint tint=baseTone;
        for(int i=0;i<=steps;i++){
            int cell=i%63;
            if(cell==0)tint=Tint(baseTone,r.Range(.91f,1.086f));
            var a=Tau*i/7;
            var z=start+i*pitch/7f;
            float offset=Cos(a)*amp+(cell<4?.004f:0);
            var n=(outwards+Z*(Sin(a)*amp*Tau/pitch)).Normalized();
            float ripple=.0043f*Sin(z*2.39f+.37f*seed)+.0038f*Sin(z*.64f);
            var root=centre+Z*z+outwards*offset;
            int k=zinc.Vert(root,n,new(dx+z/2.95f,0),tint,world);
            var edge=root+fall*(len+ripple);
            zinc.Vert(edge,n,new(dx+z/2.95f,len/2.95f),tint,world);
            if(i>0)zinc.SmartGrid(k-2,k-1,k+1,k);
            if(i%42==0&&fittings!=null){
                var bolt=fittings["ironwork"];
                for(float a1=.35f;a1<len;a1+=1.063f){
                    var at=root+fall*a1;
                    bolt.Rod(at-outwards*.013f,at+outwards*.009f,.021f,0x645143,6);
                    bolt.Rod(at+outwards*.005f,at+outwards*.02f,.012f,0x7d7972,6);
                }
            }
        }
        m["ironwork"].Beam(centre-Y*.002f-Z*(l*.5f+.459f),
             centre-Y*.002f+Z*(l*.5f+.459f),.27f,.087f,0x869395,outwards);
        // Rolled eaves and gutter, downpipe and swan neck.
        var metal=m["ironwork"];
        float ex=x+sign*.055f;
        float ez=(l*.5f-.163f)*sign;
        float drop=high-.183f;
        metal.Rod(V(ex,drop,start+.121f),V(ex,drop,end-.059f),.087f,0x989d99,11);
        metal.Rod(V(ex,drop,ez),V(ex,drop-.117f,ez),.104f,0x6a6c66,10,true,.071f);
        float pipeX=x-sign*.182f;
        metal.Tube([V(ex,drop,ez),V(ex,drop-.217f,ez),V(ex-.031f*sign,drop-.271f,ez),
          V(pipeX+.034f*sign,drop-.396f,ez),V(pipeX,drop-.448f,ez),
          V(pipeX,.271f,ez),V(ex-.124f*sign,.183f,ez),V(ex,.126f,ez)],.057f,0xbec1bb,9,true);
        for(int i=0;i<3;i++){
            var brace=V(pipeX,.52f+i*(high-.92f)*.41f,ez);
            metal.Rod(brace,brace+Y*.038f,.066f,0x776a5d,9);
            metal.Box(brace-X*.061f*sign,V(.14f,.041f,.058f),0x726958);
        }
        for(float z=start+.283f;z<end;z+=1.37f)
            metal.Torus(V(ex,drop,z),Z,.087f,.011f,0x776f64,8,4);
    }
}
