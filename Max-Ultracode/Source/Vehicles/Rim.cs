using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public sealed partial class RunningGear
{
    const float Inner=.174f,Outer=.257f;
    static Vector3 Out(float a)=>V(0,Cos(a),Sin(a));

    // Forge the annulus as equal angular sectors. Each sector bridges a rounded
    // slot to the two circular boundaries; the back face follows the same cut.
    // The rays through a slot see the disc/caliper (no black discs or decals).
    static void PressWheel(Surface skin,Axle type,Hub trim,float plane,float rise,float thickness,
                           uint tint,int sectors,int steps,int level)
    {
        float sweep=PI/sectors;
        int n=steps*4;
        float slope=rise/(Outer-Inner);
        float offset=type==Axle.Power?-.009f:type==Axle.Semi?.004f:.008f;
        float kind=type==Axle.Semi?.86f:trim==Hub.Graphite?.943f:1;
        float w=kind*(sectors==6?.054f:sectors==8?.043f:.037f);
        float h=kind*(type==Axle.Semi?.023f:.025f);
        float round=sectors>=10?.793f:.677f;
        float mid=(Inner+Outer)*.5f;
        float At(float r)=>plane+(r-Inner)*slope;
        float Cap(float x)=>CopySign(Pow(Abs(x),round),x);
        for(int j=0;j<sectors;j++){
            float a0=(2*j+1)*sweep;
            // Each loop describes a chamfer where even a dirty rim catches sky.
            int start=skin.Count;
            int loops=level==0?8:4;
            int[] coarse=[0,2,5,7];
            for(int q=0;q<loops;q++){
                int k=level==0?q:coarse[q];
                bool border=k==0||k==7;
                float inset=k==1||k==6?.0043f:k==2||k==5?.00136f:0;
                float shift=k switch{2=>-.0009f,3=>-.0034f,4=>-thickness+.0034f,5=>-thickness+.0009f,
                    6 or 7=>-thickness,_=>0};
                float well=k==0||k==7||k==1||k==6?0:k==2||k==5?.459f:.966f;
                for(int l=0;l<n;l++){
                    int edge=l/steps;
                    float t=(l%steps)*2f/steps-1;
                    float x=edge==0?1:edge==1?-t:edge==2?-1:t;
                    float y=edge==0?t:edge==1?1:edge==2?-t:-1;
                    var dir=new Vector2(x,y).Normalized();
                    float dx=Cap(dir.X),dy=Cap(dir.Y);
                    float r=mid+(border?x*(Outer-Inner)*.5f:dx*(h+inset)+offset*dy*dy*.29f);
                    float a=a0+(border?y*sweep:(w+inset)*dy/mid);
                    Vector3 radial=Out(a),around=X.Cross(radial);
                    var p=X*(At(r)+shift)+radial*r;
                    var normal=(X-radial*slope).Normalized()*(k<=3?1:-1);
                    var through=(-radial*(dir.X/h)-around*(dir.Y/w)).Normalized();
                    float light=k==3||k==4?.52f:k>=5?.673f:k==2?1.071f:1;
                    int at=skin.Vert(p,normal.Lerp(through,well).Normalized(),new(r,a),Tint(tint,light));
                    if(l>0&&q>0)skin.SmartGrid(at-n-1,at-n,at,at-1);
                }
                if(q>0){
                    int b=start+q*n,c=b+n-1;
                    skin.SmartGrid(c-n,b-n,b,c);
                }
            }
        }
    }

    static void Barrel(Model art,Axle type,Hub trim,int lod,float face,float lip,uint color)
    {
        bool deep=type!=Axle.Steering;
        bool tandem=type==Axle.Power;
        int vents=type==Axle.Semi?6:trim==Hub.Graphite?8:10;
        int steps=lod==0?(vents==6?14:10):lod==1?(vents==6?9:6):5;
        int segments=steps*vents;
        float slope=deep?(tandem?.044f:.037f):-.054f;
        float rim=face+slope;
        float thickness=trim==Hub.Alloy?.017f:.013f;
        float seam=Min(rim-.024f,lip-.046f);
        float far=tandem?-.337f-lip:-lip;
        var metal=art["finish"];
        PressWheel(metal,type,trim,face,slope,thickness,color,vents,steps,lod);
        // Rolled, polished lip. Travel outward along the bead seat, then continue
        // down the wall of the dish. Its mating edge lies on the outer slot circle.
        metal.Lathe(default,X,[(seam,.288f),(lip-.032f,.29f),(lip-.02f,.296f),
            (lip-.013f,.306f),(lip-.007f,.309f),(lip,.307f),(lip+.003f,.301f),
            (lip,.296f),(lip-.008f,.291f),(lip-.014f,.284f),
            (lip-.026f,.281f),(rim+(lip-rim)*.268f,.274f),(rim+(deep?.015f:-.003f),.267f),
            (rim,Outer)],color,segments);
        metal.Lathe(default,X,[(rim-thickness,Outer),(rim-thickness+.007f,.266f),
            (rim-.029f,.272f),(rim-.061f,.282f),(far+.023f,.283f),(far+.012f,.291f),
            (far+.005f,.297f),(far-.004f,.297f),(far-.006f,.303f),(far,.307f),
            (far+.014f,.303f),(far+.024f,.291f),(seam,.288f)],Tint(color,.789f),segments);
        metal.Lathe(default,X,[(face,Inner),(face+.002f,.169f),(face+.0025f,.161f),
            (face,.158f),(face,.109f),(face-.004f,.105f),(face-.027f,.103f),
            (face-thickness,.137f),(face-thickness,Inner)],color,segments);
        if(tandem){
            var band=art["ferrous"];var inner=art["pot"];
            // Joined steel rear wheel pair with a real inside recess and lip.
            inner.Lathe(default,X,[(-.337f+lip-.038f,.28f),(-.337f+lip-.019f,.298f),
                (-.337f+lip-.009f,.304f),(-.337f+lip,.299f),(-.337f+lip+.019f,.28f)],
                Tint(color,.727f),48);
            band.Lathe(default,X,[(-lip-.036f,.277f),(-lip-.015f,.304f),
                (-lip,.302f),(-lip+.014f,.279f)],Tint(color,.678f),48);
        }
        if(lod==0){
            art["shine"].Torus(X*(lip+.0029f),X,.303f,.00185f,Tint(color,1.176f),segments,6);
            art["pot"].Torus(X*(lip-.0097f),X,.288f,.002f,Tint(color,.719f),segments,5);
            metal.Torus(X*(face+.0013f),X,.165f,.0027f,color,segments,6);
            // Valve core, washer and ribbed insulating cap.
            var outwards=Out((vents==6?8.23f:vents-.16f)*PI/vents);
            var pos=outwards*.268f+X*(tandem?-.03f:deep?.043f:lip-.049f);
            var end=pos+X*(tandem?.135f:deep?.074f:.059f)-outwards*.018f;
            var pipe=art["ferrous"];
            pipe.Tube([pos+outwards*.023f-X*.01f,pos,pos+X*.014f-outwards*.013f,
                pos+X*.026f-outwards*.018f,end],.0058f,0x676863,10);
            pipe.Rod(pos+outwards*.019f-X*.006f,pos-outwards*.002f,.0104f,0x4d4641,9);
            art["shine"].Rod(end-X*.014f,end,.0069f,0xa69578,8);
            art["pot"].Rod(end-X*.003f,end+X*.009f,.0074f,0x292a2b,12);
        }
    }

    static void Fasteners(Model art,Axle type,Hub trim,float face,int lod,uint color)
    {
        bool drive=type==Axle.Power;
        bool steer=type==Axle.Steering;
        var bright=art["shine"];var metal=art["finish"];
        var hub=art["ferrous"];var dark=art["pot"];
        float cap=face+(steer?.037f:drive?.191f:.139f);
        int circle=lod==0?56:32;
        // Cast flange with exposed inner shoulders and an axle end cap.
        float step=steer?.014f:drive?.069f:.047f;
        uint tint=drive?0x67665eu:0x757675u;
        hub.Lathe(default,X,[(face-.016f,.105f),(face+.004f,.108f),(face+.01f,.108f),
            (face+step,.101f),(cap-.021f,.097f),(cap-.014f,.093f),
            (cap-.004f,.084f),(cap,.078f),(cap,.008f)],tint,circle);
        dark.Rod(X*(face+.001f),X*(face+.007f),.116f,0x353330,circle,false);
        hub.Disk(X*(face+.0075f),X,.116f,0x575955,circle,.091f);
        if(steer){
            metal.Lathe(default,X,[(face+.009f,.109f),(face+.014f,.112f),
                (face+.021f,.111f),(cap-.003f,.107f),(cap+.006f,.103f),
                (cap+.007f,.092f),(cap+.006f,.089f),(cap+.012f,.085f),
                (cap+.013f,.059f),(cap+.015f,.0001f)],color,circle);
            bright.Torus(X*(cap+.007f),X,.102f,.0016f,0xbbbab4,circle,5);
        }else{
            float flange=cap-.049f;
            dark.Rod(X*(flange-.021f),X*(flange+.003f),.112f,0x353639,circle);
            hub.Lathe(default,X,[(flange-.02f,.106f),(flange-.019f,.114f),(flange-.01f,.116f),
                (flange+.003f,.114f),(flange+.009f,.109f),(flange+.009f,.085f),
                (flange+.016f,.081f),(flange+.028f,.076f),(cap+.003f,.076f),(cap+.006f,.072f),
                (cap+.006f,.064f),(cap+.003f,.059f),(cap+.005f,.001f)],0x676966,circle);
            for(int j=0;j<10;j++){
                var d=Out(Tau*j/10+PI/10);
                var bolt=d*.097f+X*(flange+.009f);
                hub.Rod(bolt,bolt+X*.012f,.0112f,0x88857c,6);
                if(lod==0)dark.Rod(bolt-X*.002f,bolt+X*.002f,.0136f,0x302a23,11);
                if(drive&&lod==0){
                    var rib=d*.098f+X*(face+.026f);
                    hub.Beam(rib,rib+X*.094f,.031f,.019f,0x595b56,d);
                }
            }
        }
        // Ten lug seats and bevelled hexagons on a 285.75 mm pitch circle.
        for(int i=0;i<10;i++){
            Vector3 n=Out(i*Tau/10f);
            var p=n*.142875f+X*face;
            float a=Sin(4.625f*i+1.23f)*.414f;
            float length=steer?.037f:drive?.045f:.039f;
            var steel=trim==Hub.Graphite?hub:bright;
            uint bolt=drive?0x8e8a7cu:0xa9aaa5u;
            int samples=lod==0?18:12;
            dark.Rod(p-X*.001f,p+X*.002f,.0251f,0x373534,samples);
            hub.Lathe(p,X,[(.001f,.024f),(.003f,.025f),(.008f,.025f),(.0095f,.0235f),
                (.0095f,.013f)],0x736d63,samples,false);
            steel.Lathe(p,X,[(.009f,.0181f),(.011f,.0205f),(.028f,.0205f),
                (.032f,.0176f),(.032f,.0123f)],bolt,6,false,a);
            hub.Rod(p+X*.031f,p+X*length,.0125f,0x77736a,samples);
            steel.Disk(p+X*(length+.0003f),X,.011f,0xa9a59c,samples,.0087f);
            if(lod==0){
                int rounds=drive?4:2;
                for(int j=0;j<rounds;j++){
                    var pin=p+X*(length-.0023f-.0021f*j);
                    dark.Rod(pin,pin+X*.00089f,.01274f,0x393631,16,false);
                }
                steel.Torus(p+X*.0085f,X,.0235f,.0008f,0xacaca4,15,4);
            }
        }
    }
}
