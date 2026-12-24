using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    // Headlamp housings are lofted onto the fender return. The glass, guide,
    // inner facets and dipped beam have separate roughness/emission behaviour.
    void Headlamps(int i)
    {
        float h=Elbow(Edge(-1));
        var optics=pieces["lens"];
        float eye=Van?.816f:Compact?.778f:Utility?.769f:.759f;
        float height=h-(Van?.139f:Compact?.119f:Utility?.273f:.086f);
        void Guide(ReadOnlySpan<Vector2> points,float thickness=.012f){
            WrapLine(Pilot,-1,i,points,.057f,0xe6edf2,thickness);
        }
        if(Estate||Saloon){
            Rib(Gasket,-1,i,[new(.458f,h-.118f,h-.107f),new(.575f,h-.156f,h-.052f),
                new(.681f,h-.158f,h-.021f),new(.908f,h-.146f,h+.003f),
                new(1.007f,h-.123f,h+.011f),new(1.112f,h-.046f,h+.012f),new(1.171f,h-.006f,h+.008f)],.035f,0x15181a,.002f);
            Rib(optics,-1,i,[new(.507f,h-.111f,h-.096f),new(.608f,h-.145f,h-.055f),
                new(.697f,h-.144f,h-.033f),new(1.003f,h-.116f,h),new(1.105f,h-.031f,h+.002f)],
                .039f,0x4a5157,.032f,3,true);
            Guide([new(.516f,h-.1f),new(.719f,h-.081f),new(.957f,h-.062f),new(1.051f,h-.05f)],.016f);
            if(!far){
                Guide([new(.62f,h-.061f),new(.703f,h-.045f),new(1.014f,h-.017f),new(1.112f,h-.01f)],.008f);
                for(int j=0;j<4;j++){
                    float a=.655f+.086f*j,y=h-.101f+.009f*j;
                    Rib(j%2==0?Lamp:Alloy,-1,i,[new(a,y,y+.028f),new(a+.052f,y+.005f,y+.033f)],.049f,
                        j%2==0?0xd4e1e9u:0xb5b7b6u,.043f,1);
                }
                Rib(Amber,-1,i,[new(.981f,h-.093f,h-.074f),new(1.052f,h-.064f,h-.052f)],.052f,0xcb7633,.042f,1);
                if(close)WrapLine(Trim,-1,i,[new(.72f,h-.193f),new(.771f,h-.218f),new(.844f,h-.208f),new(.811f,h-.178f),
                    new(.724f,h-.185f)],.009f,0x3b4146,.0034f);
            }else Rib(Lamp,-1,i,[new(.661f,h-.1f,h-.067f),new(.957f,h-.078f,h-.043f)],.051f,0xd7e3ed,-1,1);
        }else if(Compact){
            Rib(Gasket,-1,i,[new(.421f,h-.153f,h-.145f),new(.516f,h-.164f,h-.109f),new(.793f,h-.19f,h-.041f),
                new(.927f,h-.166f,h-.008f),new(1.066f,h-.057f,h+.017f),new(1.179f,h+.004f,h+.024f)],.026f,0x15181b,.001f);
            Rib(optics,-1,i,[new(.492f,h-.149f,h-.139f),new(.741f,h-.172f,h-.074f),
                new(.891f,h-.163f,h-.03f),new(1.051f,h-.042f,h+.002f)],.033f,0x49525a,.023f,3,true);
            Guide([new(.493f,h-.141f),new(.723f,h-.159f),new(.854f,h-.157f),new(.91f,h-.133f),
                new(.966f,h-.046f),new(.649f,h-.109f)],.014f);
            if(!far)Rib(Amber,-1,i,[new(.991f,h-.067f,h-.038f),new(1.096f,h-.009f,h+.002f)],.041f,0xbe712d,.036f,1);
        }else if(Utility){
            Rib(Gasket,-1,i,[new(.456f,h-.11f,h-.102f),new(.513f,h-.122f,h-.061f),new(.822f,h-.104f,h-.02f),
                new(.986f,h-.096f,h),new(1.154f,h-.014f,h+.014f)],.029f,0x13181a,.003f);
            Rib(optics,-1,i,[new(.519f,h-.108f,h-.078f),new(.906f,h-.088f,h-.021f),
                new(1.09f,h-.024f,h-.016f)],.036f,0x454b50,.029f,3,true);
            Guide([new(.54f,h-.085f),new(.726f,h-.069f),new(.901f,h-.057f),new(1.011f,h-.041f)],.022f);
            Rib(Gasket,-1,i,[new(.604f,h-.21f,h-.185f),new(.627f,h-.258f,h-.168f),
                new(.751f,h-.447f,h-.161f),new(.914f,h-.441f,h-.149f),new(.963f,h-.391f,h-.201f)],
                .026f,0x202428,.003f);
            Guide([new(.722f,h-.322f),new(.906f,h-.317f)],.021f);
            if(!far){
                Rib(optics,-1,i,[new(.766f,h-.412f,h-.361f),new(.881f,h-.412f,h-.359f)],.043f,0x42494d,.036f,2);
                WrapLine(Amber,-1,i,[new(.911f,h-.397f),new(.932f,h-.205f)],.041f,0xa8602a,.012f);
            }
        }else{
            Rib(Gasket,-1,i,[new(.453f,h-.211f,h-.191f),new(.587f,h-.219f,h-.066f),
                new(.772f,h-.217f,h-.031f),new(.941f,h-.199f,h-.013f),
                new(1.061f,h-.123f,h-.011f),new(1.141f,h-.048f,h-.013f)],.027f,0x181b1e,.003f);
            Rib(optics,-1,i,[new(.516f,h-.2f,h-.17f),new(.648f,h-.206f,h-.066f),
                new(.928f,h-.18f,h-.025f),new(1.068f,h-.055f,h-.035f)],.033f,0x4f565b,.02f,3,true);
            Guide([new(.528f,h-.189f),new(.844f,h-.174f),new(.903f,h-.155f),new(.946f,h-.046f)],.015f);
            if(!far)WrapLine(Amber,-1,i,[new(.938f,h-.149f),new(1.046f,h-.045f)],.046f,0xb7692c,.029f);
        }
        if(!Saloon&&!Estate){
            int count=Utility?1:2;
            for(int j=0;j<count;j++){
                float r=Van?.056f:Utility?.044f:.027f;
                float col=eye-(Van?.126f:.091f)*j;
                var pivot=Face(-1,i*col,height+.011f*j,.052f);
                var axis=(Face(-1,i*col,height,.1f)-Face(-1,i*col,height)).Normalized();
                if(!far){
                    Gasket.Rod(pivot-axis*.019f,pivot+axis*.006f,r*1.127f,0x101215,close?14:7);
                    Alloy.Disk(pivot+axis*.009f,axis,r,0x8e9599,close?16:9,r*.769f);
                    if(close)Alloy.Torus(pivot+axis*.01f,axis,r,.003f,15,5);
                }
                (j==0?Lamp:optics).Disk(pivot+axis*.011f,axis,r*.768f,j==0?0xdfebeau:0x5d686fu,close?16:8);
            }
        }
        if(kind!=Vehicle.DamageCar)
            Glare.Sprite(pieces["glare"],Face(-1,i*eye,height,.093f),-Z,.759f,0xffefd7,-2);
        if(close){
            var joint=Face(-1,i*.64f,Rocker+.284f,.018f);
            Gasket.Rod(joint+Z*.013f,joint-Z*.008f,.015f,0x1d2123,10);
            Paint.Disk(joint-Z*.009f,-Z,.012f,0xbec1c0,10);
        }
    }
}
