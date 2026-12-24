using Godot;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

public sealed partial class Streaming
{
    // Secondary traffic stays on the cross roads. Column phase remains in metres,
    // with an independent, constant platoon speed in each direction.
    sealed class Crossing
    {
        public Crossways.Link Route;
        public int Direction;
        public float Offset,Speed;
        public readonly List<(MeshInstance3D Car,Vehicle Type,float Start,int Level)> Platoon=[];
    }
    readonly List<Crossing> service=[];
    void LocalTraffic()
    {
        var motor=new Node3D{Name="Überlandverkehr"};
        root.AddChild(motor);
        foreach(var link in Land.Links.All){
            if(link.Rail)continue;
            for(int j=-1;j<=1;j+=2){
                var r=new Dice(link.S*6+j*81);
                Crossing travel=new(){Route=link,Direction=j,Speed=r.Range(15.91f,21.38f)/link.Run};
                float phase=r.Range(-75.63f,54);
                int[] allotment=[1,3,2,4,2,3,1,3,2,4,2,3];
                for(int i=0;i<allotment.Length;i++){
                    int key=r.Pick(3164507);
                    var kind=(Vehicle)r.Pick(r.Coin(.108f)?6:5);
                    float dx=phase+(i+r.Range(-.308f,.273f))*151.72f;
                    var m=Barn.Show(motor,new(kind,key,Transform3D.Identity));
                    m.VisibilityRangeEnd=978;
                    m.Visible=false;
                    travel.Platoon.Add((m,kind,dx,allotment[i]));
                }
                service.Add(travel);
            }
        }
    }
    void DriveLocal(float dt,float station,Atmosphere air,int density)
    {
        const float total=151.72f*12;
        foreach(var run in service){
            var road=run.Route;
            float diff=Abs(Route.Diff(station,road.S));
            run.Offset=Wrap(run.Offset+run.Direction*dt*run.Speed*(1-air.Wet*.09f-air.Snow*.18f),total);
            foreach(var (obj,kind,start,level) in run.Platoon){
                float x=Wrap(start+run.Offset+total*.5f,total)-total*.5f;
                bool display=level<=density&&diff<1375;
                if(display){
                    var dir=road.Forward(x)*run.Direction;
                    var pose=Frame(dir,Y);
                    float offset=Lerp((road.Width(x)-1.12f)*.49f,1.944f,S(66,200,Abs(x)));
                    var place=road.Point(x)+pose.X*offset+Y*.018f;
                    obj.Transform=new(pose,place);
                    MotorPool.Motion(obj,-x*run.Direction*road.Run/Fleet.Size(kind).Radius,0,0,air.AutoLights?1:0);
                }
                if(obj.Visible!=display)obj.Visible=display;
            }
        }
    }
}
