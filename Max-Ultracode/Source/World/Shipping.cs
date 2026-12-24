using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
using System.Collections.Generic;
namespace Kammweg;

public sealed partial class Shipping
{
    static readonly int[] Berths=[13028,13335,13524,13817,14604,14879,15134,15419];
    static readonly int[] Bays=[-2,1];
    static readonly float[] Yards=[-18.7f,-12.1f];
    static readonly float[] Holds=[20.3f,15.2f];
    const float Freeboard=7.15f,Keel=17.75f;
    const float BayLength=12.78f;
    internal static bool Handling(float s)
    {
        foreach(int b in Berths)foreach(int j in Bays)
            if(Abs(s-(b+j*BayLength))<18.6f)return true;
        return false;
    }
    readonly List<(Node3D arm,Node3D carriage,Node3D lift,Node3D line,Node3D crate,int bay,int berth,float phase)> hoists=[];
    readonly List<(Node3D rig,int at)> fleet=[];
    readonly Node3D root;
    readonly MeshInstance3D sail;
    readonly BowWave wash;
    readonly Route route;
    readonly Materials mats;
    readonly Instances models;
    readonly Mesh hull,promenade,baseFrame,catwalk,trolley,block,cable,workgear;
    readonly List<(People.Body Man,Node3D Cab)> pilots=new();
    float clock;
    internal float Phase {get;set;}=-1;
    internal float Pace {get;set;}=1;
    static (float X,float Y,float Roll) Hook(int j,float u,float rise){
        float x=Lerp(Holds[j],Yards[j],S(.237f,.686f,u));
        float pickup=Freeboard+.28f+Port.Height*4-3.842f+rise;
        float putdown=Port.Height*3;
        float h=Lerp(pickup,22.58f,S(.044f,.225f,u));
        h=Lerp(h,putdown,S(.7f,.973f,u));
        float roll=.017f*Sin(29*u)*S(.21f,.31f,u)*S(.8f,.67f,u);
        return (x,h,roll);
    }
    bool active;
    public Shipping(Node3D owner,Route way,Materials library,Instances entities)
    {
        root=new Node3D{Name="Nordhafen",Visible=false};owner.AddChild(root);
        route=way;mats=library;models=entities;
        hull=Feeder().Bake(mats,"Nordgate");
        promenade=UpperWorks().Bake(mats,"Accommodation");
        baseFrame=Gantry(false).Bake(mats,"Panamax");
        catwalk=Gantry(true).Bake(mats,"Service");
        workgear=RailDrive().Bake(mats,"Drehgestell");
        trolley=Carriage().Bake(mats,"Transfer");
        block=Spreader().Bake(mats,"Twistlocks");
        cable=Hoist().Bake(mats,"Falls");
        OuterYard();
        Jetty();
        for(int i=0;i<Berths.Length;i++){
            int b=Berths[i];
            var q=route.Sample(b);
            var side=q.P(Quay(b)+Keel);
            Node3D unit=Vessel(Flat(side),q.Basis*RY(PI),b);
            fleet.Add((unit,b));
            for(int j=0;j<2;j++)Crane(b,j);
        }
        var channel=Channel.Freight.Pose(0);
        sail=Vessel(channel.Origin,channel.Basis,19445);
        wash=new(root,mats,Channel.Freight,172,28.4f,264,"kelvin");
    }
    MeshInstance3D Node(Node3D p,Mesh mesh,string name,float range=2650)
    {
        var node=new MeshInstance3D{Name=name,Mesh=mesh,VisibilityRangeEnd=range};
        p.AddChild(node);return node;
    }
    internal static void MarkUnits(ApronShadow pad)
    {
        foreach(int b in Berths)for(int j=0;j<Bays.Length;j++){
            float s=b+BayLength*Bays[j];
            float edge=Quay(b);
            pad.Pad(edge+Yards[j],s,Port.Width,Port.Length,Port.Height*2);
            foreach(float x in new[]{edge-3.21f,edge-27.21f})
                foreach(float d in new[]{-RailZ,RailZ})pad.Pad(x,s+d,1.95f,6.17f,9);
        }
    }
    void Crane(int b,int j)
    {
        var q=route.Sample(b);
        var site=q.T(Quay(b),.042f);
        site=site.TranslatedLocal(-Z*Bays[j]*BayLength);
        var arm=Node(root,baseFrame,"Kran"+b+"_"+j);
        arm.Transform=site;
        Node(arm,catwalk,"Gangway",671);
        Node(arm,workgear,"Drive",258);
        var slide=Node(arm,trolley,"Cab");
        pilots.Add((People.Add(slide,mats,People.Craneman(b/7+j),128,"Kranführer"),slide));
        var spread=Node(slide,block,"Frame",1622);
        var ropes=Node(slide,cable,"Wire",1370);
        Model freight=Port.Box(false,false,Port.Colours[(b*27+j*7)%Port.Colours.Length]);
        freight.Add(Port.Box(false,true),default(Vector3));
        var container=freight.Put(spread,mats,"Unit",-Y*Port.Height);
        // The intermediate landing stack is two boxes high. The third slot is the carried box.
        Scatter wait=new();
        for(int l=0;l<2;l++)Port.Drop(wait,new(Basis.Identity,V(Yards[j],Port.Height*l,0)),false,Port.Colours[(b+5*j+l*3)%Port.Colours.Length],true);
        models.Put(arm,wait);
        hoists.Add((arm,slide,spread,ropes,container,j,b,(j*.467f+.73f*Hash(b))%1));
        foreach(float z in new[]{-4.58f,4.58f}){
            var p=site*V(-26.82f,10,z);
            var w=site*V(-2.81f,11.06f,z);
            // Lit pools at the landside legs and under the water-side rail.
            SceneLights.Add((b,p));SceneLights.Add((b,w));
            SceneLights.Add((b,site*V(-31.13f,31.22f,z*1.6f)));
        }
    }
    public readonly List<(float s,Vector3 pos)> SceneLights=[];
    MeshInstance3D Vessel(Vector3 position,Basis frame,int seed)
    {
        var ship=Node(root,hull,"Mare"+seed,3120);
        ship.Transform=new Transform3D(frame,position);
        int no=System.Array.IndexOf(Berths,seed)+2;
        uint[] paints=[0x23505b,0x243b51,0x785044,0x285863,0x4d5651,0x344c61,0x265059,0x8b3c2d,0x3e4641,0x2a4357];
        var pigment=C(paints[no]).SrgbToLinear();
        ship.SetInstanceShaderParameter(Word.Of("register_colour"),new Vector4(pigment.R,pigment.G,pigment.B,.46f+.47f*Hash(seed)));
        var label=new Model();
        Nautical.Identity(label,no,V(0,5.26f,84.82f),X*11.68f,Y*3.51f+Z*2.08f);
        label.Put(ship,mats,"Register").VisibilityRangeEnd=1150;
        Node(ship,promenade,"Lookout",1350);
        Scatter boxes=new();
        Dice r=new(709*seed);
        for(int j=-4;j<=3;j++){
            int max= j==-4?2:j==-3||j==3?3:4;
            int common=r.Pick(2)+3;
            for(int i=-max;i<=max;i++){
                float h=System.Math.Min(5,common+r.Pick(3)-1);
                if((j==Bays[0]&&i==-1)||(j==Bays[1]&&i==1))h=3;
                for(int k=0;k<h;k++){
                    var t=V(i*2.55f,Freeboard+.28f+Port.Height*k,BayLength*j);
                    boxes.Place("ship40",t,default,Port.Colours[r.Pick(Port.Colours.Length)]);
                }
            }
        }
        models.Put(ship,boxes);
        return ship;
    }
    /// <summary>Кабина i-го крана в мире, для съёмки крановщика.</summary>
    internal Transform3D CabAt(int i)=>pilots[i%pilots.Count].Cab.GlobalTransform*new Transform3D(Basis.Identity,Booth);
    public void Tick(float dt,float station)
    {
        if(station<9980||station>18100){if(active)root.Visible=active=false;return;}
        root.Visible=active=true;
        clock+=dt;
        Swell();
        TowMotion(clock,station);
        for(int i=0;i<pilots.Count;i++)
            if(Abs(hoists[i].berth-station)<166)
            {
                // Смотрит на груз под ногами и на ячейку, куда его ставит
                var (man,cab)=pilots[i];var seat=new Transform3D(Basis.Identity,Booth+V(.02f,-1.207f,.213f));var all=cab.GlobalTransform*seat;
                float far=S(-.3f,.5f,Sin(clock*.23f+i*2.1f));
                man.Pose(new Motion{Time=clock+i*5,Lean=.13f+.05f*Sin(clock*.19f+i),Look=all*V(-1.2f+2.6f*far,-7,-4.5f-3*far)},seat,all);
            }
        foreach(var (ship,b) in fleet){
            bool near=Abs(station-b)<2810;
            ship.Visible=near;
            if(near){
                var p=ship.Position;
                ship.Position=V(p.X,Sin(clock*.47f+b)*.085f,p.Z);
            }
        }
        var approach=Channel.Freight.Pose(clock);
        sail.Transform=approach.TranslatedLocal(Y*(.146f*Sin(clock*.73f)));
        wash.Update(approach,clock);
        foreach(var (arm,carriage,lift,line,box,j,b,shift) in hoists){
            arm.Visible=Abs(station-b)<2590;
            if(!arm.Visible)continue;
            float age=Wrap(shift+clock*Pace*(.0124f+Hash(b*23+j)*.0053f),1);
            float u=Phase>=0?Phase:1-Abs(age*2-1);
            var (x,h,roll)=Hook(j,u,.085f*Sin(clock*.47f+b));
            carriage.Position=X*x;
            lift.Position=Y*h;
            line.Position=Y*(h+WireStart);
            line.Scale=V(1,WireEnd-(h+WireStart),1);
            lift.Rotation=Z*roll;
        }
    }
}
