using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public sealed partial class Rig
{
    MeshInstance3D collection;
    void CargoMotion(Dynamics car)
    {
        if(Trim.Trailer==Body.Curtain)mats.ShaderMat("curtain").SetShaderParameter(Word.Of("airflow"),S(0,28,Abs(car.Velocity)));
        if(Trim.Trailer==Body.Lowbed){
            mats.ShaderMat("oilcloth").SetShaderParameter(Word.Of("windage"),S(0,27,Abs(car.Velocity)));
        }
    }
    internal static void TarpMaterial(Materials mats,string name)
    {
        if(!mats.Has(name)){
            var tarp=mats.Custom(name,"curtain");
            tarp.SetShaderParameter(Word.Of("roll"),mats.Tex("vinyl.png"));
            tarp.SetShaderParameter(Word.Of("film"),mats.Tex("beading.png"));
            tarp.SetShaderParameter(Word.Of("grime"),mats.Tex("runmark.png"));
            tarp.SetShaderParameter(Word.Of("spray"),mats.Tex("slush.png"));
            tarp.SetShaderParameter(Word.Of("noise_tex"),mats.Tex("noise.png"));
            tarp.SetShaderParameter(Word.Of("dirt_tex"),mats.Tex("oxidation.jpg"));
        }
    }
    void BuildTrailer(TruckSpec t,Garage garage)
    {
        TarpMaterial(mats,"curtain");
        Body type=garage.Trailer;
        if(type==Body.Tanker&&steelTank==null)NewFacets();
        float z=Catalog.PivotRear[(int)type],tail=Catalog.Tail[(int)type];
        bool low=type==Body.Lowbed;
        BrakeLights(tail);
        Bogie=new(LoadNode,Load,dealer,garage.Hub);
        for(int i=-1;i<=1;i++)Bogie.Add(z+i*1.325f,Axle.Semi,1.012f);
        Footprint(LoadNode,Bogie,(tail+1.2f)*.5f,tail,.567f);
        var (under,load)=freight.Result;freight=null;
        var chassis=new MeshInstance3D{Name="Bogie",Mesh=under.Full,Layers=Load};
        LoadNode.AddChild(chassis);
        collection=new(){Name="Consignment",Layers=Load,Mesh=load.Full};
        Cargo.AddChild(collection);
        Eclipse(chassis,under.Dark);Eclipse(collection,load.Dark);
    }
    internal static void TrailerParts(Body type,out Model under,out Model load)
    {
        float z=Catalog.PivotRear[(int)type],tail=Catalog.Tail[(int)type];
        load=new();under=new();
        for(int i=-1;i<=1;i++){
            float pos=z+i*1.325f;
            AxleFrame(under,pos,false);
            for(int j=-1;j<=1;j+=2){
                Fender(under,pos,j,true);
                var pin=V(j*1.034f,1.029f,pos-.402f);
                under["steel"].Box(pin,V(.386f,.24f,.069f),0x494848);
            }
        }
        SemiChassis(under,tail,z,type);
        TrailerPanel(under,type);
        if(type==Body.Curtain)Curtains(load,tail);
        else if(type==Body.Tanker)Tank(load,tail);
        else if(type==Body.Container)BoxFreight(under,load,tail);
        else Platform(under,load,tail,z);
    }
    static void SemiChassis(Model m,float tail,float z,Body kind)
    {
        bool low=kind==Body.Lowbed,tank=kind==Body.Tanker;
        var chassis=m["deck"];var metal=m["alloy"];var steel=m["steel"];
        uint tint=low?0x244864u:tank?0x762727u:kind==Body.Container?0x464c51u:0x31383eu;
        float height=1.179f;
        chassis.Box(V(0,height+.025f,-.27f),V(1.33f,.068f,2.38f),tint);
        steel.Rod(V(0,1.168f,0),V(0,1.195f,0),.487f,0x373635,46);
        steel.Rod(V(0,1.053f,0),V(0,1.172f,0),.051f,0x383837,24);
        metal.Rod(V(0,1.034f,0),V(0,1.059f,0),.067f,0x6a685f,24);
        for(int side=-1;side<=1;side+=2){
            float x=.514f*side;
            float width=1.201f;
            float rear=tail-.126f;
            if(!low){
                float extent=tail+1.438f;
                chassis.Box(V(x,1.207f,(tail-1.62f)*.5f),V(.143f,.112f,extent),tint);
                float toe=2.443f;
                chassis.Box(V(x,1.009f,(rear+toe)*.5f),V(.109f,.306f,rear-toe),tint);
                chassis.Box(V(x,.86f,(rear+toe)*.5f),V(.174f,.033f,rear-toe),tint);
                chassis.Beam(V(x,1.154f,2.246f),V(x,.86f,toe+.04f),.174f,.042f,tint,X);
                chassis.Box(V(width*side,1.219f,(tail-1.58f)*.5f),V(.081f,.163f,extent),tint);
                bool box=kind==Body.Container;
                float tabA=box?tail-11.997f:-1.507f,tabB=box?tail-.558f:tail-.071f;
                metal.Box(V((width+.046f)*side,1.262f,(tabA+tabB)*.5f),V(.018f,.035f,tabB-tabA),0xb4bab7);
                for(float s=-1.24f;s<tail-.32f;s+=1.46f){
                    chassis.Beam(V(x,1.193f,s),V(side*1.178f,1.194f,s),.08f,.089f,tint);
                    if(!box||s<tail-.99f)Marker(m,V(side*1.251f,1.189f,s),side);
                    if(kind!=Body.Curtain){
                        float a=Max(tabA,s+.121f),b=Min(tabB,s+.839f);
                        if(b-a>.046f)m["boards"].Box(V(side*1.252f,1.262f,(a+b)*.5f),V(.013f,.026f,b-a),0xe8c244);
                    }
                }
                if(tank&&side<0)LockerBay(m,z);
                else SideRail(m,z,side,tint);
                Locker(m,tail,side);
            }
            SplashApron(m,z,side);
        }
        Landing(m,low,tint);
        if(!low)Spare(m);
        Sill(m,tail,kind,tint);
    }
}
