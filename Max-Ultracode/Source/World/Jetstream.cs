using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public sealed partial class Airspace
{
    readonly record struct Run(Vector3 Origin,Vector3 Course,float Knots);
    static readonly Run[] Paths=[
        new(V(2310,2021,-8556),V(-1,0,.446f),429),
        new(V(-2701,1948,8562),V(-1,0,-.254f),418),
        new(V(8947,2645,-3277),V(-.037f,0,-1),447),
        new(V(-8869,2314,5384),V(.42f,0,1),413),
        new(V(15011,2331,3591),V(1,0,-.39f),388)];
    readonly Node3D[] jets=new Node3D[Paths.Length];
    ShaderMaterial wake,aircraft;
    void Aircraft(Materials materials,Route path)
    {
        aircraft=materials.Custom("airframe","airframe");
        wake=materials.Custom("vapour","vapour");
        wake.SetShaderParameter(Word.Of("cloud_noise"),materials.Tex("noise.png"));
        wake.RenderPriority=-21;
        var body=Airliner().Bake(materials,"Airliner");
        Model jetsam=new();
        var vapour=jetsam["vapour"];
        for(int side=-1;side<=1;side+=2){
            const int rings=198,sides=8;
            for(int j=0;j<=rings;j++){
                float target=j/(float)rings;
                float z=21+target*(.29f+.71f*target)*9800;
                for(int i=0;i<=sides;i++){
                    var n=V(Sin(Tau*i/sides),Cos(Tau*i/sides),0);
                    var p=V(side*10.83f,-3.47f,z);
                    int k=vapour.Vert(p+n,n,new(z,side),White);
                    if(i*j>0)vapour.SmartGrid(k-sides-2,k-sides-1,k,k-1);
                }
            }
        }
        var traces=jetsam.Bake(materials,"Contrails");
        for(int i=0;i<jets.Length;i++){
            var jet=jets[i]=new Node3D{Name="Crossing"+i};
            root.AddChild(jet);
            jet.AddChild(new MeshInstance3D{Name="Fuselage",Mesh=body,CastShadow=Shadow.Off});
            jet.AddChild(new MeshInstance3D{Name="Tail",Mesh=traces,ExtraCullMargin=250,CastShadow=Shadow.Off});
        }
    }
    void Airlines(Atmosphere air)
    {
        float layer=air.Mode switch{SkyMode.Sun=>1,SkyMode.Variable=>.904f,SkyMode.Sunrise=>.38f,_=>0};
        var light=new Vector4(layer,air.Time is Hour.Early or Hour.Sunset?1:0,air.Night,air.Fog);
        aircraft.SetShaderParameter(Word.Of("atmosphere"),light);wake.SetShaderParameter(Word.Of("atmosphere"),light);
        for(int i=0;i<jets.Length;i++){
            var flight=Paths[i];
            var d=flight.Course.Normalized();
            var pos=flight.Origin+d*(air.Clock*flight.Knots*.51444f);
            float progress=pos.Dot(d);
            pos+=d*(Wrap(progress+18900,46100)-18900-progress);
            jets[i].Visible=layer>0;
            jets[i].Transform=new(Frame(d,Y),pos);
        }
    }
    void ObserveJet(Camera3D camera,int id)
    {
        var pose=jets[id%jets.Length].GlobalTransform;
        camera.Position=pose*V(-126,-43,161);
        camera.LookAt(pose.Origin,Y);camera.Fov=14;
    }
}
