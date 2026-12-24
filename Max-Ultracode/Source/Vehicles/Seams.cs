using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Knows which part of which mesh belongs to which piece. Whole fittings go by the place of
/// their middle, the large plates of the mask are torn along the cracks between the cells.</summary>
public sealed class Seams
{
    readonly Breakage set;readonly Tarpaulin tarp;readonly TruckSpec truck;readonly Tractor type;readonly Body load;
    readonly float plane,axle,foot,head,lamp;readonly Vector2 lampLow,lampHigh;
    public Seams(Breakage parts,TruckSpec spec,Tractor tractor,Body body,Tarpaulin curtain=null)
    {
        set=parts;tarp=curtain;truck=spec;type=tractor;load=body;plane=spec.Front;axle=-spec.Base;
        foot=type==Tractor.Brannar?1.918f:type==Tractor.Rovant?1.96f:2.012f;
        head=type==Tractor.Brannar?2.968f:type==Tractor.Rovant?3.04f:3.127f;
        lamp=parts.Cells[0].Y;
        (lampLow,lampHigh)=type switch{Tractor.Veldra=>(new Vector2(.56f,.41f),new Vector2(1.29f,.99f)),
            Tractor.Rovant=>(new Vector2(.66f,.43f),new Vector2(1.29f,1.61f)),_=>(new Vector2(.6f,.38f),new Vector2(1.29f,.95f))};
    }
    static bool Left(Vector3 p)=>p.X<0;
    bool Lamp(in Cutting.Item t)
    {
        float a=Min(Abs(t.Low.X),Abs(t.High.X)),b=Max(Abs(t.Low.X),Abs(t.High.X));
        return a>lampLow.X&&b<lampHigh.X&&t.Low.Y>lampLow.Y&&t.High.Y<lampHigh.Y&&t.Low.X*t.High.X>0&&t.High.Z<plane+.35f;
    }
    public int Sort(string mesh,in Cutting.Item t,string material)
    {
        var c=t.Centre;float z=c.Z-plane,x=Abs(c.X),y=c.Y;int right=Left(c)?0:1;
        switch(mesh){
            case "Nose":
                if(Lamp(t))return Piece.Mask+right;
                return t.Hold==Grip.Rigid?set.Cell(c):Piece.Unsorted;
            case "ScreenBlade0":return Piece.WiperLeft;
            case "ScreenBlade1":return Piece.WiperRight;
            case "OutsideGlass":return Piece.MirrorLeft+right;
            case "Sleeper":
            {
                float reach=Max(Abs(t.Low.X),Abs(t.High.X));
                if(reach>1.335f&&t.Low.Y>1.55f&&y<head+.1f&&z<1.35f&&t.Low.X*t.High.X>0)return Piece.MirrorLeft+right;
                if(material=="windscreen")return x>.95f?Piece.PaneLeft+right:Piece.Screen;
                if(t.Low.Z<plane+.12f&&t.Low.Y>head-.16f&&t.High.Y<head+.26f&&t.High.Z<plane+.75f)return t.Hold==Grip.Rigid||t.Low.X*t.High.X>0?Piece.VisorLeft+right:Piece.Unsorted;
                if(y>truck.Height-.13f&&t.Low.Y>truck.Height-.19f&&z<1.5f&&material!="coach"&&material!="window"){
                    if(Abs(c.X+.736f)<.12f&&t.Long>.02f&&Abs(c.Z-(plane+(type==Tractor.Brannar?.861f:type==Tractor.Rovant?1.043f:1.079f)))<.3f&&t.Wide<.2f)return Piece.Aerial;
                    if(z>.35f&&z<1.32f&&(type==Tractor.Brannar||z<.95f))return Piece.Bow;
                }
                if(type==Tractor.Brannar&&c.X>.86f&&Abs(c.Z-axle-.8f)<.38f&&y>truck.Height-.95f&&t.High.X<1.3f&&t.Wide<.45f&&t.Low.Y>2.2f&&material!="coach")return Piece.Intake;
                if(x>.84f&&t.High.Y<1.29f&&c.Z>axle-1.26f&&c.Z<axle-.52f)return Piece.StepLeft+right;
                if(x>.8f&&t.High.Y<1.3f&&c.Z>axle+.38f&&t.Hold!=Grip.Strip)return Piece.SkirtLeft+right;
                return 0;
            }
            case "Consignment":
                if(load==Body.Curtain&&tarp!=null){
                    if(material=="curtain")return Piece.Unsorted;
                    // Straps with their buckles hang on the hem of the curtain.
                    if(t.Long<.4f&&x>1.215f&&x<1.33f&&t.Low.Y>1.17f&&t.High.Y<1.79f&&material is "enclosure" or "brushed" or "tow_iron" or "cloth"&&t.Hold!=Grip.Sheet&&Belt(c.Z,out _))return Piece.Belts;
                }
                if(load==Body.Curtain)return t.High.Z<-1.36f&&y>1.42f&&y<3.6f&&x<1.12f?Piece.Headboard:0;
                if(load==Body.Tanker){
                    // The saddles are welded to the frame and stay on it when the tank breaks loose.
                    bool rack=material=="deck"||t.Hold==Grip.Rigid&&y<2f&&x<1.02f&&material is "enclosure" or "alloy" or "tow_iron"&&Saddle(c.Z);
                    return rack?Piece.Stay:Piece.Load;
                }
                if(load==Body.Container){
                    float rear=Catalog.Tail[2]-.119f;
                    // The blind plate behind the leaves would close the box after the doors have flown open.
                    if(material=="enclosure"&&t.High.X-t.Low.X>2f&&t.High.Y-t.Low.Y>2f&&t.Low.Z>rear-.2f)return Piece.Gone;
                    bool door=t.Low.Z>rear-.105f&&x<1.16f&&y>1.44f&&y<3.88f&&(t.Low.X*t.High.X>-.0001f||t.High.X-t.Low.X<.08f);
                    return door?Piece.LeafLeft+(c.X<.001f?0:1):Piece.Load;
                }
                if(material=="webbing"||t.Long<.3f&&material is "exposed" or "alloy" or "tow_iron" or "enclosure" or "ribs"&&Lashings.Ratchet(c)!=null)return Piece.Webbing;
                return Piece.Load+(c.Z<1.23f?0:c.Z<6.735f?1:2);
            case "Ladder":case "Bogie":case "Coolers":case "Lining":return 0;
            // What hangs on the wall of the cab goes with the plate of the mask in front of it.
            case "Firewall":return Piece.Behind+set.Cell(c)-Piece.Mask;
            case "Hold":return Piece.Load;
            case "Backing":return Piece.Headboard;
            case "Stakes":return material=="sawn"?Piece.Unsorted:Piece.Webbing;
        }
        if(mesh=="CabAccessories"){
            // Radio, flask, cup, glasses and papers lie loose on the shelf in front of the passenger.
            var p=c-V(truck.DriverX+.802f,truck.Eye+(type==Tractor.Rovant?-.244f:type==Tractor.Brannar?-.272f:-.256f),truck.EyeZ-1.025f);
            if(t.High.Y-c.Y+p.Y>.0165f||p.Y>.001f&&t.Low.Y-c.Y+p.Y>-.0035f&&t.Thick<.02f&&Abs(p.X)<.47f&&t.Long<.42f){
                (float at,int id)[] row=type==Tractor.Rovant?[(-.356f,0),(-.175f,1),(.066f,2),(.337f,3)]:type==Tractor.Brannar?[(-.243f,0),(.192f,1),(.344f,2)]:[(-.337f,0),(-.108f,1),(.131f,2),(.38f,3)];
                int best=0;float least=9;foreach(var (at,id) in row)if(Abs(p.X-at)<least){least=Abs(p.X-at);best=id;}
                if(least<.17f&&p.Y>-.02f)return Piece.Thing+best;
            }
            return 0;
        }
        // The rest is the interior. Its own pillars and lockers stand proud of the painted shell,
        // from outside only the furniture inside the shell is shown.
        return t.Long>.055f&&t.Low.X>-1.12f&&t.High.X<1.12f&&t.High.Y<truck.Height-.32f&&t.Low.Z>plane+.2f+Sat(t.High.Y-1.9f)*.2f
            &&t.High.Z<axle+1.05f&&t.Low.Y>1.1f&&material!="suit"?0:Piece.Outer;
    }
    static bool Saddle(float z)
    {
        const float front=-1.477f+.421f;float end=Catalog.Tail[1]-.586f-.421f;
        foreach(int j in new[]{1,3,5,6})if(Abs(z-Lerp(front,end,j/7f))<.24f)return true;
        return false;
    }
    bool Belt(float z,out float middle)
    {
        const int n=24;float end=Catalog.Tail[0]-.123f,step=(end-Tarpaulin.Front)/n;
        float k=(z-Tarpaulin.Front)/step;int j=(int)Floor(k);middle=Tarpaulin.Front+(j+.5f)*step;
        return j>=0&&j<n&&Abs(z-middle)<.09f;
    }
    public void Tear(string mesh,string material,int id,List<(int piece,Func<Vector3,float> edge)> seams)
    {
        if(id==0&&mesh=="Sleeper"&&material=="coach"){
            // The closed boxes of the shell have walls and lids in the middle of the room.
            var low=V(-1.1f,foot-.03f,plane+.42f);var high=V(1.1f,head+.02f,axle+.4f);
            seams.Add((Piece.Gone,p=>{var q=(p-(low+high)*.5f).Abs()-(high-low)*.5f;return Max(q.X,Max(q.Y,q.Z));}));
            return;
        }
        if(id!=Piece.Unsorted)return;
        if(mesh=="Stakes"){
            float end=Catalog.Tail[0]-.123f;
            for(int i=0;i<Stakes.Slats;i++){
                var s=Stakes.Slat(i,end);bool left=(i&1)==0;
                seams.Add((Piece.Slat+i,p=>{
                    float cut=(left?s.z1:s.z0)+Stakes.Fibre(p.Y,s.seed);
                    float f=Max(Abs(p.Y-s.y)-.2f,-s.side*p.X);
                    return left?Max(f,Max(s.z0-.05f-p.Z,p.Z-cut)):Max(f,Max(cut-p.Z,p.Z-s.z1-.05f));
                }));
            }
            return;
        }
        if(mesh=="Nose"){
            for(int i=0;i<set.Cells.Length;i++){int cell=i;seams.Add((Piece.Mask+i,p=>set.Edge(cell,p)));}
        }else if(mesh=="Consignment"&&tarp!=null)tarp.Seams(Piece.Canvas,seams);
        else if(mesh=="Sleeper"){
            seams.Add((Piece.VisorLeft,p=>p.X+.17f+.05f*Sin(p.Y*31+1)+.018f*Sin(p.Y*97)));
            seams.Add((Piece.VisorRight,_=>-1));
        }
    }
    /// <summary>Lamps and mirror heads consist of dozens of small bodies. They share one mount, or
    /// the reflector would leave its glass behind.</summary>
    public Vector3? Mount(string mesh,Vector3 c)
    {
        float s=Sign(c.X),x=Abs(c.X);
        if(mesh=="Nose"&&x>lampLow.X&&x<lampHigh.X&&c.Y>lampLow.Y&&c.Y<lampHigh.Y&&c.Z<plane+.25f){
            float top=type==Tractor.Rovant&&c.Y>1.02f?.27f:0,low=type==Tractor.Rovant&&c.Y<=1.02f?-.27f:0;
            return V(s*.93f,lamp+top+low,plane-.02f);
        }
        if(mesh is "Sleeper" or "OutsideGlass"&&x>1.335f&&c.Y>1.7f){
            var at=c.Y>head-.68f?V(s*(type==Tractor.Rovant?1.456f:1.482f),head-.402f,c.Z):V(s*(type==Tractor.Rovant?1.456f:1.482f),head-.862f,c.Z);
            at.Z=axle-truck.Tip+.42f;return at;
        }
        if(mesh=="Consignment"&&load==Body.Lowbed)return Lashings.Ratchet(c);
        if(mesh=="Consignment"&&tarp!=null&&x>1.2f&&c.Y>1.17f&&c.Y<1.79f&&Belt(c.Z,out float z))return V(s*Tarpaulin.Out,1.5f,z);
        return null;
    }
}
