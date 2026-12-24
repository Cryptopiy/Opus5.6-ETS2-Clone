using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    void RearPanel(float floor)
    {
        float height=H-floor;
        float mid=(H+floor)*.5f;
        uint tint=Chilled?0xe0e0d9u:0xd9d8d2u;
        uint rim=Seabox?0x384954u:LocalVan?0xaaa9a1u:0x858989u;
        var edge=Seabox?PaintedSteel:Trim;
        foreach(int j in new[]{-1,1}){
            float top=j>0?H-.053f:floor+.011f;
            edge.Box(V(0,top,E-.041f),V(W*2-.092f,.118f,.1f),rim);
            if(!far){
                Alloy.Box(V(0,top-j*.058f,E+.011f),V(W*2-.129f,.012f,.008f),Seabox?0x57524du:0x9b9e9fu);
                if(close)for(int k=-5;k<=5;k++){
                    var lug=V(k*.206f,top,E+.008f);
                    Trim.Rod(lug,lug+Z*.009f,.0095f,Seabox?0x423e38u:0x636661u,6);
                }
            }
        }
        for(int i=-1;i<=1;i+=2){
            float x=i*(W-.047f);
            var border=V(x,mid,E-.036f);
            edge.Box(border,V(.087f,height-.059f,.099f),rim);
            var panel=V((W*.46f)*i,mid-.032f,E-.046f);
            if(Seabox)SteelDoor(i,floor);
            else{
                Gasket.Box(panel,V(W-.067f,height-.164f,.088f),0x212426);
                DoorMetal.Box(panel+Z*.021f,V(W-.125f,height-.231f,.064f),tint);
                if(!LocalVan){
                    var strip=V(x-i*.091f,mid-.026f,E+.011f);
                    Tape.Box(strip,V(.047f,height-.323f,.009f),0xa92126);
                    for(int j=-1;j<=1;j+=2){
                        var end=V(i*(W-.103f)*.5f,mid-.026f+j*(height*.5f-.174f),E+.016f);
                        Tape.Rect(end,X*(W-.123f),-Y*.048f,0xaf1d26,Z);
                    }
                }
            }
            if(Seabox){
                Consign(9,V(i*.82f,H-.058f,E+.018f),X*.285f,Y*.072f);
                for(int j=-1;j<=1;j+=2){
                    var corner=V(i*(W-.077f),j>0?H-.058f:floor+.023f,E+.024f);
                    PaintedSteel.Round(corner,V(.156f,.149f,.056f),.021f,0x765540,Fillet);
                    if(!far)Gasket.Round(corner+Z*.03f,V(.061f,.081f,.019f),.009f,0x13181a,Fillet);
                }
            }else{
                var upper=V(i*(W-.156f),H-.062f,E+.026f);
                Gasket.Box(upper,V(.191f,.083f,.062f),0x212629);
                Tail.Box(upper+Z*.035f,V(.117f,.041f,.018f),0xd72714);
                if(close)for(int j=-1;j<=1;j+=2)Tail.Disk(upper+V(j*.027f,0,.048f),Z,.012f,0xff6031,6);
            }
            if(!LocalVan){
                int bars=Seabox?2:1;
                for(int j=0;j<bars;j++){
                    var rod=V(i*(j>0?.613f:Seabox?.224f:Chilled?.157f:.222f),mid,E+.046f);
                    Drawbar(rod,i,j,floor);
                }
                Hinges(floor,i);
                if(!Seabox){
                    var board=Chilled?V(i*(W-.295f),floor+.569f,E+.027f):V(i*.718f,floor+.362f,E+.026f);
                    Tape.Box(board,Chilled?V(.168f,.653f,.018f):V(.476f,.221f,.018f),0xac211e);
                    Tape.Box(board+Z*.011f,Chilled?V(.114f,.587f,.009f):V(.411f,.165f,.009f),0xe6a423);
                    if(Chilled&&i==1)Consign(2,V(.696f,H-.692f,E+.027f),X*.646f,Y*.284f);
                    if(Chilled)Consign(8,V(.723f*i,floor+.287f,E+.026f),X*.204f,Y*.096f);
                    else Consign(7,board+Y*.321f,X*.331f,Y*.331f,White,i>0?.5f:0,i>0?1:.5f);
                }
            }
        }
        if(LocalVan)Platform(floor);
        if(Seabox){
            Consign(3,V(-.855f,2.973f,E+.019f),X*.385f,Y*.164f);
            Consign(8,V(-.859f,1.906f,E+.019f),X*.271f,Y*.174f);
            Consign(4,V(.635f,3.456f,E+.018f),X*.849f,Y*.393f);
            Consign(5,V(.604f,2.618f,E+.018f),X*.814f,Y*.94f);
            Consign(6,V(.846f,1.939f,E+.019f),X*.271f,Y*.285f);
        }
    }

    void SteelDoor(int side,float floor)
    {
        var rear=PaintedSteel;
        float height=H-floor;
        var panel=V((W*.46f)*side,(H+floor)*.5f,E-.049f);
        rear.Box(panel,V(W-.079f,height-.154f,.031f),0x2d3e51);
        var outer=V((W-.122f)*side,panel.Y,E-.026f);
        rear.Box(outer,V(.098f,height-.17f,.066f),0x334a5f);
        rear.Box(V(.057f*side,panel.Y,E-.026f),V(.092f,height-.163f,.067f),0x364b5c);
        if(far)return;
        Gasket.Box(V(.013f*side,panel.Y,E+.008f),V(.023f,height-.137f,.023f),0x252629);
        int count=5;
        float pitch=(height-.266f)/count;
        for(int i=0;i<count;i++){
            var mid=V(panel.X,floor+.125f+pitch*(i+.5f),E-.034f);
            float w=W*.432f;
            float h=pitch*.362f;
            if(close){
                Vector2[] outline=Die.Rectangle(-w,-h,w,h);
                var tool=new Die(mid,X,Y,Z);
                tool.Roll(rear,outline,0x324962,[(0,-.003f,.029f),(.052f,.036f,.027f),(.068f,.039f,.023f)],2);
                tool.Fill(rear,outline,.067f,.039f,.022f,0x344c65,2);
            }else rear.Box(mid+Z*.024f,V(w*2,h*2,.031f),0x344c65);
        }
    }

    void Hinges(float floor,int side)
    {
        if(far)return;
        int n=Seabox?4:Chilled?3:4;
        for(int k=0;k<n;k++){
            var wing=V(side*(W-.091f),Lerp(floor+.308f,H-.397f,k/(n-1f)),E+.045f);
            var joint=wing-X*.013f*side;
            var metal=Seabox?PaintedSteel:Alloy;
            uint finish=Seabox?0x564f48u:0xa3a5a1u;
            Trim.Box(wing+X*.028f*side-Z*.021f,V(.088f,.061f,.059f),0x4d5051);
            metal.Rod(joint-Y*.054f,joint+Y*.054f,.027f,finish,close?9:5);
            if(close){
                var stamp=new Die(wing,-X*side,Y,Z);
                Vector2[] sides=[new(.025f,-.044f),new(.167f,-.029f),new(.167f,.029f),new(.025f,.044f)];
                stamp.Stop(metal,sides,0,.015f,.012f,.035f,finish,2);
                for(int j=-1;j<=1;j+=2){
                    var screw=wing-X*side*(.096f+.044f*j)+Z*.016f;
                    Trim.Rod(screw,screw+Z*.007f,.011f,0x575856,6);
                    metal.Rod(joint+Y*.043f*j,joint+Y*.061f*j,.03f,0x7d7b76,9);
                }
                metal.Rod(joint+Y*.058f,joint+Y*.072f,.016f,0x8e8d85,6);
            }else metal.Box(wing-X*.083f*side,V(.152f,.055f,.036f),finish);
        }
    }

    void Drawbar(Vector3 rod,int sign,int ordinal,float floor)
    {
        float h=H-floor;
        var reach=Y*(h*.5f-.073f);
        Alloy.Rod(rod-reach,rod+reach,.0195f,0xb4b5b0,close?10:far?4:6);
        if(far)return;
        for(int k=-2;k<=2;k++){
            float level=k*(h*.25f-.067f);
            var joint=rod+Y*level;
            if(k!=0){
                Trim.Box(joint-Z*.017f,V(.099f,.059f,.047f),0x494b4c);
                Alloy.Rod(joint-Y*.034f,joint+Y*.034f,.028f,0xa7a49f,close?9:5);
                if(close)for(int i=-1;i<=1;i+=2){
                    var bolt=joint+X*.039f*i;
                    Trim.Rod(bolt,bolt+Z*.012f,.009f,0x76756e,6);
                }
            }
            if(close&&Abs(k)==2){
                var lug=joint+Y*.029f*k;
                Trim.Box(lug-Z*.019f,V(.116f,.069f,.066f),0x595852);
                Alloy.Rod(lug-X*.051f,lug+X*.051f,.017f,0x8a8883,9);
            }
        }
        float side=ordinal>0?-sign:sign;
        float above=Seabox?.602f:.462f;
        var catchBase=V(rod.X,floor+above,E+.067f);
        var datum=catchBase+X*.185f*side;
        if(!Seabox||ordinal==0){
            Alloy.Rod(catchBase-X*.033f*side,datum+X*.051f*side,.019f,0x9b9b93,8);
            Trim.Box(datum-Z*.019f,V(.051f,.119f,.105f),0x595a57);
            Alloy.Box(datum+Z*.038f,V(.061f,.078f,.033f),0xa9a9a0);
            if(close){
                for(int i=-1;i<=1;i+=2){
                    var nut=datum+V(0,i*.022f,.054f);
                    Trim.Rod(nut,nut+Z*.014f,.011f,0x5d5e59,7);
                }
                Trim.Box(catchBase+X*.106f*side+Z*.017f,V(.081f,.011f,.006f),0x6c6d6a);
                Alloy.Tube([datum+Y*.035f,datum+Y*.08f,datum+Y*.086f+X*.028f,
                    datum+Y*.043f+X*.038f],.005f,0xb5b3ab,6);
                if(sign==1)Shell.Box(datum+Z*.061f-X*.022f-Y*.063f,V(.036f,.067f,.017f),0xb5842f);
            }
        }
        Trim.Box(catchBase-Z*.019f,V(.061f,.091f,.091f),0x6c6e6b);
        Alloy.Rod(catchBase-Y*.039f,catchBase+Y*.039f,.028f,0xaaa9a2,8);
    }

    void Platform(float floor)
    {
        float upper=H-.674f,lower=floor+.046f;
        float center=(upper+lower)*.5f,span=upper-lower;
        float w=W-.095f;
        var face=V(0,center,E+.079f);
        Trim.Box(face-Z*.036f,V(spec.Width-.12f,span+.103f,.051f),0x747672);
        // Horizontal extruded planks have their own rolled edge. Long coplanar
        // overlays produced sampled spots on the floor when baking visibility.
        if(far)DoorMetal.Box(face,V(2*w,span,.085f),0xb7b8b2);
        else for(int j=0;j<9;j++){
            float step=span/9f;
            float level=lower+step*(j+.5f);
            var beam=V(0,level,E+.079f);
            DoorMetal.Box(beam,V(w*2,step-.005f,.085f),j==8||j==1?0xa9aba8u:0xbbbbb7u);
            if(close&&j!=8)Alloy.Rect(beam+V(0,step*.5f-.007f,.044f),X*(w*2),-Y*.006f,0x93948f,Z);
        }
        foreach(int i in new[]{-1,1}){
            var leg=V(i*(w+.025f),center,E+.114f);
            Trim.Box(leg,V(.075f,span+.083f,.085f),0x797b7c);
            Consign(i>0?10:11,V(i*(w-.161f),upper-.506f,E+.142f),X*.241f,Y*.547f);
            if(far)continue;
            var lever=V(.676f*i,1.255f,E+.126f);
            var shaft=V(.639f*i,.381f,E-.019f);
            var clevis=lever+Y*.321f+Z*.043f;
            var pin=lever-Y*.112f+Z*.059f;
            Gasket.Beam(pin,shaft,.11f,.144f,0x272b2c,X);
            Alloy.Beam(pin,clevis,.106f,.095f,0xa7a69f,X);
            Trim.Rod(shaft+X*i*.116f,pin+X*i*.118f,.052f,0x404141,10);
            Alloy.Rod(pin+X*i*.118f,clevis+X*i*.067f,.024f,0x9d9c97,9);
            Alloy.Box(clevis-Z*.018f,V(.179f,.121f,.086f),0x83827d);
            Alloy.Box(pin-Z*.042f,V(.237f,.094f,.107f),0x7a7974);
            for(int j=-1;j<=1;j+=2){
                var joint=pin+X*.094f*j;
                Trim.Rod(joint-Y*.079f,joint+Y*.088f,.024f,0x585954,8);
            }
            Trim.Rod(pin-X*.099f,pin+X*.131f,.041f,0x484944,10);
            Alloy.Rod(clevis-X*.093f,clevis+X*.091f,.023f,0x93948e,9);
            if(close){
                var link=shaft+X*.121f*i;
                for(int j=0;j<9;j++){
                    var spring=link.Lerp(pin+X*.118f*i,j*.056f+.114f);
                    Trim.Rod(spring,spring+Y*.018f,.068f,0x323336,9);
                }
                for(int j=0;j<9;j++){
                    var bolt=leg+V(0,span*(j*.125f-.5f),.042f);
                    Alloy.Rod(bolt,bolt+Z*.011f,.012f,0x9a9993,6);
                }
            }
        }
    }
}
