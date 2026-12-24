using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public static partial class Town
{
    internal record struct Design(string Wall,string Cover,float Breadth,float Length,int Bays,int Levels,
          float Pitch,uint Tone,uint Frame,uint Shutter,bool Dormers,bool Lodge=false,bool End=false)
    {
        public float Eave=>.57f+2.886f*Levels;
        public float Peak=>Eave+(End?Breadth:Length)*.5f*Pitch;
        public float Tile=>Wall switch{"backstein"=>1.535f,"kiln"=>2.52f,"brickold"=>1.252f,"sandstone"=>1.83f,"siding"=>2.03f,"keuper"=>3.314f,"kalk"=>4.56f,"plaster"=>2.74f,_=>1.48f};
    }
    internal static readonly Design[] Plans=[
        new("kiln","slate",9.31f,8.52f,3,2,.847f,0xf9e8d5,0xe8dbc4,0xdac6a0,false),
        new("sandstone","redroof",10.2f,7.44f,3,1,.933f,0xd9d3c3,0xece7cc,0,true),
        new("brickold","shingle",11.87f,8.68f,4,2,.758f,0xe0c8b3,0xe3d9b8,0x405544,false),
        new("plaster","slate",8.65f,8.26f,3,1,1.05f,0xf6ebd6,0xc0ad89,0x597164,true),
        new("kiln","redroof",11.96f,8.45f,4,2,.89f,0xefd2c2,0xd5c8ac,0,true),
        new("plaster","redroof",13.63f,9.34f,5,2,.683f,0xeed4b9,0xdbc7a2,0x5e4430,false),
        new("brickold","slate",8.86f,7.34f,3,1,1.24f,0xfce7d3,0xd4e7e5,0,true),
        new("kiln","shingle",9.88f,8.75f,3,1,.965f,0xebd2c4,0xe3e4d7,0x4a5031,true),
        new("sandstone","slate",13.36f,9.71f,5,2,.742f,0xe7d2ab,0xcab994,0x44554d,false),
        new("kiln","slate",7.75f,8.69f,3,2,.862f,0xf0f1ee,0x9caea9,0,false),
        new("plaster","shingle",13.59f,9.48f,4,2,.585f,0xeae3d3,0xbeb999,0x755534,false,true),
        new("siding","slate",12.46f,8.66f,4,2,.622f,0xc88e58,0xd6c6b8,0xb88a59,false,true),
        new("plaster","redroof",10.71f,9.45f,3,2,.539f,0xffefd7,0xb59a81,0x54765d,false,true),
        new("plaster","shingle",13.92f,11.38f,5,3,.43f,0xefe9dc,0xb69572,0,false,true,true),
        new("plaster","redroof",9.91f,10.64f,3,2,.491f,0xeabd82,0xe1dfc3,0x638278,false,true,true),
        new("plaster","slate",12.53f,13.42f,3,2,.626f,0xe7dcbf,0xcbbea5,0x638070,false,true,true),
        new("siding","shingle",10.18f,9.69f,3,1,.721f,0xb69b77,0xc0ad98,0xb39568,false,true,true),
        new("plaster","slate",11.92f,9.45f,3,2,.482f,0xf2e5c4,0xc5ac93,0x7f9e94,false,true,true),
        new("kalk","beaver",11.87f,8.71f,4,2,.909f,0xf2eee6,0xe9e0ca,0,true),
        new("kalk","slate",14.77f,9.12f,5,2,.827f,0xfffcf6,0xded7c1,0x596854,true),
        new("keuper","beaver",10.692f,7.815f,3,1,.933f,0xf5ebdf,0xe4ccb8,0xe4dbcd,true),
        new("kalk","slate",9.15f,7.324f,3,2,.809f,0xf6e6cb,0xe8ddc8,0x354736,false),
        new("keuper","slate",8.736f,8.132f,3,2,.871f,0xe8dace,0xd4d3bf,0x92987f,false),
        new("kalk","beaver",11.92f,8.709f,4,1,.816f,0xfff7f1,0xd6c6ab,0x686b55,true),
        new("backstein","slate",10.841f,8.314f,3,1,.946f,0xf2efe2,0xdfd7bd,0x493f32,false),
        new("backstein","shingle",9.518f,9.931f,3,2,.831f,0xe3d1c2,0xf0e4cd,0,false,false,true),
        new("sandstone","slate",9.735f,8.37f,3,2,.817f,0xe8cda7,0xeaebe1,0x464c41,false,false,true),
        new("backstein","redroof",13.63f,9.34f,5,2,.742f,0xf0e4d7,0xeee4d2,0x604e38,true)];
    internal static readonly string[] Flowers=["geranium","daisy","rose","lavender","ivy","boxwood","ears","straw"];
    const uint Seal=0x5c513f, Casing=0xe7dfca, Lead=0x4e5150;
    internal static void Register(Materials mats,Instances items)
    {
        var clay=mats.Custom("kiln","brick",true);
        clay.SetShaderParameter("kiln",mats.Tex("flemish.png"));
        clay.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        var pane=mats.Custom("pane","dwelling");
        pane.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        pane.SetShaderParameter("interiors",mats.Tex("homestead.png"));
        pane.SetShaderParameter("timber",mats.Tex("oak.jpg"));
        var print=mats.Custom("townsign","print");
        print.SetShaderParameter("ink",mats.Tex("town.png"));print.SetShaderParameter("dust",mats.Tex("noise.png"));
        foreach(var name in new[]{"dial","lancet","kaiser"}){
            var m=mats.Custom(name,"ornament");
            m.SetShaderParameter("paint",mats.Tex(name+".png"));
            m.SetShaderParameter("glow",name=="kaiser"?.266f:name=="dial"?.62f:name=="lancet"?.84f:0);
            m.SetShaderParameter("rough",name=="dial"?.32f:name=="lancet"?.14f:.95f);
        }
        var floral=mats.Custom("garden","leaves");
        floral.SetShaderParameter("crown",mats.Tex("garden.png"));
        floral.SetShaderParameter("balance",V(1,.93f,.84f));
        floral.SetShaderParameter("reach",new Vector4(0,0,119,164));
        floral.SetShaderParameter("flexible",.73f);floral.SetShaderParameter("cut",.38f);floral.SetShaderParameter("below",.68f);
        for(int i=0;i<8;i++)items.Add(Flowers[i],Herbs(i),309,0,i==6||i==7?Shadow.Off:Shadow.On,1,.21f);
        mats.Custom("clockhands","clockhands");
        var fresco=mats.Custom("stucco","limewash",true);
        fresco.SetShaderParameter("paint",mats.Tex("plaster.jpg"));
        fresco.SetShaderParameter("bump",mats.Tex("plaster_nr.png"));
        mats.Custom("malerei","fresco").SetShaderParameter("paint",mats.Tex("malerei.png"));
        items.Add("porchLight",PorchLight(),256);
        RegisterBrick(mats);
        MarketGoods(mats,items);
        Hinterland(mats,items);
        Parish(mats,items);
        Stift(items);
        GardenGoods(mats,items);
        for(int i=0;i<Plans.Length;i++){
            var house=new Model();var trim=new Model();Cottage(house,trim,Plans[i],i);
            Cladding(house,mats);Cladding(trim,mats);
            items.Add("cottage"+i,house,1430);
            items.Add("woodwork"+i,trim,349);
        }
    }
    public static void Label(Model m,int index,Vector3 p,Vector3 right,Vector3 up)
    {
        m["townsign"].Rect(p,right,-up,White,right.Cross(up).Normalized(),.25f,.125f,new(index%4*.25f,index/4*.125f));
    }
    static void Cottage(Model m,Model detail,Design plan,int i)
    {
        float w=plan.Breadth,d=plan.Length,h=plan.Eave,hw=w*.5f;
        Dice r=new(2943+i*293);
        m[i<10||i>=18?"keuper":"stones"].Box(V(0,-.467f,-d*.5f),V(w+.194f,1.877f,d+.193f),0xe6d7bf,default,i>=10&&i<18?1.52f:2.774f);
        m["form"].Box(V(0,.456f,-d*.5f),V(w+.213f,.106f,d+.208f),0xc0ae94,default,2.1f);
        bool shop=i==18||i==19;
        float recess=shop?2.176f:0;
        m["black"].Box(V(0,1.7f,-d*.5f-recess*.5f),V(w-.59f,h-.343f,d-.59f-recess),0x242522);
        for(int j=0;j<4;j++){
            bool side=j%2!=0;
            Basis frame=RY(j*.5f*PI);
            Vector3 center=V(0,0,-d*.5f)+frame.Z*(side?hw:d*.5f);
            var wall=new Model();var trim=new Model();
            float span=side?d:w;
            bool yard=i==27&&j==1;
            int n=yard?3:side?(i%3==0?1:2):plan.Bays;
            if(j==2)n=2;
            float cell=span/n;
            for(int story=0;story<plan.Levels;story++){
                float low=.397f+2.886f*story;
                float high=story==plan.Levels-1?h+.086f:low+2.886f;
                if(shop&&j==0&&story==0){Arcade(wall,trim,plan,i,ref r);continue;}
                bool chalet=plan.Lodge&&story==1&&i is not (13 or 14 or 17);
                var skin=wall[chalet?"siding":plan.Lodge&&plan.Wall=="plaster"?"stucco":plan.Wall];
                float tile=chalet?2.16f:plan.Tile;
                uint tone=chalet?(i==15?0x967555u:0xbb9271u):plan.Tone;
                for(int k=0;k<n;k++){
                    float cx=(k-(n-1)*.5f)*cell;
                    bool portal=story==0&&(j==0&&k==n/2||yard&&k==2);
                    float a=cx-cell*.5f,b=cx+cell*.5f;
                    float width=portal?1.23f:side?1.018f:Min(1.33f,cell*.465f);
                    float left=cx-width*.5f,right=cx+width*.5f;
                    float from=low+(portal?-.01f:.643f),to=from+(portal?2.194f:story==0?1.58f:1.415f);
                    void Panel(float x0,float x1,float y0,float y1){
                        if(y1<=y0||x1<=x0)return;
                        int t=skin.Count;
                        foreach(var p in new[]{V(x0,y0,0),V(x1,y0,0),V(x1,y1,0),V(x0,y1,0)})
                            skin.Vert(p,Z,new(p.X/tile,-p.Y/tile),tone);
                        skin.Grid(t,t+1,t+2,t+3);
                    }
                    bool arch=!portal&&!plan.Lodge&&j!=2&&ArchedHead(i);
                    Panel(a,left,low,high);Panel(right,b,low,high);Panel(left,right,low,from);
                    if(arch)HeadPanel(skin,left,right,to,high,tile,tone);else Panel(left,right,to,high);
                    for(int sign=-1;sign<=1;sign+=2){
                        uint deep=Tint(tone,.82f);
                        float x=sign<0?left:right;
                        skin.Quad(V(x,from,0),V(x,to,0),V(x,to,-.224f),V(x,from,-.224f),deep,-X*sign,(to-from)/tile,.224f/tile);
                        if(arch&&sign>0)continue;
                        float y=sign<0?from:to;
                        skin.Quad(V(left,y,0),V(right,y,0),V(right,y,-.224f),V(left,y,-.224f),deep,-Y*sign,width/tile,.224f/tile);
                    }
                    var baseP=V(cx,from,-.168f);
                    if(portal){
                        if(yard)YardDoor(wall,trim,baseP,width,to-from);else Door(wall,trim,baseP,width,to-from,plan,i);
                        if(j==0&&(i==2||i==5||i==10||i==11||i==27))Label(wall,i==27?5:i==5?4:i==10?6:i==11?7:0,V(cx,3.271f,.031f),X*2.844f,Y*.63f);
                    }else{
                        uint trimC=(!side&&j==0)?plan.Shutter:0;
                        if(i==19&&story==1&&j==0)trimC=0;
                        if(i==5&&k==2)trimC=0;
                        Window(wall,trim,baseP,width,to-from,plan.Frame,trimC,r.Next(),j!=2,arch);
                        if(arch)Architrave(wall,trim,baseP,width,to-from,plan.Frame,plan.Wall=="keuper",i*712+j*157+story*11+k);
                        if(j==0&&i is 13 or 14 or 17)Mural(trim,2,V(cx,to+.176f,.027f),X*1.86f,Y*.556f);
                    }
                }
            }
            if(side!=plan.End){
                bool timber=plan.Lodge&&i is not (13 or 14 or 17);
                var material=wall[timber?"siding":plan.Lodge&&plan.Wall=="plaster"?"stucco":plan.Wall];float k=plan.Tile;
                uint tone=timber?0xa78a6au:plan.Tone;
                if(!plan.Lodge)Attic(wall,trim,material,span,h,plan,k,tone,r.Next(),i);
                else {
                int a=material.Vert(V(-span*.5f,h-.016f,0),Z,new(-span*.5f/k,-h/k),tone);
                material.Vert(V(span*.5f,h-.016f,0),Z,new(span*.5f/k,-h/k),tone);
                material.Vert(V(0,plan.Peak+.019f,0),Z,new(0,-plan.Peak/k),tone);
                material.Tri(a,a+1,a+2);
                if(j==0&&i is 13 or 14 or 17)
                    Mural(wall,i==14?0:3,V(0,h+.635f,.043f),i==14?X*1.74f:X*3.393f,i==14?Y*1.458f:Y*1.936f);
                else Window(wall,trim,V(.06f,h+.414f,.014f),.813f,1.13f,plan.Frame,0,r.Next(),true);
                }
                if(i==0||i==9){
                    int steps=12;
                    for(int k0=0;k0<steps;k0++)for(int sign=-1;sign<=1;sign+=2){
                        float u=(k0+.5f)/steps;
                        float x0=sign*(1-u)*d*.5f;
                        float y0=Lerp(h,plan.Peak,u);
                        material.Box(V(x0,y0,.024f),V(d*.5f/steps+.02f,1.037f,.334f),tone,default,k);
                        trim["form"].Box(V(x0,y0+.498f,.026f),V(d*.5f/steps+.037f,.111f,.386f),0xc1ac93,default,1.36f);
                    }
                }
            }
            if(side&&!plan.Lodge)WallIrons(trim,plan,i,j,n);
            if(i==19||i==21&&j==2)Fachwerk(wall,trim,span,n,side,plan);
            var face=new Transform3D(frame,center);
            m.Add(wall,face);detail.Add(trim,face);
        }
        if(plan.End)Giebel(m,detail,plan,i);
        else Roof(m,detail,plan,i,ref r);
        if(plan.Lodge)Tyrol(m,detail,plan,i);
    }
}
