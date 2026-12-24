using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Numbers of the pieces which can come off. The front mask of the tractor is plastic and
/// breaks along a net of cracks, the other pieces leave their mounts whole.</summary>
public static class Piece
{
    public const int Gone=-1,None=0,Mask=1,Masks=20,MirrorLeft=24,MirrorRight=25,VisorLeft=26,VisorRight=27,Bow=28,
        SkirtLeft=29,SkirtRight=30,StepLeft=31,StepRight=32,Aerial=33,WiperLeft=34,WiperRight=35,Intake=36,
        PaneLeft=37,PaneRight=38,Screen=39,Headboard=40,Load=50,Stay=60,LeafLeft=61,LeafRight=62,Behind=70,Outer=98,Unsorted=99,Belts=100,Webbing=110,Thing=120,Slat=130,Canvas=200;
}

/// <summary>A piece with its place on the undamaged vehicle, the crush it survives and, once it is
/// off, the rigid body which carries it.</summary>
public sealed class Shard
{
    public int Id;
    public Host Host;
    public Vector3 Low=V(99,99,99),High=V(-99,-99,-99);
    public Vector3 Home;public float Weight=5,Limit=.4f,Shock=99;
    /// <summary>Mount which holds the piece by one corner before it falls, and for how long.</summary>
    public Vector3 Mount;public float Hang;
    public Chunk Body;
    /// <summary>Axes of the undamaged vehicle seen from the rigid body.</summary>
    public Transform3D Grip;
    public bool Known=>High.X>=Low.X;
    public Vector3 Centre=>(Low+High)*.5f;
    public void Take(ReadOnlySpan<Vector3> points){foreach(var p in points){Low=Low.Min(p);High=High.Max(p);}}
}

/// <summary>Decides when a piece leaves the vehicle and gives it a body. The place of a piece on the
/// front tells how hard it is pressed, no moment is scripted.</summary>
public sealed class Breakage
{
    public readonly SortedDictionary<int,Shard> Parts=[];
    readonly TruckSpec truck;readonly Tractor type;
    public readonly Vector3[] Cells;
    public float Plane=>truck.Front;
    public Breakage(TruckSpec spec,Tractor tractor)
    {
        truck=spec;type=tractor;
        float lamp=type==Tractor.Rovant?1.0f:type==Tractor.Veldra?.69f:.665f,cheek=type==Tractor.Rovant?1.68f:1.38f;
        // Middle of every cell of the mask: lamps, corners of the bumper, plate, grille, bonnet, cheeks.
        Cells=[V(-.93f,lamp,0),V(.93f,lamp,0),V(-.98f,.3f,0),V(.98f,.3f,0),V(-.02f,.31f,0),
            V(-.46f,.7f,0),V(.4f,.76f,0),V(-.08f,1.04f,0),V(-.42f,1.33f,0),V(.45f,1.38f,0),
            V(-.62f,1.72f,0),V(.06f,1.69f,0),V(.66f,1.74f,0),V(-1.08f,cheek,0),V(1.08f,cheek,0),V(.02f,.62f,0)];
        for(int i=0;i<Cells.Length;i++){
            float hold=Hash(i*37+11);
            bool light=i<2;
            Add(Piece.Mask+i,Host.Cab,light?7.5f:4+5*hold,light?.3f:.17f+.26f*hold,light?31:19+13*Hash(i*53+7));
        }
        for(int s=0;s<2;s++){
            Add(Piece.MirrorLeft+s,Host.Cab,9,.3f,21.5f+s*2);
            Add(Piece.VisorLeft+s,Host.Cab,6,.62f,30);
            Add(Piece.SkirtLeft+s,Host.Cab,8,.07f,99);
            Add(Piece.StepLeft+s,Host.Cab,21,.95f,99);
            Add(Piece.WiperLeft+s,Host.Cab,1.6f,.8f,99);
        }
        Add(Piece.Bow,Host.Cab,19,.9f,23.5f);Add(Piece.Aerial,Host.Cab,.4f,.8f,99);Add(Piece.Intake,Host.Cab,9,1.5f,99);
        for(int s=0;s<2;s++)Add(Piece.PaneLeft+s,Host.Cab,1,.42f,99);
        Add(Piece.Headboard,Host.Trailer,140,99,99);
        for(int i=0;i<Stakes.Slats;i++)Add(Piece.Slat+i,Host.Trailer,3.2f,99,99);
    }
    void Add(int id,Host host,float weight,float limit,float shock)=>Parts[id]=new(){Id=id,Host=host,Weight=weight,Limit=limit,Shock=shock};
    /// <summary>A crack is not a straight cut. The place is shaken before the nearest cell is found.</summary>
    static Vector2 Crack(Vector3 p)
    {
        float a=.030f*Sin(p.Y*23+p.X*7)+.013f*Sin(p.X*61-p.Y*37)+.006f*Sin(p.Y*139+p.X*83);
        float b=.030f*Sin(p.X*21-p.Y*9+1.7f)+.013f*Sin(p.Y*57+p.X*41)+.006f*Sin(p.X*151-p.Y*67);
        return new(p.X+a,p.Y+b);
    }
    static float Far(Vector2 q,Vector3 s){float x=q.X-s.X,y=(q.Y-s.Y)*1.12f;return x*x+y*y;}
    public int Cell(Vector3 p)
    {
        var q=Crack(p);int best=0;float d=99;
        for(int i=0;i<Cells.Length;i++){float e=Far(q,Cells[i]);if(e<d){d=e;best=i;}}
        return Piece.Mask+best;
    }
    /// <summary>Negative inside the cell. Every point has exactly one cell, so the rims of two
    /// neighbours fit together.</summary>
    public float Edge(int cell,Vector3 p)
    {
        var q=Crack(p);float own=Far(q,Cells[cell]),other=99;
        for(int i=0;i<Cells.Length;i++)if(i!=cell)other=Min(other,Far(q,Cells[i]));
        return Sqrt(own)-Sqrt(other);
    }
    /// <summary>Distance to the nearest crack of the mask.</summary>
    public float Rim(Vector3 p)
    {
        var q=Crack(p);float a=99,b=99;
        for(int i=0;i<Cells.Length;i++){float e=Far(q,Cells[i]);if(e<a){b=a;a=e;}else if(e<b)b=e;}
        return Sqrt(b)-Sqrt(a);
    }
    readonly List<int> free=[];
    /// <summary>One look at all the mounts. Returns the pieces which have just come off.</summary>
    public List<int> Step(Shape shape)
    {
        free.Clear();
        var w=shape.Wreck;var face=w.Body.Face;float v0=w.Entry;
        foreach(var s in Parts.Values){
            if(s.Body!=null||!s.Known)continue;
            var c=s.Centre;
            bool off;
            if(s.Id>=Piece.Slat)off=Leant(w,s);
            else if(s.Id==Piece.Headboard)off=w.Breached;
            else{
                float press=face.Sample(Math.Clamp(c.X,-1.24f,1.24f),c.Y);
                var flank=c.X<0?w.Body.Left:w.Body.Right;
                float rub=Abs(c.X)>.8f?flank.Sample(c.Z,c.Y):0;
                off=press>s.Limit||w.Since>.05f+.06f*Hash(s.Id*91)&&v0>s.Shock;
                if(s.Id is Piece.MirrorLeft or Piece.MirrorRight)off|=rub>.03f;
                else if(s.Id is Piece.SkirtLeft or Piece.SkirtRight)off=rub>s.Limit&&v0>12;
                else if(s.Id is Piece.StepLeft or Piece.StepRight)off|=rub>.16f;
                else if(s.Id is Piece.PaneLeft or Piece.PaneRight)off|=rub>.045f;
                else off|=rub>.11f&&v0>11;
            }
            if(off){Release(s,shape);free.Add(s.Id);}
        }
        return free;
    }
    /// <summary>Tells whether the curtain in front of a place has gone. A board stays in its pockets
    /// as long as the sheet still covers it.</summary>
    public Func<Vector3,bool> Torn;
    // A reel lies against the board. Its ends jump out of the pockets.
    Chunk pusher;Vector3 shove;
    bool Leant(Wreck w,Shard s)
    {
        if(w.Swell[s.Centre.X<0?0:1]<.012f||Torn?.Invoke(s.Centre)==false)return false;
        var a=w.TrailerPose*s.Low;var b=w.TrailerPose*s.High;
        foreach(var c in w.Cargo){
            if(!c.Drum)continue;
            for(int k=0;k<=6;k++){
                var p=a.Lerp(b,k/6f);var l=c.R.Transposed()*(p-c.X);
                if(Abs(l.X)>c.Half.X+.04f||l.Y*l.Y+l.Z*l.Z>(c.Half.Y+.03f)*(c.Half.Y+.03f))continue;
                pusher=c;shove=c.Speed(p);return true;
            }
        }
        return false;
    }
    void Release(Shard s,Shape shape)
    {
        var w=shape.Wreck;var mass=shape.Body(s.Host);var pose=shape.Pose(s.Host);
        // The box round the bent piece, in the axes of the metal at its middle.
        var c=s.Centre;
        // Mask plates are long to the rear on the flanks, the body follows their front.
        var o=shape.Bend(s.Host,c,0,out _);var turn=shape.Turn(s.Host,c);
        Vector3 lo=V(99,99,99),hi=-lo;var back=turn.Transposed();
        for(int i=0;i<27;i++){
            var p=V(M.Lerp(s.Low.X,s.High.X,(i%3)*.5f),M.Lerp(s.Low.Y,s.High.Y,(i/3%3)*.5f),M.Lerp(s.Low.Z,s.High.Z,(i/9)*.5f));
            var q=back*(shape.Bend(s.Host,p,0,out _)-o);lo=lo.Min(q);hi=hi.Max(q);
        }
        var half=((hi-lo)*.44f).Max(V(.025f,.025f,.025f));
        o+=turn*((lo+hi)*.5f);
        var body=new Chunk(pose*new Transform3D(turn,o),half,s.Weight){Id=200+s.Id,Bounce=.17f,Rub=.5f};
        float v0=w.Entry,k=Sat(v0/25);int h=s.Id*7;
        float side=Abs(c.X)<.12f?(Hash(h+5)<.5f?-1:1):Sign(c.X);
        // Pressed plates are squeezed out along the wall, away from the middle and upwards.
        Vector3 fly=s.Id switch{
            Piece.MirrorLeft or Piece.MirrorRight=>V(side*1.7f,.6f,-.21f*v0),
            Piece.VisorLeft or Piece.VisorRight=>V(side*(.6f+2*k),1.2f+1.8f*k,-.12f*v0),
            Piece.Bow=>V(.5f,1.6f,-.34f*v0),Piece.Aerial=>V(0,1,-.3f*v0),
            Piece.SkirtLeft or Piece.SkirtRight=>V(side*1.5f,.9f,.6f),
            Piece.StepLeft or Piece.StepRight=>V(side*(1+1.4f*k),.5f,.8f),
            Piece.Headboard=>V(.5f,.4f,.8f),
            >=Piece.Slat=>V(side*(.8f+1.6f*Hash(h)),.4f+1.4f*Hash(h+1),(Hash(h+2)-.5f)*2),
            _=>V(side*(.5f+Abs(c.X)*2.6f*(.35f+k)+1.6f*k*Hash(h)),(.3f+2.6f*Hash(h+1))*(.35f+k)*(c.Y>.6f?1:.5f),(.5f+2.2f*Hash(h+2))*(.3f+k))};
        body.V=mass.Speed(body.X)*(s.Id<Piece.MirrorLeft?.25f:.6f)+mass.R*fly;
        body.W=mass.R*V((Hash(h+3)-.5f)*(3+11*k),(Hash(h+4)-.5f)*(3+9*k),(Hash(h+6)-.5f)*(4+10*k));
        if(s.Id>=Piece.Slat&&pusher!=null){body.V=shove*(.85f+.3f*Hash(h+9))+mass.R*fly;body.W*=.35f;pusher=null;}
        w.Scrap.Add(body);
        s.Body=body;s.Grip=body.Pose.AffineInverse()*pose;
    }
    public void Clear(){foreach(var s in Parts.Values){s.Body=null;}}
}
