using Godot;
using System.Collections.Generic;
using static Kammweg.Palette;
using static Kammweg.M;
using static System.MathF;
namespace Kammweg;

/// <summary>Light pooling keeps tunnel lamps, yards, and village street lighting local to the viewer.</summary>
public sealed class Lighting
{
    readonly List<(float s,Vector3 position, Color color, float energy,float radius,bool hooded)> positions=[];
    readonly List<OmniLight3D> lights=[];
    public readonly Dictionary<int,List<PorchLight>> Porches=[];
    internal System.ReadOnlySpan<OmniLight3D> Bulbs=>System.Runtime.InteropServices.CollectionsMarshal.AsSpan(lights)[..active];
    int active;
    public Lighting(Node3D scene, Route route)
    {
        for(int i=0;i<74;i++){
            var bulb=new OmniLight3D{Name="Practical"+i,Visible=false,OmniAttenuation=1.22f,LightSpecular=.851f,ShadowEnabled=false,LightVolumetricFogEnergy=.29f};
            lights.Add(bulb);scene.AddChild(bulb);
        }
        for(int s=12600;s<15800;s+=4)for(int i=-1;i<=1;i+=2)
            if((s+(i>0?0:64))%116==0){
                Add(s,route.Sample(s).P(i*6.91f,19.93f),0xffcd86,10.69f,54);
            }
        for(int s=8796;s<9500;s+=42){
            var q=route.Sample(s);
            int i=((s-8796)/42)%2==0?1:-1;
            var arm=q.P(i*(q.Half-1.08f),8.09f);
            Add(s,arm,0xffc686,3.54f,28.8f);
        }
        foreach(var t in Route.Tunnels){
            for(int s=t.A+10;s<t.B;s+=20){
                var q=route.Sample(s);
                foreach(int direction in t.Id==0?new int[]{-1,1}:new int[]{0}){
                    positions.Add((s,q.P(direction*6.32f,5.58f),C(0xffdfbc),2.16f,15.2f,true));
                }
            }
        }
    }
    public void Add(float station,Vector3 position,uint rgb,float power=3,float range=22,bool on=false)=>positions.Add((station,position,C(rgb),power,range,on));
    public void Tick(float s,Atmosphere air)
    {
        int n=0;
        float live=Sat((air.Night-.14f)*2.5f+air.Rain*.66f+(air.Mode==SkyMode.Fog?.56f:0));
        foreach(var (at,pos,color,lumens,radius,hooded) in positions){
            float d=Abs(Route.Diff(s,at));
            if(d>190||(!hooded&&live<=0))continue;
            var l=lights[n++];
            l.Position=pos;
            l.LightColor=color;
            l.LightCullMask=hooded?0xffbefu:0xfffffu;
            l.LightSpecular=.851f;
            l.LightEnergy=lumens*S(190,112,d)*(hooded?1:live);
            l.OmniAttenuation=hooded?1.39f:radius>28?1.187f:1.381f;
            l.OmniRange=radius;
            l.Visible=true;
            if(n>=lights.Count)break;
        }
        if(live>0)foreach(var row in Porches.Values){
            foreach(var lamp in row){
                float distance=Abs(Route.Diff(s,lamp.S));
                if(distance>92||n==lights.Count)continue;
                var l=lights[n++];
                l.Position=lamp.Position;
                l.LightColor=C(lamp.Colour);
                l.LightCullMask=0xfffff;
                l.LightSpecular=.112f;
                l.LightEnergy=lamp.Power*live*S(92,62,distance);
                l.OmniRange=lamp.Radius;
                l.OmniAttenuation=1.63f;
                l.Visible=true;
            }
        }
        active=n;
        for(;n<lights.Count;n++)lights[n].Visible=false;
    }
}
