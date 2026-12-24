using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    static void WalkRail(Model m,Vector3 start,Vector3 end,float h,int n)
    {
        var metal=m["galva"];
        for(int j=0;j<=n;j++){
            var post=start.Lerp(end,(float)j/n);
            metal.Rod(post,post+Y*h,.023f,0x737979,6,false);
            var col=Tint(0x858481,.781f+.22f*Hash(j));
            metal.Rod(post,post+Y*.099f,.043f,col,7,false);
        }
        foreach(float level in new[]{.41f,.716f,1f})
            metal.Rod(start+Y*(level*h),end+Y*(level*h),level<1?.017f:.029f,0x8e9292,7,false);
    }

    static void Steps(Model m,Vector3 a,Vector3 b,Vector3 side,Vector3 outwards,bool safety,uint rgb)
    {
        var zinc=m["galva"];
        Vector3 u=(b-a).Normalized();
        float rise=a.DistanceTo(b);
        int n=(int)(rise/.308f);
        var axis=new Basis(side,u,side.Cross(u));
        foreach(int k in new[]{-1,1}){
            var foot=a+side*(.274f*k);
            zinc.Box(foot+u*(rise*.5f),V(.032f,rise,.068f),rgb,axis);
            for(float y=.49f;y<rise-.218f;y+=1.918f){
                var clip=foot+y*u;
                zinc.Box(clip-outwards*.107f,V(.049f,.059f,.237f),0x6a6a64,axis);
                zinc.Box(clip-outwards*.214f,V(.102f,.254f,.041f),0x69665d,axis);
            }
        }
        for(int j=0;j<=n;j++){
            var point=a.Lerp(b,(float)j/n);
            zinc.Rod(point-side*.287f,point+side*.287f,.016f,rgb,7,false);
        }
        if(!safety||n<12)return;
        // The fall cage starts above head height, open toward the ladder.
        for(int k=0;k<=6;k++){
            float phase=(k+.5f)*PI/7;
            var arm=.422f*Cos(phase)*side+(.18f+.417f*Sin(phase))*outwards;
            zinc.Rod(a+u*2.39f+arm,b+arm,.011f,0x878686,5,false);
        }
        int count=(int)((rise-2.39f)/.98f)+1;
        Span<Vector3> loop=stackalloc Vector3[13];
        for(int k=0;k<=count;k++){
            Vector3 at=(a+u*2.39f).Lerp(b,(float)k/count);
            for(int j=0;j<=12;j++){
                float angle=-.482f+j*(PI+.964f)/12;
                loop[j]=at+.422f*Cos(angle)*side+(.18f+.417f*Sin(angle))*outwards;
            }
            zinc.Tube(loop,.016f,0x898c8b,5);
            zinc.Rod(at+side*.273f,loop[0],.016f,0x646565,5,false);
            zinc.Rod(at-side*.273f,loop[12],.016f,0x646565,5,false);
        }
    }

    static void Appliance(Piece p,Vector3 at,Basis axis,float width=.612f)
    {
        var metal=p.Near["galva"];
        var trim=p.Close["iron"];
        var z=axis.Z;
        metal.Round(at,V(width,.849f,.277f),.027f,0xa9aaa6,1,axis);
        trim.Box(at+z*.138f,V(width-.022f,.801f,.027f),0x656361,axis);
        metal.Box(at+z*.156f,V(width-.037f,.783f,.017f),0xaba9a4,axis);
        var latch=at+z*.181f+axis.X*(width*.316f);
        trim.Rod(latch-z*.018f,latch+z*.021f,.031f,0x414341,9);
        trim.Box(latch+z*.035f-Y*.043f,V(.028f,.144f,.029f),0x424341,axis);
        var warn=at+z*.17f+Y*.124f;
        p.Close["plain"].Plate([warn+Y*.082f,warn-axis.X*.079f-Y*.052f,warn+axis.X*.079f-Y*.052f],z*.002f,0xe9a824);
        trim.Rod(warn+Y*.029f+z*.005f,warn-Y*.021f+z*.005f,.008f,0x4a3011,5,false);
        foreach(int k in new[]{-1,1}){
            trim.Box(at+z*.14f-axis.X*(width*.41f)+Y*(k*.302f),V(.019f,.072f,.056f),0x595751,axis);
            var start=at-Y*.407f+axis.X*(k*.116f);
            metal.Rod(start,start-Y*.096f,.041f,0x676863,10);
            trim.Tube([start,start-Y*.176f,start-Y*.25f-z*.037f,start-Y*.266f-z*.17f],.024f,0x3e3a32,7);
        }
    }

    static void AccessLadder(Piece p,int station,Vector3 c,Basis frame,int sign)
    {
        var metal=p.Near["galva"];var iron=p.Close["iron"];
        // Upper shafts incline by the same 6.8 metres as the poured section.
        var slope=Y-frame.X*(6.8f*sign/83.3f);
        var along=slope.Normalized();
        var outwards=(frame.X*sign+Y*(6.8f/83.3f)).Normalized();
        Vector3 From(float level)=>c+slope*level;
        foreach(int face in new[]{-1,1}){
            Vector3 panel=From(2.649f)+frame.Z*(2.047f*face)+frame.X*(.789f*sign);
            Appliance(p,panel,frame*(face<0?RY(PI):Basis.Identity),.486f);
            for(int j=0;j<3;j++){
                var foot=c+frame.Z*(1.949f*face)+frame.X*(sign*(.62f-j*.116f));
                var end=foot+slope*(12.419f-j*.036f);
                metal.Rod(foot,end,.023f,0x727674,7,false);
                if(j==0)metal.Rod(end,end+frame.X*(sign*.76f),.036f,0x797b76,7,false);
                for(float h=1.416f;h<12;h+=1.27f)
                    iron.Box(foot+slope*h,V(.111f,.032f,.143f),0x535550,frame);
            }
            if(sign==face){
                var a=c+frame.Z*(2.099f*face)-frame.X*(.538f*sign);
                Steps(p.Near,a+slope*1.95f,a+slope*13.336f,outwards*sign,frame.Z*face,false,0x9a9e9c);
                var platform=From(12.358f)+frame.Z*(2.524f*face);
                metal.Box(platform,V(2.247f,.128f,1.321f),0x6a6e68,frame);
                var side=frame.Z*(face*.612f);var across=frame.X*1.087f;
                WalkRail(p.Near,platform+side-across,platform+side+across,1.09f,2);
                for(int k=-1;k<=1;k+=2){
                    WalkRail(p.Near,platform-across*k-side,platform-across*k+side,1.09f,1);
                    var ankle=platform+across*(k*.817f);
                    metal.Beam(ankle-side-Y*1.041f,ankle+side,.087f,.081f,0x70716e,frame.X);
                }
                Appliance(p,platform+Y*.742f-side*.66f+frame.X*(.597f*sign),
                    frame*(face<0?RY(PI):Basis.Identity),.544f);
            }
        }
        var axis=frame.Z*(-sign);
        if(sign>0){
            float bottom=2.387f;
            for(int j=0;j<5;j++){
                float upper=j==4?83.49f:bottom+16.29f;
                var a=From(bottom)+outwards*1.548f+axis*.31f;
                var b=From(upper)+outwards*1.548f+axis*.31f;
                Steps(p.Close,a,b,axis,outwards,true,0xa2a39f);
                if(j<4){
                    var deck=From(upper-.08f)+outwards*1.895f;
                    metal.Box(deck,V(1.307f,.087f,1.776f),0x787874,frame);
                    for(int t=-1;t<=1;t+=2)
                        WalkRail(p.Close,deck+axis*(.818f*t)-frame.X*.533f,deck+axis*(.818f*t)+frame.X*.592f,1.116f,1);
                    WalkRail(p.Close,deck-axis*.818f+frame.X*.592f,deck+axis*.818f+frame.X*.592f,1.116f,2);
                }
                bottom=upper+.068f;
            }
        }else{
            metal.Rod(c+outwards*1.456f,From(83.388f)+outwards*1.456f,.058f,0x696969,8,false);
            for(float h=1;h<83;h+=2.66f)
                metal.Box(From(h)+outwards*1.404f,V(.265f,.055f,.19f),0x707570,frame);
        }
    }

    static void TideMark(Piece p,int station,Basis frame,Vector3 c)
    {
        var hardware=p.Near["iron"];
        var zinc=p.Near["galva"];var stops=p.Near["bearing_pad"];
        var trim=p.Close["iron"];
        for(int k=-1;k<=1;k+=2){
            var outer=c+frame.Z*(6.882f*k);
            for(int j=-1;j<=1;j++){
                var face=outer+frame.X*(j*8.46f)+Y*.348f;
                stops.Round(face,V(.755f,2.426f,.446f),.074f,0x353639,1,frame);
                for(int sign=-1;sign<=1;sign+=2){
                    var strut=face-frame.Z*(.119f*k)+frame.X*(sign*.384f);
                    hardware.Box(strut,V(.125f,2.578f,.226f),0x6b5c45,frame);
                    for(int i=0;i<5;i++){
                        var bolt=strut+Y*(-.321f+i*.361f);
                        trim.Rod(bolt,bolt+frame.Z*(.159f*k),.044f,0x897253,6);
                    }
                }
            }
            Steps(p.Near,outer-Y*.68f+frame.X*(6.98f*k)+frame.Z*(k*.219f),
                outer+Y*2.731f+frame.X*(6.83f*k)-frame.Z*(k*.071f),frame.X,frame.Z*k,false,0xe29d22);
            var wall=c+frame.X*(8.18f*k)+Y*2.324f;
            var corner=wall+frame.X*(3.974f*k);
            var high=corner+Y*2.172f;
            zinc.Box(outer+frame.X*(6.83f*k)-frame.Z*(.295f*k)+Y*1.859f,V(1.231f,.117f,.922f),0x777368,frame);
            WalkRail(p.Near,corner-Y*.518f-frame.Z*3.911f,corner-Y*.518f+frame.Z*3.911f,.989f,6);
            for(int j=-1;j<=1;j+=2){
                var edge=corner+frame.Z*(3.911f*j)-Y*.518f;
                WalkRail(p.Near,edge,edge-frame.X*(2.686f*k)+frame.Z*(2.308f*j),.989f,3);
                var fender=corner-Y*1.936f+frame.X*(.638f*k)+frame.Z*(j*2.758f);
                stops.Round(fender,V(.491f,2.514f,.869f),.11f,0x202428,2,frame);
                hardware.Box(fender-frame.X*(.116f*k),V(.194f,2.619f,1.035f),0x605347,frame);
            }
            var ladder=wall+frame.X*(2.544f*k);
            Steps(p.Close,ladder-Y*.362f,ladder+Y*6.919f-frame.X*(.573f*k),frame.Z,frame.X*k,true,0xc58229);
            var landing=ladder+Y*6.417f;
            zinc.Box(landing,V(1.393f,.146f,2.989f),0x646560,frame);
            WalkRail(p.Close,landing+frame.X*(.631f*k)-frame.Z*1.421f,landing+frame.X*(.631f*k)+frame.Z*1.421f,1.052f,3);
            for(int j=-1;j<=1;j+=2){
                var pin=landing+frame.Z*(1.412f*j);
                WalkRail(p.Close,pin-frame.X*.631f,pin+frame.X*.631f,1.052f,1);
                zinc.Beam(pin-frame.X*(.638f*k)-Y*1.021f,pin+frame.X*(.63f*k),.069f,.08f,0x756e5f,frame.Z);
            }
        }
    }

    static void Apex(Piece p,Basis frame,Vector3 at)
    {
        var plate=p.Built["slipform"];
        plate.Round(at,V(5.782f,.342f,3.994f),.085f,0xd4cdc0,2,frame);
        var deck=p.Near["galva"];
        var rim=p.Near["iron"];
        var metal=p.Close["galva"];
        var centre=at+Y*.329f;
        deck.Round(centre,V(5.635f,.134f,3.837f),.036f,0x818380,1,frame);
        for(int i=-1;i<=1;i+=2){
            Vector3 x=frame.X*(i*2.749f),z=frame.Z*(i*1.837f);
            WalkRail(p.Near,centre+x-z,centre-x-z,1.146f,5);
            if(i<0)WalkRail(p.Near,centre+x-z,centre+x+z,1.146f,4);
            else {
                WalkRail(p.Near,centre+x-z,centre+x-frame.Z*.846f,1.146f,1);
                WalkRail(p.Near,centre+x+z,centre+x+frame.Z*.181f,1.146f,2);
            }
            for(int row=0;row<5;row++)
                rim.Box(at+Y*.227f+frame.X*(row*.618f*i),V(.137f,.174f,3.417f),0x646869,frame);
            var upright=centre+frame.X*(i*1.881f)-frame.Z*(.734f*i);
            var beacon=upright+Y*1.443f;
            deck.Lathe(upright,Y,[(0,.207f),(.114f,.207f),(.125f,.087f),(1.291f,.087f),(1.302f,.192f),(1.362f,.192f)],0x767a7b,14,false);
            p.Built["red"].Lathe(beacon,Y,[(-.09f,.164f),(.129f,.164f),(.211f,.13f),(.238f,.018f)],0xff3519,18);
            rim.Rod(beacon+Y*.208f,beacon+Y*.244f,.135f,0x604c40,19);
            Glare.Quay(p.Built,beacon+Y*.143f,2.28f,0xff220b,-13,.079f);
            var mast=centre+frame.X*(1.26f*i)+frame.Z*(1.243f*i);
            deck.Rod(mast,mast+Y*3.338f,.034f,0x535553,9,true,.018f);
            deck.Rod(mast,mast+Y*.416f,.076f,0x676562,9);
            metal.Rod(mast+Y*1.964f-frame.Z*.363f,mast+Y*1.964f+frame.Z*.363f,.026f,0x797875,7);
            for(int k=-1;k<=1;k+=2){
                var q=mast+Y*1.718f+frame.Z*(.327f*k);
                metal.Rod(q,q+Y*.641f,.038f,0xbabab3,9);
            }
        }
        var box=centre+Y*.647f-frame.X*.307f+frame.Z*.419f;
        Appliance(p,box,frame,.803f);
        for(int k=-1;k<=1;k+=2)deck.Box(box-Y*.337f+frame.X*(.252f*k),V(.065f,.677f,.089f),0x78797a,frame);
        rim.Box(centre+Y*.097f+frame.X*1.189f,V(.683f,.069f,1.132f),0x525556,frame);
    }
}
