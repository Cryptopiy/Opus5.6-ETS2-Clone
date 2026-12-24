using Godot;
using static Kammweg.M;
using static Kammweg.Palette;
using static System.MathF;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public static partial class Botany
{
    // Each willow rod goes outside and then inside alternate stakes.
    internal static void Wicker(Model m,int rows,float lower,float upper,float height,ref Dice r)
    {
        var straw=m["cloth"];
        int stakes=24;
        float step=height/rows;
        int n=stakes*6;
        var path=new Vector3[n+1];
        for(int i=0;i<stakes;i++){
            var nx=Heading(Tau*i/stakes);
            straw.Rod(nx*lower,nx*upper+Y*height,.0071f,0x775935,6,false);
        }
        straw.Disk(Y*.003f,Y,lower,0x846132,26);
        for(int i=0;i<rows;i++){
            float t=(i+.5f)/rows;
            float radius=Lerp(lower,upper,t);
            uint hue=Blend(0x986944,0xdeac6e,r.Next());
            for(int j=0;j<=n;j++){
                float angle=Tau*j/n;
                float variation=.011f*Cos(i*PI+angle*stakes*.5f);
                path[j]=Heading(angle)*(radius+variation)+Y*(t*height+.001f*Sin(angle*5.0f));
            }
            straw.Tube(path,step*.563f,hue,6);
        }
        straw.Torus(Y*height,Y,upper,.0121f,0xaa7941,42,7);
        straw.Torus(Y*.007f,Y,lower,.011f,0x886532,37,7);
    }

    static void RegisterCider(Instances items)
    {
        Model cart=new();
        var iron=cart["iron"];
        var oak=cart["applewood"];
        var heart=cart["applewood"];
        var screw=cart["steel"];
        var r=new Dice(377998);
        uint Plank()=>Blend(0xdac29d,0xfffcde,r.Next());
        iron.Rod(V(-.873f,.478f,.032f),V(.873f,.478f,.032f),.044f,0x766350,14);
        for(int i=0;i<8;i++){
            int side=(i%2*2-1);
            oak.Box(V((i-3.5f)*.136f,.651f,0),V(.134f,.052f,1.93f),Plank(),default,1.477f);
            if(i%2==0)heart.Box(V(0,.582f,(i-3)*.286f),V(1.139f,.096f,.078f),Plank(),default,.997f);
        }
        foreach(int s in new[]{-1,1}){
            var hub=V(.737f*s,.48f,.032f);
            iron.Lathe(hub,X,[(-.048f,.453f),(-.048f,.479f),(-.041f,.488f),(.041f,.488f),(.048f,.479f),(.048f,.453f),(-.048f,.453f)],0x766252,44,false);
            heart.Lathe(hub,X,[(-.046f,.409f),(-.041f,.461f),(.041f,.461f),(.046f,.409f),(-.046f,.409f)],0xb18a5c,36,false);
            oak.Lathe(hub,X,[(-.093f,.066f),(-.054f,.102f),(.036f,.1f),(.072f,.071f),(.131f,.054f)],0x876441,14,true);
            for(int j=0;j<13;j++){
                var turn=RX(Tau*j/13+.16f);
                oak.Rod(hub+turn.Y*.076f,hub+turn.Y*.428f,.022f,Plank(),7,true,.014f,.284f);
                iron.Rod(hub+turn.Y*.433f,hub+turn.Y*.433f+X*s*.051f,.0093f,0x514330,6);
            }
            iron.Rod(hub+X*(s*.064f),hub+X*(s*.132f),.059f,0x66544a,15);
            screw.Rod(hub+X*(s*.132f),hub+X*(s*.161f),.034f,0x544238,7);
            var stile=V(s*.337f,.518f,0);
            oak.Box(stile,V(.103f,.097f,1.994f),Plank(),default,1.284f);
            oak.Beam(stile-Z*.96f,stile-Z*2.35f+Y*.151f+X*(s*.07f),.09f,.074f,Plank(),Y,.94f);
            iron.Box(stile-Z*.77f-Y*.263f,V(.061f,.529f,.068f),0x6a5246);
            iron.Box(stile-Z*.77f-Y*.501f,V(.112f,.039f,.131f),0x816c52);
            foreach(float z in new[]{-.932f,.931f}){
                oak.Box(V(s*.544f,.862f,z),V(.07f,.564f,.068f),Plank(),default,.738f);
                iron.Box(V(s*.551f,.807f,z),V(.078f,.044f,.079f),0x64594e);
                iron.Box(V(s*.552f,1.058f,z),V(.081f,.053f,.079f),0x64594e);
            }
            for(int i=0;i<3;i++){
                var p=V(s*(.586f+i*.009f),.759f+i*.129f,0);
                heart.Box(p,V(.036f,.108f,1.927f),Plank(),default,1.31f);
                heart.Box(V(0,p.Y,.981f*s),V(1.119f,.105f,.034f),Plank(),default,1.4f);
                for(int j=-1;j<=1;j+=2){
                    Vector3 nail=p+Z*(j*.931f)+X*(s*.013f);
                    screw.Rod(nail,nail+X*(s*.015f),.0084f,0x4e3e32,6);
                }
            }
        }
        items.Add("handcart",cart,211);
        for(int type=0;type<3;type++){
            bool empty=type==0,fruit=type==2;
            Model box=new();
            var wood=box["applewood"];
            var nails=box["plain"];
            for(int j=-1;j<=1;j++){
                wood.Box(V(j*.119f,.021f,0),V(.115f,.028f,.533f),Plank(),default,.692f);
                foreach(int dir in new[]{-1,1}){
                    float y=.146f+j*.094f;
                    wood.Box(V(dir*.188f,y,0),V(.018f,.076f,.54f),Plank(),default,.57f);
                    wood.Box(V(0,y,dir*.283f),V(.4f,.076f,.022f),Plank(),default,.55f);
                    for(int t=-1;t<=1;t+=2)
                        nails.Disk(V(t*.15f,y,dir*.295f),Z*dir,.0061f,0x534031,6);
                }
            }
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                wood.Box(V(.156f*x,.143f,z*.243f),V(.039f,.287f,.041f),0xd1ae7f,default,.737f);
            if(!empty){
                box["plain"].Box(V(0,.147f,0),V(.347f,.211f,.529f),0x6e1708);
                for(int i=0;i<4;i++)for(int j=0;j<6;j++){
                    var pos=V((i-1.5f)*.085f+r.Range(-.006f,.009f),r.Range(.246f,.284f),(j-2.5f)*.085f+r.Range(-.007f,.007f));
                    var tint=fruit?Blend(0xd63715,0x910e0b,r.Next()):Blend(0xe59719,0xa0ae35,r.Next());
                    Fruit(box,new Dice(j+24*i+17),pos,r.Range(.039f,.045f),V(r.Range(-.69f,.64f),.89f,r.Range(-.65f,.4f)).Normalized(),tint,true,0);
                }
            }
            items.Add(type==0?"fruitbox":type==1?"granny":"gala",box,102,0,Shadow.On,VehicleArt.Fine);
        }
        var hamper=new Model();
        var straw=hamper["plain"];
        Wicker(hamper,18,.158f,.226f,.277f,ref r);
        for(int i=0;i<2;i++){
            float radius=.223f+i*.013f;
            for(int j=0;j<20;j++){
                Vector3 Loop(int k)=>X*Cos(PI*k/20)*radius+Y*(.269f+Sin(PI*k/20)*.231f);
                straw.Rod(Loop(j),Loop(j+1),.012f,i==0?0xc38f4fu:0x9b6b34u,7,false);
            }
        }
        straw.Disk(Y*.248f,Y,.218f,0x491e08,20);
        for(int i=0;i<2;i++){
            int n=i==0?14:7;
            for(int j=0;j<n;j++){
                float a=j*Tau/n;
                var dir=Heading(a);
                var pos=dir*(.181f-i*.084f)+Y*r.Range(.254f,.273f)+Y*i*.057f;
                Fruit(hamper,new Dice(i*3119+j*991),pos,r.Range(.039f,.046f),(.87f*Y+dir*.394f).Normalized(),
                    Blend(0x95151c,0xcd2c0f,r.Next()),true,0);
            }
        }
        Fruit(hamper,new Dice(2339),Y*.362f,.049f,Y,0xaa2f1e,true,0);
        items.Add("punnet",hamper,89,0,Shadow.On,VehicleArt.Fine);
    }
}

public sealed partial class Streaming
{
    void Cider(Piece p)
    {
        if(p.First<23800||p.First>27800)return;
        foreach(var (s,d) in new (int,float)[]{(24546,10.57f),(26694,-10.65f),(24039,21.13f),(25987,-27.1f)}){
            if(!p.Contains(s))continue;
            int side=d<0?-1:1;
            var q=route.Sample(s);
            float across=Abs(d)-q.Half;
            Vector3 Feet(float t,float b)=>Plot(p,t,across+b,side).Position;
            var r=new Dice((int)(s*934.75f));
            var pos=Feet(s,0);
            var track=(Feet(s+1.23f,0)-Feet(s-1.23f,0)).Normalized();
            var along=(Feet(s,.69f)-Feet(s,-.69f))*side;
            var up=along.Cross(track).Normalized();
            var axis=Frame(track*side,up)*RY(r.Range(-.227f,.282f));
            var posture=new Transform3D(axis,pos);
            p.Group.Place("handcart",pos,axis);
            for(int i=0;i<3;i++)for(int j=0;j<2;j++){
                string name=r.Coin(.336f)?"gala":"granny";
                var off=V((j-.5f)*.449f,.682f,(1-i)*.594f);
                p.Group.Place(name,posture*off,axis,0xfbefe5);
                if(i==1||i==0&&j==0)p.Group.Place("punnet",posture*(off+Y*.324f),axis*RY(r.Next()*PI));
                else{
                    p.Group.Place(r.Coin()?"granny":"gala",posture*(off+Y*.324f),axis*RY(.08f*r.Sign()));
                }
            }
            for(int k=0;k<6;k++){
                var foot=Feet(s-(k/2)*.665f-1.67f,(k%2)*.473f-.492f);
                int n=(k==2||k==5)?3:(k==3?1:2);
                for(int i=0;i<n;i++){
                    var b=axis*RY(r.Range(-.1f,.122f));
                    p.Group.Place(i==n-1?k%3==0?"granny":"gala":"fruitbox",foot+b.Y*(.294f*i),b);
                }
                if(k==3)p.Group.Place("punnet",foot+axis.Y*.329f,axis*RY(2.23f));
            }
            p.Group.Place("punnet",Feet(s-1.23f,-1.24f),axis*RY(.87f));
            for(int n=0;n<27;n++){
                var apple=Feet(s+r.Range(-4.52f,-.79f),r.Range(-1.681f,.612f));
                var dir=(Y+Heading(n*2.381f)*.56f).Normalized();
                Botany.Fruit(p.Close,new Dice(s+n*871),apple+.038f*Y,.041f,dir,Blend(0x831712,0xc5270f,r.Next()),false,.0f);
            }
        }
    }
}
