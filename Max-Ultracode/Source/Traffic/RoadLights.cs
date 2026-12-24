using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;

/// <summary>Headlamps going the other way cast light on the player's cab, carriageway and armco.
/// The two individual lenses and their halos remain attached to each vehicle at all distances.</summary>
public sealed partial class Motorcade
{
    readonly SpotLight3D[] headlights=new SpotLight3D[32];
    readonly OmniLight3D[] stoplights=new OmniLight3D[18];
    static int ByRange(Shell a,Shell b)=>a.Range.CompareTo(b.Range);
    void LampPool()
    {
        for(int i=0;i<headlights.Length;i++){
            headlights[i]=new(){Name="Dipped"+i,SpotAngle=17.87f,SpotAngleAttenuation=1.61f,SpotAttenuation=1.21f,
                SpotRange=46,LightEnergy=19.4f,LightVolumetricFogEnergy=.212f,LightSpecular=.33f,
                ShadowEnabled=false,Visible=false};
            root.AddChild(headlights[i]);
        }
        for(int i=0;i<stoplights.Length;i++){
            stoplights[i]=new(){Name="Red"+i,OmniRange=4.71f,OmniAttenuation=1.72f,
                LightColor=C(0xff2914),LightSpecular=1.72f,LightVolumetricFogEnergy=.066f,
                ShadowEnabled=false,Visible=false};
            root.AddChild(stoplights[i]);
        }
    }
    void Illuminate(Atmosphere air)
    {
        Near.Sort(ByRange);
        int a=0,b=0;
        foreach(var unit in Near){
            if(unit.Range>148)break;
            var t=unit.Driver;
            float on=maxLamp(air,t.S);
            // Crushed lamps throw no light on the road.
            var stern=Fleet.Long(t.Kind)?t.Aft:t.Dented;
            float rear=stern.Face==1?S(.22f,.06f,stern.Depth):1,front=t.Dented.Face==2?S(.3f,.08f,t.Dented.Depth):1;
            if(on>0&&a<headlights.Length){
                int pairs=unit.Range<97&&a<22&&air.Quality>0?2:1;
                for(int j=0;j<pairs;j++){
                    int side=pairs==1?0:j==0?-1:1;
                    var spot=headlights[a++];
                    spot.LightColor=C((t.Id%3) switch{1=>0xffebc6u,2=>0xe3f1ffu,_=>0xfff6e8u});
                    spot.Transform=unit.Pose*new Transform3D(RY(-.016f-.042f*side)*RX(-.079f),
                        V(t.Width*.354f*side,.684f,t.Size.Front-.26f));
                    spot.LightEnergy=(Fleet.Large(t.Kind)?19.1f:14.19f)*S(148,85,unit.Range)/pairs*front;
                    spot.Visible=front>.02f;
                }
            }
            if(unit.Range>81||b>=stoplights.Length)continue;
            bool braking=t.BrakeAlert>0||t.Velocity<.29f;
            float power=(on*.376f+(braking?1.39f:0))*S(81,45,unit.Range)*rear;
            if(power<=.001f)continue;
            var tail=stoplights[b++];
            var tx=Fleet.Long(t.Kind)?unit.Trailer:unit.Pose;
            tail.Position=tx*V(0,.696f,t.Tail+.57f);
            tail.LightEnergy=power;tail.Visible=true;
        }
        for(;a<headlights.Length;a++)headlights[a].Visible=false;
        for(;b<stoplights.Length;b++)stoplights[b].Visible=false;
    }
}
