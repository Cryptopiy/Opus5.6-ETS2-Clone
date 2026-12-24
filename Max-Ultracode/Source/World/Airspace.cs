using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>Coastal gulls, hunting raptors and swifts over fields. Motion follows
/// fixed local flight paths independent of observer position and direction.</summary>
public sealed partial class Airspace
{
    readonly struct Path
    {
        public readonly Vector3 O,A,B;
        public readonly float Rate,Initial,Sway,Size,Flex,Seed;
        public readonly Species Kind;
        public Path(Species kind,Vector3 centre,Vector3 ex,Vector3 ez,float speed,float t,float radius,ref Dice r)
        {
            Kind=kind;O=centre;A=ex;B=ez;Rate=speed;
            Initial=t;Sway=r.Range(.5f,3.8f);Size=radius;Flex=r.Next();Seed=r.Next();
        }
        public Transform3D Pose(float seconds)
        {
            float a=seconds*Rate+Initial;
            float b=seconds*.731f+Seed*Tau;
            float c=b*.56f+a*.46f;
            Vector3 p=O+A*Sin(a)+B*Cos(a)+Y*(Sin(b)*Sway+.526f*Cos(c));
            float climb=Sway*.731f*Cos(b)-.526f*(.409f+Rate*.46f)*Sin(c);
            var v=(A*Cos(a)-B*Sin(a))*Rate+Y*climb;
            var acceleration=(-A*Sin(a)-B*Cos(a))*Rate*Rate;
            float roll=-Atan(.102f*acceleration.Dot(Flat(v).Normalized().Cross(Y)))+.042f*Sin(c);
            var angles=Frame(v.Normalized(),Y)*RZ(roll);
            return new Transform3D(angles.Scaled(Vector3.One*Size),p);
        }
    }
    readonly List<Path> birds=new();
    readonly MultiMesh[] flights=new MultiMesh[3];
    readonly int[] filled=new int[3];
    readonly Node3D root;
    public Airspace(Node3D owner,Route route,Materials mats)
    {
        root=new Node3D{Name="SkyTraffic"};owner.AddChild(root);
        mats.Custom("plumage","plumage").SetShaderParameter(Word.Of("noise_tex"),mats.Tex("noise.png"));
        for(int j=0;j<3;j++){
            Species kind=(Species)j;
            var v=flights[j]=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
                UseCustomData=true,Mesh=Bird(kind).Bake(mats,"Wings"+j),InstanceCount=80,VisibleInstanceCount=0};
            var node=new MultiMeshInstance3D{Name=kind.ToString(),Multimesh=v,CastShadow=j==2?Shadow.Off:Shadow.On,ExtraCullMargin=2};
            root.AddChild(node);
        }
        var dice=new Dice(835661);
        void Flock(Species kind,int count,float s,float side,float height,float width,float depth,float speed,float turn=0)
        {
            var q=route.Sample(s);
            var u=Flat(q.R).Normalized().Rotated(Y,turn);
            var w=Flat(q.F).Normalized().Rotated(Y,turn);
            int d=dice.Sign();
            float pace=speed/width;
            var p=q.P(side,height);
            Vector3 centre=p-w*depth;
            bool small=kind==Species.Swift;
            for(int j=0;j<count;j++){
                float bias=j==0?0:dice.Range(-1,1);
                Vector3 flock=centre+u*(bias*(small?4:9))+w*(dice.Range(-1,1)*(small?5:12))+Y*dice.Range(-3.1f,3.2f);
                float yscale=dice.Range(.86f,1.08f);
                float scale=kind switch{Species.Swift=>.336f,Species.Kite=>1.131f,_=>1.013f};
                float delay=small?.43f:.837f;
                birds.Add(new(kind,flock,u*(width*d*dice.Range(.904f,1.055f)),w*depth*yscale,
                    pace*dice.Range(.954f,1.016f),-delay*bias,scale*dice.Range(.891f,1.128f),ref dice));
            }
        }
        Flock(Species.Kite,2,1217,-14,28,63,45,9.84f,.23f);
        Flock(Species.Gull,7,7824,3.8f,13.2f,37.5f,33,8.36f,.34f);
        Flock(Species.Gull,4,9142,-86,14,54,45,9.73f,.11f);
        Flock(Species.Gull,8,10581,115,3.98f,67,48,11,.85f);
        Flock(Species.Gull,7,13819,19.5f,24,41,49,9.21f,.08f);
        Flock(Species.Gull,12,14619,163,12.7f,75,93,13.43f,.946f);
        Flock(Species.Kite,2,16812,17,28,59,48,11.38f);
        Flock(Species.Swift,10,25303,37,19.6f,45,15,12.8f,.03f);
        Flock(Species.Gull,5,7796,16.1f,9.7f,25.9f,25.2f,8.69f,-.21f);
        Flock(Species.Gull,4,12616,10.8f,9.52f,30.3f,56,9.26f,.17f);
        Flock(Species.Gull,6,11529,3.6f,11.44f,27.5f,58,8.11f,-.35f);
        for(int s=271;s<30000;s+=519+dice.Pick(657)){
            var q=route.Sample(s);
            if(Route.Depth(Route.Tunnels,s)>-150)continue;
            if(q.Area==Region.Fjord||q.Area==Region.Harbour)
                Flock(Species.Gull,4+dice.Pick(8),s,dice.Range(121,264),dice.Range(19,43),68,52,dice.Range(9,13),dice.Next());
            else if(q.Area==Region.Alps)
                Flock(Species.Kite,1+dice.Pick(2),s,-41,85,54,37,8.7f,dice.Next());
            else if(dice.Coin(.67f))
                Flock(Species.Swift,6+dice.Pick(9),s,dice.Range(-63,103),dice.Range(19,32),52,38,12.1f,dice.Next());
            else Flock(Species.Kite,2,s,42*dice.Sign(),33,53,64,9.26f,dice.Next());
        }
        Aircraft(mats,route);
    }
    public void Tick(Atmosphere air,Camera3D camera)
    {
        var eye=camera.GlobalPosition;
        Array.Clear(filled);
        if(air.Night<.89f&&air.Mode!=SkyMode.Thunder){
            foreach(var path in birds){
                if(path.O.DistanceSquaredTo(eye)>702*702)continue;
                int id=(int)path.Kind;
                var m=flights[id];
                int index=filled[id];
                if(index>=80)continue;
                var t=path.Pose(air.Clock);
                if(t.Origin.DistanceSquaredTo(eye)>570*570)continue;
                m.SetInstanceTransform(index,t);
                m.SetInstanceCustomData(index,new Color(path.Seed,path.Flex,0,1));
                filled[id]++;
            }
        }
        for(int i=0;i<filled.Length;i++)flights[i].VisibleInstanceCount=filled[i];
        Airlines(air);
    }
    public void Tally(Camera3D camera,Atmosphere air)
    {
        int count=0;float best=1e5f;Vector2 xy=default;
        for(int i=0;i<birds.Count;i++){
            Path p=birds[i];var point=p.Pose(air.Clock).Origin;
            if(!camera.IsPositionInFrustum(point)) continue;
            float d=point.DistanceTo(camera.Position);
            if(d>535)continue;
            count++;
            if(d<best){best=d;xy=camera.UnprojectPosition(point);}
        }
        GD.Print($"Flight {air.Clock:F2} s, {count} in view zone. Nearest {best:F1} m near {xy:F1}");
    }
    public void LookAtFlight(Camera3D camera,Atmosphere air,int id)
    {
        camera.CullMask=VehicleArt.WorldMask|VehicleArt.Lens;
        camera.Near=.055f;
        if(id>=100){ObserveJet(camera,id%100);return;}
        var body=birds[id].Pose(air.Clock);
        camera.Position=body*V(-1.591f,-.79f,-2.083f);
        camera.LookAt(body.Origin,Y);camera.Fov=24;
    }
}
