using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Shipping
{
    // Each sill beam carries two bogies, each bogie runs on two pairs of
    // flanged wheels equalised with swivel pins. Datum of a rail head is +97 mm.
    static void Traverse(Model m,float x,float z,int hand)
    {
        var cast=m["crane_yellow"];var wear=m["gunmetal"];var b=m["span"];
        Vector3 P(float dx,float y,float dz)=>V(x+dx,y,z+dz*hand);
        const uint ochre=0xc08d32;
        var turn=P(0,1.991f,0);
        b.Box(turn+Y*.212f,V(1.93f,.253f,3.271f),Petrol);
        wear.Rod(turn-Y*.144f,turn+Y*.163f,.759f,0x535147,14);
        var yoke=P(0,1.696f,0);
        cast.Box(yoke,V(1.462f,.385f,5.324f),ochre);
        cast.Box(yoke+Y*.215f,V(1.639f,.087f,5.516f),0xd79c2c);
        cast.Box(yoke-Y*.239f,V(1.599f,.104f,5.486f),0xb57822);
        for(int i=-1;i<=1;i+=2){
            float d=1.425f*i;
            cast.Box(P(0,1.18f,d),V(1.179f,.299f,2.411f),0xd29930);
            wear.Rod(P(-.834f,1.372f,d),P(.834f,1.372f,d),.18f,0x423930,10);
            for(int j=-1;j<=1;j+=2){
                var hub=P(0,.587f,d+.644f*j);
                wear.Rod(hub-X*.147f,hub+X*.147f,.49f,0x69625b,16);
                wear.Rod(hub-X*.587f,hub+X*.587f,.222f,0x544e42,11);
                for(int face=-1;face<=1;face+=2){
                    Vector3 B(float y,float zz)=>hub+V(face*.337f,y,zz);
                    cast.Plate([B(.447f,-.574f),B(.447f,.574f),B(.063f,.433f),B(-.186f,.221f),
                                 B(-.186f,-.224f),B(.057f,-.44f)],X*(.127f*face),Safety);
                    cast.Rod(hub+X*(face*.447f),hub+X*(face*.602f),.239f,0xc28b24,11);
                }
            }
        }
        b.Box(P(0,1.372f,2.93f),V(1.63f,1.521f,.434f),0x25566a);
        wear.Box(P(0,1.422f,3.201f),V(1.599f,.323f,.213f),0x373432);
        for(int f=-1;f<=1;f+=2){
            var buffer=P(.585f*f,1.424f,3.411f);
            wear.Rod(buffer-Z*(hand*.22f),buffer+Z*(hand*.149f),.193f,0x393532,10);
        }
    }

    static Model RailDrive()
    {
        Model kit=new();
        var iron=kit["gunmetal"];var oxide=kit["comb"];var rib=kit["span"];var dark=kit["iron"];
        var coat=kit["crane_yellow"];var guard=kit["counter"];var silver=kit["galva"];
        var rail=kit["signal"];var mesh=kit["palisade"];
        const uint cast=0xd29923,bolts=0x625e54;
        for(int track=0;track<2;track++){
            float x=track==0?-27.21f:-3.21f;
            for(int hand=-1;hand<=1;hand+=2){
                Vector3 P(float dx,float y,float z)=>V(x+dx,y,hand*(RailZ+z));
                for(int i=-1;i<=1;i+=2){
                    float d=1.425f*i;
                    for(int j=-1;j<=1;j+=2){
                        var hub=P(0,.587f,d+.644f*j);
                        for(int f=-1;f<=1;f+=2){
                            var axis=X*f;
                            var flank=hub+axis*.131f;
                            iron.Lathe(flank,axis,[(-.041f,.488f),(-.019f,.528f),(.014f,.532f),(.032f,.524f),(.039f,.424f),(.044f,.201f)],0x88847b,21,false);
                            dark.Rod(flank+axis*.076f,flank+axis*.196f,.309f,0x36302a,10);
                            var boss=hub+axis*.602f;
                            iron.Rod(boss,boss+axis*.037f,.207f,bolts,12);
                            coat.Rod(boss+axis*.033f,boss+axis*.103f,.177f,cast,12);
                            for(int l=0;l<6;l++){
                                var stud=boss+V(0,Cos(Tau*l/6)*.19f,Sin(Tau*l/6)*.19f);
                                dark.Rod(stud+axis*.034f,stud+axis*.075f,.024f,0x2d2926,6);
                            }
                            var seat=hub+axis*.527f+Y*.448f;
                            coat.Box(seat,V(.194f,.071f,.948f),0xd1a240);
                            for(int p=-1;p<=1;p+=2){
                                var anchor=seat+Z*(p*.233f);
                                iron.Rod(anchor-Y*.386f,anchor+Y*.067f,.028f,bolts,6);
                                iron.Box(anchor-Y*.286f,V(.096f,.041f,.112f),0x473e33);
                            }
                        }
                    }
                    for(int f=-1;f<=1;f+=2){
                        var boss=P(f*.813f,1.371f,d);
                        iron.Rod(boss,boss+X*(f*.074f),.185f,0x473b30,10);
                        coat.Rod(boss+X*(f*.068f),boss+X*(f*.115f),.131f,0xc08a2b,9);
                    }
                }
                for(int side=-1;side<=1;side+=2){
                    var flange=P(side*.972f,2.199f,0);
                    rib.Box(flange,V(.126f,.18f,3.238f),0x4c7a86);
                    for(int k=-4;k<=4;k++){
                        var bolt=flange+Z*(k*.355f);
                        iron.Rod(bolt+X*(side*.051f),bolt+X*(side*.115f),.047f,bolts,6);
                    }
                    var foot=P(.89f*side,2.31f,-.052f);
                    for(int k=-2;k<=2;k++){
                        var at=foot+Z*(k*.427f-.022f);
                        oxide.Plate([at,at+X*(.3f*side),at+X*(.024f*side)+Y*1.164f],Z*.074f,0x2b6475);
                    }
                    for(int k=-5;k<=5;k++){
                        float dz=k*.446f;
                        var bolt=P(.733f*side,1.787f,dz);
                        iron.Rod(bolt,bolt+X*(side*.077f),.034f,0x5c5143,6);
                    }
                    for(int k=-1;k<=1;k+=2){
                        var grip=P(.632f*side,1.072f,2.197f*k);
                        guard.Tube([grip,grip+X*(side*.14f),grip+X*(side*.14f)+Y*.301f,grip+Y*.327f],.024f,bolts,6);
                    }
                    var pin=P(side*.686f,1.261f,2.943f);
                    iron.Box(pin,V(.149f,1.194f,.444f),0x544837);
                    oxide.Beam(pin-Y*.51f+X*(side*.137f),P(side*.766f,.211f,2.892f),.143f,.2f,Petrol);
                    iron.Box(P(side*.779f,.176f,2.958f),V(.283f,.134f,.631f),0x35312b);
                }
                // Sprung rail sweepers, limit magnets and a sacrificial end plate.
                iron.Box(P(0,.322f,2.921f),V(1.859f,.175f,.631f),0x544d42);
                rib.Box(P(0,.767f,2.973f),V(1.834f,.813f,.426f),Teal);
                for(int i=-1;i<=1;i+=2){
                    var guide=P(.237f*i,.155f,2.972f);
                    iron.Box(guide,V(.158f,.199f,.526f),0x2a2923);
                    guard.Box(P(.477f*i,.529f,3.21f),V(.421f,.218f,.136f),0x726e61);
                    for(int j=-1;j<=1;j+=2){
                        var hinge=P(.555f*i,1.519f+j*.421f,3.142f);
                        iron.Rod(hinge,hinge+Z*(hand*.067f),.046f,0x655f50,6);
                    }
                }
                Port.Label(kit,10,P(0,1.476f,3.317f),X*(1.651f*hand),Y*.39f);
                Port.Notice(kit,0,P(0,.774f,3.199f),X*(.349f*hand),Y*.309f);
                // Auxiliary hydraulic cabinet, raceway, rigid pipe and flexible hoses.
                var counter=P(0,2.831f,-2.61f);
                guard.Box(counter,V(1.54f,1.336f,1.679f),0xa7a698);
                iron.Box(counter-X*.792f,V(.088f,1.289f,1.587f),0x2a2924);
                for(int i=-1;i<=1;i+=2){
                    var door=counter-X*.833f+Z*(i*.393f);
                    guard.Box(door,V(.067f,1.256f,.757f),0xb4b0a4);
                    dark.Box(door-X*.058f-Z*(i*.316f),V(.103f,.197f,.051f),0x3c3934);
                    Port.Notice(kit,0,door-X*.035f,Z*.271f,Y*.266f);
                    Port.Notice(kit,14,door-X*.035f-Y*.489f,Z*.323f,Y*.081f);
                    for(int j=-1;j<=1;j+=2){
                        var knuckle=door+V(-.02f,j*.389f,.36f*i);
                        iron.Rod(knuckle-Y*.049f,knuckle+Y*.049f,.032f,0x5b594d,7);
                    }
                }
                for(int l=0;l<6;l++){
                    var lug=counter-Z*(hand*.842f)+X*(l*.154f-.51f);
                    var bend=lug+Z*(-hand*(.347f+.063f*l));
                    iron.Rod(lug,lug-Z*(hand*.079f),.049f,bolts,6);
                    dark.Tube([lug,bend+Y*.081f,bend+V(.041f,-.122f,-.313f*hand),bend+V(.062f,-.758f,-.464f*hand),
                               bend+V(.077f,-1.301f,-.56f*hand),bend+V(.126f,-1.423f,-.29f*hand),
                               bend+V(.129f,-1.335f,.071f*hand),lug-Y*.956f],.03f,0x282322,7);
                }
                // Landing from the chain-drive work area.
                var deck=P(track==0?-1.721f:1.715f,2.296f,-2.628f);
                int reach=track==0?-1:1;
                silver.Box(deck,V(1.664f,.16f,3.84f),0x79776d);
                iron.Box(deck-Y*.117f,V(1.494f,.131f,3.781f),0x4c5048);
                var edge=deck+X*(.779f*reach);
                for(int k=-2;k<=2;k++){
                    var root=edge+Z*(k*.913f);
                    rail.Rod(root,root+Y*1.173f,.035f,Safety,7);
                    if(k<2)mesh.Rect(root+Z*.46f+Y*.615f,Z*.884f,-Y*.976f,0xa0a19d,X*reach,1.393f,1.629f);
                }
                for(int k=0;k<2;k++){
                    var top=edge+Y*(1.17f-.532f*k);
                    rail.Rod(top-Z*1.861f,top+Z*1.861f,.039f,Safety,8);
                    rail.Rod(top-Z*(1.86f*hand),top-Z*(1.856f*hand)-X*(reach*1.591f),.038f,Safety,8);
                }
                var head=deck+Z*(1.821f*hand)+Y*.034f;
                var baseP=head+Z*(hand*2.345f)-Y*2.183f;
                for(int k=0;k<12;k++){
                    var tread=baseP.Lerp(head,k/12f);
                    silver.Box(tread,V(1.177f,.047f,.251f),0x797b75);
                }
                for(int i=-1;i<=1;i+=2){
                    var u=baseP+X*(i*.593f);
                    var v=head+X*(i*.593f);
                    dark.Beam(u-Y*.058f,v-Y*.058f,.109f,.174f,0x3c4f4d);
                    rail.Rod(u+Y*1.086f,v+Y*1.086f,.041f,Safety,8);
                    rail.Rod(u+Y*.571f,v+Y*.571f,.033f,Safety,7);
                    for(int t=0;t<=3;t++){
                        var post=u.Lerp(v,t/3f);
                        rail.Rod(post,post+Y*1.1f,.036f,Safety,6);
                    }
                }
            }
        }
        return kit;
    }
}
