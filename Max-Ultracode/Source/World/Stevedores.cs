using Godot;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

public sealed partial class Streaming
{
    readonly record struct LiftLine(float At, float Out, float Phase,Node3D Floor,MeshInstance3D Machine,
        MeshInstance3D Truckage,People.Body Seat,MeshInstance3D Slide,Node3D Shade,Node3D[] Hubs);
    /// <summary>Обход вдоль линии разметки, рядом может идти напарник.</summary>
    sealed class Beat(Transform3D place,float length,float stride,float speed,float size,float rest,float offset,int hand):Stretch(length,stride,speed,rest,offset)
    {
        readonly float half=length*.5f;
        public override Transform3D At(float c)
        {
            var m=Along(c);float z=(half-m.D)*m.Dir;
            return place*new Transform3D((m.Dir>0?Basis.Identity:RY(PI))*RY(PI*m.T*hand)*Basis.FromScale(Vector3.One*size),Z*z+X*(.34f*hand*(m.Dir>0?m.T:1-m.T)));
        }
    }
    readonly record struct Foreman(People.Body Person,Beat Path,float At,bool Tablet);
    readonly List<LiftLine> hoists=new();
    readonly List<Foreman> wharfWatch=new();
    static readonly StringName StepUniform=new("gait");
    void LoadCrews()
    {
        var zone=new Node3D{Name="Stevedoring"};
        root.AddChild(zone);
        var truck=Port.LiftTruck().Bake(mats,"Diesel forklift");
        var mast=Port.Masts().Bake(mats,"Mast");
        var wheel=Port.LiftTyre().Bake(mats,"Cushion tyre");
        var cargo=Port.Packed(true).Bake(mats,"Stacked crates");
        var slide=Port.Carriage().Bake(mats,"Carriage");
        if(!mats.Has("lcd_slab"))mats.Emit("lcd_slab",.55f,1f,.6f);
        var patch=new Model();
        patch["contact_foot"].Rect(Y*.018f,X*.86f,-Z*.94f,White,Y);
        var shoe=patch.Bake(mats,"Worker");
        var shadow=new Model();
        shadow["fleetAO"].Rect(Y*.012f,X*1.53f,-Z*1.751f,0xebebeb,Y);
        var smudge=shadow.Bake(mats,"Load cast");
        MeshInstance3D Prop(Node3D parent,Mesh item,Vector3 position=default,float span=227){
            MeshInstance3D obj=new(){Mesh=item,Position=position,VisibilityRangeEnd=span,ExtraCullMargin=.78f};
            parent.AddChild(obj);return obj;
        }
        foreach(var (site,lateral,yaw) in HandlingSites){
            var man=People.Add(zone,mats,People.Seated(site/2),121,"Driver");
            var place=route.Sample(site).T(lateral,.044f,yaw)*new Transform3D(Basis.Identity,Port.DriverChair);
            man.Pose(new Motion{Time=site},place);
        }
        foreach(var (s,start,reach) in forkliftRoutes){
            int id=hoists.Count;
            var floor=new Node3D{Name="Bay"+(int)s,Transform=start,Visible=false};
            zone.AddChild(floor);
            var machine=Prop(floor,truck);
            machine.Basis=RY(PI);
            var seat=People.Add(machine,mats,People.Seated(id*2+1),168,"Driver");
            var assembly=Prop(machine,mast);
            var forks=Prop(assembly,slide);
            var load=Prop(floor,cargo);
            var ground=Prop(floor,smudge);
            ground.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            Node3D[] wheels=new Node3D[4];
            for(int j=0;j<4;j++){
                bool rear=j>=2;
                float radius=rear?.294f:.35f;
                wheels[j]=Prop(machine,wheel,V(j%2==0?.512f:-.512f,radius,rear?.813f:-.78f));
            }
            float phase=Abs(s-13716)<11?.248f:Hash((int)s+912);
            hoists.Add(new(s,reach,phase,floor,machine,load,seat,forks,ground,wheels));
        }
        // Короткие обходы вдоль линии безопасности
        var slab=new Model();slab["poly"].Round(default,V(.182f,.011f,.252f),.006f,0x15171a,3);slab["lcd_slab"].Rect(Y*.0062f,X*.158f,-Z*.222f,White,Y);slab["rubber"].Round(-Y*.001f,V(.196f,.013f,.266f),.007f,0x24272b,2);
        void OnDuty(float s,float x,float range,int id,int dir=1,bool tablet=false){
            var place=route.Sample(s).T(x,.047f);
            var f=People.Docker(id);var man=People.Add(zone,mats,f,186,"Worker");man.Root.Visible=false;
            Prop(man.Root,shoe,default,74).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            float k=man.Cloth.K*f.Size,speed=1.12f+.16f*Hash((int)s+77);
            wharfWatch.Add(new(man,new Beat(place,range*2,1.36f*k,speed,f.Size,6+9*Hash((int)s+5),Hash((int)s+738)*52,dir),s,tablet));
            if(tablet)man.Hang(slab.Put(man.Root,mats,"Tablet"),false,V(.075f,-.115f,-.030f),RY(.05f)*RX(-.85f)*RZ(-.42f));
        }
        OnDuty(12962,-9.41f,4.6f,2);
        OnDuty(13028,-9.18f,9.3f,1,1,true);
        OnDuty(13106,-19.63f,4.37f,0,-1);
        OnDuty(13277,-11.72f,6.14f,2);
        OnDuty(13463,-15.31f,8.36f,0);
        OnDuty(13657,-8.841f,6.392f,1,-1,true);
        OnDuty(13660,-17.463f,5.398f,3);
        OnDuty(13657,-19.473f,6.118f,2,-1);
        OnDuty(13686,-8.622f,5.193f,1);
        OnDuty(13705,-8.419f,4.816f,0,-1);
        OnDuty(13726,-8.365f,5.302f,2);
        OnDuty(13759,-8.418f,9.44f,0);
        OnDuty(13792,-8.82f,5.46f,1,-1);
        OnDuty(13823,-10.51f,5.1f,2);
        OnDuty(14458,11.31f,4.5f,1);
        OnDuty(14850,-9.225f,5.1f,3,1,true);
        OnDuty(14899,-9.481f,8.6f,0,-1);
        OnDuty(15111,-17.797f,4.76f,2);
        OnDuty(15604,10.096f,4.69f,1);
    }
    void Loading(float time,float station)
    {
        if(station<12230||station>16240){
            foreach(var job in hoists)if(job.Floor.Visible)job.Floor.Visible=false;
            foreach(var op in wharfWatch)if(op.Person.Root.Visible)op.Person.Root.Visible=false;
            return;
        }
        foreach(var job in hoists){
            bool active=Abs(station-job.At)<271;
            if(active!=job.Floor.Visible)job.Floor.Visible=active;
            if(!active)continue;
            // Deliver the load, set down, clear both forks, pause and then retrieve it.
            float t=Wrap(time/31.8f+job.Phase,1);
            float run=S(.052f,.312f,t)-S(.763f,.974f,t);
            float back=S(.392f,.475f,t)-S(.546f,.643f,t);
            float load=Lerp(-7.23f,job.Out,run),axle=load-back*2.39f;
            float lift=.041f+(.14f+.61f*S(.19f,.32f,t))*S(.003f,.05f,t)*(1-S(.321f,.383f,t))+
                         (.143f+.61f*(1-S(.75f,.86f,t)))*S(.69f,.741f,t)*(1-S(.971f,1,t));
            float height=lift-.041f;
            job.Machine.Position=Z*axle;
            job.Slide.Position=Y*height;
            job.Truckage.Position=Z*(load+2.023f)+Y*height;
            job.Shade.Position=Z*(load+2.023f);
            var chair=new Transform3D(Basis.Identity,V(0,.222f,.012f));job.Seat.Pose(new Motion{Time=time+job.At},chair,job.Truckage.GlobalTransform*chair);
            for(int j=0;j<4;j++){
                var radius=j>=2?.294f:.35f;
                job.Hubs[j].Basis=RX(-axle/radius)*Basis.FromScale(Vector3.One*(radius/.35f));
            }
        }
        foreach(var op in wharfWatch){
            float d=Abs(station-op.At);
            if((d<201)!=op.Person.Root.Visible)op.Person.Root.Visible=d<201;
            if(d>=201)continue;
            float c=op.Path.Cycle(time);var place=op.Path.At(c);
            op.Person.Pose(new Motion{Track=op.Path,Cycle=c,Time=time+op.At,Left=op.Tablet?Hold.Point:Hold.Free,LeftAt=V(-.150f,1.060f,-.215f),
                Look=place.Origin.DistanceTo(People.Truck)<22&&Hash((int)op.At)>.35f?People.Truck:op.Tablet&&Sin(time*.45f+op.At)>-.1f?place*V(-.05f,1.05f,-.42f):null},place);
        }
    }
}
