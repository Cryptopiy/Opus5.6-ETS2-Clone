using Godot;
using System;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;

public enum Tractor { Veldra, Rovant, Brannar }
public enum Body { Curtain, Tanker, Container, Lowbed }
public enum Hub { Alloy, Graphite, Bright }

public sealed class Garage
{
    public Tractor Tractor=Tractor.Veldra;
    public Body Trailer=Body.Curtain;
    public Hub Hub=Hub.Alloy;
    public uint Paint=Catalog.Tones[0];
    public bool RoofLamps, Bar, Beacon, Personal=true, Gloves;
    public Garage Clone()=>(Garage)MemberwiseClone();
    public void Select(Tractor type)
    {
        Tractor=type;Paint=Catalog.Tones[(int)type];
        Bar=type==Tractor.Rovant;
        RoofLamps=Beacon=type==Tractor.Brannar;
    }
}
public readonly record struct TruckSpec(string Name,string Series,int Hp,float Base,float Tip,float DriverX,
    float Eye,float Kingpin,float Hitch,bool Tandem,float Height,float Mass,int Cylinders)
{
    public float Front=>-Base-Tip;
    public float Aft=>-Base+1.01f;
    public float EyeZ=>-Base-.11f;
    public float Rear=>Tandem?1.56f:1.04f;
}
public static class Catalog
{
    public static readonly TruckSpec[] Specs=[
        new("VELDRA","S 540",540,3.55f,1.44f,-.574f,2.664f,-.15f,1.174f,false,3.97f,7970,6),
        new("ROVANT","I 460",460,3.74f,1.43f,-.544f,2.546f,-.33f,1.174f,false,3.82f,7460,6),
        new("BRANNAR","T 600",600,3.98f,1.48f,-.581f,2.505f,-.38f,1.174f,true,3.53f,9450,8)];
    public static readonly string[] Bodies={"Шторный тент","Автоцистерна","Контейнер 40′","Низкорамная платформа"};
    public static readonly string[] Freight={"Бумага в рулонах","Дизельное топливо","Морской контейнер","Промышленные узлы"};
    public static readonly string[] Rims={"Сплав","Графит","Хром"};
    public static readonly int[] Tons=[18,24,21,23];
    public static readonly float[] PivotRear=[8.03f,7.53f,7.83f,8.69f];
    public static readonly float[] Tail=[11.98f,11.38f,11.31f,12.77f];
    public static readonly uint[] Tones=[0x214f6c,0xeee4d0,0x823337,0x1d5e59,0x292d34,0xbc7544,0x8c969d,0xc0ad45,0xeeeeeb,0x483a5c];
    public static readonly string[] Colours={"Балтика","Слоновая кость","Гранат","Малахит","Базальт","Медь","Титан","Мёд","Фарфор","Слива"};
    public static TruckSpec Vehicle(Tractor k)=>Specs[(int)k];
}

public static partial class VehicleArt
{
    public const float Radius=.514f;
    public const uint Outside=4,Load=8,Inside=2,Bodywork=32;
    public const uint Fine=8192;
    public const uint WorldMask=1|16|64|128|1024;
    // Selections and sunlight prepared for one class of cameras. The eye takes the full key
    // light. Mirrors, polished panels and water take coarser batches and a short light.
    public const uint Caster=1u<<20,Aside=1u<<21,Shore=1u<<22,KeyLight=1u<<23,SideLight=1u<<24,Boulder=1u<<25;
    // The engine drops casters from the sunlight as well when the camera lacks their layer.
    public const uint Lens=Fine|KeyLight|Caster,Return=Aside|SideLight,Puddle=Shore|SideLight;
    public static void Register(Materials mats)
    {
        mats.Standard("bay_cover",.367f,.119f,true,.082f);
        var barrel=mats.Custom("silo","silo");
        barrel.SetShaderParameter("salt",mats.Tex("slush.png"));
        barrel.SetShaderParameter("wear",mats.Tex("runmark.png"));
        barrel.SetShaderParameter("beads",mats.Tex("beading.png"));
        barrel.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        var wheel=mats.Custom("spindle","spindle");
        wheel.SetShaderParameter("dust",mats.Tex("noise.png"));
        wheel.SetShaderParameter("grit",mats.Tex("slush.png"));
        wheel.SetShaderParameter("scars",mats.Tex("runmark.png"));
        wheel.SetShaderParameter("beads",mats.Tex("beading.png"));
        var tyre=mats.Custom("tyre","tyre");
        tyre.SetShaderParameter("rubber",mats.Tex("sidewall.png"));
        tyre.SetShaderParameter("fling",mats.Tex("slush.png"));
        tyre.SetShaderParameter("scoring",mats.Tex("runmark.png"));
        tyre.SetShaderParameter("dirt",mats.Tex("noise.png"));
        foreach(var name in new[]{"print","silverprint"}){
            var plate=mats.Custom(name,"print");
            plate.SetShaderParameter("ink",mats.Tex("lettering.png"));
            plate.SetShaderParameter("dust",mats.Tex("noise.png"));
            plate.SetShaderParameter("metal",name=="silverprint"?.76f:.06f);
        }
        foreach(var name in new[]{"boards","waymarks","manifest"}){
            var m=mats.Custom(name,"fascia");
            m.SetShaderParameter("ink",mats.Tex(name=="manifest"?"manifest.png":"waymarks.png"));
            m.SetShaderParameter("slurry",mats.Tex("slush.png"));
            m.SetShaderParameter("dirt",mats.Tex("noise.png"));
            m.SetShaderParameter("drops",mats.Tex("beading.png"));
            m.SetShaderParameter("wear",mats.Tex("runmark.png"));
            m.SetShaderParameter("stencil",name!="boards");
        }
        foreach(var name in new[]{"coach","haul","deck","coachcut","tow_iron","enclosure","ribs","brushed"}){
            var m=mats.Custom(name,"coach");
            m.SetShaderParameter("paint",name.StartsWith("coach")?C(Catalog.Tones[0]):Colors.White);
            m.SetShaderParameter("dust",mats.Tex("oxidation.jpg"));
            m.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
            m.SetShaderParameter("salt",mats.Tex("slush.png"));
            m.SetShaderParameter("grain",mats.Tex("runmark.png"));
            m.SetShaderParameter("film",mats.Tex("beading.png"));
            if(name=="brushed"){
                m.SetShaderParameter("finish",new Vector4(.287f,.903f,.746f,.061f));
                m.SetShaderParameter("grind",1f);
            }
            if(name=="tow_iron")m.SetShaderParameter("finish",new Vector4(.413f,.555f,.907f,.096f));
            if(name=="ribs")m.SetShaderParameter("finish",new Vector4(.428f,.276f,.721f,.111f));
            if(name=="enclosure")m.SetShaderParameter("finish",new Vector4(.52f,.163f,.972f,.042f));
            if(name=="haul")m.SetShaderParameter("finish",new Vector4(.41f,.25f,.76f,.25f));
            if(name=="deck")m.SetShaderParameter("finish",new Vector4(.46f,.3f,.98f,.15f));
        }
        mats.Custom("treadplate","punched").SetShaderParameter("grit",mats.Tex("noise.png"));
        mats.Custom("grille","mesh").SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        mats.Custom("lamp_bowl","lamp_bowl");
        var glass=mats.Custom("head_glass","head_glass");
        glass.SetShaderParameter("debris",mats.Tex("slush.png"));
        glass.SetShaderParameter("film",mats.Tex("beading.png"));
        glass.SetShaderParameter("grime",mats.Tex("runmark.png"));
        var windshield=mats.Custom("windscreen","windscreen");
        windshield.SetShaderParameter("dust",mats.Tex("noise.png"));
        windshield.SetShaderParameter("beads",mats.Tex("beading.png"));
        windshield.SetShaderParameter("safety",mats.Tex("laminate.png"));
        mats.Custom("undercar","undercar");
        mats.Finish("crest",.225f,.812f,.117f,.077f,.35f);
        mats.Finish("inox",.114f,.972f,.086f,.073f,.26f);
        var belts=mats.Custom("webbing","webbing",true);
        belts.SetShaderParameter("dirt",mats.Tex("noise.png"));
        belts.SetShaderParameter("film",mats.Tex("beading.png"));
        foreach(var name in new[]{"sawn","oilcloth"}){
            var surface=mats.Custom(name,name,name=="sawn");
            bool plank=name=="sawn";
            surface.SetShaderParameter(plank?"strips":"canvas",mats.Tex(plank?"sawn.png":"canvas.png"));
            surface.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
            surface.SetShaderParameter("drips",mats.Tex("beading.png"));
            surface.SetShaderParameter("stain",mats.Tex("runmark.png"));
        }
        foreach(var name in new[]{"shipyard","exposed"}){
            var zinc=mats.Custom(name,"yards");
            zinc.SetShaderParameter("zinc",name=="exposed");
            zinc.SetShaderParameter("steel",mats.Tex("oxide.png"));
            zinc.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
            zinc.SetShaderParameter("streak",mats.Tex("runmark.png"));
            zinc.SetShaderParameter("spray",mats.Tex("slush.png"));
            zinc.SetShaderParameter("drips",mats.Tex("beading.png"));
        }
        var corten=mats.Custom("containersteel","corten");
        corten.SetShaderParameter("primer",mats.Tex("corten.png"));
        corten.SetShaderParameter("ink",mats.Tex("waymarks.png"));
        corten.SetShaderParameter("dirt",mats.Tex("noise.png"));
        corten.SetShaderParameter("slurry",mats.Tex("slush.png"));
        corten.SetShaderParameter("drops",mats.Tex("beading.png"));
        corten.SetShaderParameter("wear",mats.Tex("runmark.png"));
        mats.Emit("drl",2.4f,1);
        mats.Emit("lamps",5.2f,0);mats.Emit("rear",2.16f,1);
        mats.Emit("left",4.92f,0);mats.Emit("right",4.92f,0);
        var prism=mats.Custom("prism","prism");
        prism.SetShaderParameter("flecks",mats.Tex("noise.png"));
        prism.SetShaderParameter("drops",mats.Tex("beading.png"));
        mats.Custom("strobe","strobe").SetShaderParameter("flecks",mats.Tex("noise.png"));
        mats.Emit("flash",2.3f,0);mats.Emit("reverse",3.9f,0);
        mats.Emit("winch",3.64f);mats.Emit("sides",1.24f,.41f);
    }
    public static void Mark(Model m,int index,Vector3 center,Vector3 right,Vector3 up,bool plate=false,uint rgb=White)
    {
        // The narrow licence inserts use only the middle half of their cells.
        float y=index<8?.25f:0;
        var normal=right.Cross(up).Normalized();
        m[plate?"silverprint":"print"].Rect(center,right,-up,rgb,normal,.25f,.125f*(1-2*y),new Vector2(index%4*.25f,(index/4+y)*.125f));
    }
    public static void Plate(Model m,int id,Vector3 p,Basis b)
    {
        m["black"].Round(p,V(.556f,.144f,.029f),.011f,0x1c1e1e,2,b);
        Mark(m,id,p+b.Z*.0155f,b.X*.52f,b.Y*.115f);
        foreach(int s in new[]{-1,1})m["steel"].Disk(p+b.X*(s*.233f)+b.Z*.0165f,b.Z,.0057f,0x716e67,7);
    }
    public static string Turn(int sign)=>sign<0?"left":"right";
}
