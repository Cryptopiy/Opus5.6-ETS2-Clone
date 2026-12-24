using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Gravel catchpit between the guardrail and toe of the blasted rock.
    // The curb runs as precast units on the shallow edge of the drain.
    static readonly (int first,int last,int side)[] Channels=[
        (265,337,1),(729,808,1),(923,1132,1),(1193,1267,1),(1485,1578,1),
        (3467,3605,-1),(4907,4968,-1),(5017,5113,-1),(5848,5923,-1)
    ];
    void KerbSowing(Piece p,float s0,float s1,int side,ref Dice r)
    {
        // On the uphill side fine foliage only survives in pockets of silt.
        // On the downhill side, low rosettes settle into the wash from the drain.
        for(int i=0;i<78;i++){
            float s=r.Range(s0,s1);if(s>=p.First+Block)continue;
            bool high=i%5<=2;
            float d=high?r.Range(2.46f,5.04f):r.Range(.746f,2.053f);
            float turf=Noise(s*.345f,d*.589f);
            float water=Noise(s*.815f+side*37,d*1.231f);
            float patch=Sat(.59f*turf+.61f*water-.061f);
            bool barren=high&&patch<.52f||i%4==0;
            if(r.Coin(barren?.49f:.217f))continue;
            var at=Plot(p,s,d,side).Position;
            var frame=RootPlane(p,s,d,side,at)*RY(Tau*r.Next());
            if(barren){
                float scale=Min(2.24f,r.Range(.81f,2.39f)*(.41f+.86f*water));
                int slot=r.Coin(.12f)?6+r.Pick(4):r.Pick(6);
                p.Group.Place(Debris[slot],at-Y*.00061f,frame*Basis.FromScale(Vector3.One*scale),Blend(0x877858,0xfffcf4,r.Range(.217f,1)));
                continue;
            }
            float size=r.Range(.54f,1.404f)*(.41f+.86f*patch);
            string key=Botany.FlowersWild[r.Coin(.51f)?r.Pick(4):r.Coin(.57f)?8:4+r.Pick(4)];
            if(high&&r.Coin(.33f))key=r.Coin(.514f)?"curled1":"curled0";
            if(high&&i%11==0)key=r.Coin()?"polypody1":"dogrose";
            p.Group.Place(key,at,frame*Basis.FromScale(V(size,size*r.Range(.56f,1.092f),size)),Blend(0xa6a76c,0xfef5cb,r.Next()));
        }
    }
    void RockDitch(Piece p)
    {
        if(p.First>6180)return;
        foreach(var wall in Channels){
            if(wall.first>=p.First+Block||wall.last<=p.First)continue;
            int side=wall.side;
            var r=new Dice(313503+p.First*73+wall.first);
            var seeds=new Dice(p.First*40+wall.first);
            var bank=p.Near["slab"];
            var lip=p.Near["catchpit"];
            float Rise(float s)=>S(-1,5,Min(s-wall.first,wall.last-s));
            Vector3 Centre(Section q)=>q.P(side*(q.Half+2.35f),-.222f+.057f*Sin(q.S*.084f));
            for(int station=wall.first;station<wall.last;station+=2){
                if(!p.Contains(station))continue;
                float s0=station+.005f,s1=Min(wall.last,station+2)-.005f;
                KerbSowing(p,s0,s1,side,ref seeds);
                Section a=route.Sample(s0),b=route.Sample(s1),q=route.Sample(station+1);
                var outwards=q.R*side;
                float h=.29f+r.Range(-.011f,.027f);
                Vector3 Point(Section w,float x,float y)=>Centre(w)+w.R*side*x+w.U*(y-.66f*(1-Rise(w.S)));
                float off=r.Range(.0f,1);
                // Bend inwards at the nose. A shallow recess throws a dark
                // line underneath the top where adjacent casting beds meet.
                (float x,float y,uint shade)[] section=[
                    (-.28f,-.57f,0x787263),(-.28f,-.006f,0xb6aea1),
                    (-.24f,.064f,0xc0b4a0),(-.203f,.067f,0xc1bdaf),
                    (-.067f,h-.04f,0xe6e1d6),(-.047f,h,0xd7d1c7),
                    (.106f,h,0xada597),(.117f,h-.041f,0x8c867c),(.151f,-.47f,0x89857a)
                ];
                var c=Point(a,0,-.076f);var d=Point(b,0,-.076f);
                for(int j=0;j<section.Length-1;j++){
                    var lo=section[j];var hi=section[j+1];
                    var p0=Point(a,lo.x,lo.y);var p1=Point(a,hi.x,hi.y);
                    var p2=Point(b,hi.x,hi.y);var p3=Point(b,lo.x,lo.y);
                    var n=(q.U*(hi.x-lo.x)-outwards*(hi.y-lo.y)).Normalized();
                    var sheet=lip;
                    int idx=sheet.Count;
                    float rise=hi.y-lo.y;
                    if(Abs(rise)<.018f)rise=hi.x-lo.x;
                    sheet.Quad(p0,p3,p2,p1,Tint(lo.shade,.93f+.13f*off),n,s1-s0,rise,new(0,lo.y));
                    for(int t=idx;t<idx+4;t++){
                        Color col=sheet.Tints[t];col.A=off;sheet.Tints[t]=col;
                    }
                    bank.FlatTri(c,p0,p1,0x60564a,-q.F);
                    bank.FlatTri(d,p2,p3,0x60564a,q.F);
                }
                if(station%14<2){
                    Vector3 drain=Point(q,-.263f,.018f);
                    p.Close["iron"].Rod(drain+outwards*.009f,drain-outwards*.02f,.048f,0x5c5143,13);
                    p.Close["black"].Disk(drain-outwards*.021f,-outwards,.039f,0x191b19,12);
                }
                for(int j=0;j<16;j++){
                    float s=r.Range(s0,s1);if(s>=p.First+Block)continue;
                    float edge=r.Range(2.49f,4.76f);
                    float strength=Noise(s*.134f,.907f*edge);
                    var foot=Plot(p,s,edge,side);
                    Basis tilt=RootPlane(p,s,edge,side,foot.Position);
                    float size=(j<2?r.Range(.21f,.54f):r.Range(.044f,.222f))*(.47f+.82f*strength);
                    if(edge<2.8f)size=Min(size,.15f);
                    if(r.Coin(.441f+.573f*strength)){
                        var yaw=Rot(r.Range(-.26f,.39f),r.Range(-PI,PI),r.Range(-.396f,.45f));
                        var scale=V(size,size*r.Range(.43f,1.12f),size*r.Range(.79f,1.16f));
                        p.Group.Place(Shards[r.Pick(Shards.Length)],
                            new Transform3D(tilt*yaw*Basis.FromScale(scale),foot.Position-Y*.046f),
                            new Color(r.Range(.22f,.46f),r.Range(.77f,1.29f),0,1));
                    }
                    if(r.Coin(.13f)){
                        float k=r.Range(.46f,.984f);
                        p.Group.Place(r.Coin()?"polypody1":"curled0",foot.Position,tilt*RY(r.Next()*Tau)*Basis.FromScale(Vector3.One*k),0xcbbd8c);
                    }
                }
            }
        }
    }
}
