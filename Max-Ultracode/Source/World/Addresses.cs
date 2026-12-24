using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static System.MathF;
namespace Kammweg;

public static partial class Town
{
    static readonly int[] StreetStops=[24873,24892,24910,24930,24947,24964,24982,25001,25021,25043,25062,25081,25099,25116,25137,25158,25179,25234,25251,25324,25438,25458,25499,25518,25536,25555,25576,25592,25608,25627,25645,25661,25679,25696,25713,25732];
    // Front doors on the same road use a shared sequence. The two sides
    // have opposite parity and a gap is left for plots yet to be built on.
    internal static void StreetNumber(Model m,Model detail,float station,int side,float centre)
    {
        int road=station>26000?26600:station>24000?24840:3900;
        int step=station>26000||station<20000?(int)((station-road)*.08927f):
            Array.BinarySearch(StreetStops,(int)station);
        if(step<0)step=~step;
        int no=Math.Clamp(step,0,49)*2+(side==1?1:0);
        var anchor=V(centre+.984f,2.088f,.024f);
        var plate=m["nummer"];
        var line=m["iron"];
        float wide=.226f;
        line.Box(anchor-Z*.018f,V(wide+.013f,.18f,.027f),0x474037);
        plate.Rect(anchor,X*wide,-Y*.174f,0xfdfdf7,Z,.0989f,.0989f,new(.00055f+(no%10)*.1f,.00055f+no/10*.1f));
        for(int i=-1;i<2;i+=2){
            var p=anchor+X*(wide*.399f*i);
            detail["iron"].Rod(p-Z*.008f,p+Z*.007f,.006f,0x897761,6);
        }
    }

    static void RegisterBrick(Materials mats)
    {
        var fig=mats.Custom("nummer","print");
        fig.SetShaderParameter("ink",mats.Tex("nummer.png"));
        fig.SetShaderParameter("dust",mats.Tex("noise.png"));
        fig.SetShaderParameter("metal",.279f);
        var stock=mats.Custom("backstein","backstein",true);
        stock.SetShaderParameter("brick",mats.Tex("backstein.png"));
        stock.SetShaderParameter("form",mats.Tex("form.jpg"));
        stock.SetShaderParameter("limescale",mats.Tex("kalk.png"));
        stock.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        stock.SetShaderParameter("nicks",mats.Tex("plaster_nr.png"));
        var vine=mats.Custom("spalier","leaves");
        vine.SetShaderParameter("crown",mats.Tex("laubwerk.png"));
        vine.SetShaderParameter("reach",new Vector4(0,0,2600,3000));
        vine.SetShaderParameter("balance",V(1.08f,1,.86f));
        vine.SetShaderParameter("below",.66f);vine.SetShaderParameter("cut",.35f);vine.SetShaderParameter("flexible",.13f);
        var pane=mats.Custom("pineframe","pineframe",true);
        pane.SetShaderParameter("wood",mats.Tex("pfahl.png"));
        pane.SetShaderParameter("dust",mats.Tex("noise.png"));
    }

    // Some lots would have received adjacent copies of the large dormer plan
    // in the original subdivision. Their entrances and open space stay fixed.
    internal static int StreetPlan(int planned,int side,float station,float width)
    {
        int house=(int)station;
        int id=(side,house) switch{
            (-1,24910) or (1,26749)=>24,
            (-1,24982) or (1,26784)=>25,
            (-1,25099)=>26,
            (1,25661)=>27,
            _=>planned
        };
        return Plans[id].Breadth+3.01f<width?id:planned;
    }
}
