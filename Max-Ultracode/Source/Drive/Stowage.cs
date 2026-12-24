using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Cargo of the four semitrailers. Each piece is held by its lashings with a limited
/// force, then slides on the real deck, bulges the headboard and can leave the trailer.</summary>
public sealed partial class Wreck
{
    public readonly List<Chunk> Cargo=new(12);
    public Shelf[] Shelves=[];
    readonly List<Hold> holds=[];
    /// <summary>Permanent bulge of the headboard behind the left and right half of the load.</summary>
    public readonly float[] Bulge=new float[2];
    public bool Breached;
    /// <summary>Dent of the rear wall of the cab from cargo or from the trailer, left and right.</summary>
    public readonly float[] Stern=new float[2];
    float board,limit,boardForce,boardTop;
    sealed class Hold
    {
        public Vector3 Home;public float Strength,Slack,Slip,Worn;public bool Snapped;
    }
    /// <summary>True once the lashings or locks of this piece have parted.</summary>
    public bool Parted(int i)=>holds[i].Snapped;
    /// <summary>Stowed pose of a piece in the axes of the semitrailer.</summary>
    public Transform3D HomePose(int i)=>new(Cargo[i].Drum?RZ(PI*.5f):Basis.Identity,holds[i].Home);
    public float Slip(int i)=>holds[i].Slip;
    void Piece(Vector3 centre,Vector3 half,float tons,float strength,float slack,bool upright=false)
    {
        var pose=Trailer.Pose*new Transform3D(upright?RZ(PI*.5f):Basis.Identity,centre);
        var c=new Chunk(pose,half,tons*1000,upright){Id=Cargo.Count,Bounce=.04f,Rub=.42f};
        c.V=Trailer.Speed(c.X);c.W=Trailer.W;
        Cargo.Add(c);
        holds.Add(new(){Home=centre,Strength=strength*9.81f,Slack=slack});
    }
    public void Lade()
    {
        Cargo.Clear();holds.Clear();
        float tail=Catalog.Tail[(int)Load];
        switch(Load){
            case Kammweg.Body.Curtain:
                // Reels of paper on end, two abreast. Friction mats and lock bars hold them.
                for(int i=0;i<4;i++)for(int s=-1;s<=1;s+=2)
                    Piece(V(.612f*s,ReelBase+ReelHigh*.5f,ReelFront+1.19f*i),V(ReelHigh*.5f,ReelRadius,ReelRadius),1.64f,11,.24f,true);
                Shelves=[new(Trailer,V(-1.24f,.9f,-1.6f),V(1.24f,ReelBase,tail))];
                board=-1.52f;limit=.52f;boardForce=4.1e5f;boardTop=3.9f;
                break;
            case Kammweg.Body.Tanker:
                Piece(V(0,2.49f,(tail-2.06f)*.5f),V(1.16f,1.06f,(tail+.89f)*.5f),26,11.5f,.26f);
                Cargo[0].Soft=.021f;
                Shelves=[new(Trailer,V(-1.27f,.8f,-1.5f),V(1.27f,1.4f,tail))];
                board=-99;break;
            case Kammweg.Body.Container:
                Piece(V(0,2.6605f,tail-.119f-6.096f),V(1.219f,1.2955f,6.096f),24.4f,13,.52f);
                Cargo[0].Soft=.0085f;Rack=0;Leaves[0]=new();Leaves[1]=new();
                Shelves=[new(Trailer,V(-1.27f,.8f,-1.6f),V(1.27f,1.36f,tail))];
                board=-99;break;
            default:
                Piece(V(0,1.435f+.235f,-.123f),V(.96f,.235f,.9f),2.4f,10.5f,.2f);
                Piece(V(0,.695f+.852f,4.851f),V(.97f,.852f,1.28f),9.4f,11,.23f);
                Piece(V(0,1.304f+.764f,8.85f),V(.99f,.764f,1.31f),7.9f,11,.25f);
                Shelves=[new(Trailer,V(-1.25f,.95f,-1.42f),V(1.25f,1.435f,2.9f)),new(Trailer,V(-1.25f,.35f,2.9f),V(1.25f,.695f,6.6f)),
                    new(Trailer,V(-1.25f,.75f,6.6f),V(1.25f,1.304f,tail))];
                board=-1.23f;limit=.34f;boardForce=2.9e5f;boardTop=1.98f;
                break;
        }
        // Frame and rear wheels of the tractor carry whatever has slid over the front of the deck.
        Shelves=[..Shelves,new(Tractor,V(-1.27f,.42f,-Truck.Base-.35f),V(1.27f,1.06f,Truck.Rear+.1f))];
    }
    public const float ReelRadius=.585f,ReelHigh=2.12f,ReelBase=1.335f,ReelFront=-.905f;
    /// <summary>Doors of the container: opening angle and whether the cams have let go.</summary>
    public struct Leaf{public float Angle,Rate;public bool Free;}
    public readonly Leaf[] Leaves=new Leaf[2];
    /// <summary>Lasting lean of the box, metres sideways per metre of height.</summary>
    public float Rack;
    /// <summary>Turn of a door about its hinges, on the undamaged semitrailer.</summary>
    public Transform3D Open(int i)
    {
        float side=i==0?-1:1;var pin=V(side*1.13f,0,Catalog.Tail[2]-.135f);var turn=RY(side*Leaves[i].Angle);
        return new(turn,pin-turn*pin);
    }
    Vector3 boxSpeed;float boxTurn;
    void Swing(Chunk c,float h)
    {
        var back=c.R.Transposed();var a=back*((c.V-boxSpeed)/h);boxSpeed=c.V;
        a=a.Clamp(V(-260,-260,-260),V(260,260,260));
        float spin=(back*c.W).Y,twist=Math.Clamp((spin-boxTurn)/h,-90,90);boxTurn=spin;
        // A sharp push from the side leans the frame of the box. The cams of the doors are the first to give way.
        if(Abs(a.X)>26)Rack+=(Math.Clamp(-a.X*.00055f,-.075f,.075f)-Rack)*Min(1,h*70)*(Abs(a.X*.00055f)>Abs(Rack)?1:0);
        for(int i=0;i<2;i++){
            ref var d=ref Leaves[i];float side=i==0?-1:1;
            if(!d.Free){
                float load=Abs(a.Z)+Abs(a.X)*1.3f+Abs(twist)*4;
                if(Abs(Rack)>.022f+.012f*i||load>(i==0?85:130)&&Slip(0)>.4f)d.Free=true;
                continue;
            }
            // A plate on a hinge: the box runs away from under it, the turn of the box throws it out.
            float reach=.62f,s=Sin(d.Angle),k=Cos(d.Angle);
            var arm=V(-side*k*reach,0,s*reach);var feel=-a-back*Y*9.81f;
            feel+=V(-spin*spin*(side*1.15f+arm.X),0,-spin*spin*(c.Half.Z+arm.Z))*-1;
            var open=V(side*s,0,k);
            float pull=feel.Dot(open)-side*twist*(1.15f*k+reach);
            d.Rate+=(pull/(reach*1.33f)-d.Rate*1.7f-Sign(d.Rate)*Min(.9f,Abs(d.Rate)/h))*h;
            d.Rate=Math.Clamp(d.Rate,-9,9);d.Angle+=d.Rate*h;
            if(d.Angle<0){d.Angle=0;d.Rate*=-.22f;}
            if(d.Angle>4.55f){d.Angle=4.55f;d.Rate*=-.25f;}
        }
    }
    // Rear wall of the cab in the axes of the tractor.
    float Back=>-Truck.Base+1.1f+CabShift.Z;
    /// <summary>What the bunk can give up on one side. The rear wall never comes past the eyes.</summary>
    public float Berth(int side)=>Math.Clamp(Back-Datum-Body.Face.Sample(side==0?-.62f:.62f,2.4f)-.56f,.03f,.62f);
    float Sideways=>Load switch{Kammweg.Body.Curtain=>.40f,Kammweg.Body.Tanker=>.75f,Kammweg.Body.Container=>.55f,_=>.55f};
    void Stow(float h)
    {
        for(int i=0;i<Cargo.Count;i++){
            var c=Cargo[i];
            if(c.Asleep&&Asleep)continue;
            c.Wake();
            var hold=holds[i];
            c.V-=Y*(9.81f*h);
            var rail=Trailer.Speed(c.X);
            var slip=c.V-rail;
            var rest=Trailer.Local(c.X)-hold.Home;
            hold.Slip=Max(hold.Slip,rest.Length());
            if(!hold.Snapped){
                // Forwards the load stands against the headboard and the lock bars, sideways only the straps
                // and the friction hold it.
                var way=Trailer.R.Transposed()*slip;way.X/=Sideways;
                float speed=way.Length();
                if(speed>1e-5f)c.V-=slip*Min(1,hold.Strength*h/speed);
                var turn=c.W-Trailer.W;
                float rate=turn.Length();
                if(rate>1e-5f)c.W-=turn*Min(1,hold.Strength*.9f*h/rate);
                if(Load==Kammweg.Body.Container&&hold.Slip>hold.Worn+.02f&&hold.Slip>.09f){
                    // The pins hold, the corner castings above them give way.
                    hold.Worn=hold.Slip;float side=(Trailer.R.Transposed()*slip).X>0?1:-1,deep=Min(.24f,.05f+.62f*(hold.Slip-.06f));
                    c.Bruise(c.At(V(side*c.Half.X,-c.Half.Y,-c.Half.Z)),c.R*V(-side*.5f,.42f,.75f).Normalized(),1.6f+Sqrt(deep/c.Soft),.5f,.42f);
                }
                if(hold.Slip>hold.Slack){
                    hold.Snapped=true;
                    if(Load==Kammweg.Body.Tanker){
                        // The tank tears off its saddles, their edges plough into the belly and buckle the shell.
                        float to=(Trailer.R.Transposed()*slip).X>=0?1:-1;
                        void Gouge(float x,float y,float z,float deep)=>c.Bruise(c.At(V(x,y,z)),c.R*V(-x*.75f,-y*.8f,.42f).Normalized(),1.6f+Sqrt(deep/c.Soft),.5f,.52f);
                        float k=Min(.36f,.07f+.0115f*Entry);
                        Gouge(-to*.86f,-.68f,-c.Half.Z+1.25f,k);Gouge(to*.74f,-.76f,-c.Half.Z+2.9f,k*.62f);Gouge(-to*.6f,-.86f,c.Half.Z-3.4f,k*.5f);
                    }
                    if(Load==Kammweg.Body.Container){
                        // The pin tears its corner casting out of the lower frame.
                        float side=(Trailer.R.Transposed()*slip).X>0?1:-1,deep=Min(.4f,.12f+.012f*Entry);
                        c.Bruise(c.At(V(side*c.Half.X,-c.Half.Y,-c.Half.Z)),c.R*V(-side*.52f,.34f,.78f).Normalized(),1.6f+Sqrt(deep/c.Soft),.5f,.62f);
                        c.Bruise(c.At(V(-side*c.Half.X,-c.Half.Y,-c.Half.Z)),c.R*V(side*.4f,.5f,.76f).Normalized(),1.6f+Sqrt(deep*.55f/c.Soft),.5f,.5f);
                    }
                }
            }
        }
        for(int pass=0;pass<2;pass++){
            for(int i=0;i<Cargo.Count;i++){
                for(int j=i+1;j<Cargo.Count;j++)Collide(Cargo[i],Cargo[j]);
                Decks(Cargo[i],h);
                Bulkhead(Cargo[i],h);
                Cabin(Cargo[i],h);
                // The concrete has the last word, whatever pushes from behind.
                Barriers(Cargo[i]);
            }
        }
        for(int i=0;i<Cargo.Count;i++){
            var c=Cargo[i];
            Barriers(c);
            bool stand=Ground(c)|deckTouch[i];
            if(Load==Kammweg.Body.Container)Swing(c,h);
            c.Drift(h);
            c.Rest(h,stand&&Trailer.V.LengthSquared()<.002f);
        }
    }
    readonly bool[] deckTouch=new bool[16];
    /// <summary>How far the load has pushed the left and right curtain out, and whether it tore.</summary>
    public readonly float[] Swell=new float[2];
    public readonly bool[] Ripped=new bool[2];
    const float Holding=19000,Stretch=.24f;
    // Roof bows and the lashed curtains hold a reel which is still between the front and the doors.
    // The curtain with its posts bears about the weight of a reel, then the cloth rips.
    void Hoop(Chunk c,float h)
    {
        var at=Trailer.Local(c.X);
        if(at.Z<-1.45f||Abs(at.X)>1.5f||at.Y<1.2f||at.Y>4.4f)return;
        Span<Vector3> hull=stackalloc Vector3[8];
        for(int k=0;k<3;k++){
            var n=k==0?Y:k==1?X:-X;
            float edge=k==0?3.9f:1.245f;int side=k==1?1:0;
            if(k>0&&Ripped[side])continue;
            int m=c.Hull(Trailer.R*-n,hull);
            for(int i=0;i<m;i++){
                float over=Trailer.Local(hull[i]).Dot(n)-edge;
                if(over<=0)continue;
                if(k==0){c.Meet(hull[i],Trailer.R*-n,over,Trailer.Speed(hull[i]),.3f,.02f);continue;}
                Swell[side]=Max(Swell[side],over);
                if(over>Stretch){Ripped[side]=true;break;}
                var out1=Trailer.R*n;float ram=(c.Speed(hull[i])-Trailer.Speed(hull[i])).Dot(out1);
                float hold=Holding*S(0,.05f,over)*h*.5f/m;
                if(ram<0)hold*=.3f;
                c.Kick(hull[i]-c.X,out1*-Min(hold,Max(ram,.05f)*c.Weight*.5f));
            }
        }
    }
    void Decks(Chunk c,float h)
    {
        if(Load==Kammweg.Body.Curtain)Hoop(c,h);
        Span<Vector3> hull=stackalloc Vector3[8];
        int n=c.Hull(Trailer.R.Y,hull);
        deckTouch[c.Id]=false;
        foreach(var s in Shelves){
            for(int i=0;i<n;i++){
                var p=s.Body.Local(hull[i])-s.Centre;
                var over=p.Abs()-s.Half;
                if(over.X>=0||over.Y>=0||over.Z>=0)continue;
                // The top wins near the rim, the load is carried and not pushed off.
                var face=over.Y>-.16f&&p.Y>0?Y:Exit(p,s.Half);
                c.Meet(hull[i],s.Body.R*face,-face.Abs().Dot(over),s.Body.Speed(hull[i]),c.Rub,.05f);
                deckTouch[c.Id]=true;
            }
            if(!c.Drum){Lip(c,s);Riser(c,s);}
        }
    }
    // A crate which slides on the low deck meets the neck with its flat front, none of its corners
    // are inside the step then.
    void Riser(Chunk c,in Shelf s)
    {
        if(s.Body!=Trailer)return;
        var back=c.R.Transposed();var push=s.Body.R.Z;
        // Side of the crate which faces the step.
        var facing=back*push;int k=(int)facing.Abs().MaxAxisIndex();
        for(int i=-2;i<=2;i++)for(int j=0;j<2;j++){
            var world=s.Body.At(s.Centre+V(s.Half.X*.36f*i,j==0?s.Half.Y-.02f:-s.Half.Y+.06f,s.Half.Z));
            var l=back*(world-c.X);var over=l.Abs()-c.Half;
            if(over.X>=0||over.Y>=0||over.Z>=0||l[k]*facing[k]>0)continue;
            float deep=(c.Half[k]-Abs(l[k]))*Abs(facing[k]);
            if(deep>.62f)continue;
            c.Meet(world,push,deep,s.Body.Speed(world),c.Rub,.03f);
        }
    }
    // Half over the rim of the deck a box rests on the edge, where none of its corners touch.
    void Lip(Chunk c,in Shelf s)
    {
        var back=c.R.Transposed();
        for(int i=-2;i<=2;i++)Rest(V(s.Half.X*.45f*i,s.Half.Y,-s.Half.Z),s);
        if(s.Body!=Trailer)return;
        const int along=8;
        for(int side=-1;side<=1;side+=2)for(int i=0;i<=along;i++)Rest(V(side*s.Half.X,s.Half.Y,s.Half.Z*(2f*i/along-1)),s);
        void Rest(Vector3 p,in Shelf s)
        {
            var world=s.Body.At(s.Centre+p);
            var l=back*(world-c.X);var over=l.Abs()-c.Half;
            if(over.X>=0||over.Y>=0||over.Z>=0||l.Y>0)return;
            c.Meet(world,s.Body.R.Y,-over.Y,s.Body.Speed(world),c.Rub,.04f);
            deckTouch[c.Id]=true;
        }
    }
    // A plastic wall: it follows the load at a constant force and tears past the limit.
    void Bulkhead(Chunk c,float h)
    {
        if(board<-50)return;
        Span<Vector3> hull=stackalloc Vector3[8];
        var normal=Trailer.R.Z;
        int n=c.Hull(normal,hull);
        for(int i=0;i<n;i++){
            var p=Trailer.Local(hull[i]);
            if(p.Y>boardTop+.05f||p.Y<1||Abs(p.X)>1.3f)continue;
            int side=p.X<0?0:1;
            float over=board-p.Z;
            if(over<=0||over>1.1f)continue;
            float ram=-(c.Speed(hull[i])-Trailer.Speed(hull[i])).Dot(normal);
            if(ram>1)c.Knock=Max(c.Knock,ram*.7f);
            if(Bulge[side]<limit){
                if(over>Bulge[side]){
                    Bulge[side]=Min(limit+.01f,over);
                    Bulge[1-side]=Max(Bulge[1-side],Bulge[side]*.55f);
                    float j=Min(boardForce/n*h*.5f,Max(0,ram)*c.Weight*.5f);
                    c.Kick(hull[i]-c.X,normal*j);
                    if(Bulge[side]>=limit)Breached=true;
                }else if(ram>0)c.Kick(hull[i]-c.X,normal*(ram*c.Weight*.1f));
            }else if(ram>0)c.Kick(hull[i]-c.X,normal*(Min(ram*c.Weight*.3f,boardForce*.16f*h)));
        }
    }
    void Cabin(Chunk c,float h)
    {
        Span<Vector3> hull=stackalloc Vector3[8];
        var normal=Tractor.R.Z;
        int n=c.Hull(normal,hull);
        for(int i=0;i<n;i++){
            var p=Tractor.Local(hull[i]);
            if(Abs(p.X)>1.2f||p.Y<1.05f||p.Y>Truck.Height-.1f)continue;
            float over=Back-p.Z;
            // Behind the driver the bunk is folded up against the seats, nothing comes further than that.
            if(over<=0||over>Max(.8f,Back-Datum-Body.Face.Sample(p.X,Min(p.Y,3))-.1f))continue;
            int side=p.X<0?0:1;float give=Berth(side);
            if(over>Stern[side])Stern[side]=Min(give,over);
            float ram=-(c.Speed(hull[i])-Tractor.Speed(hull[i])).Dot(normal);
            if(ram<=0)continue;
            c.Knock=Max(c.Knock,ram*.8f);
            // The cab is softer than a tank end, the dent follows the push and not a single blow.
            if(c.Soft>0)c.Bruise(c.At(c.R.Transposed()*(hull[i]-c.X)*V(.25f,.6f,1)),normal,1.6f+ram*.62f,.46f);
            float yield=(over<give*.8f?3.6e5f:over<give?2.2e6f:1.4e7f)/n;
            float j=Min(yield*h*.5f,ram*c.Weight*.5f);
            c.Kick(hull[i]-c.X,normal*j);
            if(!Asleep)Tractor.Kick(hull[i],normal*(-j*.35f));
        }
    }
    static void Collide(Chunk a,Chunk b)
    {
        float reach=a.Half.Length()+b.Half.Length();
        if(a.X.DistanceSquaredTo(b.X)>reach*reach)return;
        if(a.Drum&&b.Drum){
            var (p,q)=Closest(a.X,a.R.X*(a.Half.X-.12f),b.X,b.R.X*(b.Half.X-.12f));
            var d=p-q;float gap=d.Length()-a.Half.Y-b.Half.Y;
            if(gap>=0||d.LengthSquared()<1e-6f)return;
            var n=d.Normalized();
            Pair(a,b,q+n*b.Half.Y,n,-gap);
            return;
        }
        Corners(a,b);Corners(b,a);
        static void Corners(Chunk a,Chunk b)
        {
            Span<Vector3> hull=stackalloc Vector3[8];
            var inv=b.R.Transposed();
            int count=a.Hull((a.X-b.X).Normalized(),hull);
            for(int i=0;i<count;i++){
                var p=inv*(hull[i]-b.X);
                var over=p.Abs()-b.Half;
                if(over.X>=0||over.Y>=0||over.Z>=0)continue;
                var face=Exit(p,b.Half);
                Pair(a,b,hull[i],b.R*face,-face.Abs().Dot(over));
            }
        }
        static (Vector3,Vector3) Closest(Vector3 p,Vector3 u,Vector3 q,Vector3 v)
        {
            var w=p-q;
            float a=u.Dot(u),b=u.Dot(v),c=v.Dot(v),d=u.Dot(w),e=v.Dot(w),det=a*c-b*b;
            float s=det>1e-5f?Math.Clamp((b*e-c*d)/det,-1,1):0;
            float t=c>1e-6f?Math.Clamp((b*s+e)/c,-1,1):0;
            s=a>1e-6f?Math.Clamp((b*t-d)/a,-1,1):0;
            return (p+u*s,q+v*t);
        }
        static void Pair(Chunk a,Chunk b,Vector3 p,Vector3 n,float depth)
        {
            var ra=p-a.X;var rb=p-b.X;
            var v=a.Speed(p)-b.Speed(p);
            float vn=v.Dot(n);
            float k=1/a.Weight+1/b.Weight+n.Dot(a.Turn(ra.Cross(n)).Cross(ra)+b.Turn(rb.Cross(n)).Cross(rb));
            if(vn<0){
                a.Knock=Max(a.Knock,-vn*.8f);
                float j=-vn/k;
                a.Kick(ra,n*j);b.Kick(rb,n*-j);
                v=a.Speed(p)-b.Speed(p);v-=n*v.Dot(n);
                float s=v.Length();
                if(s>.001f){
                    v/=s;
                    float f=Min(s/(1/a.Weight+1/b.Weight)*.3f,.34f*j);
                    a.Kick(ra,v*-f);b.Kick(rb,v*f);
                }
            }
            float share=b.Weight/(a.Weight+b.Weight),fix=Max(0,depth-.003f)*.24f;
            a.X+=n*(fix*share);b.X-=n*(fix*(1-share));
        }
    }
}
