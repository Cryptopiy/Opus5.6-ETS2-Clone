using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class Port
{
    static void BerthTools(Materials mats,Instances items)
    {
        var black=mats.Custom("conductor","conductor");
        black.SetShaderParameter("skin",mats.Tex("pitted.png"));
        black.SetShaderParameter("dust",mats.Tex("noise.png"));
        black.SetShaderParameter("wet_tex",mats.Tex("beading.png"));
        for(int i=0;i<3;i++){
            Winder(i,out var main,out var detail);
            items.Add("bobbin"+i,main,746);
            items.Add("bobbinT"+i,detail,173);
        }
        WaterMain(out var pipe,out var drill);
        items.Add("pipeway",pipe,428);
        items.Add("pipeclips",drill,162);
        FieldOffice(out var site,out var trim);
        items.Add("sitecabin",site,811);
        items.Add("sitefinish",trim,218);
    }
    // Local drum axis +Z, rotation of the radial cleats is independent of the chocks.
    static void Winder(int variant,out Model m,out Model fine)
    {
        m=new();fine=new();
        var oak=m["oakreel"];var steel=m["gunmetal"];var bore=m["lead"];
        var wood=fine["oakreel"];var strap=fine["scrap"];var nut=fine["gunmetal"];var iron=fine["iron"];
        var center=Y*2.067f;
        const float side=1.392f,outer=2.035f;
        float radius=variant==0?1.811f:variant==1?1.607f:1.381f;
        uint tint=variant==0?0xb39772u:variant==1?0x9f886cu:0xba9d76u;
        uint coat=variant==0?0x353639u:variant==1?0x292a2du:0x4a4741u;
        uint binding=variant==0?0x5d656cu:variant==1?0x715741u:0x675945u;
        float theta=new float[]{-.031f,.335f,1.0994f}[variant];
        var spin=RZ(theta);var u=spin.X;var v=spin.Y;
        m["conductor"].Rod(center-Z*side,center+Z*side,radius,coat,54,false);
        bore.Lathe(center,Z,[(1.599f,.193f),(1.602f,.148f),(-1.602f,.148f),(-1.599f,.193f)],0x29261f,26,false);
        Model markings=fine;
        for(int d=-1;d<=1;d+=2){
            var n=Z*d;
            var hub=center+n*side;
            var front=hub+n*.107f;
            oak.Lathe(hub,n,[(.006f,.162f),(.0f,2.008f),(.014f,outer),(.169f,outer),(.192f,2.018f),(.192f,1.911f),(.121f,1.911f),(.111f,.155f)],tint,59,false);
            var trim=hub+n*.179f;
            steel.Torus(trim,n,2.027f,.027f,binding,63,5);
            // Adjacent sectors are planked with opposing grain. Leave the axle hole clear.
            for(int j=0;j<4;j++){
                Vector3 a=spin*RZ(j*PI*.5f)*X;var b=Z.Cross(a);
                Vector3 Face(float x,float y)=>front+n*.025f+a*x+b*y;
                const float edge=1.93f;
                const int boards=10;
                for(int l=0;l<boards;l++){
                    float y0=.149f+l*.177f,y1=y0+.171f;
                    var r0=Sqrt(Max(.0f,edge*edge-y0*y0));var r1=Sqrt(Max(.0f,edge*edge-y1*y1));
                    uint raw=Blend(0x7d6040,tint,.569f+.429f*Hash(719*variant+d*219+37*l+j*7));
                    Vector3[] board=[Face(.071f,y0),Face(r0,y0),Face(r1,y1),Face(.071f,y1)];
                    wood.Quad(board[0],board[1],board[2],board[3],raw,n);
                    wood.Quad(board[0],board[1],board[1]-n*.027f,board[0]-n*.027f,raw,-b);
                    wood.Quad(board[3],board[2],board[2]-n*.027f,board[3]-n*.027f,raw,b);
                    if(l<8){
                        var bolt=Face(r0-.149f,y0+.081f);
                        iron.Rod(bolt-n*.014f,bolt+n*.009f,.019f,0x443626,6);
                    }
                }
                var cross=front+n*.066f;
                steel.Beam(cross+a*.159f,cross+a*1.918f,.316f,.096f,binding,n);
                nut.Beam(cross+a*.243f+n*.058f,cross+a*1.881f+n*.058f,.251f,.025f,0x75797c,n);
                for(int k=0;k<4;k++){
                    var pin=cross+a*(.321f+k*.463f)+n*.067f;
                    strap.Rod(pin-n*.014f,pin+n*.026f,.069f,0x815e34,12);
                    nut.Rod(pin+n*.022f,pin+n*.084f,.048f,0x6a5034,6);
                    iron.Rod(pin+n*.077f,pin+n*.109f,.024f,0x453526,8);
                }
            }
            steel.Lathe(front,n,[(-.037f,.234f),(.128f,.239f),(.165f,.203f),(.16f,.151f),(-.029f,.148f)],binding,27,false);
            for(int j=0;j<8;j++){
                var spot=front+n*.159f+.182f*(X*Sin(Tau*j/8)+Y*Cos(Tau*j/8));
                iron.Rod(spot,spot+n*.016f,.0123f,0x47361f,6);
            }
            Stamp(markings,4+variant,front+n*.029f+v*.897f-u*(d*.728f),u*(d*.763f),v*.387f);
            var ticket=front+n*.032f-v*.879f+u*(d*.879f);
            Stamp(markings,24+variant,ticket,u*(d*.342f),v*.208f);
            // Retaining wedges with through-pin and a rusting shoe wrapped over their nose.
            for(int i=-1;i<=1;i+=2){
                var root=V(0,.009f,1.277f*d);
                var a=X*i;
                Vector3 K(float x,float y)=>root+a*x+Y*y-n*.42f;
                oak.Plate([K(.423f,0),K(1.571f,0),K(1.345f,.476f),K(1.258f,.476f),K(.866f,.204f)],n*.841f,0x9d7e58);
                var corner=K(1.282f,.484f)+n*.639f;
                steel.Beam(corner,K(.481f,.052f)+n*.639f,.298f,.033f,0x666054,Y);
                nut.Beam(corner,K(1.582f,.038f)+n*.639f,.298f,.033f,0x746e5f,Y);
                var pin=K(1.179f,.203f)+n*.85f;
                nut.Rod(pin-n*.083f,pin+n*.044f,.058f,0x613e28,8);
                nut.Rod(pin+n*.041f,pin+n*.074f,.033f,0x7c5c37,6);
            }
        }
        // Longitudinal bearers support the timber cheeks.
        for(int i=-1;i<=1;i+=2){
            var p=V(i*.326f,.025f,0);
            oak.Box(p,V(.317f,.095f,3.376f),0x6e5c46);
        }
    }
}
