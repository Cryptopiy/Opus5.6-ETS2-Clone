using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // The foundation is set to the water datum, independently of the vertical
    // alignment of the roadway. Each shaft has chamfered corners, a tapered
    // waterline plinth, waisted stem and a widened bearing for the road deck.
    static void ClimbingCast(Surface stone,Vector3 c,Basis b,ReadOnlySpan<(float x,float h,float w,float l,float cut,uint colour)> lifts)
    {
        Span<Vector3> prev=stackalloc Vector3[8];Span<Vector3> ring=stackalloc Vector3[8];
        static Vector3 Corner(int n,float x,float z,float r)=>n switch{
            0=>V(-x+r,0,-z),1=>V(x-r,0,-z),2=>V(x,0,-z+r),3=>V(x,0,z-r),
            4=>V(x-r,0,z),5=>V(-x+r,0,z),6=>V(-x,0,z-r),_=>V(-x,0,-z+r)};
        for(int i=0;i<lifts.Length;i++){
            var level=lifts[i];
            var centre=c+b.X*level.x+Y*level.h;
            for(int j=0;j<8;j++)ring[j]=centre+b*Corner(j,level.w*.5f,level.l*.5f,level.cut);
            if(i==0)stone.Polygon(ring,-Y,level.colour);
            if(i==lifts.Length-1)stone.Polygon(ring,Y,level.colour);
            if(i!=0){
                for(int j=0;j<8;j++){
                    int next=(j+1)%8;
                    var n=(ring[j]-prev[j]).Cross(prev[next]-prev[j]).Normalized();
                    stone.Quad(prev[j],ring[j],ring[next],prev[next],level.colour,n);
                }
            }
            ring.CopyTo(prev);
        }
    }

    void CableTower(Piece p,int s)
    {
        var a=route.Sample(s);
        var m=p.Built;
        var stone=m["slipform"];
        var frame=RY(Yaw(a.F));
        var c=a.O;
        var base0=Flat(c);
        float h=c.Y;
        var beam=p.Soil["slipform"];
        ClimbingCast(beam,base0,frame,[
            (0,-21.6f,26.83f,15.46f,2.77f,0x625e51),
            (0,.29f,25.82f,14.06f,2.63f,0xaaa79f),
            (0,1.73f,25.48f,13.71f,2.438f,0xcac6bf),
            (0,1.837f,25.23f,13.47f,2.334f,0xcac5be)]);
        TideMark(p,s,frame,base0);
        beam.Round(c-Y*3.216f,V(19.73f,2.12f,4.846f),.138f,0xbeb9ad,2,frame);
        beam.Round(c-Y*2.236f,V(19.86f,.287f,4.91f),.049f,0x9c9b96,1,frame);
        for(int i=-1;i<=1;i+=2){
            float x=8.18f*i;
            Vector3 baseP=c+frame.X*x;
            Vector3 crown=baseP+Y*83.3f-frame.X*(6.8f*i);
            ClimbingCast(stone,base0,frame,[
                (x,1.731f,4.61f,6.52f,.428f,0xb8b3a5),
                (x,2.018f,4.61f,6.52f,.428f,0xd1cdc0),
                (x,2.117f,4.33f,6.26f,.421f,0xdad7cd),
                (x,8.496f,3.396f,4.744f,.33f,0xb8b4ab),
                (x,10.664f,2.76f,4.028f,.249f,0xc7c4bb),
                (x,h-7.98f,2.76f,4.028f,.249f,0xbebab1),
                (x,h-4.17f,3.41f,4.554f,.276f,0xc6c1b6),
                (x,h-1.37f,3.41f,4.554f,.276f,0xccc6b8),
                (x,h-.748f,2.641f,3.77f,.176f,0xbdb9b2),
                (x,h-.05f,2.641f,3.77f,.176f,0xc6c1b9),
                (i*1.38f,h+83.25f,2.641f,3.77f,.176f,0xe3e0d9)]);
            for(int side=-1;side<=1;side+=2){
                var edge=Flat(baseP)+frame.Z*(4.67f*side)+Y*2.175f;
                beam.Round(edge-Y*.218f,V(1.46f,.379f,1.017f),.061f,0xd2cabb,1,frame);
                m["iron"].Box(edge,V(.674f,.236f,.453f),0x6a6461,frame);
                m["street_lamp"].Box(edge+Y*.136f,V(.58f,.065f,.29f),0xffbb6a,frame);
                Glare.Quay(m,edge+Y*.239f,1.79f,0xffb35b,-12,.932f);
                var light=baseP+frame.Z*(side*2.415f)+Y*.94f;
                MountLamp(p,frame,light,side);
                for(int j=0;j<12;j++){
                    var tie=route.Sample(s+side*(37+j*10.47f));
                    var point=tie.P(i*(tie.Half+1.178f),.366f);
                    var top=baseP.Lerp(crown,.48f+.043f*j)-frame.Z*(1.897f*side);
                    AboveDeck(p,tie,i,point,top);
                }
            }
            AccessLadder(p,s,baseP,frame,i);
            var tieUp=c+frame.X*(i*2.63f)-Y*2.078f;
            m["iron"].Box(tieUp,V(2.352f,.238f,1.51f),0x4d4a47,frame);
            beam.Box(tieUp+Y*.538f,V(1.708f,.874f,1.16f),0xb3b4b1,frame);
        }
        stone.Round(c+Y*16,V(14,2.61f,2.88f),.131f,0xd3cfc6,2,frame);
        stone.Round(c+Y*74,V(5.19f,3.35f,3),.141f,0xd6d2c8,2,frame);
        Apex(p,frame,c+Y*83.28f);
    }

    static void MountLamp(Piece p,Basis frame,Vector3 at,int side)
    {
        var iron=p.Near["iron"];
        iron.Box(at,V(.903f,.125f,1.337f),0x535550,frame);
        for(int i=-1;i<=1;i+=2){
            var leg=at+frame.X*(.353f*i)-frame.Z*(side*.567f);
            iron.Beam(leg-Y*.793f,leg+frame.Z*(side*1.169f),.063f,.056f,0x514f4c,frame.X);
            iron.Box(leg-Y*.387f,V(.126f,.928f,.104f),0x515451,frame);
        }
        var lamp=at+Y*.221f;
        var aim=frame*RX(-.409f*side);
        p.Built["iron"].Box(lamp,V(.714f,.21f,.377f),0x847968,aim);
        p.Built["street_lamp"].Box(lamp+aim.Y*.117f,V(.598f,.046f,.277f),0xffbb68,aim);
        Glare.Quay(p.Built,lamp+Y*.212f,1.49f,0xffbb6a,-12,.267f);
    }
}
