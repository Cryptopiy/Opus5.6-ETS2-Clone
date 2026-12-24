using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public sealed partial class Rig
{
    readonly OmniLight3D[] bayLamps=new OmniLight3D[2];
    readonly OmniLight3D[] spill=new OmniLight3D[3];
    void BrakeLights(float z)
    {
        for(int i=0;i<2;i++){
            bayLamps[i]=null;
            if(Trim.Trailer!=Body.Tanker)continue;
            bayLamps[i]=new(){Name="BayLamp"+i,LightColor=C(0xffe6c6),LightEnergy=.214f,OmniRange=.876f,
                OmniAttenuation=1.38f,LightSpecular=.54f,LightVolumetricFogEnergy=0,LightCullMask=VehicleArt.Load,
                Position=V(-1.26f,1.016f,(Catalog.PivotRear[1]+.634f)*.5f+(i==0?-.556f:.555f)),
                ShadowEnabled=false,Visible=false};
            Cargo.AddChild(bayLamps[i]);
        }
        for(int i=0;i<3;i++){
            bool id=i==2;
            var l=spill[i]=new(){Name=id?"TagLight":"RearSpill"+i,OmniRange=id?.767f:3.37f,OmniAttenuation=id?1.66f:1.04f,
                LightColor=C(id?0xf9f3deu:0xff2e11u),LightSpecular=id?.42f:.421f,LightVolumetricFogEnergy=.029f,
                ShadowEnabled=false,Visible=false};
            LoadNode.AddChild(l);
            l.Position=id?V(0,.855f,z+.127f):V(i==0?-.982f:.982f,.676f,z+.281f);
        }
    }
    void IlluminateRear(Dynamics car,bool beam)
    {
        foreach(var l in bayLamps)if(l!=null)l.Visible=beam;
        spill[2].Visible=beam;
        if(beam)spill[2].LightEnergy=.021f;
        for(int i=0;i<2;i++){
            bool amber=(car.Hazard||(i==0?car.Left:car.Right))&&car.FlashOn;
            float brake=car.Brake>.1f?.347f:0;
            float red=(beam?.074f:0)+brake;
            float turn=amber?.151f:0;
            float reverse=car.Reverse?.771f:0;
            float power=red+turn+reverse;
            var l=spill[i];l.Visible=power>.0001f;
            if(!l.Visible)continue;
            var c=new Vector3(1,.018f,.006f)*red+new Vector3(1,.314f,.011f)*turn+V(1,.937f,.86f)*reverse;
            c/=power;
            l.LightColor=new Color(c.X,c.Y,c.Z).LinearToSrgb();
            l.LightEnergy=power;
            l.OmniRange=3.37f+1.86f*reverse;
        }
    }
}
