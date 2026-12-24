using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>Two offset sources per axle. A fine cloud and a curtain of larger beads have
/// separate trajectories. Feed a single multi-mesh for traffic, mirrors, and the player's rig.</summary>
public sealed class Spray
{
    const int Capacity=144;
    readonly float[] payload=new float[Capacity*16];
    readonly MultiMesh jets;
    readonly MultiMeshInstance3D clouds;
    readonly ShaderMaterial face;
    int count;
    float moisture;
    public Spray(Node3D owner,Materials mats)
    {
        face=mats.Custom("mist","mist");
        face.SetShaderParameter(Word.Of("noise_tex"),mats.Tex("noise.png"));
        face.RenderPriority=3;
        Model proto=new();var s=proto["mist"];Dice r=new(709067);
        for(int i=0;i<1000;i++){
            int side=(i%2)*2-1;
            var p=V(r.Next(),r.Next(),r.Next());
            var c=new Color(r.Next(),r.Next(),r.Next(),r.Next());
            int a=s.Count;
            for(int j=0;j<4;j++)s.Vert(p,Y,new(j==1||j==2?1:0,j<2?0:1),c,new(side,i<110?0:1));
            s.Grid(a,a+1,a+2,a+3);
        }
        var mesh=proto.Bake(mats,"TyreWake");
        mesh.CustomAabb=new Aabb(-6,-.18f,-1,12,4,19);
        jets=new MultiMesh{ TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,Mesh=mesh,
            InstanceCount=Capacity,VisibleInstanceCount=0 };
        clouds=new MultiMeshInstance3D{Name="AxleSpray",Multimesh=jets,CastShadow=Shadow.Off,Layers=64,Visible=false};
        owner.AddChild(clouds);
    }
    void Axle(Transform3D tx,float z,float x,float speed,float flow,float key,float power)
    {
        if(count>=Capacity||flow<.011f||speed<1.6f)return;
        var p=tx*V(0,.026f,z);
        var b=tx.Basis;
        int n=(count++)*16;
        payload[n]=b.X.X;payload[n+1]=b.Y.X;payload[n+2]=b.Z.X;payload[n+3]=p.X;
        payload[n+4]=b.X.Y;payload[n+5]=b.Y.Y;payload[n+6]=b.Z.Y;payload[n+7]=p.Y;
        payload[n+8]=b.X.Z;payload[n+9]=b.Y.Z;payload[n+10]=b.Z.Z;payload[n+11]=p.Z;
        payload[n+12]=x;payload[n+13]=speed;payload[n+14]=flow*moisture;payload[n+15]=key+power;
    }
    static float Dry(float s)=>1-S(-1.6f,19,Route.Depth(Route.Tunnels,s));
    public void Tick(Atmosphere air,Dynamics driver,Cabin interior,Motorcade traffic)
    {
        count=0;
        moisture=Max(S(.165f,.987f,air.Wet),.57f*air.Snow);
        if(moisture<=.004f||driver==null&&traffic==null){clouds.Visible=false;return;}
        bool lamps=driver!=null&&driver.EngineRunning&&
            (interior.Lights==0?air.AutoLights:interior.Lights>1);
        Vector3 p=lamps?driver.Pose*V(0,.75f,driver.Truck.Front):Vector3.Zero;
        var dir=lamps?-driver.Pose.Basis.Z:Vector3.Zero;
        face.SetShaderParameter(Word.Of("lamp"),p);face.SetShaderParameter(Word.Of("forward"),dir);
        if(driver!=null){
            float j=Dry(driver.S),v=driver.Velocity;
            var t=driver.Truck;
            Axle(driver.Pose,-t.Base,1.016f,v,j*.69f,0,.135f);
            if(t.Tandem)Axle(driver.Pose,-.67f,1.036f,v,j*.51f,0,.381f);
            Axle(driver.Pose,t.Tandem?.67f:0,1.036f,v,j*.92f,0,.241f);
            float wet=Dry(driver.TrailS);
            for(int k=0;k<3;k++){
                float flow=wet*(k==2?1.26f:k==0?.64f:.59f);
                Axle(driver.TrailerPose,driver.Bogie+(k-1)*1.325f,1.032f,v,flow,k==2?1:0,.51f+.203f*k);
            }
        }
        if(traffic!=null)foreach(var a in traffic.Near){
            var t=a.Driver;
            var m=t.Size;
            float v=t.Velocity;
            float w=S(156,69,a.Range)*Dry(t.S);
            if(w<.012f||v<1.6f)continue;
            bool large=Fleet.Large(t.Kind);
            float x=m.Width*.421f;
            float id=Hash(t.Id)*.998f;
            Axle(a.Pose,m.AxleA,x,v,w*(large?.58f:.412f),0,id);
            Axle(a.Pose,m.AxleB,x,v,w*(large?.96f:.75f),Fleet.Long(t.Kind)?0:1,id*.67f);
            if(Fleet.Long(t.Kind)){
                var tr=Fleet.Size(Fleet.Rear(t.Kind));
                Axle(a.Trailer,tr.AxleA,1.037f,v,w*.67f,0,id*.41f);
                Axle(a.Trailer,tr.AxleB,1.037f,v,w*1.22f,1,id*.18f);
            }
        }
        clouds.Visible=count!=0;
        if(count==0)return;
        jets.Buffer=payload;jets.VisibleInstanceCount=count;
    }
}
