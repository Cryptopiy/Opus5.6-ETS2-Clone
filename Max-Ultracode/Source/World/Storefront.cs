using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
namespace Kammweg;
public static partial class Port
{
    internal static void Industrial(Materials mats,Instances items)
    {
        items.Add("picking",Rack(),179);
        var clad=mats.Custom("hallwall","cladding");
        clad.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        clad.SetShaderParameter("steel_tex",mats.Tex("metal.jpg"));
        clad.SetShaderParameter("patina",mats.Tex("preservative.png"));
        clad.SetShaderParameter("rust",mats.Tex("oxidation.jpg"));
        var pane=mats.Custom("clerestory","clerestory");
        pane.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        pane.SetShaderParameter("beads",mats.Tex("beading.png"));
        pane.SetShaderParameter("body",mats.Tex("pitted.png"));
        mats.Custom("workroom","workroom").SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        BerthTools(mats,items);
        items.Add("roller",Bay(0),706);
        items.Add("garnet",Bay(1),706);
        items.Add("vanbay",Bay(2),731);
        items.Add("landing",Landing(),508);
        items.Add("vents",Cooler(),673);
        var coating=mats.Custom("foundry","foundry");
        var tyres=mats.Custom("dockrubber","foundry");
        foreach(var layer in new[]{coating,tyres}){
            layer.SetShaderParameter("finish",mats.Tex("mechanical.png"));
            layer.SetShaderParameter("stain",mats.Tex("oxidation.jpg"));
            layer.SetShaderParameter("grime",mats.Tex("noise.png"));
            layer.SetShaderParameter("bead",mats.Tex("beading.png"));
            layer.SetShaderParameter("grit",mats.Tex("pitted.png"));
            layer.SetShaderParameter("clay",mats.Tex("slush.png"));
            layer.SetShaderParameter("rubber",layer==tyres);
        }
        Stacker(out var shell,out var fittings);
        items.Add("stacker",shell,601);
        var carried=Box(true,false);
        carried.Add(Box(true,true),Vector3.Zero);
        items.Add("liftload",carried,601);
        items.Add("machineRoom",fittings,153,0,Godot.GeometryInstance3D.ShadowCastingSetting.On,VehicleArt.Fine);
        items.Add("silo",BulkStore(),1900);
        items.Add("baydetail",Hardware(),246);
        Rig.TarpMaterial(mats,"storedcanvas");
        items.Add("sparevan",ReadyToLoad(),611);
    }
    const uint primrose=0xf5b624;
    static Model Bay(int colour)
    {
        Model kit=new();
        var tarp=kit["cloth"];var iron=kit["steel"];
        var gloss=kit["enamel"];var pad=kit["rubber"];
        uint canvas=colour==1?0x8e463a:colour==2?0xa9a795u:0x303338u;
        uint enamel=colour==0?0xc2bdb2u:0xd9d8d1u;
        float h=4.83f;
        pad.Box(V(0,3.114f,.118f),V(3.35f,3.97f,.21f),0x212320);
        for(int j=0;j<9;j++){
            float y=1.419f+j*.415f;
            gloss.Box(V(0,y,.229f),V(2.869f,.402f,.096f),Tint(enamel,.94f+.06f*Hash(j+colour)));
        }
        for(int j=-1;j<=1;j++){
            var p=V(.846f*j,2.669f,.29f);
            pad.Round(p,V(.654f,.309f,.081f),.038f,0x151b1a,2);
            kit["window"].Round(p+Z*.036f,V(.565f,.23f,.047f),.022f,0x516069,2);
        }
        iron.Box(V(0,1.094f,.315f),V(3.28f,.258f,.58f),0x545450);
        iron.Box(V(0,.71f,.221f),V(2.92f,.476f,.33f),0x4e5053);
        kit["black"].Box(V(0,.43f,.201f),V(2.32f,.11f,.17f),0x25231f);
        tarp.Box(V(0,h,.354f),V(3.53f,.52f,.75f),canvas);
        iron.Box(V(0,h+.25f,.37f),V(3.66f,.098f,.81f),0xb6b5aa);
        for(int k=-1;k<=1;k+=2){
            float x=1.596f*k;
            tarp.Box(V(x,2.945f,.37f),V(.32f,3.77f,.728f),canvas);
            iron.Box(V(x+.162f*k,3.086f,.37f),V(.051f,4.0f,.809f),0x676863);
            pad.Box(V(x-.29f*k,.911f,.562f),V(.288f,.669f,.44f),0x2d2b27);
            kit["enamel"].Box(V(x,.94f,.669f),V(.179f,.697f,.051f),primrose);
            kit["enamel"].Box(V(x,1.59f,.748f),V(.047f,.523f,.038f),0xe6b54d);
            kit["iron"].Box(V(x+.31f*k,1.644f,.107f),V(.209f,.318f,.199f),0x777776);
            if(colour!=2){
                var pos=V(x*1.23f,0,1.36f);
                kit["signal"].Rod(pos,pos+Y*.85f,.084f,primrose,12);
                iron.Box(pos+Y*.055f,V(.292f,.075f,.274f),0x56595a);
            }
        }
        var lamp=V(.038f,5.977f,.33f);
        iron.Box(lamp,V(.94f,.21f,.568f),0x5c615f);
        kit["street_lamp"].Box(lamp+V(0,-.076f,.19f),V(.88f,.116f,.27f),0xffead5);
        return kit;
    }
    static Model Hardware()
    {
        Model kit=new();
        for(int j=0;j<18;j++){
            float x=-1.24f+.15f*j;
            kit["iron"].Box(V(x,1.424f,.282f),V(.022f,.286f,.014f),0x797875);
        }
        for(int i=-1;i<=1;i+=2){
            kit["black"].Box(V(i*1.19f,1.44f,.314f),V(.263f,.116f,.036f),0x232422);
            var col=V(1.993f*i,0,1.34f);
            kit["galva"].Box(col+Y*.856f,V(.14f,.03f,.14f),0x87806b);
            for(int j=0;j<7;j++){
                float h=.69f+j*.08f;
                kit["black"].Beam(V(i*1.52f,h,.699f),V(i*1.66f,h+.071f,.699f),.041f,.043f,0x20201f,Z);
            }
            kit["red"].Box(V(1.902f*i,1.685f,.22f),V(.06f,.04f,.035f),0xfc4a15);
        }
        return kit;
    }
    static Model Landing()
    {
        Model kit=new();
        var steel=kit["galva"];var rail=kit["signal"];
        steel.Box(V(0,1.17f,.81f),V(1.89f,.132f,1.72f),0x888d90);
        kit["iron"].Box(V(0,2.51f,.056f),V(1.48f,2.65f,.14f),0x242522);
        steel.Box(V(0,2.51f,.147f),V(1.341f,2.5f,.08f),0x929595);
        kit["window"].Box(V(.22f,2.81f,.19f),V(.36f,.83f,.056f),0x263336);
        kit["street_lamp"].Box(V(0,3.987f,.195f),V(.86f,.16f,.184f),0xffebc3);
        for(int i=-1;i<=1;i+=2){
            float x=.852f*i;
            steel.Box(V(x,.587f,1.54f),V(.125f,1.19f,.142f),0x737576);
            rail.Rod(V(x,1.208f,1.54f),V(x,2.357f,1.54f),.043f,primrose,8);
            for(float h=1.729f;h<2.4f;h+=.601f){
                rail.Rod(V(x,h,.125f),V(x,h,1.54f),.041f,primrose,8);
                rail.Rod(V(x,h,1.54f),V(x,h-1.11f,3.491f),.043f,primrose,8);
            }
            steel.Box(V(x,.064f,3.481f),V(.239f,.133f,.251f),0x6f6c67);
            rail.Rod(V(x,.03f,3.481f),V(x,1.24f,3.481f),.043f,primrose,7);
            steel.Beam(V(x,.1f,3.49f),V(x,1.14f,1.57f),.117f,.228f,0x666969);
        }
        for(int j=0;j<6;j++)
            steel.Box(V(0,.204f+.163f*j,3.29f-.3f*j),V(1.68f,.117f,.298f),0x9ca1a5);
        return kit;
    }
    static Model Cooler()
    {
        Model kit=new();
        kit["steel"].Box(default,V(3.21f,1.67f,1.94f),0xbbbdbb);
        for(int i=-1;i<=1;i+=2){
            var c=V(.78f*i,0,1);
            kit["black"].Rod(c-Z*.081f,c+Z*.095f,.683f,0x262b29,14);
            for(int j=0;j<10;j++)
                kit["steel"].Box(c+Y*(j*.137f-.627f)+Z*.113f,V(1.182f,.039f,.086f),0x6a6d69);
        }
        return kit;
    }
}
