using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public static partial class Botany
{
    internal static readonly string[] Plots=["goldEar","barleyEar","ryeEar","rapeseed","cornfield"];
    internal static readonly string[] Plant=["maize1","maize2","maize3"];
    public static void Cultivars(Materials mats,Instances items)
    {
        var earth=mats.Custom("mould","mould");
        earth.SetShaderParameter("loam_tex",mats.Tex("furrows.png"));
        earth.SetShaderParameter("straw_tex",mats.Tex("stubble.png"));
        earth.SetShaderParameter("gravel_nr",mats.Tex("gravel_nr.png"));
        earth.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        earth.SetShaderParameter("clay",mats.Tex("schollen.png"));
        Stubble(mats,items);
        foreach(var name in new[]{"kernel","awn","greenMaize","silk"}){
            var mat=mats.Custom(name,"stalk");
            mat.SetShaderParameter("acre_tex",mats.Tex("acre.png"));
            mat.SetShaderParameter("seed",mats.Tex(name=="kernel"?"ears.png":name=="awn"?"grain.png":"mais.png"));
            mat.SetShaderParameter("cobs",name!="kernel"&&name!="awn");
            mat.SetShaderParameter("blade",name=="awn");
            mat.SetShaderParameter("full",name=="silk");
        }
        for(int i=0;i<5;i++)items.Add(Plots[i],HarvestBlock(i),393,0,i==4?Shadow.On:Shadow.Off,VehicleArt.Fine,.423f);
        for(int i=0;i<Plant.Length;i++)items.Add(Plant[i],Maize(i),122,0,Shadow.On,VehicleArt.Fine,.32f);
    }
    static Model HarvestBlock(int type)
    {
        Model model=new();var crop=model[type==4?"greenMaize":"kernel"];
        var dice=new Dice(14019+type*741);
        for(int i=0;i<(type==4?15:42);i++){
            int across=i%5,row=i/5;
            if(type!=4){across=i%6;row=i/6;}
            float x=(across-2)*.594f+dice.Range(-.157f,.157f);
            float z=(row-1)*.86f+dice.Range(-.23f,.23f);
            if(type!=4){
                x=(across-2.5f)*.443f+dice.Range(-.227f,.282f);
                z=(row-3)*.361f+dice.Range(-.174f,.207f);
            }
            var fan=RY(dice.Range(-.45f,.46f)+(i%2)*PI*.5f);
            float w=type==4?dice.Range(.753f,1.34f):dice.Range(.387f,.643f);
            float h=dice.Range(.946f,1.22f);
            float a=type*.25f,b=a+.25f;
            float u=.49f;
            if(type==4){
                if(i%4==0){a=.024f;b=.294f;w*=1.24f;u=.511f;}
                else {a=.314f;b=.671f;w*=1.59f;}
                h*=2.38f;
            }else if(type==2)h*=1.28f;
            else if(type==3)h*=1.54f;
            var normal=(Y*.84f+fan.Z*.561f+fan.X*dice.Range(-.54f,.392f)).Normalized();
            float k=dice.Range(.74f,1.088f);
            if(type!=4){h*=.923f;w*=1.24f;}
            Card(crop,V(x,type==4?-.328f:-.181f,z),Y*h+fan.Z*.197f,fan.X*w,normal,0xffffff,
                a+.004f,.007f,b-.003f,.982f,u,k,1.36f,.04f);
        }
        if(type!=4){
            var tips=model["awn"];
            for(int i=0;i<18;i++){
                var foot=V(dice.Range(-1.456f,1.516f),-.158f,dice.Range(-1.374f,1.536f));
                var axis=RY(dice.Range(-1.51f,1.58f));
                float a=type*.25f;
                float h=dice.Range(1.03f,1.226f)*(type==3?1.52f:type==2?1.28f:1f);
                var normal=(Y*.92f+axis.Z*.399f).Normalized();
                var top=Y*h+axis.Z*dice.Range(-.124f,.152f)+axis.X*dice.Range(-.135f,.14f);
                Card(tips,foot,top,axis.X*dice.Range(.53f,.79f),normal,0xffffff,
                     a+.004f,.003f,a+.243f,.993f,.5f,dice.Range(.827f,1.088f),1.44f,.039f);
            }
        }
        return model;
    }
    static Model Maize(int index)
    {
        Model model=new();
        var straw=model["double"];
        var leaf=model["silk"];
        Dice r=new(6122+index*151);
        uint colour=index==1?0x7d8736u:index==0?0x7c902cu:0x9c9b50u;
        float h=r.Range(2.07f,2.38f);
        straw.Rod(-Y*.147f,Y*h,.024f,colour,6,false,.009f);
        for(int j=0;j<11;j++){
            float v=(j+.21f)/11;
            float angle=j*2.79f+r.Range(-.268f,.31f);
            var axis=RY(angle);
            int kind=j<2&&r.Coin(.78f)?2:r.Pick(2);
            float a=(kind==0?1147:kind==1?1330:1499)/1672f;
            float b=(kind==0?1315:kind==1?1494:1663)/1672f;
            float baseH=.123f+v*h*.882f;
            float l=r.Range(.68f,1.03f)*(1.08f-v*.38f);
            float w=r.Range(.105f,.173f);
            float stem=r.Range(.567f,.928f);
            float slope=r.Range(1.07f,2.16f)-.671f*v;
            float drift=r.Range(-.22f,.33f);
            for(int step=0;step<=8;step++){
                float s=step/8f;
                float theta=slope*s;
                var mid=Y*(baseH+l*(s*stem-.588f*s*s*s*slope))+
                        axis.Z*l*(1.12f*s-.411f*s*s)+axis.X*(drift*s*s);
                var edge=axis.X*w*(.83f+.24f*Sin(s*3.15f));
                var normal=(Y*(.172f+theta)+axis.Z*(.519f-theta)*1.6f).Normalized();
                var flex=new Vector2(.672f+.51f*v,.42f+.67f*s);
                float y=.968f-.937f*s;
                int k=leaf.Vert(mid-.5f*edge,normal.Lerp(axis.X,.18f).Normalized(),new(a,y),0xfafcef,flex);
                leaf.Vert(mid+Y*.018f,normal,new((a+b)*.5f,y),0xfafcef,flex);
                leaf.Vert(mid+.5f*edge,normal.Lerp(-axis.X,.18f).Normalized(),new(b,y),0xfafcef,flex);
                if(step>0)for(int e=0;e<2;e++)leaf.Grid(k+e-3,k+e-2,k+e+1,k+e);
            }
            if(j is 5 or 7){
                var tip=Y*baseH+axis.Z*.053f;
                straw.Ellipsoid(tip,V(.034f,.156f,.037f),0xa89544,7,5,axis*RX(.331f));
                for(int u=0;u<3;u++){
                    var bud=tip+Y*.125f+axis.Z*.044f;
                    straw.Rod(bud,bud+Y*.062f+axis.X*(u-1)*.017f,.008f,0x985732,3,false,.002f);
                }
            }
        }
        for(int i=0;i<8;i++){
            var fan=RY(i*2.397f);
            var start=Y*(h-.128f+r.Next()*.11f);
            var finish=start+Y*r.Range(.143f,.244f)+fan.Z*r.Range(.045f,.171f);
            straw.Rod(start,finish,.0062f,0xb1975e,4,false,.002f);
        }
        return model;
    }
}
