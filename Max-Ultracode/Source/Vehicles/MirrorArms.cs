using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class VehicleArt
{
    public static (Vector3 center,Basis b,float w,float h) WingPose(TruckSpec t,int i,Tractor type,int j)
    {
        float top=type==Tractor.Veldra?3.127f:type==Tractor.Rovant?3.04f:2.968f;
        float rake=type==Tractor.Brannar?.109f:type==Tractor.Veldra?.231f:.166f;
        var center=V(i*(type==Tractor.Rovant?1.456f:1.482f),top-(j==0?.402f:.862f),
            -t.Tip+.34f+rake*.476f+(j==1?.017f:0));
        var b=RY(i>0?-.491f:.351f)*RX(j==0?.021f:.141f);
        return (center,b,j==0?.257f:.246f,j==0?.50f:.219f);
    }

    static void OutsideMirror(Model m,int i,float low,float top,TruckSpec t,Tractor type)
    {
        bool a=type==Tractor.Veldra,b=type==Tractor.Rovant;
        var mount=m["enclosure"];var rubber=m["rubber"];var steel=m["alloy"];
        var (p,pose,_,_)=WingPose(t,i,type,0);
        Vector3 u=X*i;
        var ear=V(1.181f*i,top-.074f,p.Z-.098f);
        var foot=V(1.202f*i,low-.096f,p.Z-.092f);
        var spine=p-Z*.064f;
        var joint=spine+Y*.341f-u*.045f;
        var heel=V(joint.X,foot.Y+.082f,joint.Z-.026f);
        mount.Tube([ear,ear+u*.098f,joint-u*.062f,joint-Y*.009f,joint+u*.03f-Y*.038f,
            joint+u*.037f-Y*.092f,spine+Y*.223f,spine-Y*.506f,heel+V(.03f*i,.057f,.014f),
            heel,heel-u*.046f,foot+u*.071f,foot],.037f,0x1e1e1e,12,true);
        foreach(var q in new[]{ear,foot}){
            rubber.Round(q,V(.117f,.176f,.162f),.039f,0x171717,3);
            mount.Round(q+u*.051f,V(.091f,.138f,.133f),.038f,0x303131,4);
            var axis=q+u*.101f;
            mount.Rod(axis-Y*.073f,axis+Y*.069f,.051f,0x343435,16);
            rubber.Torus(axis+Y*.049f,Y,.051f,.004f,0x151619,20,6);
            steel.Disk(axis+Y*.0695f,Y,.022f,0x64645f,9);
            rubber.Disk(axis+Y*.07f,Y,.009f,0x202221,6);
        }
        // Curved painted caps, an intermediate tongue and a feathered lip for the silvering.
        for(int j=0;j<2;j++){
            var (q,azimuth,w,h)=WingPose(t,i,type,j);
            var n=azimuth.Z;
            var vertical=azimuth.Y;
            var along=azimuth.X;
            var back=new Die(q,along,vertical,-n);
            var face=new Die(q,along,vertical,n);
            var rim=Die.Rectangle(-w*.5f,-h*.5f,w*.5f,h*.5f);
            var paint=a?m["coach"]:mount;
            uint tint=a?White:b?0x2a2a29u:0x333333u;
            // Each housing is deep enough to conceal the swivel.
            back.Roll(mount,rim,0x202223,[(-.013f,-.088f,.063f),(-.022f,-.079f,.069f),
                (-.024f,.046f,.075f),(-.019f,.062f,.068f),(-.014f,.069f,.063f)],7);
            back.Roll(paint,rim,tint,[(-.018f,.056f,.062f),(-.016f,.085f,.064f),
                (-.008f,.104f,.06f),(.003f,.12f,.053f),(.024f,.132f,.041f),(.043f,.138f,.03f)],7);
            back.Fill(paint,rim,.043f,.138f,.03f,tint,7);
            back.Roll(rubber,rim,0x151617,[(-.024f,.043f,.073f),(-.0245f,.05f,.073f),(-.02f,.056f,.069f)],6);
            face.Roll(rubber,rim,0x171717,[(-.016f,.07f,.055f),(-.015f,.093f,.055f),
                (-.011f,.102f,.05f),(-.004f,.103f,.046f),(.001f,.093f,.04f)],7);
            face.Fill(m["window"],rim,-.004f,.086f,.045f,0x534f4a,7);
            if(a){
                var z=-h*.5f+.053f;
                Vector2[] ridge=[new(-.113f,z),new(.114f,z),new(.094f,z+.015f),new(-.093f,z+.016f)];
                back.Stop(m["chrome"],ridge,0,.142f,.003f,.037f,0xcac9c1,2);
            }
            if(j==0){
                Vector2[] led=Die.Rectangle(-.069f,h*.5f-.031f,.07f,h*.5f+.005f);
                back.Stop(mount,led,-.0052f,.134f,.014f,.057f,0x292a2b);
                back.Stop(m["sides"],led,.003f,.137f,.009f,.019f,0xfa9227);
                back.Fill(m[Turn(i)],led,.008f,.1377f,.004f,0xe29d4f);
                for(int l=-5;l<=5;l++){
                    var pin=back.At(.0104f*l,h*.5f-.012f,.1385f);
                    steel.Rod(pin-vertical*.011f,pin+vertical*.011f,.0008f,0xb18a43,4,false);
                }
            }
        }
    }
}
