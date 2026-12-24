using Godot;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.HighCoast;
using static Kammweg.Nautical;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>Outer basin and the training wall. All coordinates in the same harbour
/// survey frame as the island banks and the swept tracks of the two vessels.</summary>
public sealed partial class Shipping
{
    readonly List<(MeshInstance3D node,Vector3 centre,float phase)> marks=[];
    internal static readonly Vector2[] Spars=[
        new(6250,-2294),new(6230,-1548),new(5277,-2023),new(4617,-1602),
        new(5900,-2270),new(6464,-3161),new(6767,-3544),new(6702,-3889),
        new(6780,-2585),new(6936,-3834),new(7230,-3658)];
    static readonly Basis YardBasis=new(U,Y,D);
    static Vector3 Stone(float t)=>Out(7061+t*519,-3797+OffsetAlongBank(t));
    static float OffsetAlongBank(float t)=>75*Sin(t*2.52f)-Max(0,t-.624f)*423;

    public static void CheckHarbour(System.Action<Vector3,float> test)
    {
        foreach(var p in Spars)test(Out(p.X,p.Y),1.41f);
        for(int i=0;i<256;i++)test(Stone(i/255f),15);
        for(int i=0;i<789;i++)test(Out(6810+i,-3900),12);
    }
    void OuterYard()
    {
        for(int j=0;j<Spars.Length;j++){
            var point=Spars[j];
            bool red=(j%3==0||j==4||j==7||j==9);
            uint rgb=red?0xb8331du:0x218362u;
            Model buoy=new();
            var plate=buoy["plating"];var rigging=buoy["iron"];
            plate.Rod(Y*-.51f,Y*.74f,1.31f,rgb,21,true,1.22f);
            plate.Rod(Y*.74f,Y*1.04f,1.22f,rgb,21,true,.81f);
            rigging.Rod(Y*-.23f,Y*.154f,1.347f,0x423e31,22);
            for(int k=0;k<4;k++){
                var d=Heading(k*.5f*PI);
                rigging.Beam(d*.68f+Y*.94f,d*.284f+Y*2.94f,.121f,.102f,rgb);
                rigging.Beam(d*.68f+Y+X*.016f,Heading((k+1)*.5f*PI)*.37f+Y*2.42f,.058f,.077f,rgb);
            }
            plate.Rod(Y*2.68f,Y*2.78f,.49f,rgb,16);
            plate.Rod(Y*2.77f,Y*3.18f,.362f,rgb,12,true,red?.37f:.09f);
            buoy[red?"red":"marker"].Rod(Y*3.13f,Y*3.42f,.131f,red?0xff392au:0x69ffa3u,9);
            Glare.Sprite(buoy["glare"],Y*3.29f,Y,2.4f,red?0xff3031u:0x37ffa4u,-9);
            var position=Out(point.X,point.Y);
            var node=buoy.Put(root,mats,"Starboard"+j,position,16);
            node.ExtraCullMargin=6;node.CastShadow=Shadow.Off;
            marks.Add((node,position,j*1.746f));
        }

        // A wave barrier of individually rotated interlocking four-arm units.
        Model cell=new();Surface concrete=cell["slab"];
        for(int j=0;j<4;j++){
            var n=j==3?Y:Heading(j*Tau/3)*.94281f-Y*.33333f;
            concrete.Rod(-n*.082f,n*2.13f,.974f,0xaeaaa1,7,true,.514f,1.83f);
        }
        models.Add("tetrapod",cell,3600,0,Shadow.Off,16);
        Dice r=new(94145);
        var breaker=new Model();
        var scatter=new Scatter();
        var edge=breaker["form"];var wash=breaker["coastbreak"];
        for(int s=0;s<231;s++){
            float t=s/230f;
            var p=Stone(t);var q=Stone(t+.00437f);
            var right=Flat(q-p).Normalized().Cross(Y);
            edge.Beam(p-Y*2.72f,q-Y*2.72f,10.22f,11.38f,0x787263,Y,3.8f);
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<2;j++){
                    var a=p+right*(side*r.Range(5.4f,8.7f))+Y*r.Range(-.491f,1.18f);
                    Pilotage.Stones(breaker,a,V(r.Range(2.6f,4.71f),r.Range(1.46f,2.52f),r.Range(2.1f,3.31f)),
                        Rot(r.Range(-.5f,.5f),r.Range(0,Tau),r.Range(-.49f,.31f)),s*7+j);
                }
                float sz=r.Range(.83f,1.51f);
                scatter.Place("tetrapod",p+right*r.Range(2.71f,6.56f)*side+Y*r.Range(2.05f,3.85f),
                    Rot(r.Range(-PI,PI),r.Range(-PI,PI),r.Range(-PI,PI))*Basis.FromScale(Vector3.One*sz),
                    Blend(0x858882,0xe6e1d3,r.Next()));
                wash.Quad(p+right*(side*8.46f),q+right*(side*8.46f),q+right*(side*18.6f),p+right*(side*18.6f),
                    White,Y,2.3f,1,new(2.3f*s,0));
            }
        }
        var lamp=Stone(0);
        edge.Rod(lamp-Y*4,lamp+Y*4.86f,7.36f,0xa9a397,28,true,6.79f,3.25f);
        edge.Rod(lamp+Y*4.82f,lamp+Y*5.25f,6.82f,0x4b4842,30,true,6.8f,3.47f);
        for(int i=0;i<3;i++)
            breaker["plating"].Rod(lamp+Y*(5+i*4.22f),lamp+Y*(9.22f+i*4.22f),2.57f-i*.31f,i==1?0xc22e25u:0xf9f8efu,30,true,2.26f-i*.31f);
        var iron=breaker["iron"];
        iron.Rod(lamp+Y*17.53f,lamp+Y*17.98f,2.55f,0x202c2e,30);
        iron.Rod(lamp+Y*17.97f,lamp+Y*20.39f,1.26f,0x222f3a,20);
        for(int i=0;i<16;i++){
            Vector3 n=Heading(PI*i*.125f);
            iron.Rod(lamp+Y*17.92f+n*2.51f,lamp+Y*19.31f+n*2.51f,.049f,0x313039,7);
            iron.Rod(lamp+Y*17.92f+n*1.27f,lamp+Y*20.39f+n*1.27f,.044f,0x8b9892,6);
        }
        for(int i=0;i<3;i++)iron.Torus(lamp+Y*(18.33f+i*.439f),Y,2.51f,.042f,0x373c39,22,6);
        breaker["plating"].Rod(lamp+Y*20.31f,lamp+Y*21.62f,1.57f,0x304438,25,true,.37f);
        iron.Rod(lamp+Y*21,lamp+Y*22.71f,.096f,0x252928,8);
        Glare.Sprite(breaker["glare"],lamp+Y*21.869f,Y,6.9f,0xc0ffe0,-9);
        breaker.Put(root,mats,"Training bank",default,16).CastShadow=Shadow.Off;
        models.Put(root,scatter);
        GrainHarbour();
    }
    void Swell()
    {
        foreach(var (marker,at,phase) in marks){
            var t=clock*1.07f+phase;
            marker.Position=at+Y*(.17f*Sin(t)+.069f*Sin(2*t));
            marker.Basis=Rot(.066f*Cos(t*1.73f),phase,.083f*Sin(t*.69f));
        }
    }
}
