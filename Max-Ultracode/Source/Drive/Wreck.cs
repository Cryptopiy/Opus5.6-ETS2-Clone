using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Rigid body in the lane frame of the test site. Vehicle axes have their origin on
/// the road below the rear axle or the kingpin, the same as the driven pose.</summary>
public sealed class Mass
{
    public float Weight;
    public Vector3 Centre,Inertia;
    public Vector3 X,V,W;
    public Basis R=Basis.Identity;
    Vector3 force,torque;
    public Vector3 Origin=>X-R*Centre;
    public Transform3D Pose=>new(R,Origin);
    public Vector3 At(Vector3 local)=>X+R*(local-Centre);
    public Vector3 Local(Vector3 world)=>R.Transposed()*(world-X)+Centre;
    public Vector3 Speed(Vector3 world)=>V+W.Cross(world-X);
    public void Place(Transform3D pose,Vector3 velocity,Vector3 spin)
    {
        R=pose.Basis.Orthonormalized();X=pose.Origin+R*Centre;V=velocity;W=spin;
        force=torque=Vector3.Zero;
    }
    public void Push(Vector3 at,Vector3 f){force+=f;torque+=(at-X).Cross(f);}
    public void Twist(Vector3 t)=>torque+=t;
    public Vector3 Turn(Vector3 t)=>R*((R.Transposed()*t)/Inertia);
    public void Kick(Vector3 at,Vector3 j){V+=j/Weight;W+=Turn((at-X).Cross(j));}
    public void Forces(float h)
    {
        V+=(force/Weight-Y*9.81f)*h;W+=Turn(torque)*h;
        W=W.LimitLength(7);V=V.LimitLength(45);
        force=torque=Vector3.Zero;
    }
    public void Drift(float h)
    {
        X+=V*h;
        float a=W.Length()*h;
        if(a>1e-9f)R=(new Basis(W.Normalized(),a)*R).Orthonormalized();
    }
}

/// <summary>Plastic probes over one side of a vehicle. Every probe looks out of the panel and
/// remembers how far the concrete has travelled past the original datum plane.</summary>
public sealed class Net
{
    public readonly float[] U,H;
    public readonly Vector3 Out;
    public readonly Vector3[] Rest;
    public readonly float[] Lift,Yield,Depth,Set;
    public readonly float Core,Reach,Spring;
    public readonly bool Front;
    public int Count=>Rest.Length;
    public Net(bool front,float side,float datum,float[] along,float[] rows,float core,float spring,Func<float,float,(float lift,float yield)> metal)
    {
        Front=front;U=along;H=rows;Core=core;Spring=spring;Reach=core+.62f;
        Out=front?-Z:X*side;
        int n=along.Length*rows.Length;
        Rest=new Vector3[n];Lift=new float[n];Yield=new float[n];Depth=new float[n];Set=new float[n];
        for(int j=0;j<rows.Length;j++)for(int i=0;i<along.Length;i++){
            int k=j*along.Length+i;
            Rest[k]=front?V(along[i],rows[j],datum):V(side*datum,rows[j],along[i]);
            (Lift[k],Yield[k])=metal(along[i],rows[j]);
        }
    }
    static int Cell(float[] axis,float x,out float t)
    {
        int i=0;
        while(i<axis.Length-2&&x>axis[i+1])i++;
        t=Sat((x-axis[i])/(axis[i+1]-axis[i]));
        return i;
    }
    public float Sample(float u,float h)
    {
        int i=Cell(U,u,out float a),j=Cell(H,h,out float b),n=U.Length,k=j*n+i;
        return Lerp(Lerp(Depth[k],Depth[k+1],a),Lerp(Depth[k+n],Depth[k+n+1],a),b);
    }
    public float Deepest(float low=0,float high=9)
    {
        float d=0;
        for(int k=0;k<Count;k++)if(Rest[k].Y>=low&&Rest[k].Y<=high)d=Max(d,Depth[k]);
        return d;
    }
}

/// <summary>Contact of one tyre. Load is the share of weight at rest, Sink the lost radius.</summary>
public sealed class Tread
{
    public Mass Body;
    public Vector3 Home,Shift,At,Slip;
    public float Load,Rate,Damp,Sink,Toe,Lean,Travel,Force,Lock,Burst;
    public int Side;
    public bool Steering,Semi,Flat,Lost;
}

public readonly record struct Touch(Vector3 At,Vector3 Normal,Vector3 Slip,float Force,bool Rail,bool Trailer,bool Side);

/// <summary>Tractor and semitrailer after the first touch. The energy goes into probes with a
/// constant yield force, so the depth grows with the square of the speed. Nothing is scripted:
/// lift, yaw and folding of the combination follow from the forces.</summary>
public sealed partial class Wreck
{
    public const float Step=.001f;
    const float Elastic=.012f,Concrete=.42f,Beam=36000;
    public readonly Mass Tractor=new(),Trailer=new();
    public readonly Net Nose,Left,Right,Head,Port,Starboard;
    public readonly Tread[] Treads;
    /// <summary>Shape of the tractor and of the semitrailer after the hit, in their own axes.</summary>
    public readonly Fold Body,Box;
    public readonly Slab[] Walls;
    public readonly Strike Hit;
    public readonly TruckSpec Truck;
    public readonly Kammweg.Body Load;
    public readonly float Datum;
    public readonly System.Collections.Generic.List<Touch> Touches=new(96);
    readonly Vector3 king,pin;
    readonly Vector3[] belly,keel;
    readonly float grip;
    public float Clock,Since,Entry,Peak,Alpha=1;
    public bool Struck,Asleep;
    bool bite;
    float carry,quiet,printed;
    Vector3 window;float windowAt;
    Transform3D wasTractor,wasTrailer;
    public Transform3D TractorPose=>Alpha>=1?Tractor.Pose:wasTractor.InterpolateWith(Tractor.Pose,Alpha);
    public Transform3D TrailerPose=>Alpha>=1?Trailer.Pose:wasTrailer.InterpolateWith(Trailer.Pose,Alpha);

    // Shares of the crush force over the height. The rails of the frame carry
    // most of it, the cab above them is a box of thin sheet.
    static readonly (float y,float share)[] Bands=[(.40f,.33f),(.80f,.47f),(1.25f,.085f),(1.75f,.04f),
        (2.25f,.02f),(2.75f,.025f),(3.12f,.03f)];
    const float Crushing=5.5e6f;
    public Wreck(TruckSpec truck,Kammweg.Body load,Slab[] walls,Strike hit,float wet,float snow)
    {
        Truck=truck;Load=load;Walls=walls;Hit=hit;
        grip=.74f-.24f*wet-.43f*snow;Wetness=wet;
        king=V(0,truck.Hitch,truck.Kingpin);pin=V(0,truck.Hitch,0);
        float tons=5500+Catalog.Tons[(int)load]*1000,bogie=Catalog.PivotRear[(int)load],tail=Catalog.Tail[(int)load];
        Tractor.Weight=truck.Mass;
        Tractor.Centre=V(0,1.04f,-(truck.Tandem?.565f:.672f)*truck.Base);
        Tractor.Inertia=V(3.17f,3.09f,1.04f)*truck.Mass;
        Trailer.Weight=tons;
        Trailer.Centre=V(0,load switch{Kammweg.Body.Curtain=>1.68f,Kammweg.Body.Tanker=>1.8f,Kammweg.Body.Container=>1.7f,_=>1.32f},bogie*.69f);
        Trailer.Inertia=V(11.6f,11.6f,1.12f)*tons;

        Datum=truck.Front-.11f;
        float glass=truck.Base==3.55f?2.012f:truck.Base==3.74f?1.96f:1.918f;
        float rake=truck.Base==3.55f?.231f:truck.Base==3.74f?.166f:.109f;
        float Recess(float x,float y)
        {
            float s=y<.6f?.012f:y<1?.034f:y<1.5f?.067f:y<2?.082f:.13f+rake*Sat((y-glass)/1.08f);
            if(y>3)s=.19f;
            x=Abs(x);
            return s+.052f*x*x+(x>1.05f?.06f:0);
        }
        float[] rows=new float[Bands.Length];
        for(int i=0;i<rows.Length;i++)rows[i]=Bands[i].y;
        float[] cols=[-1.5f,-1.2f,-.9f,-.6f,-.3f,0,.3f,.6f,.9f,1.2f,1.5f];
        float[] weight=[0,.07f,.095f,.15f,.145f,.08f,.145f,.15f,.095f,.07f,0];
        Nose=new(true,0,Datum,cols,rows,1.98f,Elastic,(x,y)=>{
            int i=(int)Round((x+1.5f)/.3f),j=Array.IndexOf(rows,y);
            return (Recess(x,y),Crushing*Bands[j].share*weight[i]);
        });
        float end=truck.Rear;
        var along=new float[16];
        for(int i=0;i<along.Length;i++)along[i]=Lerp(Datum+.2f,end-.12f,i/15f);
        (float,float) Flank(float z,float y)
        {
            float local=z+truck.Base;
            bool cab=local<1.33f;
            float wheel=Max(S(.62f,.38f,Abs(z)),S(.62f,.38f,Abs(z+truck.Base)));
            if(truck.Tandem)wheel=Max(S(.62f,.38f,Abs(Abs(z)-.67f)),S(.62f,.38f,Abs(z+truck.Base)));
            if(!cab&&y>1.3f)return (3,0);
            if(!cab&&y>1&&wheel<.5f)return (.42f,60000);
            float force=y switch{<.7f=>118000+150000*wheel,<1.3f=>92000,<2=>43000,<2.6f=>19000,_=>26000};
            return (cab?.012f:.036f,force);
        }
        float[] heights=[.55f,1.1f,1.7f,2.35f,3.05f];
        Left=new(false,-1,1.25f,along,heights,.72f,.011f,Flank);
        Right=new(false,1,1.25f,along,heights,.72f,.011f,Flank);

        bool low=load==Kammweg.Body.Lowbed;
        float[] deck=low?[1.35f,1.85f]:[1.3f,2.1f,2.9f,3.7f];
        Head=new(true,0,-1.6f,[-1.2f,-.9f,-.6f,-.3f,0,.3f,.6f,.9f,1.2f],deck,1.5f,Elastic,
            (_,y)=>(y<1.5f?.03f:.09f,y<1.5f?210000:46000));
        var length=new float[19];
        for(int i=0;i<length.Length;i++)length[i]=Lerp(-1.52f,tail-.08f,i/18f);
        float[] wall=low?[.55f,1.2f]:[.55f,1.24f,2.45f,3.68f];
        (float,float) Board(float z,float y)
        {
            if(y<1)return Abs(z-bogie)<2?(.05f,175000):z>2.6f?(.1f,45000):(3,0);
            if(y<1.3f)return (.012f,155000);
            return (.006f,y<3?(load==Kammweg.Body.Tanker?82000:34000):52000);
        }
        Port=new(false,-1,1.275f,length,wall,.66f,.011f,Board);
        Starboard=new(false,1,1.275f,length,wall,.66f,.011f,Board);

        Body=new(new(true,0,Datum,-1.65f,1.65f,23,.1f,4.1f,21),new(false,-1,1.25f,Datum,end+.2f,33,.1f,3.3f,17),
            new(false,1,1.25f,Datum,end+.2f,33,.1f,3.3f,17),2.72f,truck.Height);
        Box=new(new(true,0,-1.6f,-1.35f,1.35f,19,.3f,4.1f,20),new(false,-1,1.275f,-1.6f,tail+.05f,35,.3f,4.1f,20),
            new(false,1,1.275f,-1.6f,tail+.05f,35,.3f,4.1f,20),2.6f,low?1.95f:load==Kammweg.Body.Tanker?3.6f:3.98f);
        if(hit!=Strike.Glance)Body.Face.Graze=.07f;
        float share=tons*9.81f*(bogie-Trailer.Centre.Z)/bogie,rest=tons*9.81f-share;
        float ahead=(truck.Mass*9.81f*-Tractor.Centre.Z+share*-truck.Kingpin)/truck.Base;
        float drive=truck.Mass*9.81f+share-ahead;
        var set=new System.Collections.Generic.List<Tread>();
        void Axle(Mass body,float z,float x,float weightOn,bool steer,bool semi)
        {
            for(int i=-1;i<=1;i+=2){
                float n=weightOn*.5f,k=n/.074f;
                set.Add(new(){Body=body,Home=V(x*i,0,z),Load=n,Rate=k,Damp=2*.31f*Sqrt(k*n/9.81f),Side=i,Steering=steer,Semi=semi});
            }
        }
        Axle(Tractor,-truck.Base,1.016f,ahead,true,false);
        if(truck.Tandem){Axle(Tractor,-.67f,.87f,drive*.5f,false,false);Axle(Tractor,.67f,.87f,drive*.5f,false,false);}
        else Axle(Tractor,0,.87f,drive,false,false);
        for(int i=-1;i<=1;i++)Axle(Trailer,bogie+i*1.325f,1.012f,rest/3,false,true);
        Treads=set.ToArray();
        float roof=truck.Height-.12f,top=low?1.9f:load==Kammweg.Body.Tanker?3.5f:3.98f;
        belly=[V(-1.08f,.23f,truck.Front+.12f),V(1.08f,.23f,truck.Front+.12f),V(-1.1f,.31f,-truck.Base+.98f),V(1.1f,.31f,-truck.Base+.98f),
            V(-.46f,.57f,end-.1f),V(.46f,.57f,end-.1f),V(-1.1f,roof,truck.Front+.75f),V(1.1f,roof,truck.Front+.75f),
            V(-1.1f,roof,-truck.Base+1),V(1.1f,roof,-truck.Base+1)];
        keel=[V(-1.18f,1.12f,-1.45f),V(1.18f,1.12f,-1.45f),V(-.92f,.36f,2.35f),V(.92f,.36f,2.35f),
            V(-1.16f,.31f,tail-.1f),V(1.16f,.31f,tail-.1f),V(-1.2f,top,-1.4f),V(1.2f,top,-1.4f),V(-1.2f,top,tail-.2f),V(1.2f,top,tail-.2f)];
    }
    public void Begin(Transform3D tractor,Transform3D trailer,float speed)
    {
        Tractor.Place(tractor,tractor.Basis.Z*-speed,Vector3.Zero);
        Trailer.Place(trailer,trailer.Basis.Z*-speed,Vector3.Zero);
        Entry=speed;window=lastSpeed=Tractor.V;
        wasTractor=tractor;wasTrailer=trailer;
        CloseJoint();Lade();
    }
    /// <summary>Clear distance ahead of the front corners and along the flank.</summary>
    public static float Ahead(TruckSpec truck,Transform3D pose,Slab[] walls)
    {
        float gap=99;
        foreach(var wall in walls){
            if(wall.Rail)continue;
            for(int i=-2;i<=2;i++){
                float x=i*.62f;
                gap=Min(gap,wall.Gap(pose*V(x,.8f,truck.Front-.1f+(Abs(i)==2?.1f:0))));
            }
            for(int i=0;i<6;i++)for(int s=-1;s<=1;s+=2)
                gap=Min(gap,wall.Gap(pose*V(1.25f*s,.9f,Lerp(truck.Front+.25f,truck.Rear,i/5f))));
        }
        return gap;
    }
    public void Advance(float seconds)
    {
        carry+=Min(seconds,.1f);
        while(carry>=Step){
            carry-=Step;
            wasTractor=Tractor.Pose;wasTrailer=Trailer.Pose;
            Cycle();Loosen();
        }
        Alpha=carry/Step;
        foreach(var c in Scrap)c.Lag=wait+carry;
        foreach(var c in Cargo)c.Lag=wait+carry;
        Meter(seconds);
    }
    // A single sample per probe and frame is enough for sparks, dust and scars.
    void Note(Touch t)
    {
        if(Touches.Count<96)Touches.Add(t);
    }
    void Cycle()
    {
        Clock+=Step;
        if(Struck)Since+=Step;
        if(Asleep)return;
        bool sample=carry<Step;
        bite=false;
        Brakes();
        foreach(var t in Treads)Roll(t);
        foreach(var p in belly)Scrape(Tractor,p);
        foreach(var p in keel)Scrape(Trailer,p);
        foreach(var wall in Walls){
            Press(Tractor,Nose,wall,sample);
            Press(Tractor,Left,wall,sample);Press(Tractor,Right,wall,sample);
            Press(Trailer,Head,wall,sample);
            Press(Trailer,Port,wall,sample);Press(Trailer,Starboard,wall,sample);
            if(wall.Rail)continue;
            Edges(Tractor,Left,Right,Nose,wall);
            Edges(Trailer,Port,Starboard,Head,wall);
        }
        Saddle();
        if(sample||Clock-printed>=.005f){
            float step=Max(.03f,(Clock-printed)*9);printed=Clock;
            Body.Face.Track(Tractor,Walls,null,step);
            Body.Left.Track(Tractor,Walls,Body.Face,step);Body.Right.Track(Tractor,Walls,Body.Face,step);
            Box.Face.Track(Trailer,Walls,null,step);
            Box.Left.Track(Trailer,Walls,Box.Face,step);Box.Right.Track(Trailer,Walls,Box.Face,step);
        }
        Tractor.Forces(Step);Trailer.Forces(Step);
        CloseJoint();
        Tractor.Drift(Step);Trailer.Drift(Step);
        FrontAxle();
        if(Clock-windowAt>=.01f){
            Peak=Max(Peak,(Tractor.V-window).Length()/(Clock-windowAt)/9.81f);
            window=Tractor.V;windowAt=Clock;
        }
        bool still=Struck&&Since>1.1f&&Tractor.V.Length()+Trailer.V.Length()<.045f&&Tractor.W.Length()+Trailer.W.Length()<.03f;
        quiet=still?quiet+Step:0;
        if(quiet>.45f){
            Asleep=true;Tractor.V=Tractor.W=Trailer.V=Trailer.W=Vector3.Zero;
        }
    }
    // The hoses are torn and the spring brakes close. On a glancing hit the
    // combination keeps rolling and the brake is applied a moment later.
    void Brakes()
    {
        if(!Struck)return;
        float drive=Hit==Strike.Glance?S(.34f,1.05f,Since):S(.015f,.11f,Since);
        float bogie=Hit==Strike.Glance?S(.42f,1.2f,Since):S(.04f,.19f,Since);
        foreach(var t in Treads){
            float want=t.Semi?bogie:drive;
            if(t.Steering&&(t.Flat||t.Shift.Z>.1f))want=1;
            t.Lock=Max(t.Lock,want);
        }
    }
    void Roll(Tread t)
    {
        if(t.Lost){
            Scrape(t.Body,V(t.Home.X*.83f,.29f,t.Home.Z)+t.Shift,2.2f);
            t.Force=0;t.Slip=Vector3.Zero;return;
        }
        var p=t.Body.At(t.Home+t.Shift);
        t.At=p;
        var v=t.Body.Speed(p);
        float depth=-(p.Y+t.Sink);
        float force=t.Load+t.Rate*depth-t.Damp*v.Y;
        if(depth>.095f)force+=t.Rate*6*(depth-.095f);
        t.Travel=Math.Clamp(depth,-.074f,.105f);
        t.Force=force=Max(0,Min(force,t.Load*7));
        if(force<=0){t.Slip=Vector3.Zero;return;}
        var f=Flat(-t.Body.R.Z);
        if(f.LengthSquared()<.01f)return;
        f=f.Normalized();
        if(t.Toe!=0)f=f.Rotated(Y,t.Toe);
        var s=V(-f.Z,0,f.X);
        float ahead=Flat(v).Dot(f),aside=Flat(v).Dot(s);
        float limit=Lerp(Max(.35f,.085f*Abs(ahead)),.3f,t.Lock);
        var slip=f*(ahead*t.Lock)+s*aside;
        float size=slip.Length();
        t.Slip=size>.6f&&(t.Lock>.6f||size>limit)?slip:Vector3.Zero;
        sum.Skid+=t.Slip.Length()*Min(1.4f,force/t.Load)*Step;
        float mu=t.Flat?grip*.82f:grip;
        var push=slip*(-mu*force/Max(size,limit))-f*(Sign(ahead)*Sat(Abs(ahead)*3)*.009f*force);
        t.Body.Push(p,push+Y*force);
    }
    void Scrape(Mass body,Vector3 local,float scale=1)
    {
        var p=body.At(local);
        if(p.Y>=0)return;
        var v=body.Speed(p);
        float n=Max(0,scale*(-p.Y*1.6e6f-v.Y*5.2e4f));
        n=Min(n,9e5f);
        var flat=Flat(v);
        body.Push(p,Y*n-flat*(.51f*n/Max(.3f,flat.Length())));
        sum.Drag+=.51f*n*flat.Length()*Step;
    }
    // Side probes ahead of the fold already belong to the crushed nose.
    bool Consumed(Net side,int k)
    {
        if(side.Front)return false;
        bool semi=side==Port||side==Starboard;
        var front=semi?Head:Nose;
        var p=side.Rest[k];
        return p.Z<(semi?-1.6f:Datum)+front.Sample(Sign(p.X)*1.05f,p.Y)+.03f;
    }
    void Press(Mass body,Net net,in Slab wall,bool sample)
    {
        var dir=body.R*net.Out;
        for(int k=0;k<net.Count;k++){
            float yield=net.Yield[k];
            var rest=body.At(net.Rest[k]);
            if(!wall.Enter(rest-dir*net.Reach,dir,out float range,out var normal))continue;
            float travel=net.Reach-range;
            if(travel<=0)continue;
            float square=-normal.Dot(dir);
            if(square<.56f||Consumed(net,k))continue;
            // The far side of a block seen from inside the vehicle is not a contact of this panel.
            if(!net.Front&&travel>net.Depth[k]+.075f)continue;
            if(wall.Rail){
                // Two waves of sheet steel on posts. The rail bends away, the lorry is only marked.
                float push=Min(travel*2.4e5f,Beam)*(yield>0?1:0);
                var q=rest-dir*travel;
                var drag=body.Speed(q);
                if(drag.Dot(normal)>0)push*=.25f;
                drag-=normal*drag.Dot(normal);
                body.Push(q,normal*push-drag*(.3f*push/Max(.5f,drag.Length())));
                if(!net.Front)net.Depth[k]=Max(net.Depth[k],Min(travel,.035f));
                sum.Rail+=.3f*push*drag.Length()*Step;
                if(sample&&push>4000)Note(new(q,normal,drag,push,true,body==Trailer,!net.Front));
                continue;
            }
            if(!Struck){Struck=true;Since=0;Entry=Tractor.V.Length();windowAt=Clock;window=Tractor.V;}
            if(travel>net.Depth[k])net.Depth[k]=travel;
            float metal=travel-net.Lift[k];
            if(metal<=0||yield<=0)continue;
            float e=metal-net.Set[k];
            if(e<=0)continue;
            if(e>net.Spring){net.Set[k]=metal-net.Spring;e=net.Spring;}
            float force=yield*e/net.Spring*(1+(net.Front?.3f:.1f)*metal);
            if(travel>net.Core)force*=1+Min(7,(travel-net.Core)*26);
            var at=rest-dir*travel;
            var v=body.Speed(at);
            float closing=-v.Dot(normal);
            if(closing<0)force*=travel>net.Core-.3f?.07f:.27f;
            v+=normal*closing;
            float slide=v.Length();
            if(closing>0)sum.Crush+=force*square*closing*Step;
            sum.Rub+=.35f*force*square*slide*Step;
            float mu=net.Front?(Hit==Strike.Oblique?.62f:Concrete):.33f;
            body.Push(at,normal*(force*square)-v*(mu*force*square/Max(.5f,slide)));
            if(net==Nose)bite=true;
            if(sample&&force>yield*.2f)Note(new(at,normal,v,force,false,body==Trailer,!net.Front));
        }
    }
    // A vertical arris can pass between two probes. Test it against the box of the vehicle.
    void Edges(Mass body,Net left,Net right,Net front,in Slab wall)
    {
        float half=Abs(left.Rest[0].X),z0=front.Rest[0].Z,z1=left.U[^1]+.1f;
        for(int i=0;i<4;i++){
            var foot=wall.Pose*V((i&1)==0?-wall.Half.X:wall.Half.X,0,(i&2)==0?wall.Half.Z:-wall.Half.Z);
            float top=wall.Pose.Origin.Y+wall.Half.Y;
            for(int j=0;j<left.H.Length;j++){
                if(left.H[j]>top)break;
                var p=V(foot.X,left.H[j],foot.Z);
                var q=body.Local(p);
                if(Abs(q.X)>=half||q.Z<=z0||q.Z>=z1)continue;
                float side=Sign(q.X),depth=half-Abs(q.X);
                if(depth>.62f||q.Z<z0+front.Sample(side*1.05f,q.Y)+.12f)continue;
                var net=side<0?left:right;
                int row=j*net.U.Length,k=0;
                for(int n=1;n<net.U.Length;n++)if(Abs(net.U[n]-q.Z)<Abs(net.U[k]-q.Z))k=n;
                float yield=net.Yield[row+k];
                if(yield<=0)continue;
                if(!Struck){Struck=true;Since=0;Entry=Tractor.V.Length();}
                for(int n=Math.Max(0,k-1);n<=Math.Min(net.U.Length-1,k+1);n++)
                    net.Depth[row+n]=Max(net.Depth[row+n],depth-Abs(net.U[n]-q.Z)*.72f);
                float metal=depth-net.Lift[row+k],e=metal-net.Set[row+k];
                if(e<=0)continue;
                if(e>net.Spring){net.Set[row+k]=metal-net.Spring;e=net.Spring;}
                var normal=body.R*V(-side,0,0);
                var v=body.Speed(p);
                float closing=-v.Dot(normal);
                float force=1.9f*yield*e/net.Spring*(closing<0?.31f:1);
                if(depth>.5f)force*=4;
                v+=normal*closing;
                if(closing>0)sum.Crush+=force*closing*Step;
                sum.Rub+=.36f*force*v.Length()*Step;
                body.Push(p,normal*force-v*(.36f*force/Max(.5f,v.Length())));
            }
        }
    }
    // The plate of the fifth wheel carries roll. Pitch is free up to the stops.
    void Saddle()
    {
        var a=Tractor.R;var up=Trailer.R.Y;
        float roll=Asin(Math.Clamp(up.Dot(a.X),-1,1)),pitch=Asin(Math.Clamp(up.Dot(a.Z),-1,1));
        var spin=Trailer.W-Tractor.W;
        var twist=a.Z*(roll*2.7e6f-spin.Dot(a.Z)*1.35e5f);
        float over=pitch-Math.Clamp(pitch,-.235f,.235f);
        if(over!=0)twist-=a.X*(over*6e6f+spin.Dot(a.X)*2.2e5f);
        // A jack-knifed trailer rests its side against the corner of the cab.
        float fold=Rad(Yaw(-a.Z)-Yaw(-Trailer.R.Z));
        float jam=Abs(fold)-1.62f;
        if(jam>0)twist+=Y*(Sign(fold)*jam*5e6f-spin.Y*2e5f);
        Trailer.Twist(twist);Tractor.Twist(-twist);
    }
    void CloseJoint()
    {
        var a=Tractor.At(king);var b=Trailer.At(pin);
        var ra=a-Tractor.X;var rb=b-Trailer.X;
        var u=Tractor.Speed(a)-Trailer.Speed(b)+(a-b)*(.22f/Step);
        // Columns of the inverse mass at the pin.
        Vector3 Column(Vector3 e)=>e*(1/Tractor.Weight+1/Trailer.Weight)+
            Tractor.Turn(ra.Cross(e)).Cross(ra)+Trailer.Turn(rb.Cross(e)).Cross(rb);
        var k=new Basis(Column(X),Column(Y),Column(Z));
        var j=k.Inverse()*-u;
        Tractor.Kick(a,j);Trailer.Kick(b,-j);
    }
}
