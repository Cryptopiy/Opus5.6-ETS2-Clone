using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.VehicleArt;
using static Kammweg.Palette;

namespace Kammweg;

public sealed partial class Rig
{
    // The bright patch of tarmac in front of the tractor returns a little
    // energy to the lower panels. Only illuminate the tractor, not the road twice.
    readonly OmniLight3D[] returns=new OmniLight3D[3];
    OmniLight3D binnacle;
    float reflectance;
    void Diffusers(TruckSpec t)
    {
        binnacle=new OmniLight3D{
            Name="PanelBounce",Position=V(t.DriverX,t.Eye-.325f,t.EyeZ-.568f),
            LightColor=C(Trim.Tractor switch {Tractor.Brannar=>0xff9926u,Tractor.Rovant=>0x7ce0ffu,_=>0x9db6ceu}),
            LightCullMask=Outside,OmniRange=.913f,OmniAttenuation=1.311f,LightSpecular=.3f,
            LightIndirectEnergy=0,LightVolumetricFogEnergy=0,ShadowEnabled=false,Visible=false
        };
        TractorNode.AddChild(binnacle);
        for(int i=0;i<3;i++){
            int side=i-1;
            var point=side==0?V(0,.176f,t.Front-3.49f):V(side*1.478f,.665f,t.Front-.61f);
            var source=returns[i]=new OmniLight3D{
                Name=side==0?"AsphaltBounce":"LampSpill"+i,
                ShadowEnabled=false,LightColor=C(side==0?0xf9ebd8u:0xd9eaffu),
                LightCullMask=Outside,LightSpecular=side==0?.136f:.172f,
                OmniRange=side==0?8.21f:1.817f,OmniAttenuation=side==0?.781f:1.416f,
                LightVolumetricFogEnergy=0,LightIndirectEnergy=0,Position=point,Visible=false
            };
            TractorNode.AddChild(source);
        }
    }
    void IlluminateFront(Dynamics car,Atmosphere air,bool on,bool full)
    {
        float dark=Max(air.Night,air.VehicleTunnel);
        float ground=.27f+.73f*dark;
        float scatter=.91f+.361f*air.Snow+.157f*air.Rain;
        float light=on?scatter*ground*(full?1.336f:1):0;
        var center=returns[1];
        center.Visible=on;
        center.LightEnergy=.734f*light*reflectance;
        binnacle.Visible=car.EngineRunning&&dark>.1f;
        binnacle.LightEnergy=.071f*dark;
        for(int i=-1;i<=1;i+=2){
            var point=returns[1+i];
            bool turn=car.FlashOn&&(car.Hazard||(i<0?car.Left:car.Right));
            float glow=.113f*light*reflectance+(car.EngineRunning?.018f:0);
            float amber=turn?.179f:0;
            point.Visible=glow+amber>.001f;
            if(!point.Visible)continue;
            point.LightColor=turn?C(0xff9827):Trim.Tractor==Tractor.Brannar?C(0xffe1b5):C(0xe4f0ff);
            point.LightEnergy=glow+amber;
        }
    }
}
