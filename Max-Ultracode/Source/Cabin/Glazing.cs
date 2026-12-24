using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;
using Update=Godot.SubViewport.UpdateMode;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;
public sealed partial class Cabin
{
    const uint Lamination=256;
    readonly MeshInstance3D[] wipers=new MeshInstance3D[2];
    ShaderMaterial pane;
    SubViewport reflect;
    Camera3D interior;
    Transform3D virtualEye;
    Vector3[] basePts=new Vector3[2];
    Basis lean;
    public int Wiping=0; // 0 rain sensor, 1 off, 2 continuous, 3 rapid
    public float Frequency {get;private set;}
    public float Phase {get;private set;}
    public float Sweep {get;private set;}
    public int Passes {get;private set;}
    float stopped=4,moisture,wash;
    public readonly record struct SweepState(float Phase,float Moisture,float Clock,float Stopped,float Arc);
    public SweepState HoldGlass()=>new(Phase,moisture,wash,stopped,Sweep);
    public void RevertGlass(SweepState values)
    {
        Phase=values.Phase;moisture=values.Moisture;wash=values.Clock;
        stopped=values.Stopped;Sweep=values.Arc;
    }
    void Glass()
    {
        if(pane==null){
            reflect=new(){Name="InsideReflection",Size=new(512,256),OwnWorld3D=false,
                PositionalShadowAtlasSize=0,TransparentBg=true,RenderTargetUpdateMode=Update.Disabled};
            root.GetParent().AddChild(reflect);
            interior=new(){Name="MirrorEye",Near=.98f,Far=4.4f,Fov=64,CullMask=Inside|Indirect,Environment=air.Mirror};
            reflect.AddChild(interior);interior.MakeCurrent();
            pane=mats.Custom("laminated","laminated");pane.RenderPriority=-11;
            pane.SetShaderParameter(Word.Of("patina"),mats.Tex("laminate.png"));
            pane.SetShaderParameter(Word.Of("dust"),mats.Tex("noise.png"));
            pane.SetShaderParameter(Word.Of("interior"),reflect.GetTexture());
        }
        DoorLights();
        var normal=V(0,-Rake,Header-Sill).Normalized();
        var mid=Wind(-.29f,.5f);
        Vector3 eye=normal*mid.Dot(normal)*2;
        virtualEye=new(Frame((mid-eye).Normalized(),Y),eye);
        pane.SetShaderParameter(Word.Of("virtual_eye"),eye);
        pane.SetShaderParameter(Word.Of("ref_axes"),virtualEye.Basis);
        Model m=new();
        var face=m["laminated"];
        for(int i=0;i<=42;i++){
            float u=i/42f;
            for(int j=0;j<=1;j++){
                var p=Wind(2*u-1,j);
                // Inner sheet faces the driver.
                int k=face.Vert(p,V((.5f-u)*.19f,normal.Y,normal.Z).Normalized(),new(u,1-j),White);
                if(i*j>0)face.SmartGrid(k-3,k-1,k,k-2);
            }
        }
        MeshInstance3D screen=m.Put(root,mats,"Laminated",default,Lamination);
        screen.CastShadow=Shadow.Off;
        lean=RX(Atan2(Rake,Header-Sill));
        var size=V(2*(Half-.11f),Sqrt(Rake*Rake+(Header-Sill)*(Header-Sill)),0);
        pane.SetShaderParameter(Word.Of("metres"),new Vector2(size.X,size.Y));
        var blade=Scraper(true);
        pane.SetShaderParameter(Word.Of("to_sheet"),lean.Transposed());
        for(int j=0;j<2;j++){
            float rootU=j==0?.448f:.934f;
            var pivot=Wind(rootU*2-1,.006f);
            pivot.Z=Front-.083f+Rake*.006f;
            basePts[j]=pivot;
            pane.SetShaderParameter(j==0?"pivot_l":"pivot_r",pivot);
            wipers[j]=Put(blade,"Wiper"+j);
        }
    }
    void Wipe(float dt,bool active)
    {
        float rain=air.Rain*(1-air.VehicleTunnel);
        float freq=(!car.EngineRunning||car.Impacted)?0:Wiping switch{1=>0,2=>.59f,3=>1.024f,_=>rain>.06f?.32f+.69f*rain:0};
        if(freq==0&&Phase>.00001f&&car.EngineRunning)freq=.71f;
        Frequency=freq;
        if(freq>0){
            float next=Phase+dt*freq;
            if((Phase<.5f&&next>=.5f)||next>=1)Passes++;
            Phase=next>=1&&Wiping==1?0:next%1;
            if(next>=1&&rain<.06f&&Wiping==0)Phase=0;
            stopped=0;
        }else stopped+=dt;
        Sweep=.049f+1.505f*(.5f-.5f*Cos(Phase*Tau));
        wash=Wrap(wash+dt*rain,240);
        moisture=Mathf.MoveToward(moisture,rain,dt*(rain>moisture?.586f:.052f));
        float residual=air.Mode==SkyMode.Sunrise?air.Wet*.54f:0;
        var state=new Vector4(Max(moisture,residual),Phase,Min(stopped,3),Sweep);
        mats.ShaderMat("windscreen").SetShaderParameter(Word.Of("wear"),state);
        if(!active)return;
        for(int i=0;i<2;i++){
            wipers[i].Transform=new(lean*RZ(-Sweep),basePts[i]);
        }
        pane.SetShaderParameter(Word.Of("wear"),state);
        pane.SetShaderParameter(Word.Of("delivery"),new Vector4(rain,Frequency,air.VehicleTunnel,residual));
        pane.SetShaderParameter(Word.Of("speed"),car.Speed/100);
        pane.SetShaderParameter(Word.Of("wet_clock"),wash);
        pane.SetShaderParameter(Word.Of("damage"),car.FrameCrush);
    }
}
