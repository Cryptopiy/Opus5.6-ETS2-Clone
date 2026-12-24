using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;

public static partial class VehicleArt
{
    static Die LampDie(int sign,float f,Tractor type,out Basis rot)
    {
        rot=RY(-sign*(type==Tractor.Brannar?.119f:type==Tractor.Rovant?.175f:.209f));
        Vector3 u=rot.X*sign,n=-rot.Z;
        return new(V(sign*.92f,0,f-(type==Tractor.Brannar?.123f:.126f))-u*.92f,u,Y,n);
    }

    static void Optics(Model m,int sign,float f,Tractor type)
    {
        bool a=type==Tractor.Veldra,b=type==Tractor.Rovant,c=type==Tractor.Brannar;
        var d=LampDie(sign,f,type,out var rot);
        Vector3 n=d.Normal,u=rot.X*sign;
        var trim=m["enclosure"];var black=m["black"];var metal=m["chrome"];
        var drl=m["drl"];var turn=m[Turn(sign)];
        Vector3 At(float x,float y,float off=0)=>d.At(x,y,off);
        Vector2[] outline=a?[new(.614f,.461f),new(1.173f,.513f),new(1.189f,.934f),new(.759f,.833f)]:
            b?[new(.72f,.484f),new(1.156f,.559f),new(1.158f,1.547f),new(.876f,1.412f)]:
            [new(.67f,.434f),new(1.174f,.457f),new(1.17f,.883f),new(.68f,.866f)];
        // Three independent pressings with their own radiused chamfer, rubber seal and return.
        d.Roll(c?m["tow_iron"]:m["coach"],outline,c?0x535659u:White,
            [(-.042f,-.208f,.081f),(-.035f,-.003f,.075f),(-.027f,.016f,.067f),(-.017f,.021f,.064f),(-.004f,.02f,.052f)]);
        d.Roll(black,outline,0x151515,[(-.007f,-.041f,.058f),(-.005f,.023f,.057f),(.003f,.028f,.049f),(.01f,.023f,.041f)]);
        d.Roll(trim,outline,c?0x62615eu:0x282828u,
            [(.004f,.013f,.05f),(.008f,.044f,.045f),(.016f,.051f,.042f),(.03f,.05f,.032f),(.036f,.043f,.026f),(.045f,-.042f,.022f)]);
        d.Stop(black,outline,.022f,-.039f,.032f,.136f,0x0f1111);
        d.Fill(black,outline,.034f,c?-.014f:-.023f,.032f,0x141519);
        d.Roll(metal,outline,c?0x282926u:0x78797bu,[(.03f,.045f,.031f),(.033f,.051f,.029f),(.036f,.05f,.027f),(.039f,.041f,.025f)]);
        void Screw(float x,float y,float depth=.049f)
        {
            var p=At(x,y,depth);
            black.Rod(p-n*.006f,p+n*.001f,.0095f,0x0c0d0e,12);
            metal.Lathe(p,n,[(.0009f,.008f),(.002f,.0072f),(.003f,.005f),(.003f,.003f)],0xacaead,12);
            black.Disk(p+n*.0031f,n,.0031f,0x312f2d,6);
        }
        void Pipe(ReadOnlySpan<Vector2> line,float radius,float depth,uint color,bool signal=false)
        {
            var points=new Vector3[line.Length];
            for(int j=0;j<points.Length;j++)points[j]=d.At(line[j],depth-.012f);
            metal.Tube(points,radius+.0096f,0x666560,9,true);
            for(int j=0;j<points.Length;j++)points[j]+=n*.006f;
            black.Tube(points,radius+.005f,0x1d1e1f,8,true);
            for(int j=0;j<points.Length;j++)points[j]+=n*.009f;
            (signal?turn:drl).Tube(points,radius,color,8,true);
        }
        void Unit(float x,float y,float r,bool upper=false)
        {
            Projector(m,At(x,y),rot,r,c,upper);
        }
        if(a){
            Unit(.844f,.652f,.082f,true);Unit(1.033f,.677f,.091f);
            Pipe([new(.698f,.559f),new(.766f,.722f),new(.783f,.743f),new(.811f,.76f),new(.836f,.767f),new(1.123f,.821f)],.0113f,.032f,0xf5f8ff);
            Pipe([new(.706f,.532f),new(1.093f,.567f)],.0097f,.031f,0xfff9f0);
            Pipe([new(.851f,.793f),new(1.13f,.851f)],.0067f,.022f,0xd39841,true);
            Screw(.654f,.483f);Screw(1.15f,.552f);Screw(1.16f,.898f);
            Auxiliary(m,d,.946f,.359f,.29f,.138f);
        }else if(b){
            for(int j=0;j<4;j++){
                float h=.684f+.198f*j;
                Unit(.947f+j*.018f,h,.083f-.0025f*j,j%2==0);
                if(j>0){
                    var p=At(.832f+j*.019f,h-.108f,-.006f);
                    trim.Beam(p,At(1.12f,h-.095f,.0f),.021f,.056f,0x343637,n);
                    metal.Beam(p+n*.018f,At(1.12f,h-.091f,.016f),.007f,.021f,0x585956,n);
                }
            }
            Pipe([new(.797f,.579f),new(.913f,1.294f),new(.925f,1.332f),new(.949f,1.36f),new(1.095f,1.438f)],.0103f,.028f,0xe3f4fd);
            Pipe([new(.828f,.557f),new(1.07f,.598f)],.0087f,.03f,0xe8f7ff);
            Pipe([new(1.105f,.656f),new(1.105f,.913f)],.0078f,.028f,0xd88c3f,true);
            Screw(.757f,.52f);Screw(1.13f,.597f);Screw(1.125f,1.503f);
            Auxiliary(m,d,.948f,.359f,.337f,.138f);
        }else{
            Unit(.823f,.703f,.092f);Unit(1.024f,.713f,.093f,true);
            Screw(.708f,.828f);Screw(1.142f,.844f);
            Screw(.708f,.48f);Screw(1.143f,.492f);
            Vector2[] glass=Die.Rectangle(.831f,.484f,1.117f,.559f);
            d.Roll(trim,glass,0x2a2926,[(-.011f,-.071f,.015f),(-.008f,.027f,.014f),(-.004f,.034f,.009f),(.005f,.033f,.008f)]);
            d.Stop(turn,glass,.001f,.034f,.007f,.027f,0xf09122);
            for(int j=1;j<=28;j++){
                var p=At(.832f+.0098f*j,.492f,.0346f);
                metal.Rod(p,p+Y*.06f,.00062f,0xa88454,4,false);
            }
            Screw(.847f,.524f,.0346f);Screw(1.099f,.524f,.0346f);
            d.Fill(trim,Die.Rectangle(.717f,.483f,.814f,.565f),0,.017f,.011f,0x353431);
            Auxiliary(m,d,1.025f,.343f,.239f,.132f);
        }
        if(!c)d.Fill(m["head_glass"],outline,.0295f,.049f,.029f,0x30414d);
        Glare.Sprite(m["glare"],At(b?.973f:a?1.034f:.823f,b?.881f:.692f,.064f),-Z,1.161f,0xfff3e1,-4);
    }
}
