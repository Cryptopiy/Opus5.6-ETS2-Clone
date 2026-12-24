using Godot;
using static Kammweg.M;
using static System.MathF;
namespace Kammweg;

public sealed partial class Runoff
{
    // Analytic highlights for the two filament images. Each pair is projected to
    // the local road plane through the virtual image of the eye below its surface.
    // The scattering term runs along the incident plane and varies over the asphalt.
    const int Pairs=20;
    readonly Vector4[] cone=new Vector4[Pairs];
    readonly Vector4[] spread=new Vector4[Pairs];
    readonly Vector4[] shade=new Vector4[Pairs];
    static readonly StringName Rows="ray_pairs",Chords="ray_origin",Footprint="ray_shape",Tint="ray_spectrum";
    void Refractions(Camera3D lens,Vector3 eye,Vector3 view,Section q,Motorcade traffic,Dynamics driver,Cabin interior,Lighting street,Closure closure)
    {
        float elevation=(eye-q.O).Dot(q.U);
        int n=0;
        float gain=S(.07f,.42f,elevation)*S(38,13,elevation);
        gain*=1-.62f*sky.Night;
        float limit=-Sin((lens.Fov*.51f+13)*Deg);
        void Pair(Transform3D frame,float z,float y,float arm,bool front,float energy,int hue)
        {
            if(n>=Pairs||energy<.001f)return;
            Vector3 source=frame*V(0,0,z);
            Vector3 away=Flat(source-eye);
            float reach=away.Length();
            if(reach<.24f||reach>192)return;
            away/=reach;
            float facing=(front?1:-1)*frame.Basis.Z.Dot(away);
            float aim=away.Dot(view);
            energy*=gain*S(limit-.21f,limit+.24f,aim)*S(.08f,.814f,facing)*S(.37f,1.19f,reach)*S(192,102,reach);
            if(energy<.0005f)return;
            float fraction=elevation/(elevation+y);
            Vector3 centre=eye.Lerp(source,fraction);
            float half=fraction*arm;
            var chord=frame.Basis.X*half;
            float height=Min(elevation,4);
            float width=.072f+.0036f*reach;
            float length=.20f+reach*Min(.29f*fraction,ClampF(.321f/(height+.35f)+.045f,.055f,.26f));
            cone[n]=new(centre.X,centre.Z,away.X,away.Z);
            spread[n]=new(chord.X*away.Z-chord.Z*away.X,chord.Dot(away),1/width,1/length);
            var rgb=!front?V(1,.019f,.004f):hue==1?V(1,.767f,.514f):hue==2?V(.79f,.899f,1):V(1,.914f,.762f);
            shade[n++]=new(rgb.X*energy,rgb.Y*energy,rgb.Z*energy,1/Max(.17f,reach*(1-fraction)));
        }
        // Elevated and offset sources. Reflect the point through the road
        // locally. The short footprint grows with the distance to the lamp.
        void Pool(OmniLight3D bulb,bool beacon){
            if(n>=Pairs||!bulb.Visible||bulb.LightEnergy<.036f)return;
            var point=bulb.GlobalPosition;
            Vector3 offset=point-eye;
            float y=offset.Dot(q.U)+elevation;
            if(y<.483f||y>32||!beacon&&(bulb.OmniRange<8||y<3.51f))return;
            float d=offset.Length();
            if(d>(beacon?186:148)||d<3.49f)return;
            Vector3 axis=Flat(offset).Normalized();
            float live=S(limit-.06f,limit+.28f,view.Dot(axis))*S(.13f,.61f,elevation)*S(41,15,elevation);
            if(live<.001f)return;
            float t=elevation/(elevation+y);
            var centre=eye.Lerp(point,t);
            float reach=Flat(offset).Length();
            float length=(.439f+reach*Min(t*.595f,.283f))*(beacon?1.18f:.843f);
            float width=(beacon?.106f:.071f)+reach*(beacon?.00461f:.003748f);
            var strength=live*(beacon?.247f:.0218f)*Min(bulb.LightEnergy,12)*S(9.63f,28.7f,reach);
            strength*=beacon?S(172,113,reach):S(143,89,reach);
            if(strength<.001f)return;
            if(!beacon)strength*=S(.61f,3.8f,t*reach);
            var tint=bulb.LightColor.SrgbToLinear();
            cone[n]=new(centre.X,centre.Z,axis.X,axis.Z);
            spread[n]=new(0,0,1/width,1/length);
            shade[n++]=new(strength*tint.R,strength*tint.G,strength*tint.B,1/Max(.17f,reach*(1-t)));
        }
        if(gain>.0001f){
            if(closure?.IsVisible==true)
                foreach(var (bulb,_,_) in closure.Beacons)Pool(bulb,true);
            if(driver!=null){
                bool lit=driver.EngineRunning&&(interior.Lights==0?sky.AutoLights:interior.Lights>1);
                if(lit)Pair(driver.Pose,driver.Truck.Front,.72f,.897f,true,interior.Lights==3?2.16f:1.04f,0);
                float brake=Max(driver.Brake,driver.Handbrake?1:0);
                Pair(driver.TrailerPose,Catalog.Tail[(int)driver.Build.Trailer],.725f,.942f,false,(lit?.335f:0)+1.2f*S(.0f,.26f,brake),0);
            }
            if(traffic!=null)foreach(var a in traffic.Near){
                if(n>=Pairs||a.Range>205)break;
                var t=a.Driver;
                bool lit=sky.AutoLights||Route.Depth(Route.Tunnels,t.S)>-90;
                if(lit)Pair(a.Pose,t.Size.Front,.684f,t.Width*.354f,true,Fleet.Large(t.Kind)?1.05f:.834f,t.Id%3);
                var tx=Fleet.Long(t.Kind)?a.Trailer:a.Pose;
                bool brake=t.BrakeAlert>0||t.Velocity<.29f;
                Pair(tx,t.Tail,.696f,t.Width*.365f,false,(lit?.26f:0)+(brake?.976f:0),0);
            }
        }
        if(gain>.0001f&&street!=null)
            foreach(var bulb in street.Bulbs){
                if(n>=Pairs)break;
                Pool(bulb,false);
            }
        foreach(var m in surfaces){
            m.SetShaderParameter(Rows,n);
            if(n==0)continue;
            m.SetShaderParameter(Chords,cone);
            m.SetShaderParameter(Footprint,spread);
            m.SetShaderParameter(Tint,shade);
        }
    }
}
