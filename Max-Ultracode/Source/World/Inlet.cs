using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Landscape;
using static Kammweg.Palette;
namespace Kammweg;

public sealed partial class Streaming
{
    static readonly int[] SoundFront=[7468,7653,7685,7706,7794,7920,8273,8481,8590,8599,8953,9282,9429,10293,10640,10859,10925,10959,11140,11383,11682,12044];
    static readonly int[] SoundNear=[7706,8047,8376,8417,8694,9570,10334,10574,11204,11269,11626,12188];
    Vector3 Datum(Piece p,float s,bool far)
    {
        if(far)return Coastline.Shore(s-8080);
        float est=0;
        float lo=Max(0,est-168),hi=est+(far?201:102);
        for(int i=0;i<13;i++){
            float mid=(lo+hi)*.5f;
            float y=Plot(p,s,mid,1).Position.Y;
            if((y>0)==far)hi=mid;else lo=mid;
        }
        return Flat(Plot(p,s,(lo+hi)*.5f,1).Position);
    }
    void Coast(Piece p)
    {
        if(p.First==15800||p.First==16000)Marsh(p);
        if(p.First<6200||p.First>=12400)return;
        Foreland(p);
        if(p.First<7000)StoneBeach(p);
        var swash=ShoreArmour(p);
        long last=-1;
        var froth=p.Built["lace"];
        // Shoreline foam and shallows, confined to the actual intersection of sea and land.
        for(int s=p.First;s<=p.First+Block;s+=(swash==null?2:1)){
            if(Route.Depth(Route.Bridges,s)>-6||Route.Depth(Route.Tunnels,s)>-52){last=-1;continue;}
            var edge=Datum(p,s,false);
            var q=route.Sample(s);
            if(q.O.DistanceTo(edge)>86){last=-1;continue;}
            var into=Flat(q.R);
            if(swash!=null)edge+=into*swash[s-p.First];
            int k=froth.Vert(edge-into*2.9f,Y,new(s,0),White);
            froth.Vert(edge+into*7.9f,Y,new(s,1),White);
            if(k==last+2&&last>=0)froth.Grid(k-2,k-1,k+1,k);
            last=k;
        }
        void Huts(int s,bool far)
        {
            if(!p.Contains(s))return;
            var waterline=Datum(p,s,far);
            var q=route.Sample(s);
            var offshore=Flat(waterline-q.O).Normalized()*(far?-1:1);
            if(!far&&waterline.DistanceTo(q.O)>64)return;
            var frame=Frame(-offshore,Y);
            if(!far&&s==12188)Sundet(p,ref waterline,ref offshore,ref frame);
            Dice r=new(257*s);
            float width=r.Range(5.83f,8.35f),length=r.Range(8.7f,13.63f);
            float size=far?r.Range(1.11f,1.52f):r.Range(.93f,1.18f);
            frame*=Basis.FromScale(Vector3.One*size);
            var anchor=waterline+offshore*(length*.51f*size)+Y*((far?1.71f:1.324f)*size);
            uint rgb=r.Pick(7) switch{1=>0xd4a35a,3=>0xebefea,5=>0xda7161,_=>0xc45541};
            Nautical.Boathouse(p.Built,p.Near,new Transform3D(frame,anchor),width,length,rgb,s,far,p.Close);
            if(!far){
                var lamp=anchor+frame*V(.16f*width,2.95f,length*.5f+1.14f);
                p.Porches.Add(new(s,lamp,0xffae5f,3.519f,13.269f));
                bool small=r.Coin(.44f);
                var heading=Frame(r.Sign()*frame.X.Normalized(),Y);
                float end=length*.5f+2.35f;
                var boat=Flat(anchor+frame.Z*end)+offshore*(small?1.528f:2.31f);
                int style=small?0:s is 12188 or 8694 or 10574?2:s is 8047 or 11204||s%3==0?1:3;
                var spacer=frame.X*((width*.5f+1.94f-.24f)*.92f);
                var top=anchor+frame*V(0,.363f,end-.31f);
                p.Sund.Add(new(s,style,new Transform3D(heading,boat),new Transform3D(frame,anchor),top-spacer,top+spacer));
                for(int j=0;j<4;j++)p.Group.Place(Rocks[r.Pick(Rocks.Length)],
                        waterline+frame.X*r.Sign()*r.Range(4.5f,9.3f)-Y*.33f,
                        RY(r.Range(0,Tau))*Basis.FromScale(Vector3.One*r.Range(1.4f,3.8f)),0x85867c);
            }
        }
        foreach(int s in SoundFront)Huts(s,true);
        foreach(int s in SoundNear)Huts(s,false);
    }
}

public static partial class Nautical
{
    public static void Boathouse(Model group,Model detail,Transform3D site,float w,float l,uint color,int seed,bool far,Model close=null)
    {
        Model mass=new(),trim=new(),fine=far||close==null?null:new Model();
        Dice r=new(1537+seed);
        var quay=mass["planks"];var wood=mass["boathouse"];var paint=mass[far?"plain":"worn_paint"];
        const uint tidy=0xdad7ca;
        float high=r.Range(3.12f,4.3f);
        float pitch=r.Range(.54f,.79f),top=high+w*.5f*pitch;
        float endZ=l*.5f+2.35f,half=w*.5f+1.94f;
        Piles(mass,trim,fine,l,w,seed,far);
        quay.Box(V(0,-.191f,1.16f),V(w+3.89f,.38f,l+2.37f),0xd2c6af,default,2.38f);
        wood.Box(Y*(high*.5f),V(w,high,l),color,default,3.91f);
        for(int sign=-1;sign<=1;sign+=2){
            float x=sign*(w*.5f+.31f);
            float z=l*.5f*sign;
            wood.Polygon([V(-w*.5f,high,z),V(0,top,z),V(w*.5f,high,z)],Z*sign,color,3.91f);
            mass["metal"].Beam(V(0,top+.098f,0),V(x,high-.13f,0),l+.93f,.163f,r.Coin()?0x9da1a1u:0x80898du,Y,3.12f);
            for(int j=-1;j<=1;j+=2){
                paint.Beam(V(0,top+.11f,z+j*.001f+sign*.466f),V(j*Abs(x),high-.137f,z+sign*.466f),.097f,.224f,tidy);
                paint.Box(V(j*w*.5f,high*.5f,z),V(.156f,high,.16f),tidy);
            }
            if(far)continue;
            for(float q=-l*.5f+.085f;q<l*.5f;q+=.218f){
                trim["boathouse"].Box(V(w*.5f*sign,high*.5f,q),V(.066f,high,.041f),Tint(color,r.Range(.87f,1.09f)),default,3.58f);
            }
            for(float q=-w*.5f+.085f;q<w*.5f;q+=.195f){
                float h=top-Abs(q)*pitch;
                trim["boathouse"].Box(V(q,h*.5f,z),V(.039f,h,.072f),Tint(color,r.Range(.846f,1.098f)),default,3.26f);
            }
            Galvanized(trim,fine,site,x,high,top,l,sign,seed);
        }
        if((seed%7)!=2){
            int side=(seed&1)==0?-1:1;
            var start=V(side*(half-.36f),.06f,endZ-.363f);
            var arm=start+Y*(3.25f+(seed%5)*.24f);
            mass["steel"].Rod(start,arm,.059f,0x4d4644,9,true,.043f);
            var tip=arm-X*(.74f*side)+Y*.13f;
            mass["steel"].Rod(arm-Y*.074f,tip,.047f,0x6c6561,8);
            mass["steel"].Rod(tip,tip-Y*.192f,.11f,0x46403a,9,true,.244f);
            mass["street_lamp"].Ellipsoid(tip-Y*.205f,V(.147f,.112f,.147f),0xffcd86,8,5);
            Glare.Quay(mass,tip-Y*.28f,far?2.45f:1.26f,0xffae5c,-12,.492f);
        }
        if(!far||seed%4==0){
            var awning=V(.16f*w,3.14f,l*.5f+.31f);
            MewsLamp(mass,fine,awning,far);
        }
        void Lite(Vector3 p,float yaw,float scale=1){
            float w=.92f*scale,h=1.28f*scale;
            var f=RY(yaw);
            paint.Box(p+f.Z*.043f,V(w+.19f,h+.17f,.097f),tidy,f);
            bool open=r.Coin(.47f);
            mass[open?"inlet_window":"window"].Box(p+f.Z*.093f,V(w,h,.036f),open?(seed%4==2?0xa9d2d7u:0xf9af54u):0x526266u,f);
            if(open)Glare.Sprite(mass["glare"],p+f.Z*.22f,f.Z,far?2.32f:1.24f,seed%4==2?0xbddce9u:0xffb769u,-14);
            if(!far)Glazed(trim,fine,p,f,w,h,seed);
        }
        Lite(V(0,high+.61f,l*.5f),0,.74f);Lite(V(-w*.31f,1.91f,l*.5f),0);
        for(int sign=-1;sign<=1;sign+=2){
            for(int j=-1;j<=1;j++)
                Lite(V(w*.5f*sign,high*.57f,l*.34f*j),PI*.5f*sign,.88f);
            float x=w*.16f+sign*.743f;
            quay.Box(V(x,1.46f,l*.5f+.11f),V(1.48f,2.92f,.124f),0xf0f0ee,default,2.86f);
            if(!far)Hinges(trim,fine,x,l*.5f,sign);
        }
        if(!far){LandingStage(trim,fine,w,l,seed);ShoreDoor(trim,fine,l,w,high,seed);}
        var lightCenter=V(.16f*w,3.14f,l*.5f+.31f);
        void Lumber(Surface skin){
            for(int i=0;i<skin.Count;i++){
                var p=skin.Points[i];
                var local=p-lightCenter;
                bool flank=Abs(skin.Normals[i].X)>.89f;
                float course=flank?(p.Z+l*.5f-.085f)/.218f:(p.X+w*.5f-.085f)/.195f;
                skin.Tex[i]=new Vector2(course,p.Y);
                skin.Data[i]=skin.Normals[i].Z>.98f?new(local.X,local.Y):new(22,0);
            }
        }
        Lumber(wood);
        if(!far)Lumber(trim["boathouse"]);
        group.Add(mass,site);if(!far)detail.Add(trim,site);
        if(fine!=null)close.Add(fine,site);
    }
}
