using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public sealed partial class Cabin
{
    float Sill=0,Header=0,Front=0,Rake=0,Half=0;
    Vector3 Wind(float u,float v)
    {
        float width=Lerp(Half-.083f,Half-.142f,v);
        return V(center+u*width,Lerp(Sill,Header,v),Front+Rake*v+.061f*u*u+.035f*Pow(Abs(u),10));
    }
    void Envelope(Model m,Model[] panels)
    {
        Sill=(classic?1.918f:luxury?1.96f:2.012f)-t.Eye;
        Header=(classic?2.968f:luxury?3.04f:3.127f)-t.Eye;
        Front=-t.Tip+.015f+.11f;
        Rake=classic?.109f:luxury?.166f:.231f;
        Half=classic?1.215f:luxury?1.207f:1.224f;
        var dark=m["tpe"];var lining=m["suit"];var black=m["keycap"];var panel=m["nappa"];
        var silver=m["cabmetal"];
        uint liner=classic?0x363432u:luxury?0x796351u:0x303236u;
        uint column=classic?0x313233u:luxury?0x705641u:0x282b2fu;
        for(int i=-1;i<=1;i+=2){
            var foot=Wind(i,0); var head=Wind(i,1);
            // Laminated seals follow the corner curvature. Recess for the integral grab rail.
            var width=X*i;
            for(int j=0;j<20;j++){
                float h=j*.05f;
                Vector3 Seal(float v){
                    float corner=Pow(Abs(2*v-1),17);
                    return Wind(i,v)-width*corner*.055f;
                }
                var a=Seal(h);var b=Seal(h+.05f);
                black.Beam(a,b,.055f,.061f,0x101214,X);
                dark.Beam(a+Z*.018f+width*.031f,b+Z*.018f+width*.031f,.077f,.069f,0x17181a,X);
            }
            Vector3 p=foot+width*.029f+Z*.041f,q=head+width*.05f+Z*.046f;
            Vector3 aa=p-Y*.067f,bb=q+Y*.046f;
            dark.Beam(aa,bb,.086f,.132f,0x0b0c0d,X);
            lining.Beam(aa+Z*.014f,bb+Z*.017f,.083f,.121f,column,X,.32f);
            dark.Rod(aa+Z*.064f,bb+Z*.064f,.056f,column,19);
            dark.Rod(aa+width*.057f+Z*.061f,bb+width*.057f+Z*.061f,.019f,0x111515,10);
            var grip=p.Lerp(q,.294f)+Z*.146f-width*.041f;
            var gripEnd=p.Lerp(q,.655f)+Z*.14f-width*.041f;
            Vector3 arm=Z*.081f-width*.014f;
            silver.Tube([grip-arm*.68f,grip,grip+arm*.71f+Y*.011f,grip+arm+Y*.034f,
                gripEnd+arm-Y*.033f,gripEnd+arm*.76f-Y*.009f,gripEnd,gripEnd-arm*.41f],.021f,luxury?0xaea694u:0x5c6366u,19,true);
            foreach(var handle in new[]{grip,gripEnd}){
                black.Ellipsoid(handle-Z*.018f,V(.044f,.058f,.044f),0x111414,14,9);
                silver.Disk(handle+Z*.027f-Y*.008f,Z,.008f,0x727274,8);
            }
            // Door pull, ledge, lined arm rest and window switch bank.
            float outer=center+i*(Half-.049f);
            DoorPanel(panels?[i>0?0:1]??m,i,outer);
            Vector3 edge=V(outer,Sill+.034f,.234f);
            dark.Round(edge+Y*.491f,V(.14f,1.287f,.399f),.056f,column,4);
            black.Rod(edge-Z*.215f,edge-Z*.209f+Y*1.081f,.018f,0x0a0c0d,11);
            lining.Round(V(outer,Header,-.393f),V(.19f,.195f,1.653f),.059f,column,4);
            dark.Beam(head+Z*.063f+width*.079f,edge+Y*(1.015f+Header-.42f),.056f,.048f,0x131516);
        }
        // Curved headliner, rubber glazing channel, blinds, bolt caps and overhead compartments.
        for(int j=0;j<34;j++){
            float u=-1+2f*j/34;
            black.Beam(Wind(u,1)-Y*.051f,Wind(u+2f/34,1)-Y*.051f,.088f,.061f,0x101213);
            dark.Beam(Wind(u,0)+Y*.018f,Wind(u+2f/34,0)+Y*.018f,.084f,.061f,0x191b1d);
        }
        Crown(panels?[4]??m,liner);
    }
    void BackWall(Model whole,Model[] panels)
    {
        Model m=panels?[2]??whole;
        var soft=m["suit"];var frame=m["tpe"];var pad=m["nappa"];
        soft.Round(V(center,0,1.086f),V(2.403f,2.52f,.146f),.032f,cloth,3);
        var floor=panels?[5]??whole;
        floor["tpe"].Box(V(center,-1.216f,-.14f),V(2.452f,.107f,2.48f),0x17191b);
        Footwells(floor);
        var attic=panels?[4]??whole;
        soft=attic["suit"];frame=attic["tpe"];
        float high=t.Height-t.Eye-(classic?.047f:.162f);
        soft.Box(V(center,high,0),V(2.413f,.34f,2.415f),cloth);
        for(int s=-1;s<=1;s+=2){
            soft=attic["suit"];frame=attic["tpe"];
            m["suit"].Box(V(center+1.194f*s,.008f,.786f),V(.11f,2.49f,.979f),cloth);
            soft.Round(V(center+1.161f*s,.5f*(Header+high),-.267f),V(.157f,high-Header+.16f,1.805f),.046f,cloth,4);
            soft.Round(V(center+.983f*s,Header+.235f,-.117f),V(.363f,.38f,1.234f),.071f,vinyl,5);
            frame.Round(V(center+.788f*s,Header+.214f,-.117f),V(.066f,.29f,1.112f),.031f,baseColor,4);
            Drapes(m,s);
            var bucket=panels?[s>0?6:3]??whole;
            frame=bucket["tpe"];soft=bucket["suit"];pad=bucket["nappa"];
            Vector3 chair=V(s<0?0:center*1.967f,-.45f,.21f);
            frame.Round(chair-Y*.502f-Z*.34f,V(.434f,.374f,.473f),.071f,0x252729,3);
            pad.Round(chair-Y*.287f-Z*.26f,V(.56f,.172f,.56f),.071f,leather,5);
            var tilt=RX(.108f);
            pad.Round(chair,V(.542f,.846f,.193f),.081f,leather,5,tilt);
            soft.Round(chair-Z*.073f,V(.352f,.766f,.085f),.04f,cloth,4,tilt);
            pad.Round(chair+Y*.513f+Z*.061f,V(.398f,.263f,.217f),.081f,leather,6,tilt);
            if(s>0)Passenger(bucket,chair,tilt);
        }
        m["suit"].Round(V(center,-.57f,.735f),V(2.18f,.212f,.447f),.042f,0x67665e,3);
        Sleeper(m,floor);
    }
}
