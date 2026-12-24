using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    void BumperRack(float floor)
    {
        float drop=LocalVan?.337f:Seabox?.394f:.387f;
        float hub=LocalVan?.657f:Seabox?.728f:.694f;
        uint tint=Seabox?0x8c332fu:0x36393au;
        var post=Seabox?DoorMetal:Trim;
        float rear=E-.067f;
        var underride=V(0,drop,rear+.014f);
        post.Box(V(0,hub+.044f,rear-.101f),V(1.429f,.212f,.209f),tint);
        Gasket.Box(V(0,hub,rear+.016f),V(.711f,.219f,.083f),0x212629);
        Plate(V(0,hub,rear+.062f),1,1.08f);
        post.Box(V(0,hub+.119f,rear+.063f),V(.431f,.039f,.069f),tint);
        if(!far)Pilot.Box(V(0,hub+.101f,rear+.071f),V(.331f,.009f,.019f),0xbab9a8);
        DoorMetal.Round(underride,V(spec.Width-.106f,.129f,.126f),.026f,
            Seabox?0x88312au:LocalVan?0x444543u:0x999c9b,Fillet);
        if(!far)Trim.Box(underride+V(0,-.056f,.062f),V(spec.Width-.137f,.012f,.014f),0x60615c);
        for(int i=-1;i<=1;i+=2){
            var mount=V(.526f*i,(drop+floor)*.5f,rear-.091f);
            post.Box(mount,V(.139f,floor-drop-.02f,.187f),tint);
            if(!far){
                post.Box(mount+Z*.081f,V(.156f,floor-drop-.023f,.069f),Seabox?0x933f34u:0x414346u);
                var strip=underride+V((W-.297f)*i,.002f,.067f);
                Tape.Box(strip,V(.239f,.043f,.014f),Seabox?0xa9a9a2u:0x94161cu);
                Gasket.Box(underride+X*i*(W-.059f),V(.058f,.139f,.136f),0x222527);
                Trim.Box(V(.873f*i,floor-.215f,E-.188f),V(.525f,.164f,.309f),tint);
                Gasket.Box(V((W-.148f)*i,floor-.12f,E+.011f),V(.12f,.146f,.136f),0x272b2c);
                if(close)for(int j=0;j<=4;j++){
                    var pin=mount+V(0,(floor-drop)*(.184f*j-.322f),.117f);
                    post.Rod(pin,pin+Z*.007f,.019f,0x292c2d,8);
                    Alloy.Rod(pin+Z*.004f,pin+Z*.016f,.013f,0x999b96,6);
                }
            }
            var lamps=V((W-.339f)*i,hub,E-.088f);
            Gasket.Round(lamps,V(.552f,.217f,.214f),.038f,0x1d2123,Fillet);
            if(!far){
                post.Box(lamps-Z*.157f,V(.539f,.16f,.215f),tint);
                Alloy.Round(lamps+Z*.103f,V(.518f,.178f,.032f),.015f,0x7d7e7b,Fillet);
                Trim.Round(lamps+Z*.117f,V(.491f,.158f,.029f),.014f,0x312321,Fillet);
            }
            var light=lamps+Z*.134f;
            for(int j=0;j<4;j++){
                var site=light+X*((j-1.5f)*.119f*i);
                var lens=j==0?Shell:j==3?Amber:Tail;
                uint rgb=j==0?0xc1bba8u:j==3?0xcb5621u:j==1?0xad1514u:0xeb2617u;
                if(!close){
                    lens.Box(site,V(.116f,.135f,.047f),rgb);
                    continue;
                }
                lens.Round(site,V(.115f,.135f,.043f),.02f,rgb,2);
                for(int k=-2;k<=2;k++)
                    lens.Box(site+V(0,.019f*k,.022f),V(.093f,.006f,.009f),j==0?0x949997u:j==3?0xee8f37u:0xee3a22u);
                for(int k=-1;k<=1;k+=2){
                    var pin=site+V(.041f*k,.05f,.023f);
                    Trim.Rod(pin,pin+Z*.004f,.005f,0x4c4946,6);
                }
                if(Chilled){
                    Tail.Tube([site+V(-.044f,.054f,.026f),site+V(.034f,.054f,.026f),
                        site+V(.052f,.033f,.026f),site+V(.052f,-.049f,.026f)],.008f,0xec2c1f,6);
                }
            }
            Glare.Sprite(pieces["glare"],light+Z*.052f,Z,.669f,0xff301e,-3);
            if(!far){
                var marker=V(i*(W+.009f),hub+.161f,E-.075f);
                Trim.Rod(marker-X*.24f*i,marker,.017f,0x272a2b,7);
                Gasket.Rod(marker-Z*.067f,marker+Z*.047f,.036f,Dark,9);
                Tail.Disk(marker+Z*.049f,Z,.021f,0xd73121,10);
                Warm.Disk(marker-Z*.069f,-Z,.028f,0xec8d32,10);
                if(!LocalVan){
                    var apron=V(i*(W-.342f),.315f,E-.29f);
                    Gasket.Box(apron,V(.503f,.397f,.031f),0x212324);
                    if(close)Consign(Chilled?2:Seabox?3:1,apron+V(0,-.102f,.023f),
                        X*.281f,Y*.091f,0xb7b6ac);
                }
            }
        }
    }
}
