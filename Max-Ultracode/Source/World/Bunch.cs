using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>Single plants set by the older planting code: seed heads at a fence, flowers
/// in a pasture, weeds along a yard. They are cut from the sheet of the sward and take its
/// light, dryness, snow and wind, so a clump belongs to the meadow it stands in.</summary>
public static partial class Botany
{
    internal static readonly string[] Tufts={"tailgrass","bent","sedge","quaking","chervil","tansy","chicory","clover"};
    internal static readonly string[] Flowers={"oat","achillea","willowherb","buttercup"};
    internal static readonly string[] Wayside={"sorrel","plantain","mayweed","foxtail"};
    // Tiles of fl2_gras: 0 lush, 1 bent, 2 couch, 3 meadow grass, 4 dry reed grass, 5 oat grass,
    // 6 timothy, 7 sedge, 8 lawn, 9 hawkbit, 10 small daisies, 11 thin panicles, 12 wild carrot,
    // 13 clover and buttercup, 14 oxeye daisy, 15 knapweed and cornflower.
    static void RegisterBunches(Materials mats,Instances items)
    {
        var m=mats.Custom("bunch","gras");
        m.SetShaderParameter("sheet",mats.Tex("fl2_gras.res"));
        m.SetShaderParameter("field_tex",mats.Tex("fl_feld.png"));
        m.SetShaderParameter("planted",true);
        int key=0;
        void Add(string id,float tall,float wide,params int[] tiles)
            =>items.Add(id,Bunch(++key,tall,wide,tiles),112,0,Shadow.Off,VehicleArt.Fine,.21f);
        Add("tailgrass",.98f,.22f,6,6,1,0);
        Add("bent",1.0f,.20f,3,5,3,0);
        Add("sedge",.86f,.18f,7,0,7,1);
        Add("quaking",1.04f,.22f,4,5,2,4);
        Add("chervil",1.12f,.17f,12,0,12,3);
        Add("tansy",.94f,.20f,13,1,13,0);
        Add("chicory",1.02f,.17f,15,0,15,3);
        Add("clover",.76f,.24f,13,8,13,0);
        Add("oat",1.02f,.16f,5,3,5);
        Add("achillea",1.06f,.15f,12,14,0);
        Add("willowherb",1.04f,.16f,15,13,3);
        Add("buttercup",.92f,.18f,13,14,0);
        Add("sorrel",.96f,.25f,2,11,1,0);
        Add("plantain",.60f,.27f,8,9,8,2);
        Add("mayweed",.92f,.22f,14,10,14,0);
        Add("foxtail",1.0f,.24f,6,3,11,0);
        Add(Grass[0],.86f,.26f,0,1,7,0);
        Add(Grass[1],1.02f,.24f,4,5,4,2);
        Add(Grass[2],1.0f,.20f,12,14,0);
        Add(Grass[3],.90f,.24f,13,9,3,0);
        items.Add(Grass[4],Nettles(67),160,0,Shadow.Off,VehicleArt.Fine,.26f);
        items.Add(Grass[5],Leafy(53,false),160,0,Shadow.Off,VehicleArt.Fine,.26f);
    }
    // One unit is the height and about the width of a plant.
    static Model Bunch(int key,float tall,float wide,int[] tiles)
    {
        Model m=new();var g=m["bunch"];
        var r=new Dice(90911+key*613);
        const int cards=5;
        for(int i=0;i<cards;i++){
            int tile=tiles[i%tiles.Length];
            var fan=RY(i*2.39f+r.Range(-.3f,.3f));
            float h=tall*(i==0?1.06f:r.Range(.70f,1.04f)),w=h*r.Range(1.06f,1.36f);
            var foot=RY(r.Next()*Tau).Z*(wide*Sqrt(r.Next()));
            // One card of a clump lies half over, from above it covers the root.
            bool lodged=i==cards-1;
            float lean=lodged?r.Sign()*.62f*h:r.Range(-.20f,.20f)*h;
            if(lodged)h*=.66f;
            float dry=tile is 4 or 5?.76f:tile is 2 or 3 or 11?.20f:tile>=12?.10f:0;
            float u0=tile%4*.25f+.002f,u1=u0+.246f,v0=tile/4*.25f+.002f;
            if(r.Coin())(u0,u1)=(u1,u0);
            float seed=(i==0?.02f:lodged?.80f:.10f+.17f*i)+r.Next()*.10f;
            var up=(Y*.94f+fan.Z*r.Range(-.24f,.24f)).Normalized();
            for(int k=0;k<=2;k++){
                float t=k*.5f;
                var c=foot+Y*(t*h-.05f*(1-t))+fan.Z*(lean*t*t);
                int v=g.Vert(c-fan.X*(w*.5f),up,new(u0,v0+.2455f*(1-t)),new Color(1,1,1,dry),new(t,seed));
                g.Vert(c+fan.X*(w*.5f),up,new(u1,v0+.2455f*(1-t)),new Color(1,1,1,dry),new(t,seed));
                if(k>0)g.Grid(v-2,v-1,v+1,v);
            }
        }
        return m;
    }
}
