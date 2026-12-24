using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    bool Chilled=>kind==Vehicle.Frozen;
    bool Seabox=>kind==Vehicle.Aft;
    bool Draped=>kind==Vehicle.Box;
    Surface Tape=>pieces["outline"];
    Surface PaintedSteel=>pieces["box"];
    Surface Vinyl=>pieces["canvas"];
    Surface DoorMetal=>pieces["loading"];

    void Consign(int type,Vector3 centre,Vector3 across,Vector3 rise,uint rgb=White,float start=0,float end=1)
    {
        if(far&&type>6&&type is not (7 or 10 or 11))return;
        float u=type%4*.25f+.0005f+.249f*start;
        float v=type/4*.25f+.0005f;
        pieces["consignment"].Rect(centre,across,-rise,rgb,across.Cross(rise),.249f*(end-start),.249f,new(u,v));
    }

    void Semitrailer()
    {
        float z=(F+E)*.5f;
        float deck=Seabox?1.257f:1.215f;
        uint frame=Seabox?0x812d27u:0x36393du;
        var steel=Seabox?DoorMetal:Trim;
        foreach(int sign in new[]{-1,1}){
            float x=.497f*sign;
            steel.Box(V(x,1.128f,z),V(.158f,.164f,E-F-.056f),frame);
            steel.Box(V(x,.943f,z+1.55f),V(.107f,.199f,E-F-3.277f),frame);
            if(!far){
                steel.Box(V(x,.831f,z+1.571f),V(.166f,.034f,E-F-3.326f),frame);
                steel.Beam(V(x,.859f,1.801f),V(x,1.124f,.556f),.107f,.08f,frame,Y);
                var leg=V(.918f*sign,.818f,1.926f);
                Trim.Box(leg,V(.149f,.719f,.136f),0x2b2c2e);
                Gasket.Box(leg-Y*.339f,V(.222f,.114f,.296f),0x26282a);
                Alloy.Box(leg-Y*.233f,V(.118f,.181f,.161f),0x71777a);
                Trim.Beam(leg+Y*.018f,V(.52f*sign,1.15f,3.027f),.066f,.072f,0x383a3c);
                if(close){
                    var point=leg+V(.086f*sign,.119f,.024f);
                    Alloy.Tube([point,point+X*.069f*sign,point+V(sign*.125f,-.243f,.027f),
                        point+V(sign*.12f,-.297f,.186f)],.014f,0x777878,7);
                    for(int j=0;j<3;j++)
                        Alloy.Rod(point-Z*.056f+Y*.071f*j,point+V(.014f*sign,.071f*j,-.056f),.013f,0x747678,6);
                }
            }
        }
        Gasket.Box(V(0,1.182f,F+1.947f),V(1.727f,.105f,3.082f),0x232627);
        if(!far)for(int j=0;j<9;j++)
            steel.Box(V(0,1.116f,Lerp(F+.101f,E-.303f,j/8f)),V(1.967f,.105f,.084f),frame);
        for(int i=0;i<3;i++){
            float s=A+i*1.315f;
            Rubber(s,W-.195f);
            if(far)continue;
            Trim.Rod(V(-.992f,R,s),V(.992f,R,s),.093f,0x383b3c,10);
            for(int j=-1;j<=1;j+=2){
                ArchCover(pieces,"gasket",V(j*(W-.201f),R,s),j,.394f,R+.059f,0x353639,-.174f,PI+.174f,.027f,false);
                var flap=V(j*(W-.221f),.305f,s+R+.076f);
                if(i==2||close)Gasket.Box(flap,V(.424f,.362f,.041f),0x202122);
                if(close){
                    var shoe=V(.612f*j,.677f,s);
                    Gasket.Rod(shoe-Z*.203f,shoe+Z*.181f,.125f,0x25282b,10);
                    Gasket.Rod(shoe+Z*.247f,shoe+Z*.247f+Y*.241f,.113f,0x25282b,10);
                    Trim.Beam(shoe-Y*.145f,shoe+V(.026f*j,.111f,-.477f),.067f,.059f,0x313236,X);
                    Alloy.Box(flap+Y*.128f+Z*.024f,V(.403f,.038f,.012f),0x747572);
                    for(int k=-1;k<=1;k++)Trim.Rod(flap+V(k*.163f,.126f,.023f),flap+V(k*.163f,.126f,.038f),.011f,0x363736,6);
                }
            }
        }
        Superstructure(F,deck,Seabox,false);
    }

    void Superstructure(float begin,float floor,bool box,bool rigid)
    {
        float mid=(begin+E)*.5f;
        float length=E-begin;
        float y=(floor+H)*.5f,h=H-floor;
        float rear=E-.094f;
        // The large surface lies on the return behind the perimeter extrusions.
        // The cloth and rolled panels are actual sheets, with the lettering
        // sampled on the moving surface in cargo coordinates.
        uint cap=box?0x324760u:Chilled?0xc7cbc8u:rigid?0xb5b8b8u:0x56595au;
        var upright=box?PaintedSteel:Shell;
        var siding=box?PaintedSteel:Draped?Vinyl:DoorMetal;
        var steel=box?DoorMetal:Trim;
        uint beam=box?0x802e29u:0x46484au;
        Trim.Box(V(0,floor-.004f,mid),V(spec.Width-.092f,.087f,length-.081f),0x3c3e40);
        upright.Box(V(0,H-.049f,mid),V(spec.Width-.093f,.076f,length-.108f),box?0x32465au:0xc9c9bfu);
        upright.Box(V(0,y,begin+.073f),V(spec.Width-.091f,h-.047f,.08f),cap);
        steel.Box(V(0,floor-.123f,E-.186f),V(spec.Width-.122f,.193f,.288f),beam);
        Gasket.Box(V(0,y,rear-.025f),V(spec.Width-.11f,h-.071f,.069f),0x191c20);
        for(int sign=-1;sign<=1;sign+=2){
            float x=W*sign;
            Vector3 normal=X*sign;
            if(Draped)Pleats(sign,begin,floor,length,h);
            else if(box)Fluting(sign,begin,floor,length,h);
            else{
                var centre=V(x-sign*.032f,y,mid);
                siding.Rect(centre,-Z*length*sign,-Y*(h-.083f),Chilled?0xdedfdau:0xd9dad4u,normal);
                if(Chilled){
                    Consign(2,V(x-sign*.021f,H-.514f,E-2.523f),-Z*sign*3.579f,Y*.844f,0xffffff,0,1);
                    Consign(15,V(x-sign*.027f,H-.299f,begin+.378f),-Z*sign*.294f,Y*.231f);
                }else Transfer(30,centre+normal*.004f,-Z*3.872f*sign,Y*1.122f);
            }
            if(!box)steel.Box(V(x-.049f*sign,floor-.081f,mid),V(.096f,.155f,length-.029f),beam);
            for(int j=0;j<2;j++){
                float level=j==1?H-.046f:floor+.027f;
                upright.Box(V(x-.041f*sign,level,mid),V(.084f,j==1?.103f:.114f,length-.017f),cap);
                if(!far){
                    Alloy.Box(V(x+.001f*sign,level-.029f,mid),V(.008f,.009f,length-.113f),box?0x55595du:0x818380u);
                    if(close&&!box)Gasket.Box(V(x,level+.038f,mid),V(.007f,.007f,length-.066f),0x393c3e);
                }
                var edge=V(x-sign*.042f,y,j==0?begin+.049f:rear+.015f);
                upright.Box(edge,V(.095f,h,.117f),cap);
                if(!far)for(int k=-1;k<=1;k+=2){
                    Vector3 forging=edge+Y*k*(h*.5f-.048f);
                    if(box){
                        PaintedSteel.Round(forging,V(.133f,.141f,.177f),.018f,0x876651,Fillet);
                        Gasket.Round(forging+normal*.065f,V(.008f,.059f,.087f),.004f,0x131619,2);
                        if(j==1)Gasket.Round(forging+Z*.086f,V(.068f,.083f,.013f),.005f,0x141616,2);
                    }else{
                        Trim.Box(forging,V(.107f,.107f,.147f),0x888a86);
                        if(close)for(int t=-1;t<=1;t+=2)
                            Trim.Rod(forging+normal*.052f+Z*.047f*t,forging+normal*.06f+Z*.047f*t,.009f,0x4c5051,6);
                    }
                }
            }
            RoadGuards(sign,begin,floor);
            if(!far&&(!box||close)){
                for(int k=0;k<(rigid?4:6);k++){
                    var at=V(x+.016f*sign,floor-.084f,Lerp(begin+.25f,E-.227f,k/(rigid?3f:5f)));
                    if(box)at.X*=.958f;
                    Gasket.Box(at,V(.054f,.09f,.201f),Dark);
                    Warm.Box(at+normal*.027f,V(.014f,.043f,.153f),0xdc9e37);
                    if(close)for(int t=-1;t<=1;t+=2)
                        Alloy.Rod(at+normal*.028f+Z*(.086f*t),at+normal*.034f+Z*(.086f*t),.006f,0x958e77,6);
                }
            }
            if(!box&&!far){
                int badges=rigid?15:31;
                float stride=(length-.514f)/badges;
                for(int j=0;j<badges;j++){
                    float station=begin+.257f+stride*(j+.5f);
                    Tape.Rect(V(x+.005f*sign,floor+.008f,station),-Z*(sign*stride*.921f),Y*.043f,0xbfbfb9,normal);
                }
            }
        }
        if(Chilled)CoolingUnit();
        RearPanel(floor);
        BumperRack(floor);
    }
}
