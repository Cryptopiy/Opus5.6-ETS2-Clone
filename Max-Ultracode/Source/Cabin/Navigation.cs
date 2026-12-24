using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;

public sealed partial class Instruments
{
    public readonly Compass MapUnit=new();
    void Map()
    {
        bool night=Air.Night>.37f||Air.Tunnel>.45f;
        MapUnit.Dusk=S(.12f,.62f,Max(Air.Night,Air.Tunnel));
        var road=Path.Sample(Driver.S);
        int area=(int)road.Area;
        MapUnit.Paint(this,Path,Driver,Course,new Rect2(0,496,700,400),night,false);
        Box(0,496,700,64,C(0x0d202f,.67f));
        Box(0,559,700,2,C(0xbde5f4,.76f));
        int target=Course?.Display??(area+1)%5;
        Instruction direction=Course?.Hint??Instruction.Forward;
        string name=direction switch{Instruction.Depart=>"AUSFAHRT",Instruction.Merge=>"A 82",Instruction.Caution=>"UNFALL",
            Instruction.Bore=>"TUNNEL",Instruction.Test=>"TEST",Instruction.Bridge=>"BRÜCKE",_=>Route.Signs[target]};
        float heading=direction==Instruction.Depart?42:direction==Instruction.Merge?-42:0;
        var glyph=P(39,527);
        Vector2 A(float x,float y)=>glyph+P(x,y).Rotated(heading*Deg);
        if(direction==Instruction.Caution) {
            Poly(C(0xffaf31),A(0,-23),A(25,20),A(-25,20));
            Label("!",P(39,530),34,C(0x151719));
        }else Poly(C(0xf8fffb),A(0,-23),A(19,-1),A(7,-1),A(7,21),A(-7,21),A(-7,-1),A(-19,-1));
        Label(name,P(223,527),44,direction==Instruction.Caution?C(0xffaf61):Colors.White);
        Box(374,508,2,40,C(0xc3e6ee,.75f));
        string distance=Distance(Course?.ActionIn??Route.Ahead(Route.Stops[target],Driver.S));
        Label(distance,P(551,527),38,Colors.White,false);
        var north=P(644,621);
        Circle(north,34,C(0x0b1621,.84f));
        var up=-Flat(road.F).Normalized();
        var axis=new Vector2(up.X,up.Z);
        float head=Atan2(axis.X,axis.Y);
        Vector2 N(float x,float y)=>north+P(x,y).Rotated(head);
        for(int j=0;j<4;j++)Line(north+D(90*j)*25,north+D(90*j)*30,C(0x9cadb1),2);
        Poly(C(0xffad29),N(0,-25),N(12,13),N(0,6),N(-12,13));
        Poly(C(0xf4f0e2),N(0,23),N(8,12),N(0,8),N(-8,12));
        Box(0,853,700,43,C(0x07121d,.85f));
        int limit=Course?.Limit??(Route.Find(Route.Streets,Driver.S,30)>=0?50:area==3?90:area==2?50:80);
        var marker=P(58,794);
        Circle(marker,44,C(0xfffaf3));Circle(marker,43,C(0xc72b19));Circle(marker,34,C(0xfffaf3));
        Label(limit.ToString(),marker-P(0,6),42,C(0x101723));
        Label("km/h",marker+P(0,18),17,C(0x101723));
        Label(Driver.Autodrive?"PILOT":"GPS",P(66,871),26,accent);
        Label(Route.Signs[area],P(339,871),26,Colors.White,false);
        Label($"{Driver.Speed:0} km/h",P(621,871),29,Colors.White);
    }
}
