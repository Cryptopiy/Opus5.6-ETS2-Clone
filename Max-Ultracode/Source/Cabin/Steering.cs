using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    Model Helm()
    {
        Model m=new();
        Binding(m);
        // Collapsible shaft, two nested mouldings and a horn slip ring.
        m["tpe"].Lathe(default,Z,[(-.109f,.034f),(-.084f,.037f),(-.074f,.041f),
            (-.065f,.042f),(-.059f,.045f),(-.031f,.049f),(-.024f,.052f),(-.015f,.05f),(.003f,.048f)],
            0x121418,71);
        m["keycap"].Torus(-Z*.065f,Z,.0419f,.0016f,0x0b0d0e,57,9);
        if(classic)Rally(m);
        else {
            for(int i=-1;i<=1;i+=2){
                Spoke(m,i);
                Rocker(m,i);
            }
            Pad(m);
        }
        return m;
    }

    void Pad(Model m)
    {
        // The soft face is wrapped around a rigid reaction plate. The
        // stitching sits on its edge roll, outboard of the horn contacts.
        Vector2[] pad=luxury?
            [new(-.061f,-.112f),new(.061f,-.112f),new(.109f,.044f),new(-.109f,.044f)]
            :[new(-.055f,-.117f),new(.055f,-.117f),new(.106f,.039f),new(-.106f,.039f)];
        float r=luxury?.049f:.038f;
        var tool=new Die(default,X,Y,Z);
        uint core=luxury?0xc2a788u:0x242528u;
        uint cord=luxury?0x81674bu:0x8e8982u;
        Press(m["keycap"],tool,pad,r,0x101011,
              [(.019f,-.051f),(.001f,-.025f),(-.0021f,-.015f),
               (-.0022f,.013f),(-.0008f,.027f),(.003f,.032f),(.014f,.034f)],true,12);
        Press(m["milled"],tool,pad,r,core,
              [(.002f,.021f),(.0003f,.032f),(.001f,.036f),(.0023f,.039f),(.004f,.041f),
               (.006f,.0421f),(.008f,.0427f),(.011f,.0432f),(.019f,.04435f),(.03f,.0448f)],true,13);
        Seam(m["suit"],tool.Loop(pad,.0079f,.043f,r-.008f,13),.00375f,.000465f,cord);
        Seam(m["suit"],tool.Loop(pad,.0103f,.0435f,r-.0104f,13),.00375f,.00034f,Blend(cord,core,.267f));
        Emblem(m,luxury?1:0,V(0,-.021f,.0451f),X,luxury?.0091f:.00935f,material:"cabmetal",tone:luxury?0x4e3a23u:0xbcb8b2u);
        // Muted debossed mark low on the horn pad.
        Vector3 o=V(0,-.077f,.04491f);
        Icon(m,55,o,X*.034f,-Y*.019f,Tint(core,.56f));
    }

    void Spoke(Model m,int side)
    {
        var tool=new Die(default,X*side,Y,Z);
        var leatherPart=m["milled"];
        var bright=m["cabmetal"];
        uint nickel=luxury?0xccaf89u:0x8c8987u;
        uint shell=luxury?0x39251cu:0x16181bu;
        // Tapered cross-spoke disappears into the grip. A narrow bright
        // return continues below the switch panel on the inboard half.
        Vector2[] arm=[new(.049f,-.069f),new(.126f,-.052f),new(.211f,-.041f),
            new(.222f,-.032f),new(.226f,.028f),new(.173f,.035f),new(.054f,.042f)];
        Press(leatherPart,tool,arm,.018f,shell,
              [(.011f,-.033f),(.003f,-.029f),(.0001f,-.021f),(0,-.007f),
               (.0018f,.012f),(.005f,.0164f),(.013f,.02f)],true,9);
        // Accent bezel around the keys.
        Vector2[] frame=[new(.068f,-.052f),new(.205f,-.031f),new(.188f,.029f),new(.077f,.037f)];
        Press(bright,tool,frame,.016f,nickel,
              [(0,.001f),(.0002f,.0184f),(.0014f,.0229f),(.0037f,.0251f),
               (.0075f,.0268f),(.0091f,.0261f),(.0102f,.0245f),(.011f,.0176f)],false,10);
        tool.Stop(m["keycap"],frame,.0089f,.0235f,.008f,.016f,0x09090b,10);
        if(luxury){
            if(side<0)return;
            var upright=new Die(default,X,Y,Z);
            Vector2[] post=[new(-.0215f,-.212f),new(.0215f,-.212f),new(.044f,-.134f),new(.098f,-.053f),
                new(-.098f,-.053f),new(-.044f,-.134f)];
            Press(leatherPart,upright,post,.016f,shell,
                [(.009f,-.024f),(.001f,-.019f),(-.002f,-.011f),(-.002f,.002f),(.001f,.009f),(.008f,.012f)],true);
            Press(bright,upright,post,.015f,0xc0a37c,
                [(0,-.003f),(.0002f,.008f),(.0015f,.014f),(.004f,.016f),(.0061f,.0162f),(.008f,.014f),(.0081f,.009f)]);
            upright.Stop(m["ash"],post,.007f,.0143f,.008f,.006f,0xc1aa97,12);
        }else{
            Vector2[] strip=[new(.089f,-.196f),new(.115f,-.19f),new(.066f,-.043f),new(.016f,-.075f)];
            Press(m["tpe"],tool,strip,.012f,0x212327,
                  [(.005f,-.018f),(0,-.011f),(0,.009f),(.002f,.014f),(.005f,.016f)],true,10);
            Vector2[] returnEdge=[new(.05f,-.111f),new(.064f,-.116f),new(.098f,-.063f),
                new(.139f,-.039f),new(.068f,-.028f)];
            Press(bright,tool,returnEdge,.009f,nickel,
                  [(.001f,-.009f),(0,.01f),(.001f,.018f),(.003f,.022f),(.006f,.0228f)],true);
        }
    }

    // Alternate the slips of the low and high hand at large lock. At least
    // one hand moves exactly with the wheel. The phases are a function of
    // the column itself so reversing and stopping a take cannot drift.
    static float Feed(float angle,int side,out float release)
    {
        const float span=1.57f,sweep=.764f;
        release=0;
        float s=Abs(angle);
        float first=angle*side>0?.59f:.59f+span*.5f;
        if(s<first)return angle;
        float cycle=Floor((s-first)/span);
        float t=Sat((s-first-cycle*span)/sweep);
        release=Sin(PI*t);
        float f=t*t*(3-2*t);
        return Sign(angle)*(s-span*(cycle+f));
    }

    void Arms()
    {
        float a=car.WheelAngle;
        wheel.Transform=new(wheelBase*RZ(a),hub);
        for(int j=0;j<2;j++){
            int i=2*j-1;
            float g=Feed(a,i,out float loose);
            var rotation=wheelBase*RZ(g+i*(classic?.301f:.33f));
            var grip=hub+rotation*V((rim+.012f*loose)*i,0,.026f*loose);
            rotation*=RY(-.149f*i*loose);
            hands[j].Transform=new(rotation,grip);
            var wrist=grip+rotation*Handed(Carpus,i);
            var fore=rotation*Handed(ArmLine,i);
            Vector3 shoulder=Shoulder(i),end=default,elbow=default,dir=default;
            float forearm=.349f-CuffDepth(i);
            // A bare wrist bends with the arm: the cuff starts on the line of the forearm,
            // which in turn runs to the elbow. Three steps settle the two.
            for(int pass=gloves?2:0;pass<3;pass++){
                end=wrist+fore*CuffDepth(i);
                // The plane through the wrist and the shoulder bends outwards, 
                // clear of the legs and the central console.
                Vector3 line=end-shoulder;
                float span=Max(.002f,line.Length());
                var axis=line/span;
                var hint=V(i*.544f,-.887f,.149f);
                var radial=(hint-axis*hint.Dot(axis)).Normalized();
                float reach=(span*span+.357f*.357f-forearm*forearm)/(.0001f+2*span);
                float bend=Sqrt(Max(.00096f,.357f*.357f-reach*reach));
                elbow=shoulder+reach*axis+radial*bend;
                elbow.X=i*Math.Clamp(elbow.X*i,.213f,.314f);
                dir=(end-elbow).Normalized();
                if(!gloves)fore=-dir;
            }
            PoseHand(j,i,rotation,wrist,fore,loose);
            var orient=Frame(dir,(rotation*Handed(Dorsal,i)).Lerp(Y,.235f).Normalized());
            var arm=Frame((shoulder-elbow).Normalized(),-Z);
            // Allow the fabric to bunch without shrinking the watch or cuff width.
            float extent=end.DistanceTo(elbow)/(.438f+(luxury?.061f:classic?.069f:.049f));
            coats[j].Transform=new(new Basis(orient.X,orient.Y,orient.Z*extent),end);
            upper[j].Transform=new(new Basis(arm.X,arm.Y,arm.Z*(shoulder.DistanceTo(elbow)/.366f)),shoulder);
        }
    }
}
