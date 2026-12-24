using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // All coordinates are in the same station frame used by the road and slab generator.
    // In particular, no collision or parking slot projects into the two driving lanes.
    readonly record struct Slot(float S,Transform3D Set,string Key,uint Paint,int Seed,Vehicle Unit);
    readonly System.Collections.Generic.List<Slot> depot=new();
    void CourtPlan()
    {
        void Place(string key,float x,float s,float yaw,float w,float h,float z,uint hue=White,float elevation=0)
        {
            var frame=route.Sample(s).T(x,.044f+elevation,yaw);
            depot.Add(new(s,frame,key,hue,0,default));
            under.Pad(x,s,w,z,h,.85f,yaw);
        }
        void Park(Vehicle unit,float x,float s,float yaw,int seed,uint paint=0)
        {
            var frame=route.Sample(s).T(x,.044f,yaw);
            depot.Add(new(s,frame,null,paint,seed,unit));
            var body=Fleet.Size(unit);
            float length=Fleet.Tail(unit)-body.Front;
            float mid=(Fleet.Tail(unit)+body.Front)*.5f;
            under.Pad(x+mid*Sin(yaw),s-mid*Cos(yaw),body.Width,length,body.Height,.729f,yaw);
        }
        void Power(float x,float s,float a)
        {
            Place("service",x,s,a,4.54f,3.073f,3.21f);
            for(int i=-1;i<=1;i+=2){
                float u=i*1.193f,z=2.072f;
                Place("gatebar",x+Cos(a)*u+Sin(a)*z,s+Sin(a)*u-Cos(a)*z,a,1.88f,1.09f,.19f);
            }
        }
        // Kai 14. The sightline between the low pipe stillages and the
        // coiling yard points to the moored bow. Leave the rigging door and
        // both sides of the crossover crane clear.
        void Detail(string key,float x,float s,float yaw,float scale=1){
            var origin=route.Sample(s).T(x,.044f,yaw);
            var frame=new Transform3D(origin.Basis*Basis.FromScale(Vector3.One*scale),origin.Origin);
            depot.Add(new(s,frame,key,White,0,default));
        }
        void Reel(float x,float s,float a,int n,float factor=1){
            Detail("bobbin"+n,x,s,a,factor);
            Detail("bobbinT"+n,x,s,a,factor);
            under.Pad(x,s,3.124f*factor,3.349f*factor,4.089f*factor,.911f,a);
        }
        void Pipe(float x,float s,float a=PI*.5f){
            Detail("pipeway",x,s,a);Detail("pipeclips",x,s,a);
            under.Pad(x,s,6.311f,2.117f,2.238f,.921f,a);
        }
        void Cabin(float x,float s,float a){
            var q=route.Sample(s);
            var house=q.T(x,.044f,a);
            Place("sitecabin",x,s,a,14.78f,3.651f,5.861f);
            Detail("sitefinish",x,s,a);
            for(int i=-1;i<=1;i+=2)
                Lights.Add(s,house*V(i*5.993f,3.134f,3.541f),0xffcf84,.739f,5.339f,true);
            Lights.Add(s,house*V(0,2.927f,4.203f),0xffcf84,.951f,5.87f,true);
            under.Pad(x+Sin(a)*4.086f,s-Cos(a)*4.086f,2.343f,2.456f,.523f,.719f,a);
        }
        Pipe(11.029f,14139.65f,1.591f);
        Pipe(14.123f,14139.692f,1.561f);
        Pipe(17.187f,14139.77f,1.56f);
        Place("bluewood",8.913f,14140.92f,1.53f,1.212f,1.03f,1.09f);
        Place("wheely",8.471f,14137.289f,1.53f,2.339f,1.482f,1.292f);
        Place("yardrack",11.342f,14144.176f,.113f,.894f,1.87f,1.193f);
        Place("yardrack",12.46f,14144.371f,-.163f,.894f,1.87f,1.193f);
        Place("handtruck",14.711f,14144.293f,1.17f,.68f,1.202f,1.445f);
        for(int i=0;i<5;i++){
            int n=(i+1)%3;
            float offset=Hash(i*201+137)-.5f;
            Reel(26.212f+5.137f*i,14139.91f+.163f*i,.064f+.129f*offset,n,i%2==0?.93f:1f);
            Reel(26.432f+5.119f*i,14144.626f+.163f*i,.063f+.11f*offset,(i+2)%3,i==3?.871f:1f);
        }
        Park(Vehicle.Freight,33.571f,14161.89f,.503f,837,0x345870);
        Power(43.593f,14157.9f,-1.621f);
        // A bank of rims facing the road. Opposite row jogs out in smaller sizes.
        for(int i=0;i<3;i++){
            var s=14153.43f+4.885f*i;
            Reel(11.044f+.316f*i,s,-1.391f-.053f*i,i,1.113f-i*.0991f);
            Reel(15.716f-.019f*i,s+.313f,-1.519f,i==0?2:0,.889f+.044f*i);
        }
        Reel(10.994f,14167.265f,-1.321f,1,.68f);
        Place("fibc",13.991f,14167.83f,.02f,1.123f,1.21f,1.211f);
        Place("fibc",15.472f,14167.83f,.056f,1.13f,1.19f,1.207f);
        Place("wetcone",8.099f,14152.171f,.26f,.384f,.72f,.392f);
        Place("wetcone",8.238f,14154.945f,-.118f,.378f,.712f,.392f);
        Place("gatebar",9.671f,14149.711f,.209f,1.899f,1.097f,.182f);
        Place("wetcone",9.913f,14169.177f,-.11f,.378f,.712f,.392f);
        Place("dunnage",10.611f,14184.351f,.121f,1.111f,1.093f,1.181f);
        Place("dunnage",10.541f,14185.63f,.093f,1.113f,1.092f,1.193f);
        Place("wetcone",13.428f,14183.019f,-.12f,.382f,.716f,.392f);
        Place("bluewood",15.399f,14185.282f,.128f,1.229f,1.11f,1.11f);
        Place("handtruck",13.501f,14185.352f,.464f,.68f,1.19f,1.462f);
        Pipe(14.212f,14188.942f,.094f);
        Pipe(14.551f,14192.25f,.095f);
        for(int j=0;j<4;j++)Reel(22.64f+j*5.142f,14192.43f+j*.521f,.141f-.019f*j,j%3,j%2==1?.873f:1.04f);
        Reel(12.52f,14199.57f,-1.201f,0,1.11f);
        Reel(12.48f,14204.536f,-1.386f,2,1.046f);
        Reel(17.139f,14203.63f,-1.422f,1);
        Reel(17.283f,14199.31f,-1.441f,2,.831f);
        Place("wheely",25.102f,14204.963f,.013f,2.334f,1.49f,1.238f);
        Place("yardrack",22.118f,14204.616f,.214f,.897f,1.84f,1.156f);
        Cabin(17.257f,14223.581f,-1.453f);
        Park(Vehicle.Panel,16.726f,14212.974f,1.663f,4287,0xcacccd);
        Park(Vehicle.Utility,14.276f,14234.551f,-1.437f,5089,0x493e32);
        Place("linkbox",16.26f,14238.732f,-1.514f,1.398f,2.395f,.763f);
        Place("gatebar",15.427f,14238.476f,1.528f,1.89f,1.093f,.181f);
        Place("gatebar",19.096f,14211.61f,-.061f,1.879f,1.092f,.184f);
        for(int j=0;j<3;j++){
            Place("drum",18.139f+j*.934f,14232.065f,.099f,.597f,.889f,.62f);
            Pipe(35.481f,14219.61f+j*2.961f,-.113f);
            Pipe(42.599f,14219.298f+j*2.961f,-.081f);
        }
        Park(Vehicle.Longhaul,47.26f,14240.269f,1.509f,7219,0x3e4568);
        Park(Vehicle.Reefer,33.523f,14235.21f,1.43f,5855,0xac6342);
        for(int i=0;i<4;i++)Reel(34.56f+i*5.889f,14252.65f,-.097f+.052f*i,(i+2)%3,.998f);
        // Secondary stacks in the seaward row stop well before the gantry track.
        for(int n=0;n<3;n++)for(int i=0;i<6;i++) {
            float x=48.936f+i*3.153f;
            float s=14287.11f+n*54.235f;
            if(Hash(n*49+i*9)<.19f)continue;
            int count=1+(int)(Hash(n*75+i*313+166)*3);
            for(int j=0;j<count;j++)
                Place("iso20",x,s,.021f,Port.Width,Port.Height,6.058f,Port.Colours[(i*53+j*37+41*n)%Port.Colours.Length],j*Port.Height);
        }
        Park(Vehicle.Longhaul,39.341f,14311.613f,-.21f,709,0x555559);
        Park(Vehicle.Freight,43.641f,14316.615f,-.101f,734,0x81764c);
        Power(-14.18f,13643.6f,.68f);
        Place("gatebar",-7.11f,13641.91f,1.57f,1.89f,1.09f,.181f);
        Place("gatebar",-7.11f,13644.08f,1.57f,1.89f,1.09f,.181f);
        Place("bluewood",-9.12f,13644.79f,.265f,1.217f,1.08f,.989f);
        Place("bluewood",-9.67f,13646.16f,.031f,1.217f,1.08f,.989f);
        Place("bluewood",-8.28f,13646.31f,-.076f,1.217f,1.08f,.989f);
        Place("dunnage",-11.148f,13646.528f,.272f,1.11f,1.09f,1.18f);
        Place("handtruck",-8.88f,13648.27f,.786f,.64f,1.13f,1.482f);
        Place("wetcone",-6.81f,13647.41f,-.336f,.393f,.721f,.411f);
        Place("wetcone",-6.977f,13645.33f,-.059f,.393f,.721f,.411f);
        Place("cases",-25.41f,13643.38f,.016f,1.115f,1.261f,1.248f);
        Place("dunnage",-26.88f,13643.38f,-.1f,1.115f,1.128f,1.248f);
        // Delivery tractors back up to painted lines one row short of the fire escape.
        Park(Vehicle.Longhaul,-47.836f,13645.68f,1.549f,93,0x235274);
        Park(Vehicle.Freight,-47.361f,13650.1f,1.566f,171,0x938271);
        Park(Vehicle.Longhaul,-48.261f,13654.47f,1.59f,346,0xa13d2a);
        Place("sparevan",-29.331f,13660.07f,1.558f,2.553f,3.979f,13.58f,0xf1f1e4);
        Place("wetcone",-21.828f,13661.51f,.024f,.394f,.708f,.411f);
        Park(Vehicle.Panel,-35.882f,13667.71f,1.219f,786,0xb5b7b6);
        Park(Vehicle.Panel,-23.241f,13645.68f,1.53f,121,0xd4d8db);
        Park(Vehicle.Reefer,-65.628f,13648.41f,1.51f,443);
        Park(Vehicle.Utility,-64.613f,13653.22f,1.522f,463);
        Park(Vehicle.Panel,-62.412f,13657.48f,1.607f,541,0x4e5060);
        // Right hand wall is perpendicular to the road at 13 674 m.
        Place("gatebar",-14.696f,13672.629f,0,1.89f,1.093f,.183f);
        Place("linkbox",-15.146f,13673.33f,.012f,1.396f,2.39f,.754f);
        Place("gatebar",-17.193f,13672.859f,0,1.89f,1.093f,.183f);
        Place("wheely",-23.73f,13671.899f,-.137f,2.331f,1.482f,1.246f);
        Place("handtruck",-26.88f,13670.41f,-.907f,.636f,1.21f,1.403f);
        Place("cartons",-26.311f,13672.73f,.148f,1.117f,1.381f,1.208f);
        Place("yardrack",-27.581f,13672.915f,.074f,.887f,1.882f,1.155f);
        Place("yardrack",-28.581f,13672.804f,.034f,.887f,1.882f,1.155f);
        Place("fibc",-30.441f,13672.919f,-.09f,1.13f,1.113f,1.159f);
        Place("bluewood",-33.108f,13672.781f,.013f,1.217f,1.08f,.989f);
        Place("cartons",-34.561f,13672.712f,.092f,1.117f,1.381f,1.208f);
        Place("gatebar",-39.4f,13671.62f,0,1.893f,1.08f,.198f);
        Place("gatebar",-43.422f,13671.66f,0,1.893f,1.08f,.198f);
        Place("wheely",-56.419f,13671.846f,.23f,2.433f,1.44f,1.238f);
        Place("bin",-58.781f,13672.6f,.07f,1.377f,1.63f,.978f);
        Place("dunnage",-60.351f,13672.716f,.23f,1.131f,1.18f,1.187f);
        Place("gatebar",-66.744f,13672.634f,0,1.882f,1.11f,.186f);
        for(int i=0;i<8;i++){
            float s=13647.44f+(i%4)*6.81f;
            float x=-80.644f-(i/4)*3.11f;
            int levels=1+(int)(Hash(765+i*37)*3);
            for(int j=0;j<levels;j++)
                Place("iso20",x,s,.003f*i,Port.Width,Port.Height,6.058f,Port.Colours[(113*i+17*j)%Port.Colours.Length],j*Port.Height);
        }
        Power(-15.251f,13053.48f,1.48f);
        Power(-17.51f,13826.51f,-.04f);
        Power(-17.512f,14640.781f,.791f);
        Place("wheely",-29.522f,13054.5f,.031f,2.31f,1.51f,1.273f);
        Place("cartons",-11.731f,13828.219f,.489f,1.105f,1.387f,1.184f);
        Place("bluewood",-11.88f,13829.772f,.391f,1.217f,1.08f,.989f);
        Place("cartons",-12.081f,13831.2f,.21f,1.105f,1.387f,1.184f);
        Park(Vehicle.Panel,-25.091f,13831.145f,1.115f,832);
        Park(Vehicle.Longhaul,-43.1f,13827.347f,1.592f,1705);
        Park(Vehicle.Freight,-45.4f,13831.706f,1.575f,1724);
        for(int i=0;i<5;i++){
            float s=14625+i*4.782f;
            Park(i%2==0?Vehicle.Longhaul:Vehicle.Freight,-41.381f+Hash(i*365)*2.11f,s,1.539f+.038f*Hash(i*111),1706+i*7);
        }
        Place("bluewood",-9.66f,14637.561f,.271f,1.217f,1.08f,.989f);
        Place("dunnage",-11.41f,14637.416f,-.084f,1.135f,1.129f,1.186f);
    }

    void DockCourt(Piece p)
    {
        if(p.First<12600||p.First>=15800)return;
        foreach(var slot in depot)if(p.Contains(slot.S)){
            if(slot.Key==null)p.Stands.Add(new Parked(slot.Unit,slot.Seed,slot.Set,slot.Paint));
            else p.Group.Place(slot.Key,slot.Set.Origin,slot.Set.Basis,slot.Paint);
        }
        foreach(var (a,count,bays,back,type) in Sheds){
            if(!p.Contains(a))continue;
            var q=route.Sample(a);
            var anchor=q.T(-back,.044f);
            var main=new Model();var near=new Model();
            float depth=type==1?77:58;
            float h=type==1?13.9f:type==3?8.03f:10.18f;
            bool featured=a==13674;
            float landing=featured?6.813f:7.92f+type;
            void Fixture(string name,float x,float z=0,float y=0)=>p.Group.Place(name,anchor*V(-x,y,z),q.Basis);
            Fixture("wallset",landing,.01f);
            Fixture("drum",landing+1.672f,.024f);
            var lamp=anchor*V(-landing,2.68f,.697f);
            p.Porches.Add(new(a,lamp,0xffcb76,2.134f,5.17f));
            var shield=near["galva"];var metal=main["postmat"];var steel=near["steel"];
            var pipe=near["hatch"];var dark=near["iron"];
            for(int n=0;n<5;n++){
                if(n==2&&featured)continue;
                float x=n==0?-.221f:n==4?-depth+.267f:-n*depth*.25f;
                metal.Box(V(x,h*.48f,.039f),V(.143f,h*.998f,.158f),0x7d7770);
                if(n>0&&n<4)continue;
                var bottom=V(x,.52f,.341f);
                var top=V(x,h,.34f);
                pipe.Rod(bottom,top,.09f,0x9c9b95,12);
                pipe.Tube([bottom+Y*.093f,bottom,bottom-Y*.131f+Z*.072f,bottom-Y*.22f+Z*.162f,bottom-Y*.284f+Z*.176f,bottom-Y*.51f+Z*.176f],.089f,0x8e8d88,13);
                for(float y=.662f;y<h-.233f;y+=1.668f){
                    var ring=V(x,y,.339f);
                    dark.Rod(ring-Y*.028f,ring+Y*.027f,.103f,0x6a503b,11);
                    steel.Box(V(x,y,.181f),V(.083f,.071f,.233f),0x615248);
                }
            }
            float farSide=landing+.667f,firstSpan=landing-.667f;
            main["steel"].Box(V(-firstSpan*.5f,1.208f,.069f),V(firstSpan,.088f,.131f),0x726958);
            main["steel"].Box(V(-(depth+farSide)*.5f,1.208f,.069f),V(depth-farSide,.088f,.131f),0x726958);
            main["freshsteel"].Box(V(-depth*.5f,h-.087f,.076f),V(depth,.251f,.219f),0x858585);
            // High wall intakes and their junction cabinets are separate from
            // the rainwater system. Keep the free path at the service hatch.
            for(int j=0;j<3;j++){
                float xx=-depth*(j==0?.114f:j==1?.391f:.834f);
                if(type==2&&j==0)continue;
                float yy=Min(5.117f,h-3.118f)+.203f*Cos(a+j);
                float span=1.27f+.459f*Hash(a*98+j*7);
                var site=V(xx,yy,.128f);
                metal.Box(site,V(span+.137f,.979f,.216f),0x6f6c64);
                dark.Box(site+Z*.116f,V(span,.851f,.061f),0x282926);
                for(int l=-4;l<=4;l++)
                    pipe.Box(site+V(0,l*.093f,.158f),V(span-.027f,.031f,.159f),0x848278,RX(.268f));
                pipe.Beam(site+V(-span*.5f-.079f,.519f,.08f),site+V(span*.5f+.079f,.519f,.08f),.298f,.076f,0x868379,Y);
                var boss=V(xx+.451f,yy-.67f,.079f);
                if(j==0)continue;
                var drop=boss-Y*(boss.Y-2.141f);
                shield.Tube([boss,drop+Y*.321f,drop+Y*.251f+X*.078f,drop+V(1.12f,.251f,0),drop+V(1.182f,.181f,0),drop+X*1.182f],.024f,0x928e84,9);
                var box=drop+V(1.18f,-.243f,.022f);
                pipe.Box(box,V(.41f,.531f,.212f),0x908b82);
                dark.Box(box+Z*.112f,V(.39f,.511f,.026f),0x282623);
                pipe.Box(box+Z*.126f,V(.364f,.488f,.031f),0x97928a);
                Port.Notice(near,0,box+Z*.143f,X*.151f,Y*.146f);
                pipe.Rod(box-Y*.16f,V(box.X,.099f,.1f),.038f,0x625e56,9);
            }
            if(featured){
                var hatch=V(-4.627f,1.896f,.227f);
                pipe.Tube([V(hatch.X,4.3f,.113f),hatch,hatch-Y*1.681f,V(hatch.X,.12f,.428f)],.054f,0x736658,11);
                for(int j=0;j<12;j++){
                    var lug=V(-2.436f-4.831f*j,2.917f,.126f);
                    steel.Box(lug,V(.076f,.174f,.234f),0x605a51);
                    shield.Box(lug+Z*.166f,V(4.83f,.078f,.087f),0x90897c);
                }
                YardStair(main,near,anchor,p,a);
            }
            p.Built.Add(main,anchor);p.Near.Add(near,anchor);
        }
    }
}
