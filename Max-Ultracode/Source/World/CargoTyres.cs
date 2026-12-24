using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class Port
{
    const float RearTruck=2.388f,FrontTruck=-2.623f,RubberLine=.923f;
    static void ReachWheel(Model m,Model small,int side,bool forward)
    {
        float depth=forward?.508f:.639f;
        float seat=forward?1.746f:1.602f;
        float station=forward?FrontTruck:RearTruck;
        var axis=X*side;
        var hub=V(0,RubberLine,station);
        var tread=m["dockrubber"];var guard=m["foundry"];var latch=small["foundry"];
        var metal=small["gunmetal"];var bolts=small["iron"];
        guard.Rod(hub,hub+axis*seat,.293f,0x353433,13);
        for(int i=0;i<=(forward?1:0);i++){
            var mid=hub+axis*(seat-(depth+.076f)*i);
            float d=depth*.5f;
            tread.Lathe(mid,axis,[
                (-d*.721f,.472f),(-d*.97f,.522f),(-d,.642f),(-d*.931f,.791f),(-d*.797f,.874f),(-d*.31f,.882f),
                (d*.32f,.882f),(d*.836f,.876f),(d*.964f,.811f),(d,.679f),(d*.981f,.566f),(d*.893f,.504f),(d*.73f,.477f)],0x393635,34);
            int k=tread.Count;
            const int count=22;
            for(int j=0;j<count;j++)for(int l=-1;l<=1;l+=2){
                var b=RX(Tau*(j+.21f*l+.17f*i)/count);
                var contact=mid+b.Y*.865f;
                Vector3 Block(float x,float z)=>contact+axis*(x*l)+b.Z*z;
                Vector3[] shoe=[Block(.005f,-.161f),Block(d*.767f,-.044f),Block(d*.969f,-.035f),
                                Block(d*.999f,.087f),Block(d*.725f,.129f),Block(.011f,.023f)];
                tread.Plate(shoe,b.Y*.053f,0x42413e);
                if(i==0){
                    var lip=mid+b.Y*.819f+axis*(l*d*.971f)+b.Z*.013f;
                    tread.Box(lip,V(.034f,.121f,.112f),0x373433,b*RY(.047f*side));
                }
            }
            // Flat ground-contact section, narrow damp patches between the shoes.
            for(int j=k;j<tread.Count;j++){
                var spot=tread.Points[j];
                if(spot.Y<.004f)tread.Points[j]=V(spot.X,.003f,spot.Z);
            }
            var centre=mid+axis*d;
            if(i==1){
                guard.Rod(mid-axis*d,mid+axis*d,.484f,0x343338,16);
                continue;
            }
            tread.Torus(centre-axis*.006f,axis,.688f,.011f,0x282522,37,5);
            tread.Torus(centre+axis*.001f,axis,.593f,.009f,0x433f37,37,5);
            guard.Lathe(centre,axis,[(-depth,.477f),(-.052f,.481f),(-.012f,.515f),(.027f,.514f),(.037f,.484f),
                            (.013f,.438f),(-.107f,.409f),(-.151f,.379f),(-.152f,.257f),(-.112f,.221f),(.029f,.206f)],0x797267,29,false);
            var boss=centre+axis*.04f;
            guard.Rod(centre-axis*.167f,boss,.207f,0x494948,17);
            guard.Rod(boss-axis*.014f,boss+axis*.039f,.168f,0x4c4945,15,true,.151f);
            metal.Torus(centre-axis*.129f,axis,.286f,.026f,0x463d33,25,6);
            for(int j=0;j<10;j++){
                var n=RX(.62831853f*j).Y;
                var lug=centre-axis*.073f+n*.336f;
                bolts.Rod(lug-axis*.083f,lug-axis*.042f,.048f,0x423629,9);
                latch.Rod(lug-axis*.043f,lug,.034f,0x897761,6);
                metal.Rod(lug,lug+axis*.027f,.021f,0x5e4937,7);
                var cap=boss+n*.175f;
                metal.Rod(cap-axis*.012f,cap+axis*.039f,.019f,0x6f665a,6);
            }
            var pipe=centre+Y*.396f+axis*.012f;
            bolts.Rod(pipe,pipe-axis*.092f,.014f,0x302b27,6);
            bolts.Disk(pipe+axis*.037f,axis,.017f,0x443630,6);
        }
    }
}
