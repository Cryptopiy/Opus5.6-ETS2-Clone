using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.HighCoast;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public sealed partial class Pilotage
{
    readonly Node3D fleet;
    readonly Node3D narrows;
    readonly MeshInstance3D light;
    readonly MeshInstance3D ferry;
    readonly BowWave wake;
    static readonly Vector3 Centre=Out(4934,-1125);
    static readonly Basis HomeFrame=Frame((D+U*.89f).Normalized(),Y);
    const float Datum=16.74f;
    public Pilotage(Node3D owner,Materials mats,Instances models)
    {
        fleet=new Node3D{Name="OuterSound",Visible=false};owner.AddChild(fleet);
        narrows=new Node3D{Name="Dalsbotn",Visible=false};owner.AddChild(narrows);
        Islets(mats,models);
        Headwater(mats,models);
        Model station=new();
        station.Add(Tower(),Centre+Y*Datum,HomeFrame);
        var cottage=Centre+Y*Datum+HomeFrame*V(18.5f,.09f,3.8f);
        station.Add(Town.Lightkeeper(),cottage,HomeFrame*RY(.01f)*Basis.FromScale(Vector3.One*1.41f));
        Model gate=new();var rail=gate["enamel"];
        const uint wood=0xd4d8c8;
        for(int j=0;j<2;j++){
            float z=j==0?6.14f:-11.35f;
            for(int i=0;i<18;i++){
                float x=-8.23f+i*2.13f;
                rail.Box(V(x,.39f,z),V(.143f,1.39f,.143f),wood);
                if(i==17||j==0&&i==7)continue;
                for(int level=0;level<2;level++)
                    rail.Box(V(x+1.065f,.44f+level*.413f,z),V(2.146f,.117f,.083f),wood);
            }
        }
        rail.Rod(V(9,0,-1),V(9,9.3f,-1),.115f,wood,12,true,.061f);
        gate["iron"].Torus(V(9,8.94f,-1),Y,.116f,.032f,0x544d42,12,8);
        station.Add(gate,Centre+Y*Datum,HomeFrame);
        station.Put(fleet,mats,"Light keepers",default,16).CastShadow=Shadow.Off;
        Model signal=new();
        Glare.Sprite(signal["glare"],new Vector3(0,0,1.78f),Z,7.53f,0xffebba,-8);
        light=signal.Put(fleet,mats,"Fresnel",Centre+Y*(Datum+21.48f),16);
        light.ExtraCullMargin=18;light.CastShadow=Shadow.Off;
        ferry=Boat().Put(fleet,mats,"Sundholm",default,16);
        ferry.CastShadow=Shadow.Off;
        wake=new(fleet,mats,Channel.Local,39.6f,9.76f,113,"ferryWake");
    }
    public void Tick(float s,Atmosphere air)
    {
        narrows.Visible=s>4710&&s<11250;
        bool on=s>7350&&s<17570;
        fleet.Visible=on;
        if(!on)return;
        float t=air.Clock;
        light.Basis=RY(t*.923f);
        var pilot=Channel.Local.Pose(t);
        float b=t*1.05f;
        float rate=.112f*air.Wind;
        var tx=pilot.Basis*RZ(Sin(b*.48f)*.018f*air.Wind)*RX(Cos(b*.66f)*.0142f*air.Wind);
        ferry.Transform=new(tx,pilot.Origin+Y*(rate*Sin(b)));
        wake.Update(pilot,t);
    }
    static Model Tower()
    {
        Model tower=new();
        Surface paint=tower["enamel"],band=tower["plaster"],iron=tower["iron"];
        const uint lime=0xfff9e9,red=0xb33325,black=0x32353a,bronze=0xad8a4c;
        band.Rod(Y*-2.21f,Y*.5f,3.93f,0xc0beba,38,true,3.81f,2.38f);
        band.Rod(Y*.5f,Y*10.4f,3.55f,lime,38,true,2.841f,2.96f);
        paint.Rod(Y*10.39f,Y*14.61f,2.855f,red,38,true,2.54f);
        band.Rod(Y*14.59f,Y*18.62f,2.543f,lime,38,true,2.23f,2.86f);
        paint.Lathe(Vector3.Zero,Y,[(18.39f,2.31f),(18.56f,2.41f),(19.06f,3.38f),(19.51f,3.48f)],lime,40);
        iron.Rod(Y*19.48f,Y*19.82f,3.53f,black,44);
        tower["window"].Rod(Y*19.85f,Y*22.87f,1.85f,0x758586,16);
        for(int i=0;i<32;i++){
            Vector3 h=Heading(Tau*i/32f);
            if(i%2==0){
                iron.Rod(Y*19.72f+h*1.91f,Y*23.16f+h*1.91f,.073f,black,7);
                iron.Rod(Y*19.78f+h*3.39f,Y*21.31f+h*3.39f,.057f,black,6);
            }
            if(i%4==0)iron.Beam(Y*18.26f+h*2.27f,Y*19.48f+h*3.36f,.111f,.174f,0x4c4841);
        }
        for(int i=0;i<4;i++)iron.Torus(Y*(19.86f+i*.481f),Y,3.39f,.044f,black,40,6);
        for(int i=0;i<9;i++)iron.Torus(Y*(20.75f+i*.136f),Y,1.94f,.066f,bronze,26,6);
        iron.Rod(Y*22.87f,Y*23.23f,2.31f,black,29);
        paint.Rod(Y*23.23f,Y*24.74f,2.52f,red,29,true,.38f);
        iron.Ellipsoid(Y*24.78f,Vector3.One*.394f,black,18,8);
        iron.Rod(Y*24.61f,Y*26.73f,.08f,black,8,true,.024f);
        for(int j=0;j<4;j++){
            var r=RY(j*PI*.5f);
            for(int i=0;i<4;i++){
                bool door=i==0&&j==0;
                float y=2.21f+4.68f*i+(i==2?.59f:0);
                float w=door?1.77f:.873f;
                float height=door?3.46f:1.55f;
                float radial=3.63f-.073f*y;
                var mid=r*V(0,y,radial);
                var frame=r*RX(-.072f);
                paint.Box(mid,V(w+.237f,height+.29f,.19f),lime,frame);
                paint.Box(mid+frame.Z*.107f,V(w,height,.149f),door?red:black,frame);
                if(!door){
                    paint.Box(mid+frame.Z*.18f,V(w,.094f,.019f),lime,frame);
                    paint.Box(mid+frame.Z*.18f,V(.075f,height,.019f),lime,frame);
                }
            }
        }
        return tower;
    }
}
public static partial class Town
{
    internal static Model Lightkeeper()
    {
        Model m=new(),window=new();
        var plan=Plans[3] with{Tone=0xfff8ea,Frame=0xffffff,Shutter=0x303c44};
        Cottage(m,window,plan,3);m.Add(window,Vector3.Zero);
        return m;
    }
}
