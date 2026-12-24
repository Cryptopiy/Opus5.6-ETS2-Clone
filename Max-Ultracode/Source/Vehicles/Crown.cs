using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class VehicleArt
{
    static void WorkBow(Model m,Garage g,float h,float z)
    {
        var conduit=m["enclosure"];var alloy=m["alloy"];
        var chrome=m["chrome"];var rubber=m["rubber"];
        bool c=g.Tractor==Tractor.Brannar;
        float y=h+(c?.026f:.006f);
        Vector3 p=V(0,y,z+(c?.653f:.823f));
        if(g.RoofLamps||g.Beacon){
            // Closed stainless light bar tube with cranked rear sections.
            var half=p+X*.816f;
            chrome.Tube([half+Z*.309f-Y*.041f,half+Z*.097f,half+Z*.047f-X*.014f,half+Z*.012f-X*.038f,
                half-X*.097f,p-X*.719f,p-X*.778f+Z*.012f,p-X*.802f+Z*.047f,p-X*.816f+Z*.097f,
                p-X*.816f+Z*.309f-Y*.041f],.034f,0xc0beba,16,true);
            for(int i=-1;i<=1;i+=2){
                var n=i*X;
                var a=p+n*.619f;
                alloy.Round(a-Y*.08f+Z*.017f,V(.113f,.047f,.218f),.009f,0x686865,2,RX(-.204f));
                rubber.Round(a-Y*.11f+Z*.011f,V(.127f,.086f,.222f),.014f,0x20201f,3);
                alloy.Lathe(a,X,[(-.037f,.043f),(-.029f,.049f),(.029f,.049f),(.037f,.043f)],0x91928e,18);
                for(int s=-1;s<=1;s+=2){
                    Vector3 pin=a+Z*(s*.067f)-Y*(s<0?.069f:.041f);
                    alloy.Beam(pin,a+Z*(s*.034f),.071f,.031f,0x878783,X);
                    var bolt=pin+Z*(s*.017f);
                    chrome.Rod(bolt-Y*.011f,bolt+Y*.018f,.0128f,0x9a9896,6);
                }
                var enter=half;
                enter.X*=i;
                var root=enter+Z*.308f-Y*.103f;
                conduit.Round(root,V(.115f,.162f,.141f),.026f,0x333333,3);
                rubber.Tube([root,enter+Z*.11f-Y*.052f,enter-Y*.029f-n*.07f,p+n*.22f-Y*.046f,
                    p-Y*.061f,p+V(0,-.074f,.294f)],.0111f,0x151619,8,true);
                for(int k=0;k<4;k++){
                    var tab=p+n*(.136f+k*.138f);
                    rubber.Rod(tab-X*.007f,tab+X*.007f,.037f,0x191a1b,12,false);
                }
            }
        }
        if(g.Beacon){
            for(int i=-1;i<=1;i+=2){
                var a=p+X*(.808f*i)+Z*.093f;
                rubber.Lathe(a,Y,[(-.161f,.074f),(-.038f,.077f),(-.013f,.064f),(.024f,.108f),
                    (.031f,.113f),(.046f,.109f),(.066f,.094f),(.069f,0)],0x222323,24);
                chrome.Torus(a+Y*.057f,Y,.099f,.005f,0x878581,28,5);
                conduit.Lathe(a,Y,[(.06f,.105f),(.077f,.096f),(.08f,.082f),(.082f,.035f)],0x393937,24);
                alloy.Rod(a+Y*.071f,a+Y*.103f,.032f,0x7d6851,12);
                m["flash"].Ellipsoid(a+Y*.134f,V(.027f,.036f,.027f),0xffb640,16,10);
                m["strobe"].Lathe(a,Y,[(.067f,.09f),(.088f,.094f),(.189f,.079f),(.199f,.072f),(.204f,.06f),(.209f,.024f),(.209f,0)],0xffa810,32);
                for(int k=0;k<3;k++)chrome.Torus(a+Y*(.089f+.0075f*k),Y,.094f-.001f*k,.0013f,0xab844b,28,4);
                Glare.Sprite(m["glare"],a+Y*.142f,Y,.946f,0xff8423,-10);
            }
        }
        if(g.RoofLamps){
            for(int j=0;j<4;j++){
                var bulb=p+V((j-1.5f)*.284f,.171f,-.044f);
                alloy.Beam(bulb-Y*.068f,bulb-Y*.165f+Z*.047f,.041f,.062f,0x5f5c55,X);
                rubber.Tube([bulb+Z*.083f,bulb+Z*.127f-Y*.053f,bulb+Z*.117f-Y*.154f,bulb+Z*.048f-Y*.211f],.009f,0x242323,7);
                conduit.Lathe(bulb,Z,[(-.072f,.12f),(-.053f,.128f),(-.004f,.129f),
                    (.019f,.125f),(.055f,.093f),(.074f,.052f),(.08f,.022f),(.08f,0)],0x242424,32);
                chrome.Torus(bulb-Z*.071f,Z,.117f,.0053f,0x8e8d8a,32,5);
                Projector(m,bulb-Z*.054f,Basis.Identity,.118f,true,true);
                Glare.Sprite(m["glare"],bulb-Z*.092f,-Z,.886f,0xffecc4,-11);
            }
        }
    }

    static void Horizon(Model m,Garage g,float h,float z)
    {
        bool a=g.Tractor==Tractor.Veldra,b=g.Tractor==Tractor.Rovant,c=g.Tractor==Tractor.Brannar;
        var body=m["coach"];var iron=m["tow_iron"];var alloy=m["alloy"];
        var trim=m["enclosure"];var dark=m["black"];var seal=m["rubber"];
        // Radio aerial with turned spring and grommet.
        var radio=V(-.736f,h-.019f,z+(c?.77f:.873f));
        seal.Lathe(radio,Y,[(-.079f,.061f),(.012f,.056f),(.026f,.047f),(.028f,.033f),
            (.041f,.029f),(.061f,.019f),(.063f,.004f)],0x242526,18);
        var axis=V(.018f,.939f,.267f).Normalized();
        var wire=radio+Y*.052f;
        trim.Rod(wire,wire+axis*.467f,.0057f,0x141619,8,true,.0036f);
        trim.Rod(wire+axis*.465f,wire+axis*.493f,.0062f,0x141619,8);
        var coil=new Vector3[64];
        for(int j=0;j<coil.Length;j++){
            float v=j/63f;
            float theta=Tau*v*6;
            coil[j]=wire+axis*(v*.095f)+X*(Cos(theta)*.012f)+Z*(Sin(theta)*.012f);
        }
        alloy.Tube(coil,.0032f,0x444442,6);
        for(int i=-1;i<=1;i+=2){
            float d=c?.714f:.882f;
            var rail=V(d*i,h-.017f,.384f);
            body.Round(rail,V(.089f,.056f,1.303f),.022f,White,3);
            var seam=rail+X*(.041f*i)+Y*.016f;
            seal.Beam(seam-Z*.616f,seam+Z*.604f,.0054f,.004f,0x1d1d1c,X);
            if(c){
                for(int j=0;j<2;j++){
                    var crease=V((.237f+j*.244f)*i,h-.004f,.487f);
                    body.Round(crease,V(.052f,.033f,1.014f),.015f,White,2);
                }
            }
        }
        // Lid, water drain, hinges and two-stage lip. Veldra has a forward scoop.
        var cap=V(0,h+.006f,a?-.19f:b?-.077f:.12f);
        seal.Round(cap-Y*.017f,V(a?1.074f:.993f,.074f,.717f),.031f,0x121314,3);
        trim.Round(cap+Y*.021f,V(a?1.026f:.964f,.053f,.682f),.023f,0x262727,3);
        m["window"].Round(cap+Y*.045f,V(.936f,.034f,.664f),.016f,0x33404a,3);
        foreach(int sx in new[]{-1,1}){
            foreach(int sz in new[]{-1,1}){
                Vector3 fast=cap+V(sx*.408f,.059f,sz*.274f);
                seal.Rod(fast,fast+Y*.013f,.033f,0x151617,14);
                alloy.Rod(fast+Y*.012f,fast+Y*.019f,.015f,0x676863,7);
            }
            if(a)iron.Beam(cap+V(sx*.418f,0,-.262f),cap+V(sx*.425f,.121f,-.255f),.037f,.031f,0x60615e,X);
        }
        if(a){
            Loft(body,[new(h+.046f,.529f,-.574f,.213f,.098f,.034f),
                new(h+.084f,.536f,-.541f,.129f,.095f,.028f),
                new(h+.129f,.501f,-.478f,.028f,.112f,.037f),
                new(h+.143f,.472f,-.398f,-.054f,.137f,.042f)],White,8);
            trim.Round(V(0,h+.031f,-.538f),V(.948f,.064f,.077f),.029f,0x1a1b1b,3);
            m["grille"].Rect(V(0,h+.037f,-.579f),X*.886f,Y*.049f,0x383937,-Z);
        }else if(!c){
            var fan=V(0,h+.032f,.523f);
            body.Round(fan,V(.92f,.127f,.519f),.05f,White,3);
            dark.Rod(fan+Y*.084f,fan+Y*.094f,.193f,0x171719,32);
            for(int j=0;j<17;j++){
                float angle=Tau*j/17;
                var dir=X*Sin(angle)+Z*Cos(angle);
                var p0=fan+Y*.096f+dir*.049f;
                trim.Beam(p0,fan+Y*.096f+dir.Rotated(Y,.275f)*.181f,.056f,.007f,0x353637,Y);
            }
            for(int j=0;j<7;j++)iron.Torus(fan+Y*.105f,Y,.037f+j*.026f,.0043f,0x454441,28,5);
            iron.Rod(fan+Y*.101f,fan+Y*.109f,.031f,0x5c5b57,16);
            for(int j=0;j<6;j++){
                float angle=j*PI/3;
                var tip=fan+V(.213f*Sin(angle),.108f,.213f*Cos(angle));
                trim.Rod(fan+Y*.106f,tip,.0041f,0x3c3b38,6,false);
                alloy.Rod(tip-Y*.015f,tip+Y*.007f,.0093f,0x666564,7);
            }
        }
        if(!c){
            // A hollow air deflector on two slotted adjusters. The rear remains open.
            float high=h+(a?.146f:.194f);
            for(int i=-1;i<=1;i+=2){
                var p0=V(i*.766f,h,.592f);
                var p1=V(i*.792f,high-.018f,1.176f);
                seal.Box(p0-Y*.02f,V(.119f,.079f,.38f),0x21211e);
                iron.Beam(p0,p1,.07f,.033f,0x555550,X);
                alloy.Beam(p1,p0+Z*.164f,.043f,.018f,0xb4b5b1,X);
                alloy.Rod(p0-X*.052f,p0+X*.052f,.015f,0x65645f,8);
                alloy.Rod(p1-X*.041f,p1+X*.041f,.015f,0x878884,8);
                body.Beam(p1+X*.229f*i,p0+X*.23f*i-Z*.091f,.1f,.098f,White,X);
            }
            HoodWing(m,high,a);
        }else{
            // The high intake pipe is particular to the twin-drive version.
            var mount=V(1.055f,h+.034f,.844f);
            trim.Rod(mount-Y*1.117f,mount+Y*.069f,.101f,0x222325,25);
            for(int j=0;j<8;j++){
                var k=mount-Y*(j*.041f+.038f);
                seal.Torus(k,Y,.101f,.008f,0x343434,20,6);
            }
            var crown=mount+Y*.091f;
            trim.Round(crown,V(.318f,.219f,.416f),.059f,0x252627,4);
            var intake=crown-Z*.178f;
            dark.Round(intake,V(.287f,.154f,.077f),.031f,0x121314,3);
            m["grille"].Rect(intake-Z*.0391f,X*.244f,Y*.114f,0x3a3939,-Z);
            for(int j=-1;j<=1;j++){
                var k=intake+Y*(j*.032f)-Z*.045f;
                trim.Beam(k-X*.127f,k+X*.127f,.008f,.018f,0x3f3d3a,Z);
            }
            for(int j=0;j<3;j++){
                var k=mount-Y*(j*.333f+.32f);
                alloy.Rod(k,k+Y*.036f,.105f,0x6a6b69,20,false);
            }
        }
    }

    static void HoodWing(Model m,float high,bool a)
    {
        var skin=m["coach"];var inner=m["enclosure"];
        Vector3 Pos(float x,float t,float down)
        {
            float edge=S(.844f,1,Abs(x));
            float crown=1-x*x;
            float y=high+.037f*crown-(1-t)*(1-t)*(a?.096f:.148f)-.061f*edge;
            float z=Lerp(a?.315f:.68f,1.31f,t)+x*x*.056f;
            return V(x*(1.106f-.031f*t),y-down*(.039f+.09f*edge),z);
        }
        const int strips=28,steps=9;
        for(int i=0;i<strips;i++){
            float l=2f*i/strips-1,r=2f*(i+1)/strips-1;
            for(int j=0;j<steps;j++){
                float s=j/(float)steps,t=(j+1)/(float)steps;
                Vector3 p=Pos(l,s,0),q=Pos(r,s,0),v=Pos(r,t,0),w=Pos(l,t,0);
                Vector3 u=Pos(l,s,1),b=Pos(r,s,1),c=Pos(r,t,1),d=Pos(l,t,1);
                skin.Quad(p,q,v,w,White,Y);
                inner.Quad(u,b,c,d,0x444442,-Y);
                if(i==0)skin.Quad(p,w,d,u,White,-X);
                if(i==strips-1)skin.Quad(q,b,c,v,White,X);
                if(j==0)skin.Quad(p,q,b,u,White,-Z);
                if(j==steps-1)skin.Quad(w,v,c,d,White,Z);
            }
        }
    }

    static void Visor(Model m,float y,float z,Tractor type)
    {
        bool a=type==Tractor.Veldra,b=type==Tractor.Rovant,c=type==Tractor.Brannar;
        var chrome=m["chrome"];var trim=m["enclosure"];var dark=m["black"];
        if(!c){
            Blade(trim,y-.056f,y+.077f,.594f,.692f,z-.21f,.061f,0x27292a,.005f,.017f,.13f);
            Blade(m["ribs"],y-.046f,y+.071f,.559f,.636f,z-.218f,.059f,0x343536,.005f,.015f,.075f);
            for(int j=-1;j<=1;j+=2){
                for(int k=0;k<2;k++){
                    var pin=V(j*(.527f+k*.04f),y-.01f+.049f*k,z-.193f+.007f*k);
                    dark.Rod(pin+Z*.022f,pin-Z*.003f,.011f,0x171719,10);
                    m["alloy"].Disk(pin-Z*.0036f,-Z,.0068f,0x878683,6);
                }
            }
        }
        for(int i=-1;i<=1;i+=2){
            var rot=RY(-i*.174f);
            var p=V(i*.887f,y+.02f,z-.139f);
            var brow=new Die(p,rot.X*i,Y,-rot.Z);
            Vector2[] cut=[new(-.218f,-.041f),new(.167f,-.037f),new(.21f,.039f),
                new(-.181f,.038f)];
            brow.Roll(trim,cut,0x212324,[(-.018f,-.078f,.032f),(-.012f,.02f,.028f),
                (-.002f,.031f,.022f),(.01f,.03f,.012f),(.014f,.021f,.01f)]);
            brow.Fill(dark,cut,.009f,.019f,.013f,0x121314);
            Vector2[] led=[new(-.179f,-.017f),new(.136f,-.015f),new(.175f,.018f),new(-.148f,.014f)];
            brow.Stop(m["drl"],led,0,.027f,.009f,.009f,0xeaf0ed);
            if(a)chrome.Tube([V(0,y-.049f,z-.214f),V(i*.568f,y-.049f,z-.199f),
                p+rot.X*i*-.198f+Z*-.03f,p+rot.X*i*.164f+Z*-.034f],.0058f,0xbfbfb9,8);
            var on=V(i*1.189f,y+.269f,.531f);
            if(!c){
                var louvers=new Die(on,Z,Y,X*i);
                var grille=Die.Rectangle(-.308f,-.123f,.309f,.123f);
                louvers.Roll(m["coach"],grille,White,[(-.033f,-.051f,.071f),(-.019f,.036f,.051f),
                    (-.002f,.043f,.037f),(.009f,.033f,.027f)]);
                louvers.Stop(dark,grille,.002f,.037f,.034f,.046f,0x101212);
                for(int k=0;k<6;k++){
                    var l=louvers.At(0,-.093f+.0369f*k,.043f);
                    trim.Round(l,V(.026f,.015f,.574f),.006f,0x3e3a37,2,RZ(i*-.404f));
                }
            }
        }
    }
}
