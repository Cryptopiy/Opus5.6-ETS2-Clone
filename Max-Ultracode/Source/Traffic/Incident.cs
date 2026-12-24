using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.Glare;
namespace Kammweg;

public sealed partial class Closure
{
    readonly Route route;
    readonly Materials mats;
    readonly Node3D root;
    readonly MeshInstance3D[] units=new MeshInstance3D[Cars.Length];
    readonly List<(OmniLight3D bulb,int channel,float energy)> lights=new();
    internal bool IsVisible=>root.Visible;
    internal System.ReadOnlySpan<(OmniLight3D bulb,int channel,float energy)> Beacons=>System.Runtime.InteropServices.CollectionsMarshal.AsSpan(lights);
    readonly Model road=new(),optic=new();
    readonly ShaderMaterial glow;
    readonly Surface glare;
    const uint Blue=0x2698ff,Gold=0xffac20;
    public Closure(Node3D world,Materials library,Route path,MotorPool pool)
    {
        route=path;mats=library;
        glow=mats.ShaderMat("glare");
        glare=optic["glare"];
        root=new Node3D{Name="A82",Visible=false};world.AddChild(root);
        mats.Emit("priorityL",15.6f);mats.Emit("priorityR",14.75f);mats.Emit("warning",8.65f);
        for(int i=0;i<Cars.Length;i++){
            var c=Cars[i];var pose=Site(c.S,c.Offset,c.Turn);
            var obj=pool.Show(root,new(c.Kind,i+1,pose),0);
            units[i]=obj;
            MotorPool.Seat(obj,route.Seat(pose,c.S,c.Kind));
            if(c.Kind==Vehicle.Police)Lightbar(pose);
        }
        for(int i=-127;i<=51;i+=5){
            float s=Route.Incident+i;
            float offset=Lerp(2.11f,-1.481f,Sat((i+127)/65f))+S(31,56,i)*2.836f;
            Cone(Site(s,offset,Hash(i)*PI),i%10==-7||i%15==3);
        }
        for(int i=-60;i<=38;i+=12)Cone(Site(Route.Incident+i,3.546f,Hash(i)),false);
        Arrow(Site(Route.Incident-73,.89f,0));
        Tripod(Site(Route.Incident-6,3.184f,-.21f));
        Tripod(Site(Route.Incident+10,3.132f,.04f),true);
        BrokenGlass();
        Officers();
        road.Put(root,mats,"Emergency",default,64);
        var sparks=optic.Put(root,mats,"BeaconSpill",default,64);
        sparks.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;sparks.ExtraCullMargin=2f;
    }
    Transform3D Site(float s,float side,float yaw){
        var q=route.Sample(s);
        return new(q.Basis*RY(yaw),q.P(q.Lane+side,-.021f));
    }
    void Lamp(Vector3 point,int k,float radius,float energy,uint col)
    {
        var bulb=new OmniLight3D{Name="Blink",Position=point,LightColor=C(col),OmniRange=radius,
            OmniAttenuation=1.27f,LightEnergy=energy,LightSpecular=1.45f,
            LightVolumetricFogEnergy=.36f,ShadowEnabled=false};
        root.AddChild(bulb);lights.Add((bulb,k,energy));
    }
    void Cone(Transform3D t,bool lamp)
    {
        Pylon(road,t);
        var b=t.Basis;var basep=t.Origin;
        if(lamp){
            var obj=basep+b.Y*.768f;
            road["enamel"].Rod(obj-b.Y*.083f,obj,.056f,0x6a6251,8);
            road["warning"].Ellipsoid(obj,V(.058f,.066f,.058f),Gold,10,6);
            Sprite(glare,obj,Z,.419f,Gold,3);
        }
    }
    internal static void Pylon(Model road,Transform3D t)
    {
        var b=t.Basis;
        var basep=t.Origin;
        road["rubber"].Box(t*V(0,.026f,0),V(.415f,.072f,.419f),0x212327,b);
        for(int j=0;j<5;j++){
            float y=.052f+.129f*j;
            float r=.172f-.027f*j;
            road[j%2==0?"enamel":"reflector"].Rod(basep+b.Y*y,basep+b.Y*(y+.131f),r,j%2==0?0xe4511fu:0xe9e9dcu,13,false,r-.027f);
        }
        road["black"].Disk(basep+b.Y*.697f,b.Y,.037f,0x302320,10);
    }
    void Tripod(Transform3D tx,bool back=false)
    {
        var b=tx.Basis*RY(back?PI:0);
        Vector3 Pos(float x,float y,float z)=>tx.Origin+b*V(x,y,z);
        var metal=road["galva"];var dark=road["poly"];
        metal.Rod(Pos(0,.14f,0),Pos(0,3.643f,0),.032f,0xb7b6ac,9,true,.022f);
        for(int k=0;k<3;k++){
            var baseP=Pos(Cos(k*Tau/3)*.51f,.048f,Sin(k*Tau/3)*.51f);
            dark.Rod(baseP,Pos(0,.715f,0),.031f,0x353837,7);
            dark.Box(baseP,V(.1f,.07f,.1f),0x212120,b);
        }
        road["enamel"].Box(Pos(.02f,.293f,-.12f),V(.42f,.38f,.294f),0xe57d27,b);
        var body=b*RY(.45f)*RX(-.444f);
        dark.Round(Pos(0,3.61f,0),V(.598f,.309f,.123f),.044f,0x222424,2,body);
        var light=Pos(0,3.61f,0)-body.Z*.078f;
        road["street_lamp"].Box(light,V(.487f,.211f,.023f),0xfff9ea,body);
        Sprite(glare,light,-body.Z,.516f,0xfffaeb,-1);
        var lamp=new SpotLight3D{Name="Flood",Position=light-body.Z*.15f,Basis=body,
            SpotRange=22,SpotAngle=49,SpotAttenuation=1.44f,SpotAngleAttenuation=1.026f,
            LightColor=C(0xfff7ea),LightSpecular=.65f,LightEnergy=7.6f,LightVolumetricFogEnergy=.283f,
            ShadowEnabled=false};
        root.AddChild(lamp);
    }
    void Lightbar(Transform3D tx)
    {
        float height=Fleet.Size(Vehicle.Police).Height;
        for(int sign=-1;sign<=1;sign+=2){
            int id=sign<0?1:2;
            var surface=road[sign<0?"priorityL":"priorityR"];
            for(int j=0;j<4;j++){
                var bulb=tx*V((.349f+j*.059f)*sign,height+.189f,-.072f);
                surface.Round(bulb,V(.048f,.07f,.296f),.021f,Blue,2,tx.Basis);
            }
            var part=tx*V(.434f*sign,height+.19f,-.074f);
            Sprite(glare,part,Z,1.396f,Blue,id);
            Lamp(part+tx.Basis.Y*.08f,id,10.825f,7.23f,0x1165ff);
            Vector3 head=tx*V(.286f*sign,.589f,-2.433f);
            surface.Box(head,V(.115f,.047f,.051f),Blue,tx.Basis);
            Sprite(glare,head,-tx.Basis.Z,.658f,Blue,id);
            Vector3 rear=tx*V(.463f*sign,.832f,2.428f);
            surface.Box(rear,V(.116f,.032f,.037f),Blue,tx.Basis);
            Sprite(glare,rear,tx.Basis.Z,.687f,Blue,id);
        }
    }
    void Arrow(Transform3D tx)
    {
        var b=tx.Basis;
        Model rig=new();
        var alloy=rig["galva"];var dark=rig["black"];
        alloy.Box(V(0,.507f,0),V(1.812f,.202f,2.067f),0x71777a);
        for(int i=-1;i<=1;i+=2){
            var c=V(i*.887f,.277f,0);
            rig["rubber"].Rod(c-X*.113f,c+X*.113f,.286f,0x222424,18);
            alloy.Rod(c-X*.13f,c+X*.13f,.181f,0x999e9e,14);
            alloy.Beam(c-Z*.91f,c-Z*2.087f,.089f,.078f,0x7d7e83);
            alloy.Box(V(i*.687f,1.873f,.566f),V(.104f,2.716f,.104f),0x707476);
            alloy.Beam(V(i*.69f,2.722f,.566f),V(i*.69f,.591f,-.761f),.082f,.081f,0x777a79);
            alloy.Beam(V(i*.861f,.564f,-.871f),V(0,.51f,-2.194f),.098f,.119f,0x9b9d97);
            rig["warning"].Box(V(i*.778f,.516f,1.037f),V(.182f,.113f,.038f),Gold);
        }
        dark.Box(V(0,2.426f,.74f),V(1.778f,1.698f,.229f),0x171a1a);
        dark.Box(V(0,1.063f,.811f),V(1.819f,.913f,.151f),0x232527);
        for(int j=0;j<3;j++)for(int i=-1;i<=1;i+=2){
            float y=.931f+j*.341f;
            rig["reflector"].Quad(V(0,y,.889f),V(.866f*i,y-.498f,.889f),V(.866f*i,y-.328f,.889f),V(0,y+.171f,.889f),0xde3924,Z);
            rig["reflector"].Quad(V(0,y+.171f,.889f),V(.866f*i,y-.328f,.889f),V(.866f*i,y-.159f,.889f),V(0,y+.343f,.889f),0xe2e1cd,Z);
        }
        void Diode(float x,float y){
            var p=V(x,2.417f+y,.862f);
            dark.Rod(p,p+Z*.069f,.09f,0x343233,14);
            rig["warning"].Rod(p+Z*.07f,p+Z*.089f,.063f,0xffac1a,14);
            Sprite(glare,tx*(p+Z*.091f),b.Z,.409f,0xffaa20,3);
        }
        for(int j=0;j<9;j++)Diode((j-4)*.154f,(j-4)*.154f);
        for(int j=1;j<=4;j++){Diode(-.616f+j*.152f,-.616f);Diode(-.616f,-.616f+j*.152f);}
        road.Add(rig,tx);
        Lamp(tx*V(.01f,2.345f,1.203f),3,9.76f,2.851f,Gold);
    }
    void BrokenGlass()
    {
        Dice r=new(14378);
        var t=Site(Route.Incident,.64f,0);
        for(int i=0;i<238;i++){
            var at=t*V(r.Range(-1.921f,2.478f),.034f,r.Range(-3.17f,3.29f));
            var b=t.Basis*RY(r.Next()*PI);
            var extent=r.Range(.009f,.102f);
            var a=at+b.X*extent;var c=at+b.Z*extent*.523f;
            road[i%4==0?"polished":"window"].FlatTri(at,a,c,r.Coin()?0x47535bu:0x9fa5a1u,Y);
        }
        for(int i=0;i<19;i++){
            var p=t*V(r.Range(-1.821f,2.633f),.043f,r.Range(-1.86f,1.97f));
            var frame=t.Basis*RY(r.Next()*PI)*RX(r.Next()*.37f);
            road["poly"].Box(p,V(r.Range(.077f,.389f),.058f,r.Range(.084f,.162f)),r.Coin()?0x293030u:0x773330u,frame);
        }
        for(int i=-1;i<=1;i+=2){
            for(int k=0;k<11;k++){
                float z=Route.Incident-28+k*1.944f;
                Vector3 A(float s){var q=route.Sample(s);float offset=q.Lane+.47f+i*.791f-.009f*(Route.Incident-s);return q.P(offset,.003f);}
                road["rubber"].Beam(A(z),A(z+1.98f),.151f,.002f,Tint(0x454240,r.Range(.88f,1.16f)),Y);
            }
        }
    }
    static float Burst(float t)
    {
        t=Wrap(t,.946f);
        return Max(Band(t,.013f,.097f,.012f),Band(t,.177f,.276f,.018f));
    }
    int dented;
    sealed class Spot(Transform3D place):ITrack{public Transform3D At(float c)=>place;}
    readonly record struct Hand(People.Body Man,Spot Place,Func<float,Transform3D,Motion> Act);
    readonly List<Hand> hands=new();
    // Полицейский у машины просит сбросить скорость, второй записывает показания, водитель объясняет, рабочий эвакуатора осматривает фургон
    void Officers()
    {
        var pad=new Model();pad["poly"].Round(default,V(.155f,.012f,.225f),.005f,0x1b1d20,2);pad["cloth"].Box(Y*.0075f,V(.142f,.003f,.206f),0xe9e6da);
        for(int i=0;i<7;i++)pad["black"].Box(V(-.008f,.0094f,-.074f+i*.021f),V(.104f-.02f*(i%3),.0006f,.0022f),0x4d5058);
        pad["steel"].Box(V(0,.012f,-.098f),V(.058f,.008f,.018f),0x9fa3a6);
        var stick=new Model();stick["poly"].Rod(default,-Z*.13f,.014f,0x202225,12);stick["warning"].Rod(-Z*.13f,-Z*.41f,.017f,0xff5a2a,14,true,.013f);
        People.Body Man(float s,float side,float yaw,People.Figure who,Func<float,Transform3D,Motion> act){
            var man=People.Add(root,mats,who,190,"Einsatz");var place=Site(s,side,yaw);place.Basis*=Basis.FromScale(V(who.Size,who.Size,who.Size));
            var patch=new Model();patch["contact_foot"].Rect(Y*.020f,X*.86f,-Z*.94f,White,Y);var shade=patch.Put(man.Root,mats,"Standing");shade.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;shade.VisibilityRangeEnd=70;
            hands.Add(new(man,new Spot(place),act));return man;
        }
        // Сигнал жезлом: опустить ладонь вниз, медленно
        var guard=Man(Route.Incident-46.5f,-.62f,PI-.10f,People.Officer(0),(t,at)=>{
            float beat=Sin(t*3.4f),pass=S(-.5f,.2f,Sin(t*.37f));
            return new Motion{Time=t,Right=Hold.Point,RightAt=V(.50f+.05f*pass,1.24f+.13f*beat*pass-.18f*(1-pass),-.30f-.06f*pass),Look=People.Truck.DistanceTo(at.Origin)<60?People.Truck:at*V(.8f,1.5f,-20),Curl=.5f};
        });
        guard.Hang(stick.Put(guard.Root,mats,"Stab"),true,V(.0f,-.088f,-.030f),RX(-1.35f));
        var driver=Site(Route.Incident+13.9f,2.70f,.42f);var officer=Site(Route.Incident+15.2f,2.56f,PI+.32f);
        var clerk=Man(Route.Incident+15.2f,2.56f,PI+.32f,People.Officer(1),(t,at)=>{
            float write=S(-.2f,.3f,Sin(t*.41f));
            return new Motion{Time=t,Listen=.6f,Left=Hold.Point,LeftAt=V(-.125f,1.085f,-.255f),Right=Hold.Point,RightAt=V(.105f+.012f*Sin(t*5.3f)*write,1.130f+.10f*(1-write)*0+.006f*Sin(t*7.1f)*write,-.270f),
                Look=write>.5f?at*V(-.04f,1.02f,-.44f):driver.Origin+Y*1.62f,Curl=.55f};
        });
        clerk.Hang(pad.Put(clerk.Root,mats,"Protokoll"),false,V(.055f,-.105f,-.020f),RY(.1f)*RX(-.95f)*RZ(-.35f));
        Man(Route.Incident+13.9f,2.70f,.42f,People.Folk[7]with{Seed=6.1f},(t,at)=>new Motion{Time=t,Talk=.75f+.25f*Sin(t*.5f),Look=Sin(t*.29f)>.35f?Site(Route.Incident-2,.48f,0).Origin+Y:officer.Origin+Y*1.7f});
        Man(Route.Incident+6.4f,-.52f,1.18f,People.Docker(1)with{Seed=4.4f},(t,at)=>new Motion{Time=t,Lean=.10f+.05f*Sin(t*.33f),Left=Hold.Pocket,Look=at*V(.4f*Sin(t*.4f),1.05f,-3)});
    }
    public void Tick(float s,Atmosphere air,bool active)
    {
        root.Visible=active&&Abs(s-Route.Incident)<1138;
        if(!root.Visible)return;
        float t=air.Clock;
        bool close=Abs(s-Route.Incident)<215;
        foreach(var h in hands){
            if(h.Man.Root.Visible!=close)h.Man.Root.Visible=close;
            if(!close)continue;
            var at=h.Place.At(0);var m=h.Act(t,at);m.Track=h.Place;m.Still=true;h.Man.Pose(m,at);
        }
        float left=Burst(t),right=Burst(t+.472f),gold=.095f+.905f*Band(Wrap(t,.87f),.038f,.488f,.051f);
        mats.Lights("priorityL",left+.044f);mats.Lights("priorityR",right+.044f);mats.Lights("warning",gold);
        glow.SetShaderParameter(Word.Of("strobes"),V(left,right,gold));
        float cutoff=S(351,192,Abs(s-Route.Incident));
        foreach(var (bulb,c,energy) in lights){
            float a=(c==1?left:c==2?right:gold)*cutoff;
            bulb.Visible=a>.001f;bulb.LightEnergy=energy*a;
        }
        if(dented!=Marks){dented=Marks;for(int i=0;i<Cars.Length;i++)MotorPool.Bump(units[i],Dents[i]);}
        for(int i=0;i<Cars.Length;i++)MotorPool.Motion(units[i],0,0,Wrap(t+.041f*i,.916f)<.46f?2:0,
            air.AutoLights&&i!=1?.798f:0);
    }
}
