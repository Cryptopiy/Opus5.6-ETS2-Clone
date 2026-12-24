using Godot;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

public static partial class VehicleArt
{
    // One set of blades is shared by the exterior and cockpit meshes. The inner arm
    // starts at the axle, the rubber lip is 66 mm behind the cowl pivot plane.
    public static Model Scraper(bool cabin)
    {
        Model m=new();
        var cap=m[cabin?"keycap":"poly"];
        var lip=m[cabin?"tpe":"rubber"];
        var metal=m[cabin?"cabmetal":"steel"];
        const uint black=0x141619,graphite=0x222529,bare=0x87837a;
        void Hinge(Vector3 p,float radius=.0061f,float half=.009f)
        {
            metal.Rod(p-Z*half,p+Z*half,radius,0x44484b,16);
            foreach(int k in new[]{1,-1}){
                var n=Z*k;
                metal.Lathe(p+n*half,n,[(0,radius*1.22f),(.001f,radius*1.23f),(.002f,radius*.92f),(.0023f,.0f)],bare,16);
                cap.Disk(p+n*(half+.0024f),n,radius*.427f,0x363739,12);
            }
        }
        cap.Lathe(default,Z,[(-.021f,0),(-.019f,.027f),(-.013f,.031f),(.048f,.031f),(.063f,.044f),(.11f,.044f)],black,28);
        metal.Rod(-Z*.031f,-Z*.017f,.015f,0x626264,6);
        cap.Round(V(-.078f,.012f,-.004f),V(.158f,.038f,.032f),.011f,graphite,5,RZ(-.168f));
        Hinge(V(-.019f,.011f,-.013f),.009f,.019f);
        // Flat spring-steel stamping, four open slots between folded edges.
        Vector3 Radius(float d)=>V(-d,.0137f+.059f*d,-.003f+.023f*d);
        for(int i=0;i<2;i++){
            int side=2*i-1;
            var edge=Y*(side*.0095f);
            metal.Beam(Radius(.115f)+edge,Radius(.308f)+edge,.0052f,.011f,0x393c3f,Z);
            metal.Beam(Radius(.312f)+edge*.576f,Radius(.495f)+edge*.7f,.003f,.012f,0x181a1b,Z);
        }
        for(int k=0;k<=4;k++){
            var p=Radius(.152f+.035f*k);
            metal.Round(p,V(.0117f,.021f,.011f),.0025f,0x34383b,3,RZ(-.059f));
        }
        cap.Round(Radius(.316f),V(.061f,.026f,.018f),.004f,black,4,RZ(-.059f));
        metal.Beam(Radius(.31f),Radius(.518f),.0104f,.008f,0x2d3031,Z);
        metal.Beam(Radius(.144f)+Z*.015f,Radius(.496f)+Z*.014f,.0095f,.007f,0x272929,Z);
        Hinge(Radius(.303f),.005f,.011f);
        // The narrow edge, paired backing strips and floating end caps.
        Vector3 Rubber(float d)=>V(-d,.046f-.005f*d,.0595f+.004f*Cos((d-.04f)*Tau));
        var last=Rubber(.045f);
        for(int j=1;j<=32;j++){
            var p=Rubber(.045f+.958f*j/32);
            lip.Beam(last,p,.011f,.0062f,0x101214,Z);
            lip.Beam(last+Z*.005f,p+Z*.005f,.0047f,.0086f,black,Z);
            cap.Beam(last-Z*.006f,p-Z*.006f,.013f,.007f,0x242628,Z);
            foreach(int k in new[]{-1,1}){
                var q=Y*(.0065f*k)-Z*.0018f;
                metal.Beam(last+q,p+q,.0008f,.003f,0x6a6d6f,Z);
            }
            last=p;
        }
        foreach(float d in new[]{.052f,.997f})
            lip.Round(Rubber(d)-Z*.004f,V(.019f,.0176f,.016f),.004f,0x111312,4);
        // Three independent balances. Pins are shared by the arms and yokes.
        Vector3 Fulcrum(float r)=>Rubber(r)+V(0,.015f,-.031f);
        var middle=V(-.524f,.049f,.016f);
        var capPivot=middle-Z*.004f;
        cap.Round(capPivot,V(.08f,.034f,.036f),.007f,0x1b1d1f,5);
        Hinge(capPivot,.0077f,.020f);
        for(int s=-1;s<=1;s+=2){
            float d=.524f+s*.236f;
            var v=Fulcrum(d);
            var tie=middle.Lerp(v,.551f)+Y*.0118f;
            for(int j=-1;j<=1;j+=2){
                var n=Z*(.0062f*j);
                metal.Beam(middle+n,tie+n,.0088f,.003f,graphite,Z);
                metal.Beam(tie+n,v+n,.0091f,.003f,graphite,Z);
            }
            Hinge(v,.0057f,.0087f);
            foreach(int side in new[]{-1,1}){
                float e=d+side*.117f;
                var shoe=Rubber(e)+V(0,.006f,-.016f);
                var bend=v.Lerp(shoe,.576f)+Y*.0047f;
                cap.Beam(v,bend,.0097f,.011f,graphite,Z);
                cap.Beam(bend,shoe,.0087f,.011f,graphite,Z);
                Hinge(shoe,.004f,.0077f);
                for(int k=-1;k<=1;k+=2){
                    float f=e+k*.0915f;
                    var claw=Rubber(f)-Z*.008f;
                    cap.Beam(shoe,claw,.008f,.009f,0x191b1d,Z);
                    cap.Round(claw,V(.0165f,.018f,.017f),.002f,0x1f2224,3);
                }
            }
        }
        return m;
    }
}
