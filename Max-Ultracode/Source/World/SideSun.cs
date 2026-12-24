using Godot;
using static System.MathF;
namespace Kammweg;

/// <summary>The engine draws every sun cascade again for each camera. Mirrors, wet asphalt,
/// water and polished panels are small pictures, so they get this copy of the key light with
/// a short, hard shadow map. Only the main lens carries the layer of the full light.</summary>
public sealed partial class SideSun:DirectionalLight3D
{
    readonly DirectionalLight3D key;
    readonly Atmosphere sky;
    internal static bool Bare;
    float reach=165;
    bool rain;
    public SideSun(){}
    SideSun(DirectionalLight3D source,Atmosphere air)
    {
        key=source;sky=air;Name="SideLight";
        Layers=VehicleArt.SideLight;
        // Small plants never show in these cameras and the eye's own caster batches overlap them.
        ShadowCasterMask=~(VehicleArt.Fine|VehicleArt.Caster|VehicleArt.Boulder|VehicleArt.Inside);
        DirectionalShadowMode=ShadowMode.Parallel2Splits;
        DirectionalShadowBlendSplits=false;LightAngularDistance=0;
        SkyMode=SkyModeEnum.LightOnly;
        LightVolumetricFogEnergy=0;
    }
    public static SideSun Attach(DirectionalLight3D sun,Atmosphere air)
    {
        sun.Layers=VehicleArt.KeyLight;
        sun.ShadowCasterMask=~(VehicleArt.Aside|VehicleArt.Shore);
        var copy=new SideSun(sun,air);
        sun.GetParent().AddChild(copy);
        copy.ShadowEnabled=false;copy.Follow();
        return copy;
    }
    public void Detail(int quality)
    {
        reach=quality switch{0=>70,1=>110,2=>165,_=>240};
        Range();
        DirectionalShadowSplit1=.22f;DirectionalShadowFadeStart=.78f;
        ShadowBias=key.ShadowBias*1.6f;ShadowNormalBias=key.ShadowNormalBias*1.7f;ShadowOpacity=key.ShadowOpacity;
    }
    // Under rain clouds the shade is faint, but wet grass on a shaded bank would shine white without it.
    // One cascade over the near half says it all in a mirror.
    void Range()
    {
        rain=sky.Overcast;
        DirectionalShadowMode=rain?ShadowMode.Orthogonal:ShadowMode.Parallel2Splits;
        DirectionalShadowMaxDistance=(rain?.5f:1)*reach;
    }
    // The atmosphere writes the key light during Main's frame. Children are processed after it.
    public override void _Process(double delta)=>Follow();
    void Follow()
    {
        if(key==null)return;
        if(!Transform.IsEqualApprox(key.Transform))Transform=key.Transform;
        if(LightColor!=key.LightColor)LightColor=key.LightColor;
        if(Abs(LightEnergy-key.LightEnergy)>.0005f)LightEnergy=key.LightEnergy;
        if(LightSpecular!=key.LightSpecular)LightSpecular=key.LightSpecular;
        bool shade=key.ShadowEnabled&&!Bare;
        if(ShadowEnabled!=shade)ShadowEnabled=shade;
        if(rain!=sky.Overcast)Range();
    }
}
