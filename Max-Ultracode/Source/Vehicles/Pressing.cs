using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class VehicleArt
{
    static void Pressings(Model assembly,TruckSpec t,Tractor type)
    {
        Model m=new();
        float f=-t.Tip;
        bool a=type==Tractor.Veldra,b=type==Tractor.Rovant,c=type==Tractor.Brannar;
        var body=m["coach"];var iron=m["tow_iron"];
        var trim=m["enclosure"];var seal=m["rubber"];
        uint color=c?0x595854:White;
        var skin=c?iron:body;
        // Tucked-under spoiler. Short projecting nose on the off-road tandem.
        Loft(c?iron:trim,[new(.177f,1.083f,f-.03f,-.814f,.165f,.039f),
             new(.19f,1.168f,f-.074f,-.8f,.169f,.05f),
             new(.228f,1.19f,f-.086f,-.778f,.173f,.047f),
             new(.246f,1.17f,f-.062f,-.781f,.188f,.037f)],c?0x4c4942u:0x262727u,7);
        // Wide rolled lower bumper extends forward in line with the fog lamps.
        float z0=-1.145f;
        Loft(skin,[new(.215f,1.184f,f-.079f,-.721f,.159f,.053f),
             new(.227f,1.219f,f-.092f,-.703f,.151f,.041f),
             new(.25f,1.234f,f-.098f,-.684f,.141f,.045f),
             new(.274f,1.235f,f-.1f,-.692f,.137f,.044f)],color,7);
        Loft(skin,[new(.27f,1.228f,f-.095f,z0,.135f,.047f),
             new(.294f,1.236f,f-.098f,z0,.145f,.047f),
             new(.405f,1.232f,f-.096f,z0,.154f,.054f),
             new(.447f,1.231f,f-.087f,z0,.153f,.061f),
             new(.47f,1.22f,f-.067f,z0,.148f,.071f)],color,7);
        Loft(seal,[new(.459f,1.226f,f-.071f,z0,.153f,.066f),
             new(.485f,1.219f,f-.067f,z0,.147f,.066f)],0x1e1e1a,7);
        // The large optical casting sits in a return wrapping to the first step,
        // never in a solid covering the step well.
        float top=c?.925f:b?1.183f:.982f;
        Loft(skin,[new(.471f,1.214f,f-.066f,z0,.136f,.065f),
             new(.491f,1.233f,f-.075f,z0,.134f,.067f),
             new(.529f,1.239f,f-.079f,z0,.134f,.065f),
             new(top-.098f,1.225f,f-.076f,z0,.129f,.068f),
             new(top-.039f,1.221f,f-.066f,z0,.135f,.068f),
             new(top-.024f,1.215f,f-.053f,z0,.128f,.059f)],color,8);
        Loft(seal,[new(top-.035f,1.215f,f-.054f,z0,.13f,.069f),
             new(top+.011f,1.208f,f-.042f,z0,.128f,.072f)],0x252321,7);
        if(!b){
            Loft(body,[new(top-.015f,1.207f,f-.048f,z0,.115f,.067f),
                new(top+.006f,1.216f,f-.047f,z0,.119f,.068f),
                new(1.169f,1.202f,f-.038f,z0,.136f,.079f),
                new(1.193f,1.186f,f-.012f,z0,.117f,.085f)],White,6);
        }
        // Unpainted beam behind the wells is visible from below.
        Loft(trim,[new(.239f,.914f,f+.081f,-.658f,.087f),new(.979f,.961f,f+.055f,-.52f,.105f)],0x2d2d29,5);
        // Front wings in the door belt and the cowl above the air intake.
        Loft(body,[new(1.186f,1.201f,f-.032f,-1.119f,.126f,.068f),
            new(1.198f,1.219f,f-.044f,-1.113f,.147f,.079f),
            new(1.636f,1.213f,f-.043f,-1.10f,.159f,.072f),
            new(1.76f,1.208f,f-.028f,-1.117f,.158f,.073f),
            new(1.827f,1.181f,f+.018f,-1.147f,.145f,.069f)],White,7);
        // Pull the pressed sheet behind the grille. Leave the returns at the
        // headlamp edges. The joint is hidden under the grille ring or louvres.
        foreach(var part in m.Parts.Values){
            for(int j=0;j<part.Count;j++){
                var p=part.Points[j];
                if(p.Z>f+.06f)continue;
                float r=Abs(p.X);
                float y=System.Math.Clamp(p.Y-.29f,0f,1.46f);
                float opening=c?.647f+y*.117f:b?.554f+.255f*y:.504f+.321f*y;
                float inset=S(opening+.173f,opening-.018f,r)*S(.186f,.335f,p.Y);
                float z=Max(p.Z,f+.007f);
                p.Z=Lerp(p.Z,z,inset);
                part.Points[j]=p;
            }
        }
        assembly.Add(m,Vector3.Zero);
        m=assembly;
        for(int i=-1;i<=1;i+=2){
            var die=LampDie(i,f,type,out var rot);
            // Pressed lip just below the main optical unit.
            Vector2[] fillet=c?[new(.664f,.397f),new(1.16f,.406f),new(1.165f,.447f),new(.675f,.432f)]:
                b?[new(.616f,.415f),new(1.144f,.479f),new(1.147f,.537f),new(.657f,.456f)]:
                [new(.553f,.405f),new(1.161f,.44f),new(1.175f,.495f),new(.597f,.438f)];
            die.Roll(skin,fillet,color,[(-.007f,-.126f,.019f),(-.004f,.019f,.017f),(.003f,.029f,.014f)]);
            die.Fill(skin,fillet,.003f,.029f,.014f,color);
            if(c)Clevis(m,die,i,rot);
            else{
                // Tow socket cover, slightly recessed, with a pick slot at the bottom.
                Vector2[] cap=Die.Rectangle(.593f,.288f,.73f,.388f);
                die.Stop(trim,cap,-.003f,.005f,.016f,.038f,0x151514);
                die.Roll(skin,cap,White,[(.001f,.002f,.014f),(.005f,.011f,.013f),(.011f,.013f,.01f)]);
                die.Fill(skin,cap,.011f,.013f,.01f,White);
                trim.Beam(die.At(.648f,.294f,.011f),die.At(.681f,.294f,.011f),.005f,.005f,0x222020,die.Normal);
            }
        }
    }

    static void Clevis(Model m,Die d,int sign,Basis rot)
    {
        Vector3 u=sign*rot.X,n=d.Normal;
        var iron=m["tow_iron"];var polished=m["alloy"];
        Vector2[] cutaway=Die.Rectangle(.593f,.263f,.822f,.416f);
        d.Stop(m["black"],cutaway,-.011f,.013f,.023f,.081f,0x151414);
        d.Roll(iron,cutaway,0x595852,[(-.021f,-.044f,.033f),(-.016f,.026f,.031f),(-.007f,.031f,.024f),(.003f,.012f,.02f)]);
        var point=d.At(.707f,.363f,.062f);
        for(int k=-1;k<=1;k+=2){
            var end=point+u*k*.074f;
            iron.Round(end-n*.046f,V(.041f,.083f,.146f),.018f,0x494647,3,rot);
            iron.Rod(end-u*.022f,end+u*.022f,.041f,0x464646,16);
            polished.Rod(end+u*k*.021f,end+u*k*.035f,.025f,0x88847b,7);
            iron.Rod(point+u*k*.028f,point+u*k*.056f,.039f,0x333333,14);
        }
        iron.Rod(point-u*.113f,point+u*.113f,.018f,0x585352,12);
        var path=new Vector3[15];
        path[0]=point-u*.05f;path[^1]=point+u*.05f;
        for(int j=0;j<=12;j++){
            float a=PI*j/12;
            path[j+1]=point+(n*.35f-Y)*(.069f+.053f*Sin(a))-u*.053f*Cos(a);
        }
        iron.Tube(path,.018f,0x5d5a56,9);
    }
}
