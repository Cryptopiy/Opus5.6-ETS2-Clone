using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    MeshInstance3D steering;
    People.Body pilot;
    Node3D operatorSpace;
    float attention,waist;
    float rimSize;
    Basis shaft;
    Vector3 boss;
    void Crew(TruckSpec t,Garage g)
    {
        var type=g.Tractor;
        bool classic=type==Tractor.Brannar,luxury=type==Tractor.Rovant;
        rimSize=classic?.222f:luxury?.211f:.216f;
        boss=V(0,classic?-.404f:luxury?-.38f:-.392f,classic?-.615f:luxury?-.59f:-.603f);
        shaft=RX((classic?-36:luxury?-29:-32)*Deg);
        operatorSpace=Child(Bulkhead,"Driver");
        operatorSpace.Position=V(t.DriverX,t.Eye,t.EyeZ+t.Base);
        MeshInstance3D Mount(Model geo,string name)=>geo.Put(operatorSpace,mats,name,default,Outside);
        pilot=People.Add(operatorSpace,mats,People.Trucker(type),640,"Trucker");pilot.Layer(Outside);
        Mount(SeatBox(t,g),"DrivingSeat");
        var helm=new Model();
        var grip=helm["leather"];
        var hub=helm["poly"];
        var chrome=helm["chrome"];
        uint hue=classic?0x2d2622u:luxury?0x423128u:0x17191bu;
        grip.Torus(default,Z,rimSize,.0197f,hue,72,12);
        hub.Round(Vector3.Zero,V(.162f,.174f,.075f),.027f,0x151619,5);
        for(int i=-1;i<=1;i+=2){
            hub.Beam(V(i*.048f,0,0),V(i*rimSize,.009f,0),.057f,.043f,0x19191b,Z);
            hub.Beam(V(i*.041f,-.062f,0),V(i*.106f,-.19f,0),.053f,.043f,0x202021,Z);
            chrome.Beam(V(i*.081f,-.026f,-.015f),V(i*.092f,-.128f,-.017f),.01f,.019f,0x9e9d99,Z);
        }
        steering=Mount(helm,"WorkingWheel");
        waist=attention=0;
        PoseCrew(0,0,0,0,0,0);
    }
    void PoseCrew(float a,float desired,float dt,float roll,float decel,float crush)
    {
        steering.Transform=new(shaft*RZ(a),boss);
        float g=.82f*Tanh(a*1.22f);
        var orientation=shaft*RZ(g);
        attention=Damp(attention,desired,5.473f,dt);
        waist=Damp(waist,System.Math.Clamp(-decel*.014f,-.071f,.146f)+crush*.193f,5.07f,dt);
        // Начало сетки - между глаз, руль задан от точки глаз
        var eye=pilot.Cloth.Eye;var seat=new Transform3D(Basis.Identity,-eye);
        Vector3 Grip(int i)=>eye+boss+orientation*V((rimSize+.004f)*i,.018f,0)+orientation*V(.012f*i,-.052f,.066f);
        float look=attention+.015f*Sin(clock*.705f);var all=(operatorSpace.IsInsideTree()?operatorSpace.GlobalTransform:Transform3D.Identity)*seat;
        pilot.Pose(new Motion{Time=clock,Lean=waist*.8f,Bend=-roll*.65f,Right=Hold.Wheel,Left=Hold.Wheel,RightAt=Grip(1),LeftAt=Grip(-1),
            Look=all*(eye+V(-Sin(look),-.045f,-Cos(look))*40)},seat,all);
    }
    void Sit(float dt,Dynamics car)
    {
        var t=Catalog.Vehicle(Trim.Tractor);
        float s=.081f*Tanh(car.Steer*15);
        float turn=car.Left?.157f:car.Right?-.208f:0;
        float glance=.206f*Pow(Max(0,Cos(.69f*clock+1.238f)),11);
        operatorSpace.Position=V(t.DriverX,t.Eye-.03f*car.FrameCrush,t.EyeZ+t.Base+.167f*car.FrameCrush);
        PoseCrew(car.WheelAngle,s+turn+glance,dt,car.Roll,car.Acceleration,car.FrameCrush);
    }

    Model SeatBox(TruckSpec t,Garage g)
    {
        Model model=new();
        float mid=-t.DriverX;
        bool luxury=g.Tractor==Tractor.Rovant,classic=g.Tractor==Tractor.Brannar;
        var cloth=model["cloth"];var trim=model["poly"];var metal=model["alloy"];
        uint vinyl=luxury?0x483624u:classic?0x292827u:0x282b30u;
        uint liner=luxury?0x686053u:0x383735u;
        float sill=(classic?1.918f:luxury?1.96f:2.012f)-t.Eye;
        float header=(classic?2.968f:luxury?3.04f:3.127f)-t.Eye;
        // The interior return of the door is visible through the opposite window.
        trim.Box(V(mid,-1.15f,-.447f),V(2.284f,.187f,1.405f),0x212324);
        cloth.Box(V(mid,header+.062f,-.476f),V(2.29f,.126f,1.466f),Tint(liner,.711f));
        trim.Round(V(mid,header-.036f,-.923f),V(2.174f,.17f,.44f),.055f,0x242323,4);
        trim.Round(V(mid,header-.058f,-.477f),V(.651f,.118f,.337f),.042f,0x202021,3);
        metal.Round(V(mid,header-.118f,-.477f),V(.282f,.024f,.098f),.011f,0x7d7772,2);
        for(int i=-1;i<=1;i+=2){
            float x=mid+1.142f*i;
            trim.Box(V(x,sill-.341f,-.478f),V(.09f,.69f,1.489f),vinyl);
            trim.Round(V(x-.014f*i,sill-.005f,-.44f),V(.128f,.067f,1.434f),.03f,0x222326,3);
            cloth.Round(V(x-.026f*i,header-.019f,-.401f),V(.106f,.135f,1.364f),.042f,liner,3);
            cloth.Round(V(x-.014f*i,.0f,.207f),V(.103f,1.047f,.118f),.042f,liner,3);
            var pad=V(x-.055f*i,sill-.158f,-.398f);
            trim.Round(pad,V(.164f,.122f,.866f),.033f,vinyl,3);
            trim.Round(pad+V(-i*.042f,.066f,-.29f),V(.084f,.022f,.227f),.009f,0x121314,2);
            var pillar=V(x-.021f*i,sill,-1.11f);
            cloth.Beam(pillar,pillar+V(-.059f*i,header-sill,.191f),.079f,.084f,liner,X);
            var riser=V(x-.096f*i,sill+.022f,-1.074f);
            trim.Tube([riser+X*(i*.081f),riser,riser+V(0,.026f,.055f),
                riser+V(0,.311f,.089f),riser+V(i*.063f,.349f,.077f)],.018f,0x222223,9);
        }
        trim.Round(V(mid,-.709f,-.964f),V(2.216f,.437f,.534f),.084f,vinyl,5);
        trim.Round(V(mid,-.512f,-.985f),V(2.212f,.134f,.486f),.061f,vinyl,5);
        trim.Round(V(0,-.418f,-.842f),V(.612f,.297f,.296f),.096f,0x151619,5,RX(-.127f));
        trim.Rod(boss-shaft.Z*.018f,V(0,-.648f,-.874f),.068f,0x171719,20);
        for(int i=-1;i<=1;i+=2){
            float x=mid+.612f*i;
            trim.Round(V(x,-.442f,-1.082f),V(.73f,.029f,.073f),.013f,0x0e1012,2);
            for(int j=-2;j<=2;j++)
                trim.Box(V(x,-.424f,-1.082f+j*.013f),V(.698f,.014f,.004f),0x212327);
        }
        if(g.Personal){
            var tray=V(.802f,luxury?-.295f:classic?-.333f:-.307f,-1.043f);
            trim.Round(tray-Y*.092f,V(1.021f,.177f,.323f),.046f,vinyl,4);
            var cup=tray+V(-.099f,-.008f,.009f);
            trim.Torus(cup+Y*.018f,Y,.052f,.012f,0x191b1e,21,6);
            if(!luxury){
                cloth.Rod(cup,cup+Y*.134f,.032f,0xe3d9b8,24,true,.046f);
                cloth.Rod(cup+Y*.031f,cup+Y*.102f,.037f,0x9e5e30,24,true,.045f);
                trim.Rod(cup+Y*.123f,cup+Y*.142f,.048f,0x161719,24);
            }else{
                metal.Rod(cup,cup+Y*.167f,.042f,0xc0beba,24);
                trim.Rod(cup+Y*.163f,cup+Y*.188f,.041f,0x181819,24);
            }
            trim.Round(tray+V(-.334f,.081f,-.016f),V(.084f,.168f,.022f),.01f,0x171819,3,RY(-.273f)*RX(-.167f));
            var pages=tray+X*.167f;
            for(int j=0;j<4;j++)cloth.Box(pages+Y*(.0011f*j),V(.198f,.001f,.233f),0xdfddce,RY(-.3f+j*.03f));
        }
        // Rear cloth, stitched headrests, rolled-up berth curtains and storage web.
        // The front wall of the outer loft occupies the rear berth volume.
        // Return this dark panel just forward of the stamping, behind both headrests.
        cloth.Box(V(mid,-.305f,.216f),V(2.224f,1.676f,.014f),0x282728,RX(.016f));
        for(int i=0;i<18;i++){
            float z=.171f+.008f*Sin(i*13.61f);
            cloth.Round(V(mid+.666f+.023f*i,-.133f,z),V(.039f,1.156f,.063f),.016f,Tint(liner,.837f+.17f*Sin(i*4.529f)),2);
        }
        for(int i=0;i<17;i++){
            float x=mid-.251f+i*.042f;
            trim.Beam(V(x-.103f,-.113f,.179f),V(x+.112f,.145f,.179f),.006f,.009f,0x222321);
            trim.Beam(V(x+.103f,-.113f,.179f),V(x-.112f,.145f,.179f),.006f,.009f,0x222321);
        }
        cloth.Round(V(mid,-.195f,.212f),V(.939f,.107f,.139f),.05f,0x5c5752,4);
        for(int j=0;j<=1;j++){
            float x=mid*2*j;
            Vector3 p=V(x,-.36f,.233f);
            var padding=luxury?0x504438u:0x2a2a2cu;
            var seatBase=p+V(0,-.409f,-.243f);
            cloth.Round(seatBase,V(.513f,.15f,.596f),.063f,padding,4);
            trim.Round(seatBase-Y*.128f,V(.496f,.124f,.522f),.052f,0x1b1b1c,3);
            cloth.Round(p,V(.479f,.837f,.103f),.05f,padding,4,RX(-.087f));
            cloth.Round(p+V(0,.348f,.002f),V(.291f,.235f,.111f),.061f,padding,5);
            for(int k=-1;k<=1;k+=2){
                var edge=p+V(.192f*k,-.05f,-.015f);
                cloth.Round(edge,V(.121f,.579f,.131f),.057f,padding,3);
                trim.Beam(edge+Y*.251f-Z*.052f,edge-Y*.206f-Z*.052f,.005f,.005f,0x171818);
            }
            if(j!=0){
                for(int k=0;k<8;k++)
                    cloth.Round(p+V(0,.171f-.061f*k,-.046f),V(.379f,.063f,.059f),.024f,Tint(padding,.899f),3);
            }
        }
        return model;
    }
}
