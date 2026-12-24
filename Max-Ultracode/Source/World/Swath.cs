using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;

namespace Kammweg;

public sealed partial class Streaming
{
    sealed class Reaper
    {
        public Binding Course;
        public Node3D Parent,Puller,Tipper;
        public People.Body Driver;
        public Node3D[] Hubs=new Node3D[8];
    }
    readonly Reaper[] fieldTrain=new Reaper[Arable.Harvest.Length];

    void Harvest()
    {
        mats.Finish("dirtTyre",.812f,.054f,.77f,.667f).SetShaderParameter("cab_floor",-.08f);
        var finish=mats.Finish("tipper",.518f,.327f,.912f,.867f);
        finish.SetShaderParameter("cab_floor",-1.56f);
        mats.Custom("traildust","headland").SetShaderParameter("flecks",mats.Tex("noise.png"));
        var model=new Model();var trim=new Model();Fieldwork.Puller(model,trim);
        var engine=model.Bake(mats,"G18");var parts=trim.Bake(mats,"G18 hardware");
        var tray=new Model();var tarp=new Model();Fieldwork.GrainCart(tray,tarp);
        var deck=tray.Bake(mats,"GS62");var braces=tarp.Bake(mats,"GS62 hoops");
        var discs=new Mesh[3];var lugs=new Mesh[3];
        for(int i=0;i<3;i++){
            discs[i]=Fieldwork.Tyre(i,false).Bake(mats);
            lugs[i]=Fieldwork.Tyre(i,true).Bake(mats);
        }
        var cloud=new Model();
        var dust=cloud["traildust"];
        for(int i=0;i<69;i++){
            Vector2 phase=new(Hash(13+151*i),Hash(799+81*i));
            int k=dust.Vert(V(-2,0,0),Y,new(0,0),White,phase);
            dust.Vert(V(2,0,0),Y,new(1,0),White,phase);
            dust.Vert(V(2,3,14),Y,new(1,1),White,phase);
            dust.Vert(V(-2,3,14),Y,new(0,1),White,phase);
            dust.Grid(k,k+1,k+2,k+3);
        }
        var trail=cloud.Bake(mats,"Summer dust");
        MeshInstance3D Show(Node3D owner,Mesh mesh,Vector3 centre=default,float span=766){
            var obj=new MeshInstance3D{Mesh=mesh,VisibilityRangeEnd=span,Position=centre};
            owner.AddChild(obj);return obj;
        }
        System.Threading.Tasks.Parallel.For(0,fieldTrain.Length,workers,i=>
            fieldTrain[i]=new Reaper{Course=new Binding(Arable.Harvest[i],Land)});
        for(int k=0;k<fieldTrain.Length;k++){
            var r=fieldTrain[k];
            r.Parent=new Node3D{Name="Kornzug"+k,Visible=false};
            root.AddChild(r.Parent);
            r.Puller=Show(r.Parent,engine);
            r.Tipper=Show(r.Parent,deck);
            Show(r.Puller,parts,default,208);
            Show(r.Tipper,braces,default,212);
            var vapour=Show(r.Tipper,trail,default,416);
            vapour.ExtraCullMargin=6;
            vapour.CastShadow=Godot.GeometryInstance3D.ShadowCastingSetting.Off;
            vapour.Layers=VehicleArt.Fine;
            r.Driver=People.Add(r.Puller,mats,People.Farmer(k),219,"Bauer");
            for(int j=0;j<8;j++){
                int kind=Math.Min(j/2,2);
                int sign=(j%2==0?1:-1);
                var pos=V((j<4?.934f:1.034f)*sign,Fieldwork.Radii[kind],
                     j<2?-Fieldwork.Span:j<4?0:j<6?-.646f:.646f);
                r.Hubs[j]=Show(j<4?r.Puller:r.Tipper,discs[kind],pos);
                Show(r.Hubs[j],lugs[kind],default,132);
            }
        }
    }

    internal Transform3D Harvester(int index,bool tipper)=>
        (tipper?fieldTrain[index].Tipper:fieldTrain[index].Puller).Transform;

    void Bind(float station,Atmosphere air)
    {
        foreach(var train in fieldTrain){
            var run=train.Course.Work;
            bool live=Abs(station-run.Centre)<1117;
            if(train.Parent.Visible!=live)train.Parent.Visible=live;
            if(!live)continue;
            float travel=run.Phase+run.Speed*air.Clock;
            var pose=train.Course.Evaluate(travel);
            train.Puller.Transform=pose.Machine;
            train.Tipper.Transform=pose.Cart;
            // Руки на руле, взгляд на рядок и назад на прицеп
            var seat=new Transform3D(Basis.Identity,V(0,.945f,-.030f));float wheel=pose.Steering*2.6f;
            Vector3 Rim(float a)=>V(0,1.162f,-.538f)+RX(-.549f)*V(.205f*Sin(a),.205f*Cos(a),0)+V(0,-.012f,.088f);
            var all=train.Puller.GlobalTransform*seat;float back=S(.35f,.8f,Sin(air.Clock*.17f+run.Phase));
            train.Driver.Pose(new Motion{Time=air.Clock+run.Phase*.01f,Lean=.05f,Right=Hold.Wheel,Left=Hold.Wheel,RightAt=Rim(1.25f-wheel),LeftAt=Rim(-1.25f-wheel),
                Look=all*V(back*4.2f,1.2f-.4f*back,-6+9.5f*back)},seat,all);
            for(int k=0;k<8;k++){
                float roll=-travel/Fieldwork.Radii[Math.Min(k/2,2)];
                var ground=RY(k<2?pose.Steering:0)*RX(roll);
                train.Hubs[k].Basis=k%2==0?ground:ground*RY(PI);
            }
        }
    }
}
