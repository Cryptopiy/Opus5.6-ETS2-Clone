using Godot;
using static Kammweg.M;
using static Kammweg.Palette;
using static System.MathF;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public static partial class Botany
{
    internal static readonly string[] Pommiers=["winesap","pippin","augusta","calville"];
    internal static readonly string[] Cider=["espalier0","espalier1"];
    static void RegisterOrchard(Materials mats,Instances items)
    {
        var fruit=mats.Custom("pome","pome");
        fruit.SetShaderParameter("flecks",mats.Tex("noise.png"));
        RegisterCider(items);
        for(int i=0;i<4;i++){
            Crownlight inside=null;
            for(int l=0;l<=2;l++){
                var tree=AppleTree(i,l);
                inside??=new([tree["appleleaf"]],.42f);
                inside.Bake(tree["appleleaf"]);
                items.Add(Pommiers[i]+(l==0?"":l.ToString()),tree,151,0,Shadow.On,VehicleArt.Fine,.84f);
            }
        }
        for(int i=0;i<2;i++){
            var model=new Model();
            var leaves=model["fruitfield"];
            for(int j=0;j<3;j++){
                var turn=RY(j*PI/3);
                float rise=i==0?4.66f:4.7f;
                Vector3 right=turn.X*(rise*1.27f);
                var normal=turn.Z*.25f+Y*.64f;
                Card(leaves,-Y*.167f,Y*rise,right,normal.Normalized(),0xfffbdc,
                    i*.5f+.004f,.003f,i*.5f+.497f,.992f,i==0?.331f:.459f,.818f,.82f);
            }
            items.Add(Cider[i],model,1466,0,Shadow.Off,1,.48f);
        }
    }

    // Surface of revolution with a five-lobed blossom end and a recessed stalk.
    internal static void Fruit(Model m,Dice r,Vector3 c,float radius,Vector3 up,uint tint,bool close=false,float arm=.71f)
    {
        var peel=m["pome"];
        var wood=m["plain"];
        System.ReadOnlySpan<(float height,float radial)> ring=close?[
            (-.697f,.002f),(-.811f,.19f),(-.84f,.392f),(-.646f,.677f),(-.312f,.917f),(.071f,1),
            (.409f,.958f),(.676f,.79f),(.824f,.578f),(.859f,.367f),(.787f,.187f),(.562f,.048f),(.548f,.002f)
        ]:[(-.787f,.002f),(-.764f,.49f),(-.402f,.876f),(.111f,1),(.655f,.823f),(.827f,.316f),(.607f,.002f)];
        int n=close?16:8;
        var x=up.Cross(Z).Normalized();var z=x.Cross(up);
        float start=r.Next()*PI;
        Vector2 data=new(arm,r.Next());
        for(int i=0;i<ring.Length;i++){
            var (offset,d)=ring[i];
            var (lo,dl)=ring[System.Math.Max(0,i-1)];
            var (hi,dh)=ring[System.Math.Min(i+1,ring.Length-1)];
            for(int j=0;j<=n;j++){
                float az=start+Tau*j/n;
                var dir=x*Cos(az)+z*Sin(az);
                float scallop=.041f*Cos(az*5.13f)*Pow(Abs(offset),1.2f);
                var radial=dir*(d*(1+scallop))+up*(offset+.61f*scallop*d);
                Vector3 normal=(dir*(hi-lo)+up*(dl-dh)).Normalized();
                int k=peel.Vert(c+radius*radial,normal,new((float)j/n,(float)i/(ring.Length-1)),tint,data);
                if(i>0&&j>0)peel.SmartGrid(k-n-2,k-n-1,k,k-1);
            }
        }
        if(close){
            var top=c+up*radius*.544f;var tip=top+(.72f*up+.15f*x)*radius;
            wood.Rod(top,tip,.0043f,0x56381f,5,true,.0024f);
            wood.Disk(c-up*radius*.729f,-up,.0044f,0x502e14,5);
        }
    }
    static Model AppleTree(int id,int level)
    {
        var tree=new Model();
        var crown=tree["appleleaf"];
        var bole=tree["bark"];
        var bark=tree["plain"];
        var r=new Dice(33057+id*332);
        float tilt=id switch{0=>.42f,2=>-.32f,_=>.06f};
        Vector3 Lean(float h)=>V(tilt*h*.758f+.056f*Sin(3.41f*h),h,.103f*Sin(h*3.17f+id*2));
        uint Trunk()=>Blend(0xab997b,0xfef1d4,r.Range(.129f,.853f));
        void Branch(Vector3 a,Vector3 b,float baseSize,float topSize,int segments=8)
        {
            var stem=b-a;
            var across=stem.Normalized();
            var e=across.Cross(Z).Normalized();var f=e.Cross(across);
            var col=Trunk();
            int edges=4>>level;
            segments=level==0?segments:level==1?System.Math.Max(5,segments-3):5;
            for(int i=0;i<=edges;i++){
                float u=(float)i/edges;
                float size=Lerp(baseSize,topSize,u);
                var at=a+u*stem+(.25f-Abs(u-.5f)*.5f)*(e*size+.163f*f*size);
                for(int j=0;j<=segments;j++){
                    float v=(float)j/segments;
                    var n=(e*Cos(v*Tau)+f*Sin(v*Tau));
                    float split=1.006f+.093f*Sin(v*Tau*3+u*.88f)+.04f*Cos(v*Tau*7-.41f*u);
                    int k=bole.Vert(at+n*size*split,n,new(v*baseSize*6.43f+u*.048f,u*stem.Length()*.731f),col);
                    if(i*j>0)bole.SmartGrid(k-segments-2,k-segments-1,k,k-1);
                }
            }
        }
        var anchor=Lean(1.151f);
        Branch(Lean(-.33f),Lean(.66f),.363f,.225f,14);
        Branch(Lean(.524f),anchor,.24f,.199f,12);
        for(int i=0;i<7;i++){
            var dir=Heading(Tau*i/7);
            var joint=Lean(.14f)+dir*r.Range(.43f,.73f)-Y*.211f;
            Branch(Lean(.354f)-dir*.05f,joint,r.Range(.118f,.21f),.062f);
            var root=Y*-.129f+joint+dir*r.Range(.327f,.668f);
            var col=Trunk();
            if(level==0)bole.Rod(joint,root,.059f,col,7,true,.011f,.52f);
        }
        for(int i=0;i<8;i++){
            var n=Heading(2.39996f*i+r.Range(-.244f,.233f));
            var v=n.Cross(Y);
            bool high=i>=5;
            float reach=(high?1.53f:2.249f)*r.Range(.912f,1.198f);
            float rise=high?r.Range(2.22f,2.77f):r.Range(1.039f,1.71f);
            var start=Lean(r.Range(.824f,1.116f));
            var crook=anchor+n*reach*.33f+Y*rise*r.Range(.22f,.43f)+v*r.Range(-.147f,.216f);
            var mid=anchor+n*reach*.684f+Y*rise*.64f+v*r.Range(-.357f,.41f);
            var tip=anchor+n*reach+Y*rise+v*r.Range(-.253f,.197f);
            Branch(start,crook,.137f,.106f,10);
            Branch(crook,mid,.115f,.072f);
            Branch(mid,tip,.078f,.044f);
            var hue=Trunk();
            if(level==0)bole.Ellipsoid(crook,V(.148f,.145f,.118f),hue,9,5);
            for(int j=0;j<6;j++){
                float side=((j&1)*2-1);
                var source=j<2?crook.Lerp(mid,.68f):j<4?mid.Lerp(tip,.39f):tip;
                var dir=(n*r.Range(.17f,1.21f)+v*side*r.Range(.631f,1.09f)+Y*r.Range(.16f,1.313f)).Normalized();
                float d=r.Range(.595f,.889f)*(j==5?.718f:1);
                var joint=source+dir*d*.541f;
                var branch=joint+dir*d*.47f+Y*r.Range(-.487f,.214f);
                var tint=Trunk();
                if(level<=1)bole.Rod(source,joint,.048f,tint,level==0?6:4,level==0,.027f,.477f);
                if(level==0)bark.Rod(joint,branch,.026f,0x4e3a23,6,true,.008f);
                for(int k=0;k<8;k++){
                    var trunk=k<3?source.Lerp(joint,.67f):joint.Lerp(branch,.17f*k-.31f);
                    var sprig=(Heading(r.Next()*Tau)*r.Range(.51f,1.13f)+dir*.66f+Y*r.Range(-.82f,.911f)).Normalized();
                    var width=sprig.Cross(n+Y*.524f).Normalized().Rotated(sprig,r.Range(-1.07f,.88f));
                    float size=r.Range(.611f,.999f);
                    int atlas=k%4;
                    float a=atlas%2*.5f,b=atlas/2*.5f;
                    var orient=(.433f*n+sprig*.57f+Y*.948f).Normalized();
                    uint leaf=Blend(0xb2ac82,0xfffcf6,r.Range(.381f,1));
                    Card(crown,trunk,sprig*size,width*size*r.Range(.842f,1.014f),orient,leaf,
                        a+.007f,b+.026f,a+.492f,b+.484f,atlas==2?.61f:.5f,.652f+.341f*Sat((trunk.Y-1.22f)*.614f),.883f,.27f);
                }
                if(r.Coin(.112f))continue;
                int count=r.Pick(4)+1;
                Vector3 centre=joint.Lerp(branch,.86f);
                for(int k=0;k<count;k++){
                    var curl=Heading(2.4f*k+i);
                    Vector3 hang=centre+curl*r.Range(.061f,.081f)-Y*r.Range(.033f,.118f);
                    uint red=Blend(0x951728,0xd6461c,r.Next());
                    if(id==1&&r.Coin(.68f))red=Blend(0x91a134,0xe9c43c,r.Next());
                    float rad=r.Range(.045f,.058f);
                    if(level==0){
                        bark.Rod(centre,hang,.0041f,0x584b29,4,false);
                        Fruit(tree,new Dice(i*3119+j*31+k),hang-Y*(rad*.77f),rad,(Y+curl*.37f).Normalized(),red);
                    }else if(level==1){
                        tree["pome"].Ellipsoid(hang-Y*(rad*.77f),V(rad,.89f*rad,rad),red,5,3);
                    }else{
                        var fruitAnchor=hang-Y*(rad*.77f);
                        Vector3 x=X*rad,z=Z*rad,y=Y*rad;
                        tree["pome"].FlatTri(fruitAnchor+y,fruitAnchor-z+x,fruitAnchor-z-x,red,-Z);
                        tree["pome"].FlatTri(fruitAnchor+y,fruitAnchor+x+z,fruitAnchor+x-z,red,X);
                        tree["pome"].FlatTri(fruitAnchor+y,fruitAnchor+z-x,fruitAnchor+z+x,red,Z);
                        tree["pome"].FlatTri(fruitAnchor+y,fruitAnchor-z-x,fruitAnchor+z-x,red,-X);
                    }
                }
            }
        }
        return tree;
    }
}

public sealed partial class Streaming
{
    void Orchard(Piece p)
    {
        if(p.First<23600||p.First>=28000)return;
        var r=new Dice(694184+17*p.First);
        for(int side=-1;side<=1;side+=2)
        for(float d0=14;d0<823;d0+=d0<247?7.46f:9.64f){
            for(int j=0;j<25;j++){
                float s=p.First+8*j+3.99f+r.Range(-.81f,.81f);
                float bend=Min(1,d0*.0057f);
                float drift=1.41f*Sin(.0141f*s+side*.71f)+d0*.01271f*Sin(.0082f*s+.00236f*d0+.194f*side);
                float d=d0+drift+r.Range(-.47f,.49f);
                float signed=d*side;
                int kind=Linden.Field(s,signed);
                if(kind!=5||Linden.Edge(s,signed)<2.57f||Abs(Linden.Lane(s,side)-d)<9.2f)continue;
                if(d<22&&Abs(s-24546)<6.13f||d<22&&Abs(s-26694)<5.4f)continue;
                if(d<26&&Route.Depth(Route.Streets,s)>-8&&!Landscape.Field(s,side))continue;
                bool strip=side<0?s>24884&&s<25780:s>26524&&s<26950;
                if(strip&&Abs(d-Linden.Lane(s,side))<41)continue;
                if(r.Coin(.033f+.087f*bend))continue;
                var profile=route.Sample(s);
                var site=Plot(p,s,d-profile.Half,side);
                float rise=r.Range(.741f,1.121f);
                float width=rise*r.Range(.863f,1.091f);
                var axis=RY(r.Next()*PI)*Basis.FromScale(V(width,rise,width));
                int tree=r.Pick(4);
                var basePoint=site.Position-Y*.084f;
                uint shade=Blend(0xb1b282,0xfffcf4,r.Range(.394f,1));
                if(d<235)p.Group.Place(Botany.Pommiers[tree],basePoint,axis,shade);
                p.Group.Place(Botany.Cider[tree%2],basePoint,axis,shade);
                if(d>93)continue;
                var field=Plot(p,s,d-profile.Half+.65f,side).Position-Plot(p,s,d-profile.Half-.65f,side).Position;
                var slope=(field*side).Cross(profile.F).Normalized();
                var tangent=Frame(profile.F,slope);
                for(int j0=0;j0<9;j0++){
                    var a=s+r.Range(-1.85f,1.86f);
                    if(!p.Contains(a))continue;
                    float off=d+r.Range(-1.86f,1.85f);
                    var pos=Plot(p,a,off-route.Sample(a).Half,side).Position;
                    p.Group.Place("autumn",pos+Y*.006f,tangent*RY(r.Next()*PI));
                }
                for(int i=0;i<114;i++){
                    var a=s+r.Range(-2.44f,2.52f);
                    if(!p.Contains(a))continue;
                    float off=d+r.Range(-2.66f,2.65f);
                    var pos=Plot(p,a,off-route.Sample(a).Half,side).Position;
                    if(i>=19){
                        float scale=r.Range(.141f,.316f);
                        string grass=i%5==1?"tuft":"tuftG";
                        p.Group.Place(grass,pos-Y*.022f,tangent*RY(r.Next()*PI)*Basis.FromScale(V(scale*2.7f,scale,scale*2.43f)),
                           Blend(0x9ca56b,0xf5ebae,r.Next()));
                        continue;
                    }
                    float size=r.Range(.162f,.374f);
                    string weed=i%7==2?Botany.Flowers[1]:Botany.Tufts[r.Pick(4)];
                    p.Group.Place(weed,pos-Y*.022f,RY(r.Next()*PI)*Basis.FromScale(V(size*1.6f,size,size*1.562f)),
                        Blend(0xabb362,0xfef5cd,r.Next()));
                    if(i%4==0&&d<44){
                        var apple=V(.049f,.041f,.043f);
                        p.Close["plain"].Ellipsoid(pos+Y*.031f,apple,Blend(0x811514,0xc76222,r.Next()),7,5);
                    }
                }
            }
        }
    }
}
