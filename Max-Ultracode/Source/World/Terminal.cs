using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    static readonly (int first, int count, int bays, float setback, int type)[] Sheds=[
        (12942, 6, 3, 14f, 0),
        (13058, 7, 3, 33f, 1),
        (13196, 3, 4, 36f, 1),
        (13290, 6, 3, 18f, 3),
        (13431, 5, 4, 23f, 2),
        (13574, 4, 3, 32f, 1),
        (13674, 8, 3, 13f, 0),
        (13839, 5, 4, 24f, 0),
        (14484, 6, 4, 21f, 3),
        (14660, 9, 3, 31f, 2),
        (14832, 4, 4, 14f, 0),
        (14988, 7, 4, 27f, 1)
    ];
    // The foundation and span of each loading bay are also used by the
    // lighting and contact-shadow passes. The long halls follow the straight quay.
    void Stores(Piece p)
    {
        foreach(var (a,count,bays,back,type) in Sheds){
            float w=bays*5.61f;
            float depth=type==1?77:58;
            float h=type switch{3=>8.03f,1=>13.9f,_=>10.18f};
            float pitch=type switch{3=>1.48f,1=>1.31f,_=>3.022f};
            uint blue=type switch{0=>0x415e78u,1=>0x465b6bu,2=>0x5f7565u,_=>0x8a4c40u};
            uint white=type switch{0=>0xe3e2d9u,1=>0xc4c7c6u,2=>0xe4d8c8u,_=>0xaea99du};
            var foundation=route.Sample(a);
            var basis=Frame(-foundation.R,Y);
            var origin=foundation.P(-back,.04f);
            var set=new Transform3D(basis,origin);
            for(int j=0;j<count;j++){
                float mid=(j+.5f)*w;
                if(!p.Contains(a+mid))continue;
                Model mass=new(),near=new();
                var site=set.TranslatedLocal(X*mid);
                var panel=mass["hallwall"];var metal=mass["steel"];
                int gate=Gate(a,j,bays);
                float plinth=Max(6.75f,h-2.914f);
                Chamber(mass,w,plinth,depth,white,blue,bays,gate);
                HighBay(mass,near,w,h,depth,plinth,white,a,j);
                panel.Polygon([V(-w*.5f,h,0),V(w*.5f,h,0),V(0,h+pitch,0)],Z,white,3.464f);
                metal.Box(V(0,6.64f,.051f),V(w,.173f,.18f),0xd9d3c7u);
                panel.Polygon([V(-w*.5f,h,-depth),V(w*.5f,h,-depth),V(0,h+pitch,-depth)],-Z,white,3.46f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * w * .5f;
                    Vector3 peak = V(0f, h + pitch + .069f, .39f);
                    Vector3 gutter = V(x, h + .064f, .39f);
                    mass["metal"].Beam(peak - Z * (depth * .5f + .39f), gutter - Z * (depth * .5f + .39f), depth + .78f, .219f, 0x93989bu, Y, 4.4f);
                    metal.Beam(peak, gutter, .217f, .325f, 0x7d8485u);
                    metal.Box(V(x, h - .41f, (-depth) * .5f), V(.12f, .164f, depth + .71f), 0x616664u);
                    metal.Box(V(x, h * .5f, .054f), V(.194f, h, .211f), 0x898c8bu);
                    if (side <= 0)
                    {
                        near["galva"].Rod(V(x + .28f, .24f, .183f), V(x + .28f, h, .183f), .116f, 0x5b6262u, 9);
                        for (int t = 0; t < 6; t++)
                        {
                            near["iron"].Box(V(x + .28f, .33f + t * h * .18f, .18f), V(.275f, .044f, .26f), 0x535657u);
                        }
                    }
                }
                if (j % 3 == 0)
                {
                    Port.Label(mass, type switch
                    {
                        3 => 31,
                        2 => 30,
                        _ => 11,
                    }, V(0f, h - 1.15f, .113f), X * 6.02f, Y * 2.69f);
                }
                if (j == 0)
                {
                    for (int k = 0; k < 4; k++)
                    {
                        float z = (-(k + .5f)) * depth * .25f;
                        Vector3 s = V((-w) * .5f - .13f, h - 1.76f, z);
                        Vector3 position = s - X * .439f - Y * 1.72f;
                        metal.Box(position, V(.621f, .185f, 1.08f), 0x656362u);
                        mass["street_lamp"].Box(position - Y * .134f, V(.519f, .133f, .796f), 0xffcf89u);
                        Glare.Sprite(mass["glare"], position - Y * .22f, -X, 1.72f, 0xffc070u, -12);
                        p.Porches.Add(new PorchLight(a, site * (position - X * .85f - Y * .34f), 0xffbf77u, 2.52f, 15.87f));
                    }
                }
                if (j % 2 == 0)
                {
                    Vector3 unit = V(.715f, h + pitch + .46f, -9.6f);
                    p.Group.Place("vents", site * unit, basis);
                    metal.Rod(V(-3f, h + pitch - 1f, -3.3f), V(-3f, h + pitch + 2.42f, -3.3f), .35f, 0x9ea5a4u, 9);
                    metal.Rod(V(-3f, h + pitch + 2.16f, -3.3f), V(-3f, h + pitch + 2.44f, -3.3f), .46f, 0x727675u, 9);
                }
                for (int m = 0; m < bays; m++)
                {
                    Vector3 pos = V((m - (bays - 1) * .5f) * 5.61f, 0f, .03f);
                    Shift door = State(a, j, m, count, bays, back);
                    if (m != gate && door != Shift.Ramp)
                    {
                        Vector3 glow = pos + V(.041f, 5.812f, .561f);
                        Glare.Sprite(mass["glare"], glow, -Y, 1.63f, 0xffbe70u, -12);
                        p.Porches.Add(new PorchLight(a + mid + pos.X, site * (glow + Z * .82f - Y * .31f), 0xffb467u, 2.823f, 11.86f));
                    }
                    if (m == gate)
                    {
                        Airlock(mass, near, pos, door == Shift.Work, blue, a + j * 19);
                        Port.Label(mass, 12 + (j * bays + m) % 16, pos + Y * 6.091f + Z * .069f, X * 1.39f, Y * .74f);
                        p.Group.Place("picking", site * pos, basis);
                        continue;
                    }
                    if (door == Shift.Ramp)
                    {
                        p.Group.Place("landing", site * pos, basis);
                        continue;
                    }
                    p.Group.Place(type switch{2=>"vanbay",1 or 3=>"garnet",_=>"roller"},site*pos,basis);
                    p.Group.Place("baydetail",site*pos,basis);
                    Port.Label(mass,12+(j*bays+m)%16,pos+Y*5.584f+Z*.083f,X*1.41f,Y*.716f);
                    if(door==Shift.Van){
                        int seed=7293*a+j*5+m;
                        Vehicle knd=back>=27&&j%2==1?(m%2==1?Vehicle.Freight:Vehicle.Longhaul):
                                                         (j%2==0?Vehicle.Reefer:Vehicle.Panel);
                        Transform3D pose=new(basis*RY(PI),site*(pos+Z*(Fleet.Tail(knd)+.536f)));
                        p.Stands.Add(new Parked(knd,seed,pose));
                    }else if(door==Shift.Trailer)
                        p.Group.Place("sparevan",site*(pos+Z*7.61f),basis,Blend(0xe4e0ceu,0x929996u,Hash(7*a+j+m)));
                }
                p.Built.Add(mass,site);
                p.Near.Add(near,site);
            }
        }
    }
}
