using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    // The tractor steer wheel is dished out. The twin driven wheels have
    // inverted rims with a recessed bolting face and protruding axle flange.
    void FreightAxle(float z,float lateral,bool driven)
    {
        bool semi=Fleet.Trailing(kind);
        bool steer=!semi&&z<0;
        var s=pieces["rotor"];
        float tyre=R,lip=R*.567f,half=R*(semi?.359f:.296f);
        const int n=40;
        for(int i=-1;i<=1;i+=2){
            var axis=X*i;
            Surface.Axes(axis,out var x,out var y);
            int start=s.Count;
            var c=V(i*lateral,R,z);
            var position=new Vector2(R,z);
            s.Lathe(c,axis,[(-half*.867f,lip*.968f),(-half,tyre*.817f),(-half*.957f,tyre*.949f),
                (-half*.76f,tyre),(half*.718f,tyre),(half*.912f,tyre*.97f),(half*.998f,tyre*.884f),
                (half*1.028f,tyre*.756f),(half*.977f,tyre*.671f),(half*.976f,lip*.942f)],0x242527,n);
            if(driven)
                s.Lathe(c,axis,[(-3.051f*half,lip),(-3.09f*half,tyre*.88f),(-2.87f*half,tyre*.994f),
                    (-1.413f*half,tyre*.994f),(-1.11f*half,tyre*.888f),(-1.089f*half,lip)],0x1b1c1e,30);
            int casing=s.Count;
            float face=steer?.781f*half:semi?-.123f*half:-.586f*half;
            float inner=steer?.332f*half:face-.007f;
            float depth=inner-.031f;
            float outer=half*.976f;
            // Throat of the rim, and rolled lip against the bead.
            s.Lathe(c,axis,[(outer-.021f,lip*1.016f),(outer-.007f,lip*1.038f),(outer+.008f,lip*1.034f),
                (outer+.012f,lip*1.017f),(outer+.003f,lip*.974f),(outer-.011f,lip*.945f),
                ((inner+outer)*.5f,lip*.9f),(inner,lip*.88f),(inner-.008f,lip*.862f)],0xb1b1abu,n);
            s.Disk(c+axis*(depth-.015f),axis,lip*.965f,0x151819,28);
            s.Disk(c-axis*half*.961f,-axis,lip,0x353639,24);
            s.Lathe(c,axis,[(face-.007f,lip*.582f),(face+.001f,lip*.554f),(face+.006f,lip*.496f),
                (face+.006f,lip*.276f)],0xa9a7a3,30);
            Vector3 Hub(float angle,float r,float end)=>c+axis*end+(x*Cos(angle)+y*Sin(angle))*r;
            Vector3 Mesh(float mid,Vector2 tr){
                float u=(tr.Y+1)*.5f;
                return Hub(mid+tr.X*Tau/20f,Lerp(.579f,.888f,u)*lip,Lerp(face-.008f,inner,u));
            }
            // One perforation per bolt circle sector. The lip rolls towards a dark
            // interior surface, rather than a black disc painted on the metal.
            ReadOnlySpan<Vector2> border=[new(-1,-1),new(0,-1),new(1,-1),new(1,0),
                new(1,1),new(0,1),new(-1,1),new(-1,0)];
            ReadOnlySpan<Vector2> opening=[new(-.306f,-.436f),new(0,-.561f),new(.306f,-.436f),new(.41f,-.03f),
                new(.302f,.414f),new(0,.518f),new(-.302f,.414f),new(-.41f,-.03f)];
            for(int j=0;j<10;j++){
                float angle=j*Tau*.1f;
                for(int k=0;k<8;k++){
                    int m=(k+1)%8;
                    var a=Mesh(angle,border[k]);var b=Mesh(angle,border[m]);
                    var d=Mesh(angle,opening[k]);var e=Mesh(angle,opening[m]);
                    s.Quad(a,b,e,d,0xb0afa8,axis);
                    var centre=Mesh(angle,Vector2.Zero);
                    s.Quad(d,e,e-axis*.011f,d-axis*.011f,0x6a6865,centre-d);
                }
                var bolt=Hub(angle+Tau*.05f,lip*.436f,face+.008f);
                s.Rod(bolt-axis*.004f,bolt+axis*.006f,lip*.081f,0x6d6964,8);
                s.Rod(bolt+axis*.005f,bolt+axis*.029f,lip*.065f,0xa3a5a3,6);
                s.Disk(bolt+axis*.03f,axis,lip*.041f,0x595958,7);
            }
            float neck=driven?.115f:steer?.052f:.023f;
            uint finish=driven?0x44464bu:steer?0xb7b8b2u:0x848682u;
            s.Lathe(c,axis,[(face,lip*.32f),(face+.019f,lip*.327f),(face+neck*.91f,lip*.307f),
               (face+neck,lip*.272f)],finish,24);
            s.Disk(c+axis*(face+neck),axis,lip*.274f,finish,24);
            if(driven){
                s.Rod(c+axis*(face+neck-.006f),c+axis*(face+neck+.019f),lip*.211f,0x575955,16);
                for(int k=0;k<8;k++){
                    var lug=Hub(k*Tau/8,lip*.258f,face+neck);
                    s.Rod(lug,lug+axis*.014f,.0095f,0x858783,6);
                }
            }
            // The lining shader rotates the complete wheel about its own hub.
            for(int j=start;j<s.Count;j++)
                s.Data[j]=position+new Vector2(j<casing?(steer?25:driven?45:65):23,0);
            Gasket.Rod(c-axis*(half*(driven?3.13f:1.04f)),c-axis*half*.996f,R*.517f,0x25282b,14);
        }
    }

}
