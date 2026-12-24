using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

public static partial class VehicleArt
{
    /// <summary>Everything the front mask hides: the steel beam behind the bumper, coolers with their
    /// hoses, the fan, lamp brackets, horns, washer bottle and the wiring. Seen only in a crash.
    /// Tractor axes, the origin is on the road under the rear axle.</summary>
    public static Model Coolers(TruckSpec t,Tractor type)
    {
        var m=new Model();
        var steel=m["tow_iron"];var alloy=m["alloy"];var fin=m["brushed"];var plastic=m["enclosure"];var hose=m["rubber"];var dark=m["black"];
        float f=t.Front,side=type==Tractor.Rovant?.47f:.5f;
        const uint coat=0x2b2d2e,cast=0x6c6e6b,soot=0x17181a;
        // Underrun beam on two crash boxes with bolted flanges.
        steel.Round(V(0,.405f,f+.075f),V(2.06f,.135f,.095f),.018f,coat,3);
        for(int i=-1;i<=1;i+=2){
            steel.Beam(V(i*1.02f,.405f,f+.08f),V(i*1.17f,.41f,f+.215f),.13f,.085f,coat);
            steel.Box(V(i*.395f,.43f,f+.2f),V(.15f,.19f,.17f),0x303233);
            steel.Box(V(i*.395f,.52f,f+.285f),V(.21f,.3f,.018f),0x37393a);
            for(int k=0;k<4;k++)Rivet(m,V(i*.395f+((k&1)*2-1)*.08f,.43f+((k&2)-1)*.11f,f+.274f),-Z,.013f);
            // Lamp carrier: bent sheet with lightening holes, and its plug on a pigtail.
            var lamp=V(i*.9f,type==Tractor.Rovant?.92f:.68f,f+.16f);
            steel.Box(lamp+V(0,.19f,.02f),V(.5f,.03f,.09f),0x3a3b3b);steel.Box(lamp-V(0,.21f,-.02f),V(.5f,.03f,.09f),0x3a3b3b);
            steel.Box(lamp+V(i*.24f,0,.02f),V(.028f,.4f,.08f),0x3a3b3b);steel.Box(lamp-V(i*.235f,0,-.02f),V(.028f,.4f,.08f),0x3a3b3b);
            steel.Beam(lamp+V(-i*.2f,.15f,.06f),V(i*.42f,.78f,f+.33f),.05f,.035f,coat);
            plastic.Round(lamp+V(-i*.06f,-.05f,.06f),V(.055f,.04f,.07f),.008f,0x202224,2);
            hose.Tube([lamp+V(-i*.06f,-.05f,.09f),lamp+V(-i*.12f,-.12f,.13f),lamp+V(-i*.24f,-.05f,.17f),lamp+V(-i*.33f,.12f,.2f),lamp+V(-i*.4f,.2f,.2f)],.009f,soot,7);
        }
        // Charge air cooler in front, water radiator behind it. The flat tubes are separate
        // strips, so the block folds like a real core.
        void Core(float x0,float y0,float w,float h,float z,float depth,int rows,uint tone)
        {
            dark.Box(V(x0,y0,z+depth*.35f),V(w-.02f,h-.02f,depth*.3f),0x0f1011);
            for(int j=0;j<rows;j++){
                float y=y0+((j+.5f)/rows-.5f)*h;
                fin.Box(V(x0,y,z),V(w,h/rows*.42f,depth),Tint(tone,.86f+.22f*Hash(j*7+rows)));
            }
            for(int j=0;j<17;j++)alloy.Box(V(x0+((j+.5f)/17-.5f)*w,y0,z+.004f),V(.0035f,h,depth*.9f),Tint(tone,.72f));
            alloy.Box(V(x0,y0+h*.5f+.012f,z),V(w+.03f,.022f,depth+.016f),cast);alloy.Box(V(x0,y0-h*.5f-.012f,z),V(w+.03f,.022f,depth+.016f),cast);
        }
        Core(0,.69f,2*side-.08f,.34f,f+.225f,.05f,15,0x5d5f5f);
        Core(0,.875f,2*side-.02f,.7f,f+.315f,.055f,29,0x3f4243);
        for(int i=-1;i<=1;i+=2){
            alloy.Round(V(i*(side+.005f),.69f,f+.225f),V(.085f,.36f,.095f),.034f,cast,4);
            plastic.Round(V(i*(side+.035f),.875f,f+.32f),V(.075f,.72f,.105f),.026f,0x1f2123,4);
            for(int k=0;k<6;k++)plastic.Box(V(i*(side+.035f),.57f+k*.12f,f+.32f),V(.084f,.012f,.112f),0x25272a);
            alloy.Tube([V(i*(side+.02f),.9f,f+.24f),V(i*(side+.13f),.98f,f+.27f),V(i*(side+.17f),1.02f,f+.42f),V(i*(side+.14f),1.0f,f+.72f)],.041f,0xa6a8a5,14);
            hose.Tube([V(i*(side+.16f),1.03f,f+.36f),V(i*(side+.17f),1.02f,f+.42f),V(i*(side+.165f),1.01f,f+.5f)],.049f,0x1c1c1d,14);
            alloy.Torus(V(i*(side+.165f),1.027f,f+.375f),V(0,-.2f,1).Normalized(),.05f,.004f,0xb9bab6,20,5);
            // Cab bearing: a coil over a damper on a cast bracket.
            var b=V(i*.62f,.96f,f+.52f);
            steel.Round(b-Y*.13f,V(.16f,.09f,.17f),.02f,0x35373a,3);
            steel.Rod(b-Y*.12f,b+Y*.2f,.026f,0x9a4a22,12);
            var coil=new Vector3[57];for(int k=0;k<57;k++){float a=k*.785f;coil[k]=b+V(Cos(a)*.056f,-.09f+k*.0046f,Sin(a)*.056f);}
            steel.Tube(coil,.0085f,0x23262a,7);
        }
        // Fan in its shroud.
        var hub=V(0,.875f,f+.44f);
        plastic.Lathe(hub,Z,[(-.05f,.35f),(-.03f,.32f),(.04f,.31f),(.05f,.325f)],0x1c1e20,34);
        plastic.Rod(hub-Z*.03f,hub+Z*.045f,.085f,0x2c2e30,18);
        for(int k=0;k<9;k++){
            float a=Tau*k/9;var r=V(Cos(a),Sin(a),0);var s=V(-Sin(a),Cos(a),0);
            plastic.Plate([hub+r*.08f-s*.04f,hub+r*.295f-s*.075f+Z*.03f,hub+r*.3f+s*.05f-Z*.03f,hub+r*.08f+s*.035f-Z*.02f],Z*.006f,0x212326);
        }
        // Hoses, filler, bottle, horns, loom.
        hose.Tube([V(-.3f,1.2f,f+.33f),V(-.34f,1.24f,f+.4f),V(-.36f,1.2f,f+.55f),V(-.3f,1.1f,f+.72f)],.031f,0x1a1b1b,12);
        hose.Tube([V(.36f,.53f,f+.36f),V(.38f,.47f,f+.44f),V(.33f,.52f,f+.6f),V(.2f,.62f,f+.75f)],.033f,0x1a1b1b,12);
        plastic.Round(V(-.8f,1.13f,f+.27f),V(.2f,.3f,.15f),.045f,0xc9cbc4,4);
        plastic.Rod(V(-.8f,1.27f,f+.27f),V(-.8f,1.325f,f+.26f),.03f,0x1d5f9c,14);
        hose.Tube([V(-.74f,1.0f,f+.27f),V(-.62f,.95f,f+.25f),V(-.56f,1.1f,f+.22f),V(-.45f,1.3f,f+.2f)],.0065f,soot,6);
        for(int i=-1;i<=1;i+=2){
            var h=V(.74f,1.08f+i*.055f,f+.2f);
            steel.Lathe(h,V(.15f*i,-.1f,-1).Normalized(),[(-.02f,.034f),(.01f,.032f),(.03f,.02f),(.07f,.022f),(.1f,.034f),(.115f,.05f)],0x202123,18);
        }
        hose.Tube([V(-.95f,.95f,f+.21f),V(-.6f,.98f,f+.19f),V(-.25f,.94f,f+.185f),V(.1f,.97f,f+.185f),V(.5f,.95f,f+.19f),V(.95f,.97f,f+.21f)],.016f,0x15171a,9);
        for(int k=-4;k<=4;k++)alloy.Torus(V(k*.2f,.955f+.012f*(k&1),f+.189f),X,.018f,.0028f,0xc7c9c4,12,4);
        uint[] wire=[0xb8241c,0x1b1c1e,0xd8b21d,0x2a55a8,0x7a3d1c];
        for(int k=0;k<5;k++){
            float x=-.72f+k*.35f;
            hose.Tube([V(x,.96f,f+.19f),V(x+.04f,.9f,f+.15f),V(x+.05f*(k-2),.82f-.02f*k,f+.14f),V(x+.09f,.78f,f+.19f)],.0042f,wire[k],5,true);
        }
        return m;
    }
    /// <summary>Steel wall of the cab behind the bonnet, in the axes of the cab: pressed ribs, wiper
    /// drive, air intake, sound insulation and the main plug.</summary>
    public static Model Firewall(TruckSpec t,Tractor type)
    {
        var m=new Model();
        var skin=m["coach"];var steel=m["tow_iron"];var alloy=m["alloy"];var plastic=m["enclosure"];var hose=m["rubber"];var felt=m["cloth"];
        float f=-t.Tip-.012f,high=type==Tractor.Brannar?1.8f:type==Tractor.Rovant?1.84f:1.88f;
        const uint raw=0xd9d9d6;
        for(int i=0;i<4;i++){
            float x=(i-1.5f)*.53f;
            skin.Round(V(x,1.47f,f),V(.4f,.045f,.03f),.012f,raw,2);skin.Round(V(x,high-.13f,f),V(.4f,.045f,.03f),.012f,raw,2);
            skin.Round(V(x-.2f,1.55f,f),V(.035f,.28f,.028f),.011f,raw,2);
        }
        skin.Round(V(0,1.235f,f-.004f),V(2.18f,.075f,.045f),.018f,raw,3);
        felt.Round(V(.02f,1.55f,f-.006f),V(.78f,.21f,.022f),.01f,0x34332f,2);
        // Wiper motor, crank and two push rods.
        var motor=V(-.12f,high-.05f,f-.045f);
        steel.Round(motor,V(.13f,.1f,.075f),.02f,0x2e3032,3);alloy.Rod(motor+X*.06f,motor+X*.2f,.036f,0x9da09b,16);
        for(int i=-1;i<=1;i+=2){
            var pin=V(i<0?-.115f*2.26f-.1f:.98f,high-.02f,f-.04f);
            steel.Beam(motor-Z*.045f,pin-Z*.02f,.02f,.006f,0x55585a,Z);alloy.Rod(pin+Z*.05f,pin-Z*.05f,.017f,0xa3a5a0,12);
        }
        plastic.Round(V(.62f,1.6f,f-.03f),V(.44f,.26f,.09f),.024f,0x191b1d,4);
        for(int k=0;k<6;k++)plastic.Box(V(.62f,1.52f+k*.033f,f-.077f),V(.38f,.01f,.012f),0x2a2d30);
        plastic.Round(V(-.72f,1.58f,f-.026f),V(.3f,.22f,.07f),.016f,0x1b1d20,3);
        for(int k=0;k<3;k++)for(int j=0;j<4;j++)plastic.Box(V(-.8f+k*.075f,1.51f+j*.045f,f-.063f),V(.05f,.03f,.01f),(k+j)%3==0?0xb03a22u:(k+j)%3==1?0x2b57a0u:0xc9a52au);
        hose.Tube([V(-.58f,1.52f,f-.03f),V(-.45f,1.43f,f-.04f),V(-.1f,1.41f,f-.035f),V(.35f,1.4f,f-.035f),V(.9f,1.42f,f-.03f)],.014f,0x141619,8);
        hose.Tube([V(-.72f,1.47f,f-.03f),V(-.7f,1.38f,f-.05f),V(-.6f,1.28f,f-.06f),V(-.55f,1.12f,f-.02f)],.021f,0x141619,9);
        for(int i=-1;i<=1;i+=2)for(int k=0;k<4;k++)Rivet(m,V(i*(1.04f-.02f*k),1.3f+.13f*k,f+.002f),-Z,.009f);
        return m;
    }
    /// <summary>Trim on the inside of the cab shell. The painted sheet has no back, through a broken
    /// screen one would look right through it. Axes of the cab.</summary>
    public static Model Lining(TruckSpec t,Tractor type)
    {
        var m=new Model();var hard=m["plain"];var felt=m["cloth"];
        float front=-t.Tip+.16f,rear=1.0f,floor=1.16f,top=t.Height-.26f,half=1.135f,foot=type==Tractor.Brannar?1.918f:type==Tractor.Rovant?1.96f:2.012f;
        uint wall=type==Tractor.Rovant?0x8d8270u:0x5a5956u,low=type==Tractor.Rovant?0x5d4c3cu:0x2b2b2bu,roof=type==Tractor.Rovant?0xa79f90u:0x77756fu;
        felt.Rect(V(0,(floor+top)*.5f,rear),X*(2*half),-Y*(top-floor),wall,-Z);
        felt.Rect(V(0,top,(front+.42f+rear)*.5f),X*(2*half),Z*(rear-front-.42f),roof,-Y);
        felt.Quad(V(-half,top,front+.42f),V(half,top,front+.42f),V(half,top-.42f,front+.12f),V(-half,top-.42f,front+.12f),roof,V(0,-.5f,.8f));
        hard.Rect(V(0,floor,(front+rear)*.5f),X*(2*half),Z*(rear-front),0x1d1d1e,Y);
        for(int i=-1;i<=1;i+=2){
            float x=i*half;
            hard.Quad(V(x,floor,front),V(x,floor,rear),V(x,foot-.02f,rear),V(x,foot-.02f,front),low,-X*i);
            felt.Quad(V(x,foot-.02f,.24f),V(x,foot-.02f,rear),V(x,top,rear),V(x,top,.24f),wall,-X*i);
            felt.Quad(V(x,top-.55f,front+.34f),V(x,top-.55f,.24f),V(x,top,.24f),V(x,top,front+.42f),wall,-X*i);
            hard.Round(V(i*(half-.02f),foot-.05f,(front+.24f)*.5f+.05f),V(.05f,.07f,.24f-front-.1f),.02f,low,3);
            hard.Round(V(i*(half-.05f),1.62f,-.42f),V(.09f,.085f,.62f),.035f,0x3a3a3a,4);
        }
        hard.Round(V(0,1.9f,rear-.06f),V(2*half-.1f,.13f,.1f),.03f,0x4a4a48,3);
        felt.Round(V(0,1.72f,rear-.26f),V(2*half-.12f,.15f,.5f),.05f,0x59606b,4);
        return m;
    }
    /// <summary>Inside of the container behind its doors: walls, plywood floor, cartons on pallets.
    /// Axes of the semitrailer.</summary>
    public static Model Hold(float tail)
    {
        var m=new Model();var wall=m["plain"];var wood=m["plain"];
        float rear=tail-.119f,front=rear-12.15f,low=1.5f,top=3.86f,half=1.13f,mid=(front+rear)*.5f,len=rear-front-.1f;
        const uint grey=0x6c7378;
        wall.Rect(V(0,(low+top)*.5f,front+.06f),X*(2*half),-Y*(top-low),Tint(grey,.8f),Z);
        wall.Rect(V(0,top,mid),X*(2*half),Z*len,Tint(grey,.7f),-Y);
        for(int i=-1;i<=1;i+=2)for(int k=0;k<42;k++){
            float z=front+.12f+(k+.5f)*(len-.1f)/42,w=(len-.1f)/42;bool rib=(k&1)==0;
            wall.Rect(V(i*(half+(rib?.02f:0)),(low+top)*.5f,z),Z*(w*(i<0?-1:1)),-Y*(top-low),Tint(grey,rib?.62f:.86f),-X*i);
        }
        wood.Rect(V(0,low,mid),X*(2*half),Z*len,0x7a6243,Y);
        for(int k=0;k<8;k++)wood.Box(V((k-3.5f)*.29f,low+.002f,mid),V(.006f,.004f,len),0x4d3d29);
        // Two pallets of cartons in the doorway, more would never be seen.
        for(int pallet=0;pallet<2;pallet++)for(int side=-1;side<=1;side+=2){
            var c=V(side*.57f,low,rear-.78f-pallet*1.12f);
            for(int b=-1;b<=1;b++)wood.Box(c+V(b*.42f,.05f,0),V(.12f,.1f,1f),0x8f754f);
            for(int b=0;b<6;b++)wood.Box(c+V(0,.115f,(b-2.5f)*.17f),V(1.08f,.022f,.12f),0xa88b60);
            int high=pallet==0&&side>0?3:4;
            for(int y=0;y<high;y++)for(int x=0;x<2;x++)for(int z=0;z<2;z++){
                float turn=(Hash(y*7+x*3+z*5+pallet*31+side)-.5f)*.05f;
                var p=c+V((x-.5f)*.53f,.36f+y*.47f,(z-.5f)*.5f);var r=RY(turn);uint box=Tint(0xb08d5e,.88f+.2f*Hash(y*17+x*11+z+pallet));
                wall.Round(p,V(.515f,.455f,.485f),.007f,box,1,r);
                wall.Box(p,V(.055f,.4562f,.4862f),Tint(0xc9b48c,1),r);
                wall.Rect(p+r*V(-.13f,.03f,.2432f),r.X*.14f,-r.Y*.1f,0xe9e6dc,r.Z);
                wall.Rect(p+r*V(-.13f,.045f,.2434f),r.X*.11f,-r.Y*.014f,0x2a2a2a,r.Z);
            }
        }
        return m;
    }
    /// <summary>Film-faced plywood on the inside of the front wall, with rubbing rails and bolts. Only seen
    /// once the curtain is torn or the wall has come off.</summary>
    public static Model Backing()
    {
        var m=new Model();const float z=Tarpaulin.Front+.063f;
        for(int k=0;k<4;k++){
            float x=(k-1.5f)*.572f;
            m["oak"].Round(V(x,2.625f,z),V(.568f,2.44f,.018f),.003f,Tint(0x6b665c,.86f+.22f*Hash(k*31+5)),1,default,1.35f);
            m["enclosure"].Box(V(x+.286f,2.625f,z+.006f),V(.005f,2.44f,.010f),0x1b1a19);
            foreach(float y in new[]{1.47f,1.95f,2.62f,3.29f,3.78f})for(int s=-1;s<=1;s+=2)Rivet(m,V(x+s*.235f,y,z+.010f),Z,.011f,0x8d8d88);
        }
        foreach(float y in new[]{1.70f,2.30f,3.05f}){
            m["brushed"].Round(V(0,y,z+.021f),V(2.27f,.095f,.022f),.007f,0x9a9d9c,2);
            for(int k=0;k<12;k++)m["enclosure"].Round(V((k-5.5f)*.186f,y,z+.032f),V(.072f,.024f,.004f),.002f,0x151617,1);
        }
        return m;
    }
    /// <summary>Sliding posts with pockets and the slats between them, behind both curtains.</summary>
    public static Model Racks(float tail)
    {
        var m=new Model();float end=tail-.123f,x=Stakes.X0,high=Stakes.Head-Stakes.Foot;
        for(int s=-1;s<=1;s+=2){
            for(int k=1;k<=Stakes.Posts;k++){
                float z=Stakes.Post(k,end),y=(Stakes.Foot+Stakes.Head)*.5f;
                m["brushed"].Round(V(s*x,y,z),V(.033f,high,.092f),.006f,0x9da1a2,2);
                for(int e=-1;e<=1;e+=2)m["enclosure"].Box(V(s*(x+.0172f),y,z+e*.027f),V(.003f,high-.05f,.013f),0x1c1d1e);
                m["tow_iron"].Round(V(s*x,Stakes.Foot+.05f,z),V(.038f,.13f,.112f),.006f,0x6f706c,2);
                m["tow_iron"].Rod(V(s*(x+.012f),Stakes.Foot+.03f,z-.075f),V(s*(x+.012f),Stakes.Foot+.03f,z+.075f),.009f,0x55564f,9);
                m["enclosure"].Round(V(s*x,Stakes.Head-.03f,z),V(.04f,.06f,.12f),.008f,0x252628,2);
                foreach(float h in Stakes.Heights)for(int e=-1;e<=1;e+=2)
                    m["tow_iron"].Box(V(s*(x-.004f),h-.045f,z+e*.052f),V(.024f,.05f,.036f),0x7c7d78);
            }
            for(int k=0;k<=Stakes.Posts;k++)foreach(float h in Stakes.Heights){
                float a=Stakes.Post(k,end)+.062f,b=Stakes.Post(k+1,end)-.062f;uint wood=Tint(0xc0965f,.84f+.24f*Hash((int)(h*100)+k*17+s*5));
                m["sawn"].Round(V(s*x,h,(a+b)*.5f),V(.019f,.108f,b-a),.003f,wood,1);
            }
        }
        return m;
    }
}
