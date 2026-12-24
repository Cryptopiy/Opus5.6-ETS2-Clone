using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    // The upper plate is the dashboard datum for each part of the stepped deck.
    // The inserts on the inclines are measured along the ramp, not in plan.
    const uint Hauler=0x395b78;
    const float NeckLevel=1.435f,DropLevel=.695f,BogieLevel=1.304f;
    const float FirstCase=4.851f,SecondCase=8.85f,JoistBay=-.123f;
    static void Stepdeck(Model m,float tail,float z)
    {
        const float start=-1.42f,step=3.047f;
        float lift=z-2.27f;
        Bed(start,step-.51f,NeckLevel,NeckLevel,0);
        Bed(step-.51f,step,NeckLevel,DropLevel,1);
        Bed(step,lift,DropLevel,DropLevel,2);
        Bed(lift,lift+.514f,DropLevel,BogieLevel,3);
        Bed(lift+.514f,tail-.182f,BogieLevel,BogieLevel,4);
        var frame=m["shipyard"];var metal=m["exposed"];
        Knee(step,-1);Knee(lift,1);
        for(int i=-1;i<=1;i+=2){
            float x=i*1.164f;
            var n=X*i;
            frame.Round(V(x,1.682f,start+.136f),V(.112f,.569f,.11f),.011f,Hauler,2);
            frame.Beam(V(x,1.866f,start+.136f),V(x,1.446f,start+.542f),.081f,.077f,Hauler);
            frame.Round(V(1.158f*i,1.487f,-.2f),V(.147f,.112f,2.117f),.009f,Hauler,2);
            for(int j=0;j<4;j++)Rivet(m,V(1.229f*i,1.493f,start+.27f+.596f*j),n,.011f);
            var side=V(i*1.158f,.5f,(step+lift)*.5f);
            frame.Round(side,V(.169f,.243f,lift-step+.115f),.013f,Hauler,2);
            frame.Round(side+n*.081f-Y*.116f,V(.024f,.027f,lift-step+.133f),.009f,0x354953,2);
            var body=side+n*.086f+Y*.006f;
            Waytag(m,7,body-Y*.019f,-Z*(i*1.621f),Y*.457f,0xe5e3d8);
            for(int k=-1;k<=1;k+=2){
                var tape=body+Z*(k*1.244f);
                m["boards"].Rect(tape,-Z*(i*.761f),Y*.034f,0xd9901d,n);
                var joint=body+Z*(k*1.606f);
                metal.Round(joint,V(.028f,.208f,.092f),.008f,0x585956,2);
                for(int h=-1;h<=1;h+=2)Rivet(m,joint+n*.015f+Y*(.069f*h),n,.013f);
            }
            CarrierToolbox(m,V(1.083f*i,.904f,11.465f),i);
            foreach(float a in new[]{-1.159f,.079f,1.234f,2.257f,3.588f,5.999f,7.218f,
                    8.029f,8.941f,9.742f,10.451f,11.213f,12.147f}){
                if(Abs(Abs(a-FirstCase)-1.12f)<.084f||Abs(Abs(a-SecondCase)-1.095f)<.096f)continue;
                float bed=a<2.6f?NeckLevel:a<6.44f?DropLevel:BogieLevel;
                DShackle(m,V(i*1.231f,bed-.079f,a),i,false);
            }
            for(int k=-1;k<=1;k+=2){
                DShackle(m,V(i*1.232f,DropLevel-.053f,FirstCase+1.12f*k),i,true);
                DShackle(m,V(i*1.232f,BogieLevel-.053f,SecondCase+1.095f*k),i,true);
                DShackle(m,V(i*1.232f,NeckLevel+.031f,JoistBay+.66f*k),i,true);
            }
            foreach(float a in new[]{-.866f,.737f,1.769f,3.334f,6.17f,7.542f,8.556f,10.186f,11.648f}){
                float bed=a<2.6f?NeckLevel:a<6.44f?DropLevel:BogieLevel;
                Marker(m,V(i*1.254f,bed-.117f,a),i);
            }
        }
        frame.Round(V(0,1.929f,start+.133f),V(2.346f,.106f,.109f),.019f,0x365977,3);
        frame.Round(V(0,1.552f,start+.133f),V(2.346f,.137f,.103f),.009f,0x365976,2);
        for(int i=-3;i<=3;i++){
            frame.Round(V(.273f*i,1.721f,start+.133f),V(.074f,.436f,.081f),.009f,Hauler,2);
            Rivet(m,V(.273f*i,1.929f,start+.19f),Z,.011f);
        }

        void Knee(float lower,int d)
        {
            // A boxed knee runs across the discontinuity at the foot of the incline.
            var p=V(0,DropLevel,lower);
            var into=Z*d;
            Vector2[] web=[new(-.116f,-.262f),new(.146f,-.262f),new(.378f,.211f),new(.285f,.231f),
                new(.007f,-.031f),new(-.116f,-.031f)];
            frame.Plate([p-X*1.204f-Y*.033f-into*.05f,p-X*1.204f-Y*.279f-into*.05f,
                p-X*1.204f-Y*.279f+into*.114f,p-X*1.204f+Y*.083f+into*.256f,
                p-X*1.204f+Y*.083f+into*.17f,p-X*1.204f-Y*.033f+into*.016f],X*2.408f,0x263c51);
            for(int i=-1;i<=1;i+=2){
                var n=X*i;
                var profile=new Die(p+n*1.239f,into,Y,n);
                frame.Plate([profile.At(-.126f,-.215f,.004f),profile.At(.126f,-.215f,.004f),
                    profile.At(.232f,.068f,.004f),profile.At(.004f,-.014f,.004f),profile.At(-.126f,-.014f,.004f)],-n*.161f,Hauler);
                profile.Stop(frame,web,.003f,.015f,.016f,.018f,Hauler,3);
                foreach(var hole in new Vector2[]{new(-.08f,-.059f),new(-.08f,-.207f),new(.092f,-.197f),
                    new(.061f,-.047f),new(.171f,-.049f),new(.26f,.123f)})
                    Rivet(m,profile.At(hole,.015f),n,.013f,0x71685d);
                frame.Beam(profile.At(-.111f,-.243f,.014f),profile.At(.123f,-.243f,.014f),.021f,.017f,0x476986,n);
            }
        }

        void Bed(float a,float b,float y0,float y1,int section)
        {
            float grade=Atan2(y0-y1,b-a);
            var tilt=RX(grade);
            float span=(b-a)/Cos(grade);
            var p=V(0,(y0+y1)*.5f,(a+b)*.5f);
            bool level=section%2==0;
            var plate=m["shipyard"];
            var wood=m["sawn"];
            var tape=m["boards"];
            plate.Box(p-tilt.Y*.138f,V(2.429f,.173f,span+.036f),0x2d3f51,tilt);
            int slats=level?(int)Ceiling(span/.187f):12;
            for(int j=0;j<slats;j++){
                float len=level?2.19f:span;
                float w=(level?span:2.194f)/slats;
                var across=level?tilt.Z:X;
                var axis=level?X:tilt.Z;
                var top=p+across*((j+.5f-.5f*slats)*w);
                var pos=top-tilt.Y*.031f;
                uint tone=Blend(0x9ca3a6,0xe0e0df,Hash(j+63*section));
                Slat(wood,pos,axis,tilt.Y,len,w-.004f,.062f,section*269+j,tone,true);
                for(int side=-1;side<=1;side+=2)
                    LagBolt(m,top+axis*((len*.5f-.061f)*side),tilt.Y,.012f);
                if(level){
                    LagBolt(m,top-X*.473f,tilt.Y,.009f);
                    LagBolt(m,top+X*.473f,tilt.Y,.009f);
                }
            }
            for(int i=-1;i<=1;i+=2){
                var n=X*i;
                var rail=p+n*1.167f;
                float deep=section==4?.176f:.218f;
                plate.Round(rail-tilt.Y*(deep*.5f),V(.146f,deep,span+.012f),.011f,Hauler,2,tilt);
                plate.Round(rail+n*.073f-tilt.Y*.016f,V(.021f,.031f,span+.002f),.005f,0x456889,2,tilt);
                plate.Round(rail+n*.071f-tilt.Y*(deep-.014f),V(.018f,.024f,span+.008f),.005f,0x31475a,2,tilt);
                float rise=section<1?.071f:section==4?.182f:.223f;
                var main=p-tilt.Y*(.154f+rise*.5f)+n*.598f;
                plate.Box(main,V(.112f,rise,span+.052f),0x293d53,tilt);
                plate.Box(main-tilt.Y*(rise*.5f-.02f),V(.18f,.038f,span+.036f),0x303d48,tilt);
                int pads=(int)Ceiling(span/1.056f);
                float spacing=span/pads;
                for(int j=0;j<pads;j++){
                    var pin=rail+tilt.Z*((j+.5f)*spacing-.5f*span);
                    var reflector=pin+n*.076f-tilt.Y*(section==4?.06f:deep-.048f);
                    tape.Rect(reflector,-i*tilt.Z*(spacing*.691f),tilt.Y*.029f,0xd69425,n);
                    foreach(float d in new[]{-.38f,.38f})
                        Rivet(m,pin+n*.084f-tilt.Y*.014f+tilt.Z*(d*spacing),n,.008f,0x746e64);
                    var recess=pin-tilt.Z*(.235f*spacing);
                    m["enclosure"].Disk(recess+tilt.Y*.002f,tilt.Y,.052f,0x20201f,18);
                    m["exposed"].Torus(recess+tilt.Y*.003f,tilt.Y,.049f,.006f,0x82725b,19,6);
                    m["tow_iron"].Disk(recess+tilt.Y*.003f,tilt.Y,.031f,0x282523,13);
                }
                if(!level){
                    var face=new Die(rail+n*.071f,tilt.Z,tilt.Y,n);
                    Vector2[] cut=[new(-span*.49f,-.216f),new(span*.49f,-.214f),
                        new(span*.489f,-.036f),new(-span*.49f,-.035f)];
                    face.Stop(plate,cut,.002f,.004f,.026f,.016f,Hauler,2);
                    for(int j=-1;j<=1;j+=2){
                        Rivet(m,face.At(j*(.5f*span-.061f),-.139f,.006f),n,.014f,0x6a6561);
                    }
                }
            }
        }
    }

    static void CarrierToolbox(Model m,Vector3 c,int i)
    {
        var n=X*i;var zinc=m["exposed"];var black=m["enclosure"];
        var face=c+n*.141f;
        black.Round(c,V(.281f,.349f,1.393f),.019f,0x282828,2);
        zinc.Round(face,V(.019f,.333f,1.354f),.009f,0x737067,2);
        zinc.Round(face+n*.011f,V(.011f,.299f,1.318f),.004f,0x89857a,2);
        for(int k=-1;k<=1;k+=2){
            var clip=face+n*.02f+Z*(k*.451f);
            black.Round(clip,V(.016f,.105f,.122f),.006f,0x1d1b19,2);
            zinc.Round(clip+n*.013f+Y*.011f,V(.019f,.032f,.101f),.006f,0x807f76,2);
            zinc.Round(clip-Y*.139f,V(.018f,.049f,.134f),.006f,0x827561,2);
            metalPin(clip-Y*.138f+n*.009f);
            for(int a=-1;a<=1;a+=2)Rivet(m,clip+Y*(a*.129f)+Z*(k*.17f),n,.01f);
        }
        void metalPin(Vector3 p)=>zinc.Rod(p-Z*.074f,p+Z*.074f,.012f,0x99978c,10);
    }

    static void DShackle(Model m,Vector3 p,int i,bool up)
    {
        var iron=m["exposed"];var n=X*i;
        var axis=up?Y:-Y;
        iron.Round(p,V(.041f,.076f,.141f),.009f,0x514b44,3);
        for(int k=-1;k<=1;k+=2)Rivet(m,p+n*.022f+Z*(.051f*k),n,.009f);
        iron.Round(p+n*.028f,V(.059f,.059f,.077f),.009f,0x555452,2);
        var mid=p+n*.03f;
        var head=mid+axis*.112f;
        iron.Tube([mid-Z*.019f,mid-Z*.045f,mid-Z*.058f+axis*.011f,
            head-Z*.063f-axis*.02f,head-Z*.057f-axis*.006f,head-Z*.046f,
            head+Z*.046f,head+Z*.057f-axis*.006f,head+Z*.063f-axis*.02f,
            mid+Z*.058f+axis*.011f,mid+Z*.045f,mid-Z*.018f],.011f,0x877661,9);
    }
}
