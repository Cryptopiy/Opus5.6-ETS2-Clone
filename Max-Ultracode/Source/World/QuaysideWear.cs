using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class Port
{
    internal static void Windswept(Materials mats,Instances items)
    {
        foreach(var (name,code,size,strength) in new (string,int,float,float)[]{
            ("wharfblue",0,.628f,.65f),("hatch",1,1.354f,.79f),("freshsteel",1,.857f,.332f),
            ("scrap",2,.874f,1f),("skidblue",3,1.471f,.93f),("span",0,.321f,.73f),
            ("comb",0,.654f,.52f),("postmat",1,1.64f,.51f),
            ("crane_yellow",4,.613f,.812f),("flame",5,1.241f,.79f),("gunmetal",6,.947f,.78f),("oakreel",7,.577f,.908f),
            ("counter",1,.492f,.41f),("lead",6,.49f,.31f)}){
            var coat=mats.Custom(name,"coastalcoat");
            coat.SetShaderParameter("item",code);
            coat.SetShaderParameter("scale",size);
            coat.SetShaderParameter("worn",strength);
            coat.SetShaderParameter("on_arm",code>=4||name is "span" or "comb" or "counter");
            coat.SetShaderParameter("flecks",mats.Tex(code>=4?"mechanical.png":"preservative.png"));
            coat.SetShaderParameter("corrosion",mats.Tex("oxidation.jpg"));
            coat.SetShaderParameter("speckle",mats.Tex("pitted.png"));
            coat.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
            coat.SetShaderParameter("water",mats.Tex("beading.png"));
        }
        var print=mats.Custom("yard","print");
        print.SetShaderParameter("ink",mats.Tex("yardprint.png"));
        print.SetShaderParameter("dust",mats.Tex("noise.png"));
        print.SetShaderParameter("metal",.267f);
        items.Add("floodlight",Floodlight(),1400);
        items.Add("bluewood",Stillage(),128);
        items.Add("wheely",ScrapSkip(),241);
        items.Add("yardrack",FreightCage(),177);
        items.Add("gatebar",Protect(),274);
        items.Add("wallset",CrewHatch(),285);
        items.Add("drum",Fireline(),129);
        items.Add("service",MotorRoom(),338);
        items.Add("linkbox",CableCutout(true),139);
    }
    public static void Notice(Model m,int index,Vector3 p,Vector3 right,Vector3 up)
    {
        m["yard"].Rect(p,right,-up,White,right.Cross(up).Normalized(),.25f,.125f,new(index%4*.25f,index/4*.125f));
    }
}
