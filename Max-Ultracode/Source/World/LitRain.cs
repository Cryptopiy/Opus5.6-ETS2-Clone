using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

public sealed partial class Precipitation
{
    const int lamps=14;
    readonly Vector4[] pools=new Vector4[lamps], strobe=new Vector4[lamps], aim=new Vector4[lamps];
    readonly float[] influence=new float[lamps];
    int used;
    static readonly StringName PoolCount="pool_count",PoolCenters="pools",PoolRadial="bulbs",PoolAim="pool_aim";
    Vector3 eyePoint,heading;
    void Luminaire(Vector3 at,Color tint,float power,float radius,Vector3 direction=default,float shape=0)
    {
        if(power<.001f)return;
        Vector3 offset=at-eyePoint;
        float range=offset.Length();
        if(range>radius+46)return;
        float coefficient=power*S(radius+46,radius*.496f+21,range);
        if(coefficient<.001f)return;
        // Nearby headlights behind the camera illuminate drops ahead. Streetlights
        // farther behind receive lower priority and fade out before leaving the volume.
        float d=Max(.1f,range);
        float contact=(.221f+.779f*S(-.143f,.68f,heading.Dot(offset)/d))*coefficient;
        if(shape>0)contact=Max(contact,.64f*coefficient*S(18,1,range));
        float score=contact*radius/(Max(d,1.3f)+.72f*radius);
        int slot=used;
        if(used<lamps)used++;
        else{
            slot=0;
            for(int i=1;i<used;i++)if(influence[i]<influence[slot])slot=i;
            if(score<influence[slot])return;
        }
        var c=tint.SrgbToLinear();
        influence[slot]=score;
        pools[slot]=new(at.X,at.Y,at.Z,1/(radius*radius));
        strobe[slot]=new(c.R*coefficient,c.G*coefficient,c.B*coefficient,shape);
        aim[slot]=new(direction.X,direction.Y,direction.Z,0);
    }
    void Point(OmniLight3D bulb,bool publicLighting)
    {
        if(!bulb.Visible)return;
        Vector3 p=bulb.GlobalPosition;
        if(eyePoint.DistanceSquaredTo(p)>92*92)return;
        float r=bulb.OmniRange,power=bulb.LightEnergy;
        if(power<.013f||publicLighting&&r<6.2f)return;
        Luminaire(p,bulb.LightColor,publicLighting?Min(8.7f,.985f*power):1.116f*power,
            publicLighting?Min(36,r*.764f):r,Y,publicLighting?-1:0);
    }
    public void Illuminate(Camera3D camera,Atmosphere air,Dynamics driver,Cabin interior,Motorcade traffic,
        Lighting street,Closure incident,ShaderMaterial jets)
    {
        if(Max(air.Rain,air.Snowfall)<.01f&&air.Wet<.135f&&air.Snow<.03f)return;
        used=0;eyePoint=camera.GlobalPosition;heading=-camera.GlobalBasis.Z;
        foreach(var light in street.Bulbs)Point(light,true);
        if(incident?.IsVisible==true)foreach(var (bulb,_,_) in incident.Beacons)Point(bulb,false);
        if(traffic!=null)foreach(var a in traffic.Near){
            if(a.Range>109)break;
            var t=a.Driver;
            bool on=air.AutoLights||Route.Depth(Route.Tunnels,t.S)>-80;
            bool braking=t.Velocity<.29f||t.BrakeAlert>.0f;
            if(on){
                var p=a.Pose*V(0,.686f,t.Size.Front-.193f);
                var axis=-a.Pose.Basis.Z;
                var c=C((t.Id%3) switch{1=>0xffebc6u,2=>0xe3f1ffu,_=>0xfff6e8u});
                Luminaire(p,c,Fleet.Large(t.Kind)?4.85f:3.86f,38.67f,axis,1);
            }
            if(on||braking){
                var tx=Fleet.Long(t.Kind)?a.Trailer:a.Pose;
                var at=tx*V(0,.692f,t.Tail+.182f);
                Luminaire(at,C(0xff2914),braking?2.871f:.741f,braking?5.928f:4.118f);
            }
        }
        if(driver!=null){
            bool lit=driver.EngineRunning&&(interior.Lights==0?air.AutoLights:interior.Lights>1);
            bool brakes=driver.Brake>.1f;
            if(lit||brakes)for(int i=-1;i<=1;i+=2){
                var p=driver.TrailerPose*V(.913f*i,.743f,Catalog.Tail[(int)driver.Build.Trailer]+.179f);
                Luminaire(p,C(0xff3411),brakes?3.72f:.911f,brakes?5.9f:3.873f);
            }
        }
        Apply(fall);Apply(jets);
    }
    void Apply(ShaderMaterial shader)
    {
        shader.SetShaderParameter(PoolCount,used);
        if(used==0)return;
        shader.SetShaderParameter(PoolCenters,pools);
        shader.SetShaderParameter(PoolRadial,strobe);
        shader.SetShaderParameter(PoolAim,aim);
    }
}
