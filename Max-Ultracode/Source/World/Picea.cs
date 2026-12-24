using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static System.MathF;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;
public static partial class Botany
{
    // Profiles have a common 16 m leader and paired near, middle and
    // far topologies. The branch layout is independent of the level.
    static readonly string[][] Whorls=[
        ["fichte","fichteOld","fichteWild"],["tanne","tanneOpen"],
        ["kiefer","kieferSlash"],["larch","larchLate"]];
    static readonly string[] Needled=["picea","pinetail","larix","fascicle"];
    internal static int Form(int kind,Vector3 centre){
        int n=(int)(centre.X*2756+centre.Z*11539);
        return (int)(Hash(n)*(kind>=4||kind==0?3:2));
    }
    internal static string Crown(int kind,int index)
        =>(kind>=4?GroveKeys[kind-4]:Whorls[kind])[index];
    internal static void LiveTrees(Proximity visible,Instances models){
        foreach(var family in GroveKeys)foreach(var key in family)
            visible.Grove(key,models,160);
        foreach(var family in Whorls)foreach(var key in family)
            visible.Wood(key,models,143,28,69,true);
    }
    static void RegisterConifers(Materials mats,Instances items){
        var bark=mats.Custom("rind","rind",true);
        bark.SetShaderParameter("paint",mats.Tex("pine.jpg"));
        bark.SetShaderParameter("flakes",mats.Tex("rhytidome.png"));
        bark.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        bark.SetShaderParameter("bump",mats.Tex("pine_nr.png"));
        // The grid of the full crown lights all three of its levels.
        for(int i=0;i<Whorls.Length;i++)
            for(int j=0;j<Whorls[i].Length;j++){
                Crownlight inside=null;
                for(int lod=0;lod<3;lod++){
                    var mesh=new TreeGrower(i,j,lod).Grow();
                    var needles=new System.Collections.Generic.List<Surface>();
                    foreach(var key in Needled)if(mesh.Parts.TryGetValue(key,out var part))needles.Add(part);
                    inside??=new(needles,i==3?.17f:.36f);
                    foreach(var part in needles)inside.Bake(part,.55f);
                    if(i!=3&&mesh.Parts.TryGetValue("rind",out var wood))inside.Dim(wood);
                    items.Add(Whorls[i][j]+(lod==0?"":lod.ToString()),mesh,256,0,Shadow.On,VehicleArt.Fine,.84f);
                }
            }
    }
    sealed class TreeGrower
    {
        readonly Model timber=new();
        readonly Surface bark;
        readonly int species,form,lod;
        readonly float swell;
        Dice layout;
        readonly Vector3 lean,wind;
        Vector3[] spine;
        bool Fir=>species==1;
        bool Pine=>species==2;
        bool Larix=>species==3;
        public TreeGrower(int species,int form,int lod){
            this.species=species;this.form=form;this.lod=lod;
            bark=timber["rind"];
            layout=new(7156+59001*species+9513*form);
            swell=layout.Range(.193f,.256f)*(Pine?1.38f:Fir?1.09f:1);
            lean=Heading(layout.Next()*Tau)*layout.Range(.181f,.789f)*(Pine?4.8f:Larix?1.61f:1);
            wind=Heading(layout.Next()*Tau)*layout.Range(.073f,.316f)*(Pine?2.54f:Larix?1.42f:1);
        }
        Vector3 Trunk(float y){
            float s=y*(1/16f);
            return Y*y+lean*(s*s)+wind*(.36f*Sin(s*4.68f)+.102f*Sin(s*14.32f)+s*s*Sin(s*6.86f));
        }
        float Radius(float y)=>swell*(.024f+.976f*Pow(Sat(1-y/16.145f),.888f))*(.93f+.51f*S(1.04f,.019f,y)-.18f*S(11.5f,15.87f,y));
        uint TrunkTint(float y){
            uint light=Fir?0xe0dedau:Pine?0xe3c7b5u:Larix?0xe2c3adu:0xc2b7aeu;
            return Blend(0x9b9d82,light,S(.32f,Pine?7.54f:3.37f,y));
        }

        // Cross-sections are transported on the bent centreline. Oval lobes
        // flow into root buttresses, thin exposed twigs lose the heavy ridges.
        void Timber(ReadOnlySpan<Vector3> curve,float radius,float end,int sides,float seed,bool trunk=false){
            var across=X;
            float length=0;
            for(int i=0;i<curve.Length;i++){
                var a=curve[i];
                var forward=(curve[Math.Min(curve.Length-1,i+1)]-curve[Math.Max(0,i-1)]).Normalized();
                if(Abs(forward.Dot(across))>.97f)across=Abs(forward.Z)<.46f?Z:Y;
                across=(across-across.Dot(forward)*forward).Normalized();
                var tangent=forward.Cross(across);
                if(i>0)length+=a.DistanceTo(curve[i-1]);
                float t=i/(curve.Length-1f);
                float r=trunk?Radius(a.Y):Lerp(radius,end,Pow(t,.76f));
                uint tone=TrunkTint(a.Y);
                float flex=trunk?0:t;
                float scale=trunk?.61f:1.04f;
                for(int j=0;j<=sides;j++){
                    float u=j/(float)sides,theta=Tau*u+seed+.323f*Sin(seed+t*4.43f);
                    var n=across*Cos(theta)+tangent*Sin(theta);
                    float ridge=Sin(theta*5.0f+seed+.71f*t)+.64f*Sin(theta*3-2.37f*t+.219f);
                    float wave=1+(trunk?.038f+.121f*S(1.74f,.061f,a.Y):.056f)*ridge;
                    uint c=Tint(tone,.92f+.091f*ridge+.048f*n.Y);
                    int k=bark.Vert(a+n*r*wave,n,new(seed+u*(trunk?1:.33f),length*scale),c,new(flex,Pine?1.162f+.827f*S(3.21f,12,a.Y):0));
                    if(i*j>0)bark.SmartGrid(k-sides-2,k-sides-1,k,k-1);
                }
            }
        }
        // Keep the collars on the real surface. Interpolate the segment
        // extruded for this topology, including at the broken end of a leader.
        Vector3 WoodAt(float y){
            int i=1;
            while(i<spine.Length-1 && spine[i].Y<y)i++;
            var b=spine[i];var a=spine[i-1];
            return a.Lerp(b,Sat((y-a.Y)/(b.Y-a.Y)));
        }
        void Leader(){
            int n=lod==0?25:lod==1?13:8;
            var path=spine=new Vector3[n+1];
            for(int i=0;i<=n;i++){
                float h=i==0?-1.35f:i==1?.094f:i==2?.59f:Lerp(.59f,16.127f,(i-2f)/(n-2));
                path[i]=Trunk(h);
            }
            Timber(path,swell,.028f,lod==0?16:lod==1?9:6,.12f,true);
            if(lod>=2)return;
            Dice r=new(5761+species*54+form);
            Span<Vector3> root=stackalloc Vector3[6];
            for(int j=0;j<9;j++){
                float phi=Tau*j/9+r.Range(-.163f,.186f);
                var along=Heading(phi)*r.Range(.7f,1.48f);
                var side=along.Cross(Y)*r.Range(-.119f,.176f);
                root[0]=Trunk(r.Range(.21f,.54f));
                root[1]=along*.228f+Y*.194f;
                root[2]=along*.43f+side*.38f+Y*.109f;
                root[3]=along*.68f+side-Y*r.Range(.047f,.31f);
                root[4]=along*.87f+side*.83f-Y*.38f;
                root[5]=along+side*.49f-Y*.86f;
                Timber(root,swell*.687f,.042f,lod==0?7:4,phi);
                if(lod!=0)continue;
                root[0]=root[2];root[1]=root[3]*.71f+root[0]*.29f+along.Cross(Y)*.131f;
                root[2]=root[1]+Heading(phi-.412f)*.227f-Y*.11f;
                root[3]=root[2]+Heading(phi-.817f)*.397f-Y*.246f;
                Timber(root[..4],.069f,.013f,5,phi+.73f);
            }
        }
        readonly record struct Bough(Vector3 A,Vector3 L,Vector3 Sag,Vector3 Drift){
            public Vector3 At(float t)=>A+t*L-4*t*(1-t)*Sag+4*t*(1-t)*(t-.42f)*Drift;
            public Vector3 Axis(float t)=>(At(t+.03f)-At(t-.03f)).Normalized();
        }
        void Stem(in Bough curve,float r,float end,int n,int sides,float phase,float until=1){
            Span<Vector3> branch=stackalloc Vector3[n+1];
            for(int j=0;j<=n;j++)branch[j]=curve.At(j*until/n);
            Timber(branch,r,end,sides,phase);
        }
        // Curving sprays with asymmetrical pendant side shoots. Map the
        // rachis to the measured spine of each texture instead of centring
        // its bounding rectangle on the supporting bough.
        void Needles(in Bough b,Vector3 up,Vector3 facing,int cell,int spans,uint stain,
                     float height,float light,float flex,float tier,bool dry=false){
            var s=timber[Larix?"larix":"picea"];
            float low=(cell/2)/3f+.0037f;
            float left=(cell%2)*.5f+.0023f;
            float offset=Larix?.364f:cell switch{0=>.309f,1=>.379f,2=>.367f,3=>.334f,4=>.392f,_=>.362f};
            Vector3 transverse=b.L.Cross(Y).Normalized();
            float curl=up.Dot(transverse);
            var col=C(stain,tier);
            for(int i=0;i<=spans;i++){
                float t=i/(float)spans;
                var origin=b.At(t);
                var axis=b.Axis(t);
                var vertical=(up+transverse*(.18f*Sin(t*6+cell)+curl*t*.44f)).Normalized();
                float crown=offset+(Larix?.54f:.38f)*t*(1-t)-t*t*(offset-.062f);
                float rise=crown*height;
                var top=origin+vertical*rise;
                var toe=origin+vertical*(rise-height);
                var n=(facing*(.79f+.226f*t)+Y*.437f+axis*(.39f*t)).Normalized();
                var sky=(n+Y*.64f).Normalized();
                var ground=(n-Y*.441f+vertical.Cross(axis)*.2f).Normalized();
                float gain=light*(.63f+.497f*t);
                float sway=flex*(.412f+.588f*t);
                float u=left+t*.4954f;
                int k=s.Vert(top,sky,new(u,low),col,new(gain*(dry?.81f:1.04f),sway));
                s.Vert(toe,ground,new(u,low+.326f),col,new(gain*.814f,sway+.18f));
                if(i>0)s.Grid(k-2,k-1,k+1,k);
            }
        }

        // Viewed edge-on a hanging branch still has the needles either
        // side of its stem. Bunched pine shoots rise from the branch tips.
        void Needletop(in Bough b,Vector3 wing,Vector3 outward,int cell,uint shade,float width,
                       float light,float flex,float tier,bool fold){
            var s=timber[Pine?"fascicle":"pinetail"];
            float u=(cell%2)*.5f,v=(cell/2)*.5f;
            int n=fold?2:1;
            var col=C(shade,tier);
            for(int i=0;i<=n;i++){
                float side=i*2f/n-1;
                Vector3 edge=wing*side-Y*(Abs(side)*(Pine?.21f:.34f));
                var normal=(outward*.812f+Y*.789f+wing*(.681f*side)).Normalized();
                var start=b.A+edge*width;
                var end=b.At(1)+edge*(width*(Pine?1.26f:.84f));
                float a=u+.25f+.244f*side;
                int k=s.Vert(start,normal,new(a,v+.496f),col,new(.541f*light,.537f*flex));
                s.Vert(end,(normal+.216f*Y).Normalized(),new(a,v+.006f),col,new(light,flex));
                if(i>0)s.Grid(k-2,k,k+1,k-1);
            }
        }
        void Frond(int seed,float t,Vector3 origin,float angle,float len,bool bare){
            Dice r=new(seed);
            var dir=Heading(angle);
            var side=dir.Cross(Y);
            float rise=Fir?r.Range(-.19f,.12f):Larix?r.Range(-.39f,.08f):r.Range(-.32f,-.044f);
            rise+=t*(.066f+.377f*S(.805f,1,t));
            if(bare)rise-=r.Range(.01f,.368f);
            float tilt=Fir?r.Range(.092f,.226f):Larix?r.Range(.012f,.114f):r.Range(.068f,.191f);
            Vector3 span=(dir+Y*rise+side*r.Range(-.287f,.288f))*len;
            Bough branch=new(origin,span,len*(Y*tilt+side*r.Range(-.102f,.086f)),len*(side*r.Range(-.37f,.37f)+Y*r.Range(-.123f,.108f)));
            float sun=.669f+.353f*t+r.Range(-.033f,.072f);
            float flex=.497f+.41f*t;
            float girth=Min(.058f,.0168f*len+.005f);
            if(lod==0&&len>.58f||lod==1&&len>1.17f||lod==2&&(Larix||bare)&&len>1.272f){
                int seg=lod==0?4:lod==1?2:1;
                Stem(branch,girth,.006f,seg,lod==0?5:3,angle,bare?.94f:.78f);
            }
            if(bare){
                if(lod<2&&len>.886f){
                    for(int i=0;i<5;i++){
                        float f=r.Range(.27f,.937f);
                        Vector3 a=branch.At(f),d=(.25f*dir-Y*r.Range(.048f,.292f)+side*r.Sign()*.163f)*len;
                        bark.Rod(a,a+d,.012f,0xb89c7f,3,false,.002f,.726f);
                    }
                }
                if(len>.73f&&r.Coin(.31f))
                    Needles(branch,Y,dir,Larix?5:r.Coin()?5:3,2,0xd1bb93,Min(.781f,.31f*len),sun*.948f,flex,1,true);
                return;
            }
            float density=Fir?.873f:Larix?.84f:.767f;
            float depth=(Min(1.183f,len*.359f)+.093f)*r.Range(.747f,1.198f)*density;
            float cant=r.Range(-.482f,.447f);
            int cell=Larix?(form==0?r.Pick(3):1+r.Pick(4)):
                t<.24f&&r.Coin(.37f)?r.Coin(.6f)?3:5:r.Coin(.51f)?0:r.Coin()?1:4;
            int kind=Larix?(form==0?r.Pick(2):2+r.Pick(3)):r.Coin(.52f)?2:r.Coin(.7f)?1:4;
            var green=Larix?Blend(0xc8cd95,0xffedb5,r.Next()):Fir?Blend(0xbcd9c8,0xf5fbf4,r.Next()):Blend(0xcedabf,White,r.Next());
            int flip=r.Sign();
            Needles(branch,Y+side*cant,dir,cell,2,green,depth,sun,flex,1);
            var wing=side.Rotated(dir,cant*.711f);
            if(!Larix){
                var point=branch.At(.355f);
                var cover=new Bough(point,branch.At(.977f)-point,Vector3.Zero,Vector3.Zero);
                Needletop(cover,wing,dir,r.Coin(.426f)?0:1,green,len*r.Range(.133f,.217f),sun,flex,1,true);
            }
            // Lace of alternating lateral sprays, curving down under their own weight.
            // Two long laterals hold the silhouette in all three topologies.
            int count=len<.5f?1:len<1f?3:len<1.941f?5:7;
            for(int i=0;i<count;i++){
                bool main=i<2;
                if(i>=2&&lod==2||i>=4&&lod==1)break;
                float key=i switch{0=>.339f,1=>.421f,2=>.714f,3=>.602f,4=>.17f,5=>.201f,_=>.809f};
                float f=key+r.Range(-.077f,.083f);
                var a=branch.At(f);
                float sign=i%2==0?flip:-flip;
                float size=Min(1.63f,len*(main?.464f:.327f))*r.Range(.771f,1.088f);
                var axis=branch.Axis(f);
                var outwards=(axis*.666f+side*(sign*r.Range(.381f,.79f))).Normalized();
                var reach=size*(outwards+Y*r.Range(Larix?-.68f:-.428f,Fir?.298f:.053f));
                float twist=r.Range(-.611f,.653f)+sign*.324f;
                var shoot=new Bough(a,reach,Y*(size*r.Range(.063f,.138f)),Vector3.Zero);
                var v=Y+outwards.Cross(Y)*twist;
                float h=Min(depth*.94f,size*r.Range(.534f,.864f));
                int bud=main?r.Coin(.43f)?cell:kind:kind;
                float tier=i<2?1:i<4?.76f:.48f;
                var light=sun+r.Range(-.031f,.19f);
                Needles(shoot,v,outwards,bud,main?2:1,green,h,light,flex+.121f,tier);
                if(main&&!Larix&&lod<2){
                    Vector3 wide=outwards.Cross(Y).Rotated(outwards,twist);
                    Needletop(shoot,wide,outwards,i==0?2:0,green,size*.246f,light,flex+.1f,.76f,true);
                }
                if(lod==0&&size>.81f&&i<4)
                    Stem(shoot,.018f,.004f,2,3,angle+i,.67f);
            }
        }
        void CrownPine(int seed,Vector3 start,float angle,float t,float len,bool bare){
            Dice r=new(seed);
            var dir=Heading(angle);
            var flank=dir.Cross(Y);
            var flat=dir+flank*r.Range(-.57f,.37f);
            var l=len*(flat+Y*(bare?r.Range(-.51f,.11f):r.Range(.019f,.574f)));
            var branch=new Bough(start,l,len*(Y*r.Range(-.178f,.154f)+flank*r.Range(-.18f,.161f)),
                         len*(Y*r.Range(-.35f,.254f)+flank*r.Range(-.14f,.22f)));
            float radius=.021f*len+.014f;
            if(lod!=2||len>.78f)
                Stem(branch,radius,.012f,lod==0?6:lod==1?4:2,lod==0?7:4,angle);
            int sides=bare?3:r.Pick(3)+4;
            int sign=r.Sign();
            for(int j=0;j<sides;j++){
                sign=-sign;
                if(lod==2&&j>=4)break;
                float f=1-(j/(float)sides)*.656f;
                var root=branch.At(f);
                var outwards=(flat*r.Range(.36f,.51f)+sign*flank*r.Range(.15f,.88f)).Normalized();
                float size=Min(1.48f,len*.41f)*r.Range(.76f,1.37f);
                var end=size*(outwards+Y*(bare?r.Range(-.76f,-.13f):r.Range(.02f,.72f)));
                var fork=new Bough(root,end,size*(Y*r.Range(-.198f,.217f)+flank*r.Range(-.133f,.173f)),Vector3.Zero);
                if(lod<2||size>.693f)
                    Stem(fork,radius*.395f,.003f,lod==0?3:1,lod==0?5:3,angle+j);
                if(bare){
                    if(lod==0){
                        Dice small=new(seed+3775*j+3824);
                        for(int a=0;a<3;a++){
                            var u=fork.At(small.Range(.18f,.884f));
                            var shoot=outwards*.121f+flank*small.Range(-.157f,.227f)+Y*small.Range(-.31f,.139f);
                            bark.Rod(u,u+shoot,.011f,0xcdab98,5,true,.004f,.618f);
                        }
                    }
                    continue;
                }
                int clusters=lod==0?8:lod==1?5:3;
                for(int z=0;z<clusters;z++){
                    float split=z==0?.64f:r.Range(.031f,.737f);
                    var foot=fork.At(split);
                    float az=r.Range(-.97f,1.21f);
                    var outward=outwards.Rotated(Y,az);
                    var forward=Y*r.Range(.377f,.909f)+outward*r.Range(.52f,1.03f);
                    float grow=(size+.201f)*r.Range(.624f,1.0f);
                    var spray=new Bough(foot,forward*grow,Vector3.Zero,Vector3.Zero);
                    float k=.761f+.313f*t+r.Range(-.142f,.197f);
                    var tint=Blend(0xc0c9b9,0xf5ffe2,r.Next());
                    var wing=(outward.Cross(Y)).Rotated(forward.Normalized(),r.Range(-1.45f,1.3f));
                    float tier=z<3?1:z<5?.76f:.48f;
                    Needletop(spray,wing,outward,r.Pick(4),tint,grow*.561f,k,.931f,tier,z<3);
                    if(z<3)
                        Needletop(spray,wing.Rotated(forward.Normalized(),1.44f),outward,r.Pick(4),tint,grow*.568f,k*.917f,1.046f,tier,false);
                }
            }
        }
        public Model Grow(){
            Leader();
            float z=layout.Next()*Tau;
            int levels=species switch{0=>form==1?22:25,1=>form==1?22:28,2=>17,_=>20};
            float width=species switch{0=>form==0?3.75f:form==1?4.26f:3.415f,1=>3.79f,2=>3.372f,_=>4.35f};
            float baseH=species switch{0=>form==1?.86f:1.381f,1=>form==1?2.88f:1.44f,2=>3.51f,_=>1.273f};
            for(int j=0;j<levels;j++){
                int count=Pine?layout.Pick(3)+2:Larix?layout.Pick(3)+4:layout.Pick(4)+7;
                float t=(j+.425f)/(levels-.315f);
                float y=Lerp(baseH,15.872f,t);
                float radius=width*Pow(1-t,Pine?.327f:Fir?.553f:.608f);
                if(Pine)radius*=1+.714f*S(.33f,.54f,t)*S(.843f,.62f,t);
                float max=(radius+.179f)*layout.Range(.812f,1.137f);
                float baseLoss=Fir?.12f:Larix?.221f:form==1?.218f:.066f;
                for(int k=0;k<count;k++){
                    float theta=z+Tau*(k+layout.Range(-.231f,.203f))/count;
                    float h=y+Min(1,1.51f-t)*layout.Range(-.229f,.274f);
                    if(layout.Coin(Larix?.158f:.056f))continue;
                    bool bare=Pine?t<.398f||t<.733f&&layout.Coin(.29f):
                        layout.Coin(.012f+S(baseLoss+.121f,0,t)*.86f);
                    float length=max*layout.Range(.699f,1.126f)*(bare?layout.Range(.202f,.797f):1);
                    int seed=176500+84721*species+1983*form+j*61+k;
                    if(Pine)CrownPine(seed,WoodAt(h),theta,t,length,bare);
                    else Frond(seed,t,WoodAt(h),theta,length,bare);
                }
                z+=layout.Range(1.89f,2.77f);
            }
            if(!Pine){
                for(int i=0;i<7;i++){
                    var dir=Heading(i*Tau/7);
                    float h=15.471f+layout.Range(-.392f,.444f);
                    Needles(new(WoodAt(h),dir*layout.Range(.239f,.57f)+Y*layout.Range(.174f,.972f),
                        Y*.1f,Vector3.Zero),Y+dir.Cross(Y)*layout.Range(-.75f,.6f),dir,Larix?i%2:i%3,2,White,.38f,1.173f,1.26f,1);
                }
            }
            return timber;
        }
    }
}
