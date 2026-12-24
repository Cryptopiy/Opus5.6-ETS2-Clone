using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // A round section with two sheet steel collars. The flange is between the post and
    // the back of the sign, the nuts face away from approaching drivers.
    static void ClipBoard(Piece p,Vector3 centre,Basis frame,float radius,float reach)
    {
        Vector3 x=frame.X,y=frame.Y,z=frame.Z;
        float offset=radius+.013f;
        p.Near["galva"].Box(centre+z*((reach+radius)*.5f),V(radius*2+.107f,.065f,reach-radius),0x6b7172,frame,.317f);
        var strap=p.Close["galva"];var nuts=p.Close["steel"];
        Vector3 Pos(float a,float b,float c)=>centre+x*a+y*b+z*c;
        Vector3 prev=Pos(-offset,0,radius+.003f);
        for(int i=0;i<=15;i++){
            float a=PI*i/15f;
            Vector3 next=i<15?Pos(-Cos(a)*offset,0,-Sin(a)*offset):Pos(offset,0,radius+.003f);
            strap.Beam(prev,next,.006f,.054f,0x93989b,y);
            prev=next;
        }
        for(int side=-1;side<=1;side+=2){
            var foot=Pos((offset+.017f)*side,0,radius);
            strap.Box(foot,V(.047f,.055f,.007f),0xa2a6a6,frame,.233f);
            nuts.Rod(foot-z*.005f,foot-z*.009f,.013f,0x626569,12);
            nuts.Rod(foot-z*.008f,foot-z*.019f,.0095f,0xa5aaa9,6);
            nuts.Rod(foot-z*.018f,foot-z*.024f,.0057f,0x696b6c,8);
        }
    }

    static void Chevron(Piece p,Section q,Vector3 front,int direction)
    {
        const float span=.76f;
        // Face the same traffic on either verge. Flip the artwork in U only.
        p.Built["sign"].Rect(front,q.R*span,-q.U*span,White,-q.F,
            -.125f*direction,.125f,new((direction>0?8f:7f)*.125f,.875f));
        ReadOnlySpan<Vector2> corners=[new(-.37f,-.37f),new(.37f,-.37f),new(.37f,.37f),new(-.37f,.37f)];
        var d=new Die(front,q.R,q.U,q.F);
        d.Stop(p.Built["galva"],corners,0,.012f,.026f,.008f,0x71777a,3);
        d.Roll(p.Near["galva"],corners,0x92979a,
            [(0,.011f,.026f),(0,.031f,.026f),(.003f,.035f,.023f),(.011f,.035f,.017f),(.011f,.016f,.017f)],3);
        for(int row=-1;row<=1;row+=2){
            var axis=d.At(0,row*.234f*span,.018f);
            p.Near["galva"].Box(axis,V(.481f,.06f,.012f),0x7d8383,q.Basis,.413f);
            p.Close["iron"].Box(axis+q.U*.029f,V(.483f,.005f,.016f),0x57595a,q.Basis);
            for(int i=-1;i<=1;i+=2){
                var bolt=d.At(.34f*i,.34f*row,.012f);
                p.Close["galva"].Rod(bolt,bolt+q.F*.004f,.012f,0x424744,10);
                p.Close["steel"].Rod(bolt+q.F*.003f,bolt+q.F*.009f,.0075f,0x98989b,6);
            }
        }
    }
}
