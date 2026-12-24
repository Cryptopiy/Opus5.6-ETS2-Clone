using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>Everything the blow throws out: chips of concrete, glass and lamp plastic, sparks,
/// dust, tyre smoke, steam, coolant on the road and the marks of locked wheels. The emitters read
/// the contacts of the solver, so the debris starts where the vehicles really touch.</summary>
public sealed partial class ImpactSite
{
    enum Stuff { Concrete, Lamp, Glass, Metal, Spark, Wood, Snow, Water, Paper }
    struct Flake
    {
        public Vector3 X,V,Spin,Theta,Size;
        public Color Tint;public float Radius,Life;public Stuff Kind;public bool Live,Asleep;
    }
    struct Puff
    {
        public Vector3 X,V;public float Size,Grow,Age,Life,Alpha,Seed,Turn,Lift;public Color Tint;
    }
    const int N=1500,Clouds=260,Tongues=34;
    readonly Flake[] shards=new Flake[N];
    readonly Puff[] puffs=new Puff[Clouds];
    readonly float[] shardData=new float[16*N],puffData=new float[20*Clouds];
    MultiMesh chips,sparks,haze,fire,clods;
    readonly float[] clodData=new float[16*N];
    readonly float[] fireData=new float[16*Tongues];
    readonly (Vector3 at,float age,float life,float size,float seed)[] tongues=new (Vector3,float,float,float,float)[Tongues];
    OmniLight3D flare,blaze;MeshInstance3D spill;ShaderMaterial fuel;
    float burning,leaking,glint,wetness,snowing,dark;Vector3 glow;
    readonly float[] sparkData=new float[16*N];
    Node3D debris;
    MeshInstance3D skid,pool;
    MultiMeshInstance3D chipNode,sparkNode,hazeNode;
    ShaderMaterial wet;
    int next,cloud,lamps;
    float clock,steam,smoke;
    Dice dice=new(4107);
    Wreck event_;
    readonly List<Vector4> hits=[];
    readonly Vector4[] scars=new Vector4[20];
    Vector4 rub;
    sealed class Trace{public readonly List<Vector3> L=[],R=[];public readonly List<float> A=[];public Vector3 Last;public bool On;}
    readonly List<Trace> traces=[];
    float drawn;
    /// <summary>For the sound stage.</summary>
    public float Burning=>root.Visible?burning:0;
    public float Pouring=>root.Visible&&leaking>0?S(0,1.2f,leaking)*S(58,30,leaking):0;
    public float Steaming=>root.Visible&&event_!=null&&event_.Depth>.3f?S(.25f,1.1f,event_.Since)*S(26,9,event_.Since):0;
    void Particles()
    {
        debris=new Node3D{Name="Debris",Visible=false};root.GetParent().AddChild(debris);
        var chip=new Model();
        var material=mats.Standard("fragment",.38f,.05f,true);
        chip["fragment"].Plate([V(-.62f,0,-.469f),V(.42f,-.08f,-.371f),V(.566f,.045f,.177f),V(-.15f,.0f,.59f)],Y*.42f,White);
        chips=new(){TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,InstanceCount=N,Mesh=chip.Bake(mats,"Shard")};
        debris.AddChild(chipNode=new(){Name="Splinters",Multimesh=chips,CustomAabb=new(V(-60,-3,-60),V(120,20,120))});
        // Snow from the roofs and crumbs of concrete are lumps, not plates.
        var lump=new Model();mats.Standard("clod",.94f);var crust=lump["clod"];
        crust.Ellipsoid(Vector3.Zero,Vector3.One*.5f,White,9,6);
        for(int i=0;i<crust.Count;i++){
            var p=crust.Points[i]*2;
            float k=1+.17f*Sin(p.X*5.1f+p.Y*3.3f+1)+.15f*Sin(p.Y*6.7f-p.Z*4.1f+2.2f)+.12f*Sin(p.Z*8.3f+p.X*6.7f+.6f);
            crust.Points[i]=p*(.5f*k);
        }
        crust.SmoothNormals();
        clods=new(){TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,InstanceCount=N,Mesh=lump.Bake(mats,"Clod")};
        debris.AddChild(new MultiMeshInstance3D{Name="Clods",Multimesh=clods,CustomAabb=new(V(-60,-3,-60),V(120,20,120))});
        var hot=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,VertexColorUseAsAlbedo=true,
            AlbedoColor=new Color(6.5f,3.1f,.95f),DisableFog=true};
        sparks=new(){TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,InstanceCount=N,
            Mesh=new BoxMesh{Size=Vector3.One,Material=hot}};
        debris.AddChild(sparkNode=new(){Name="Sparks",Multimesh=sparks,CastShadow=Shadow.Off,CustomAabb=new(V(-60,-3,-60),V(120,20,120))});
        var mist=mats.Custom("wreckhaze","wreckhaze");
        mist.SetShaderParameter("field",mats.Tex("noise.png"));
        haze=new(){TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,UseCustomData=true,InstanceCount=Clouds,
            Mesh=new QuadMesh{Size=Vector2.One,Material=mist}};
        debris.AddChild(hazeNode=new(){Name="Haze",Multimesh=haze,CastShadow=Shadow.Off,CustomAabb=new(V(-60,-3,-60),V(120,30,120))});
        var rubber=mats.Custom("wreckskid","wreckskid");rubber.SetShaderParameter("field",mats.Tex("noise.png"));rubber.RenderPriority=1;
        debris.AddChild(skid=new(){Name="Skid",CastShadow=Shadow.Off});
        wet=mats.Custom("wreckpool","wreckpool");wet.SetShaderParameter("field",mats.Tex("noise.png"));wet.RenderPriority=2;
        var flames=mats.Custom("wreckfire","wreckfire");flames.SetShaderParameter("field",mats.Tex("noise.png"));
        fire=new(){TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,InstanceCount=Tongues,Mesh=new QuadMesh{Size=Vector2.One,Material=flames}};
        debris.AddChild(new MultiMeshInstance3D{Name="Blaze",Multimesh=fire,CastShadow=Shadow.Off,CustomAabb=new(V(-60,-3,-60),V(120,30,120))});
        flare=new(){Name="SparkLight",LightColor=C(0xffa04a),OmniRange=9,OmniAttenuation=1.3f,LightEnergy=0,Visible=false,ShadowEnabled=false,LightVolumetricFogEnergy=.5f};
        blaze=new(){Name="FireLight",LightColor=C(0xff8a34),OmniRange=17,OmniAttenuation=1.15f,LightEnergy=0,Visible=false,ShadowEnabled=true,OmniShadowMode=OmniLight3D.ShadowMode.DualParaboloid,ShadowBlur=1.6f,LightVolumetricFogEnergy=.6f};
        debris.AddChild(flare);debris.AddChild(blaze);
        fuel=mats.Custom("wreckfuel","wreckpool");fuel.SetShaderParameter("field",mats.Tex("noise.png"));fuel.SetShaderParameter("oily",1f);fuel.RenderPriority=2;
        debris.AddChild(spill=new(){Name="Fuel",CastShadow=Shadow.Off,Mesh=new PlaneMesh{Size=V2(15f,11f),Material=fuel},Visible=false});
        debris.AddChild(pool=new(){Name="Coolant",CastShadow=Shadow.Off,Mesh=new PlaneMesh{Size=V2(5.2f,5.2f),Material=wet},Visible=false});
    }
    static Vector2 V2(float x,float y)=>new(x,y);
    void Clear()
    {
        event_=null;next=cloud=lamps=0;clock=steam=smoke=drawn=burning=leaking=glint=0;Array.Clear(fireData);Array.Clear(tongues);
        fire.Buffer=fireData;flare.Visible=blaze.Visible=spill.Visible=false;rub=default;dice=new(4107);
        Array.Clear(shards);Array.Clear(puffs);Array.Clear(shardData);Array.Clear(puffData);Array.Clear(sparkData);Array.Clear(clodData);Array.Clear(scars);
        hits.Clear();traces.Clear();skid.Mesh=null;pool.Visible=false;
        chips.Buffer=shardData;sparks.Buffer=sparkData;haze.Buffer=puffData;clods.Buffer=clodData;
        Marks();Straighten();
    }
    float[] Drawn(Stuff kind)=>kind switch{Stuff.Spark=>sparkData,Stuff.Snow or Stuff.Concrete=>clodData,_=>shardData};
    void Throw(Stuff kind,Vector3 at,Vector3 v,float d,Color tint,float life=99)
    {
        // The slot may hold an older piece of another kind.
        Array.Clear(Drawn(shards[next].Kind),next*16,16);
        ref var p=ref shards[next];next=(next+1)%N;
        var flat=kind switch{Stuff.Concrete=>V(1,dice.Range(.9f,1.9f),dice.Range(.6f,1.2f)),Stuff.Glass=>V(1,.9f,1),
            Stuff.Snow=>V(1,dice.Range(1.1f,2f),dice.Range(.7f,1.2f)),Stuff.Water=>V(.7f,1.6f,.7f),Stuff.Wood=>V(dice.Range(1.6f,3.4f),.22f,.42f),
            Stuff.Spark=>Vector3.One,Stuff.Paper=>V(1,.010f,dice.Range(.45f,1.2f)),_=>V(1,dice.Range(.06f,.2f),dice.Range(.4f,1.3f))};
        p=new(){X=at,V=v,Kind=kind,Live=true,Size=flat*d,Radius=kind is Stuff.Concrete or Stuff.Snow?d*.3f:kind==Stuff.Paper?.005f:d*.12f+.002f,Tint=tint,Life=life,
            Spin=V(dice.Range(-18,18),dice.Range(-22,22),dice.Range(-18,18)),Theta=V(dice.Next()*6,dice.Next()*6,dice.Next()*6)};
    }
    void Blow(Vector3 at,Vector3 v,float size,float grow,float life,float alpha,Color tint,float lift=0)
    {
        puffs[cloud]=new(){X=at,V=v,Size=size,Grow=grow,Life=life,Alpha=alpha,Tint=tint,Seed=dice.Next(),Turn=dice.Range(-1,1),Lift=lift};
        cloud=(cloud+1)%Clouds;
    }
    Vector3 Any(float a)=>V(dice.Range(-a,a),dice.Range(-a,a),dice.Range(-a,a));
    static readonly Color Dust=C(0xb7afa2),Steam=C(0xe9eef0),Burnt=C(0xc3c4c6),Mist=C(0xc6ced2),Powder=C(0xf1f5f9),Soot=C(0x171615);
    // What lies on the vehicles and on the road at this weather goes up with the blow.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Shake(Dynamics car,Wreck w,float gain)
    {
        var pose=w.TractorPose;var semi=w.TrailerPose;var v=w.TractorPose.Basis*V(0,0,-w.Entry);
        float roof=car.Truck.Height,front=car.Truck.Front;int trailer=(int)car.Build.Trailer;
        if(snowing>.12f){
            float k=Sat(snowing*1.3f)*(.35f+.65f*gain);
            void Slab(Transform3D body,float x,float y,float z0,float z1,int count,float carry)
            {
                for(int i=0;i<count*k;i++){
                    var p=body*V(dice.Range(-x,x),y+dice.Range(0,.05f),Lerp(z0,z1,dice.Next()));
                    Throw(Stuff.Snow,p,v*dice.Range(carry*.55f,carry)+Any(1.3f)*gain+Y*dice.Range(.2f,2.2f)*gain,dice.Range(.008f,.030f)+(dice.Coin(.16f)?dice.Range(.015f,.055f):0),C(Blend(0xdfe7ef,0xfbfdff,dice.Next())));
                    if(i%5==0)Blow(p,v*dice.Range(.3f,carry)+Any(1)+Y*.6f,dice.Range(.3f,.6f),dice.Range(1.1f,2.6f),dice.Range(1.2f,3.4f),.26f*k,Powder,-.15f);
                }
            }
            Slab(pose,1.05f,roof,front+.9f,front+2.2f,130,.9f);
            if(trailer!=(int)Body.Lowbed)Slab(semi,1.15f,trailer==(int)Body.Tanker?3.6f:4f,-1.5f,2.6f,170,.75f);
            Slab(pose,1.1f,1.9f,front+.02f,front+.2f,40,.8f);
        }
        if(wetness>.25f){
            for(int i=0;i<150*wetness*gain;i++){
                bool low=dice.Coin(.55f);
                var p=low?pose*V(dice.Range(-1.3f,1.3f),.1f,front+dice.Range(-.3f,2.4f)):pose*V(dice.Sign()*dice.Range(1f,1.25f),dice.Range(.4f,3.2f),front+dice.Range(0,1.6f));
                Throw(Stuff.Water,p,v*dice.Range(.1f,.55f)+V(dice.Range(-5,5)*gain,dice.Range(.4f,low?4.6f:1.6f)*gain,dice.Range(-1,2)),dice.Range(.004f,.013f),C(0xd2dbe0),dice.Range(.5f,1.4f));
            }
            for(int i=0;i<22*wetness;i++)
                Blow(pose*V(dice.Range(-1.4f,1.4f),dice.Range(.1f,.7f),front+dice.Range(-.2f,1.2f)),v*dice.Range(.05f,.3f)+V(dice.Range(-5,5),dice.Range(.4f,2.4f),dice.Range(0,2.5f))*gain,
                    dice.Range(.3f,.7f),dice.Range(1.2f,2.8f),dice.Range(.7f,1.9f),.17f*wetness,Mist,-.5f);
        }
        // Dry dirt falls from the wheel houses and the frame.
        float dry=(1-wetness)*(1-snowing);
        for(int i=0;i<16*dry*gain;i++)
            Blow(pose*V(dice.Range(-1.1f,1.1f),dice.Range(.3f,1),front+dice.Range(.8f,5f)),v*dice.Range(.1f,.4f)+V(0,-.4f,0)+Any(.8f),.3f,dice.Range(.7f,1.5f),dice.Range(1,2.4f),.12f*dry,C(0x8d8273));
        for(int i=0;i<130*dry*gain;i++)
            Throw(Stuff.Concrete,pose*V(dice.Range(-1.15f,1.15f),dice.Range(.3f,1.1f),front+dice.Range(.6f,6f)),v*dice.Range(.4f,.9f)+Any(1.1f),dice.Range(.005f,.018f),C(Blend(0x4a4036,0x75695a,dice.Next())));
    }
    // The gap between the front and the concrete closes within a tenth of a second. The air in it
    // carries the dust of both surfaces out to the sides and over the roof.
    void Gust(Wreck w)
    {
        float k=S(8,25,w.Entry)*(w.Hit==Strike.Glance?.25f:1);
        if(k<.03f)return;
        var pose=w.TractorPose;var from=w.Hit==Strike.Offset?V(-.55f,1.25f,0):V(0,1.25f,0);var tint=Dust.Lerp(Mist,wetness).Lerp(Powder,snowing);
        for(int i=0;i<40*k;i++){
            var at=V(dice.Range(-1.2f,w.Hit==Strike.Offset?.1f:1.2f),dice.Range(.12f,3.1f),w.Datum+dice.Range(-.05f,.25f));
            var way=V(at.X-from.X,(at.Y-from.Y)*.75f,0).Normalized();
            Blow(pose*at,pose.Basis*(way*dice.Range(1.6f,11.5f)*k+Z*dice.Range(.2f,3.4f)*k),dice.Range(.3f,.7f),dice.Range(1.3f,3.3f)*(.45f+.55f*k),
                dice.Range(1.5f,4.4f),dice.Range(.10f,.21f)*(.4f+.6f*k)*(1-.55f*wetness),tint,.12f);
        }
        // Crumbs of the headlamps and of the plaster fly furthest along the wall.
        for(int i=0;i<150*k;i++){
            var at=V(dice.Range(-1.25f,w.Hit==Strike.Offset?.2f:1.25f),dice.Range(.2f,1.7f),w.Datum+dice.Range(0,.3f));
            var way=V(at.X-from.X,(at.Y-.7f)*.6f+.25f,0).Normalized();bool stone=dice.Coin(.45f);
            Throw(stone?Stuff.Concrete:dice.Coin(.5f)?Stuff.Lamp:Stuff.Metal,pose*at,pose.Basis*(way*dice.Range(3f,17f)*k+Z*dice.Range(.4f,8f)*k)+Any(1.2f),
                stone?dice.Range(.006f,.034f):dice.Range(.008f,.034f),stone?C(Blend(0x8f8a80,0xc9c3b6,dice.Next())):dice.Coin(.6f)?C(0x191b1d):C(0xd3dadc));
        }
    }
    // Fire needs a hard blow which opens the lines and shorts the cables.
    void Burn(Dynamics car,Wreck w,float dt)
    {
        bool tank=car.Build.Trailer==Body.Tanker;
        float fierce=S(20.5f,24.5f,w.Entry)*S(1.15f,1.6f,w.Depth)*(w.Hit==Strike.Glance?0:1);
        float want=fierce*S(.5f,5.5f,w.Since)*(1-.45f*wetness)*(tank?1.25f:1);
        if(w.Since<.12f&&w.Entry>18&&w.Depth>.3f)want=Max(want,.0f);
        burning=Lerp(burning,want,Sat(dt*2.4f));
        blaze.Visible=burning>.02f;
        if(burning<=.01f)return;
        var body=w.TractorPose;float z=w.Datum+w.Body.Face.Sample(w.Hit==Strike.Offset?-.5f:0,.6f)+.1f;
        for(int i=0;i<Tongues;i++){
            ref var t=ref tongues[i];
            t.age+=dt/Max(.05f,t.life);
            if(t.life==0||t.age>=1){
                float x=dice.Range(-.8f,.8f)+(w.Hit==Strike.Offset?-.2f:0),y=dice.Range(.3f,1.15f);bool ground=dice.Coin(.3f);
                // The tongues lick out of the bent front, not from behind the radiators.
                float skin=w.Datum+w.Body.Face.Sample(x,ground?.5f:y);
                t=(body*V(x*(ground?1.2f:1),ground?0:y-.1f,skin+(ground?dice.Range(-.35f,.5f):dice.Range(-.1f,.05f))),t.life==0?dice.Next():0,dice.Range(.32f,.72f),dice.Range(.3f,.8f),dice.Next());
                if(ground)t.at.Y=.02f;
            }
            int j=i*16;float k=burning*(i<Tongues*(.35f+.65f*burning)?1:0);
            Store(fireData,j,Basis.FromScale(V(t.size*(.5f+.35f*burning),t.size*(1.1f+1.1f*burning),1)),t.at+Y*(t.age*.16f));
            fireData[j+12]=t.seed;fireData[j+13]=t.age;fireData[j+14]=k;fireData[j+15]=0;
        }
        fire.Buffer=fireData;
        smoke+=dt*7*burning;
        if(smoke>1){
            smoke-=1;
            Blow(body*V(dice.Range(-.6f,.6f),dice.Range(1.1f,1.7f),z+dice.Range(0,.4f)),V(dice.Range(-.3f,.3f),dice.Range(1.4f,2.4f),dice.Range(0,.5f)),dice.Range(.35f,.6f),dice.Range(1.3f,2.6f),dice.Range(2.6f,5f),.30f*burning,Soot,1.5f);
        }
        float flick=.78f+.22f*Sin(clock*17)*Sin(clock*7.3f)+.12f*Sin(clock*31+2);
        blaze.Position=body*V(w.Hit==Strike.Offset?-.4f:0,1.25f,z-.35f);
        blaze.LightEnergy=burning*flick*(1.1f+5.6f*dark);
    }
    // The end of a tank opens at the dent or at the torn valve and pours until the level is reached.
    void Leak(Dynamics car,Wreck w,float dt)
    {
        if(car.Build.Trailer!=Body.Tanker||w.Cargo.Count==0){spill.Visible=false;return;}
        var c=w.Cargo[0];
        bool open=w.Parted(0)&&w.Entry>14||c.Dented>0&&c.Dents[0].Depth>.06f;
        if(open)leaking=Min(leaking+dt,60);
        if(leaking<=0){spill.Visible=false;return;}
        var tap=c.At(V(-.42f,-c.Half.Y*.93f,-c.Half.Z*.72f));var down=c.R*V(-.2f,-1,-.35f);
        float flow=S(0,1.2f,leaking)*S(58,30,leaking);
        for(int i=0;i<(int)(flow*190*dt+dice.Next());i++)
            Throw(Stuff.Water,tap+Any(.035f),c.Speed(tap)+down*dice.Range(1.2f,2.6f)+Any(.35f),dice.Range(.008f,.022f),C(Blend(0xc7a45a,0xe6d49a,dice.Next())),1.6f);
        spill.Visible=true;spill.Position=V(tap.X,.033f,tap.Z);
        fuel.SetShaderParameter("spread",.12f+.88f*S(0,34,leaking));
    }
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Emit(Dynamics car,Wreck w,float dt,Wreckage body)
    {
        float gain=Sat(w.Entry/25);
        if(clock<=dt*1.01f){Shake(car,w,gain);Gust(w);}
        Burn(car,w,dt);Leak(car,w,dt);
        // The bare hub of a lost wheel ploughs the road.
        foreach(var t in w.Treads){
            if(!t.Lost)continue;
            var hub=t.Body.At(V(t.Home.X*.83f,.05f,t.Home.Z)+t.Shift);var drag=t.Body.Speed(hub);float pace=Flat(drag).Length();
            if(hub.Y>.12f||pace<2.5f)continue;
            for(int k=0;k<(wetness>.5f?2:4);k++)Throw(Stuff.Spark,V(hub.X,.04f,hub.Z),drag*dice.Range(.3f,1f)+Any(1.4f)+Y*dice.Range(.4f,2.6f),.0045f,Colors.White,dice.Range(.2f,.8f));
        }
        var face=Trial.Face(w.Hit).AffineInverse();
        bool changed=false;
        int step=Math.Max(1,w.Touches.Count/14);
        for(int i=0;i<w.Touches.Count;i+=step){
            var t=w.Touches[i];
            float slip=t.Slip.Length();
            if(t.Rail||t.Side){
                if(slip>3&&t.Force>9000){
                    int n=slip>9?4:2;
                    for(int k=0;k<n;k++)Throw(Stuff.Spark,t.At,t.Slip*dice.Range(.5f,1.05f)+t.Normal*dice.Range(.4f,3.2f)+Any(1.6f)+Y*dice.Range(0,2),.0045f,Colors.White,dice.Range(.18f,.75f));
                }
                if(t.Rail)continue;
            }
            float power=Sat(t.Force/6.5e5f);
            if(power<.04f)continue;
            for(int k=0;k<(power>.3f?3:1);k++){
                if(!dice.Coin(.2f+power))continue;
                float d=dice.Range(.008f,.03f)+(dice.Coin(.14f)?dice.Range(.02f,.085f)*gain:0);
                Throw(Stuff.Concrete,t.At+t.Normal*.04f+Any(.09f),t.Normal*dice.Range(.4f,4.8f)*(.3f+gain)+t.Slip*.35f+Any(2.4f)*gain+Y*dice.Range(-.3f,2.6f)*gain,d,
                    C(Blend(0x9b968d,0xc9c3b6,dice.Next())));
            }
            if(dice.Coin(.25f+.5f*power))
                Blow(t.At+t.Normal*.1f+Any(.2f),t.Normal*dice.Range(.5f,3)*gain+t.Slip*.22f+Any(1.5f)*gain+X*(Sign(t.At.X)*dice.Range(0,3)*gain),
                    dice.Range(.25f,.5f),dice.Range(1.2f,2.6f)*(.35f+gain),dice.Range(1.4f,4.6f),.23f*(.35f+.65f*power)*(1-.62f*wetness),Dust.Lerp(Mist,wetness));
            // Chips stay in the face of the casting.
            var q=face*t.At;
            float r=.07f+.22f*power*(.45f+.55f*gain);
            if(t.Side||w.Hit==Strike.Glance){
                rub=rub==default?new(q.X,q.X,q.Y,q.Y):new(Min(rub.X,q.X),Max(rub.Y,q.X),Min(rub.Z,q.Y),Max(rub.W,q.Y));changed=true;
            }
            int near=hits.FindIndex(h=>new Vector2(h.X-q.X,h.Y-q.Y).Length()<.52f);
            if(near>=0){if(hits[near].Z<r){hits[near]=new(hits[near].X,hits[near].Y,r,Max(hits[near].W,power));changed=true;}}
            else if(hits.Count<scars.Length){hits.Add(new(q.X+dice.Range(-.12f,.12f),q.Y+dice.Range(-.1f,.1f),r,power));changed=true;}
        }
        w.Touches.Clear();
        if(changed)Marks();
        // Lamps burst with the first decimetre, the panes when the frame of the cab gives way.
        var front=w.Tractor;
        if(w.Depth>.12f||w.Flank>.1f){
            int want=(int)(120*gain);
            while(lamps<want&&w.Since>lamps*.0009f){
                lamps++;
                int s=w.Hit==Strike.Full?dice.Sign():-1;
                if(w.Hit==Strike.Glance)s=w.Left.Deepest()>w.Right.Deepest()?-1:1;
                var p=w.Body.Move(V(s*dice.Range(.7f,1.2f),dice.Range(.4f,1.05f),w.Datum+.05f));
                var tint=dice.Coin(.5f)?C(0xdfe6e8):dice.Coin(.2f)?C(0xd4701c):dice.Coin(.4f)?C(car.Build.Paint):C(0x1c1e21);
                bool clear=tint.R>.8f;
                Throw(clear?Stuff.Lamp:Stuff.Metal,front.At(p),front.Speed(front.At(p))*.3f+front.R*V(s*dice.Range(1,7)*gain,dice.Range(-.5f,4)*gain,dice.Range(.2f,5)*gain),
                    clear?dice.Range(.008f,.032f):dice.Range(.02f,.06f)+(dice.Coin(.22f)?dice.Range(.03f,.16f):0),tint);
            }
        }
        if(body!=null){
            foreach(var (id,at,half,speed) in body.Bursts){
                int side=id==Piece.PaneLeft?-1:id==Piece.PaneRight?1:0;
                if(id is Piece.Screen or Piece.PaneLeft or Piece.PaneRight){
                    // The film holds the splinters of the windscreen, only dust and crumbs come off it.
                    for(int k=0;k<(side==0?170:190);k++){
                        var p=at+front.R*(side==0?V(dice.Range(-1,1),dice.Range(-.4f,.4f),0):V(0,dice.Range(-.38f,.38f),dice.Range(-.5f,.5f)));
                        Throw(Stuff.Glass,p,front.V*.7f+front.R*V(side*dice.Range(.2f,3.4f),dice.Range(-.4f,1.8f),dice.Range(-2.5f,2)),side==0?dice.Range(.0025f,.008f):dice.Range(.006f,.014f),
                            C(Blend(0xa9c4c0,0xe9f6f2,dice.Next())));
                    }
                }else if(id==Piece.Load){
                    // Scraps of the kraft wrap and of the white web.
                    float hard=half.X;
                    for(int k=0;k<4+(int)(9*hard);k++){
                        float a=dice.Next()*Tau;var out_=V(Cos(a),Sin(a),dice.Range(-.6f,.6f));
                        Throw(Stuff.Paper,at+out_*.6f,speed*dice.Range(.2f,.8f)+out_*dice.Range(.5f,3.4f)+Y*dice.Range(.2f,2.4f),dice.Range(.03f,.12f)+(dice.Coin(.22f)?dice.Range(.05f,.22f):0),
                            dice.Coin(.55f)?C(Blend(0xa07c4c,0xc4a06c,dice.Next())):C(Blend(0xd5cfc0,0xefeae0,dice.Next())));
                        shards[(next+N-1)%N].Spin=Any(4.5f);
                    }
                }else if(id<Piece.Mask+Piece.Masks){
                    // A plate of the mask breaks with a cloud of splinters.
                    for(int k=0;k<9;k++)
                        Throw(Stuff.Metal,at+front.R*V(dice.Range(-1,1)*half.X,dice.Range(-1,1)*half.Y,0),speed*dice.Range(.3f,1.3f)+Any(2.6f)*gain+Y*dice.Range(0,2.4f)*gain,
                            dice.Range(.02f,.05f)+(dice.Coin(.3f)?dice.Range(.03f,.12f):0),dice.Coin(.55f)?C(0x1a1c1e):C(car.Build.Paint));
                }
            }
            body.Bursts.Clear();
        }
        // Radiator: a burst of steam, then a thinning plume.
        if(w.Depth>.34f&&w.Since<26){
            steam+=dt*(w.Since<1.4f?16:w.Since<9?6.5f:3)*Sat(w.Depth);
            while(steam>1){
                steam--;
                float x=dice.Range(-.5f,.5f);if(w.Hit==Strike.Offset)x-=.3f;
                var p=front.At(w.Body.Move(V(x,dice.Range(.7f,1.5f),w.Datum+.15f)));
                Blow(p,front.V*.4f+V(dice.Range(-.7f,.7f),dice.Range(.7f,1.9f),dice.Range(.1f,.9f)),.22f,dice.Range(.5f,.95f),dice.Range(1.8f,3.8f),
                    .20f*(w.Since<9?1:.6f),Steam,.55f);
            }
        }
        foreach(var t in w.Treads){
            float v=t.Slip.Length();
            if(t.Lost||t.Force<4000||v<3.5f||t.Lock<.5f)continue;
            smoke+=dt*v*.45f;
            if(smoke<=1)continue;
            smoke-=1;var cloudy=wetness>.3f?Mist:snowing>.2f?Powder:Burnt;float thick=wetness>.3f?.12f:snowing>.2f?.17f:.055f;
            Blow(t.At+Y*.12f+Any(.1f),V(dice.Range(-.4f,.4f),dice.Range(.2f,.7f)*(1+wetness),0)+t.Slip*(.12f+.2f*wetness),.55f,dice.Range(1.7f,2.9f),dice.Range(1.2f,2.8f)*(1-.4f*wetness),thick,cloudy,.2f-.6f*wetness);
            if(snowing>.3f)for(int k=0;k<3;k++)Throw(Stuff.Snow,t.At+Any(.12f),t.Slip*dice.Range(.2f,.7f)+Y*dice.Range(.4f,2.2f)+Any(.8f),dice.Range(.012f,.05f),C(0xeef3f8));
        }
    }
    void Marks()
    {
        for(int i=0;i<scars.Length;i++)scars[i]=i<hits.Count?hits[i]:default;
        foreach(var m in new[]{face,parapet}){
            m.SetShaderParameter("hits",scars);m.SetShaderParameter("rub",rub);
        }
    }
    int lit;
    // Compiled at once with all optimisations. Otherwise the runtime swaps the loop for a better one in
    // the middle of the first crash, which holds that frame up for fourteen milliseconds.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Fly(Wreck w,float dt)
    {
        glow=Vector3.Zero;lit=0;
        for(int i=0;i<N;i++){
            ref var p=ref shards[i];int j=i*16;
            if(!p.Live)continue;
            var data=Drawn(p.Kind);
            if(p.Kind is Stuff.Spark or Stuff.Water){
                p.Life-=dt;
                if(p.Kind==Stuff.Spark){glow+=p.X;lit++;}
                if(p.Life<=0||p.Kind==Stuff.Water&&p.Asleep){p.Live=false;Array.Clear(data,j,16);continue;}
            }else if(p.Asleep)continue;
            float left=Min(dt,.05f);
            while(left>1e-5f){
                float h=Min(left,1/120f);left-=h;
                p.V.Y-=9.81f*h;p.V*=1-h*(p.Kind==Stuff.Glass?.5f:.12f);
                if(p.Kind==Stuff.Paper){
                    // A torn sheet sails: it sinks slowly and slips to the side it leans to.
                    p.V-=V(p.V.X*2.7f,p.V.Y*7.4f,p.V.Z*2.7f)*h;p.V+=V(Sin(p.Theta.X)*5.5f,0,Cos(p.Theta.Z)*5.5f)*h;
                }
                p.X+=p.V*h;p.Theta+=p.Spin*h;
                foreach(var wall in w.Walls){
                    if(wall.Rail)continue;
                    float gap=wall.Gap(p.X);
                    if(gap>p.Radius)continue;
                    var q=wall.Local(p.X);var o=q.Abs()-wall.Half;
                    var n=o.X>o.Y&&o.X>o.Z?X*Sign(q.X):o.Y>o.Z?Y*Sign(q.Y):Z*Sign(q.Z);
                    n=wall.Pose.Basis*n;p.X+=n*(p.Radius-gap);
                    float vn=p.V.Dot(n);if(vn<0)p.V=(p.V-n*vn)*.8f-n*vn*.3f;
                }
                if(p.X.Y<p.Radius+.021f){
                    if(p.Kind==Stuff.Snow&&p.V.Y<-1.6f&&p.Size.X>.03f){
                        // A clod bursts on the road and lies flat.
                        if(p.Size.X>.055f)Blow(p.X,V(p.V.X*.25f,.3f,p.V.Z*.25f),p.Size.X*2,p.Size.X*9,.9f,.2f,Powder);
                        float kept=dice.Range(.35f,.75f);p.Size=V(p.Size.X*kept*1.3f,p.Size.Y*kept*.6f,p.Size.Z*kept*1.3f);p.Radius*=kept*.6f;p.V*=.6f;p.Theta=V(.1f,p.Theta.Y,.1f);p.Spin=V(0,p.Spin.Y*.3f,0);
                    }
                    p.X.Y=p.Radius+.021f;
                    p.V=V(p.V.X*.71f,Abs(p.V.Y)*.31f,p.V.Z*.71f);p.Spin*=.55f;
                    if(p.V.Y<.28f)p.V.Y=0;
                    if(p.V.Length()<.22f){
                        p.Asleep=true;if(p.Kind is not (Stuff.Concrete or Stuff.Snow))p.Theta=V(.05f,p.Theta.Y,-.04f);
                        break;
                    }
                }
            }
            Basis b;Color c=p.Tint;
            if(p.Kind==Stuff.Spark){
                float v=p.V.Length();
                b=Frame(p.V/Max(.01f,v),Abs(p.V.Y)>.95f*v?X:Y)*Basis.FromScale(V(p.Size.X,p.Size.X,.02f+v*.014f));
                float fade=Sat(p.Life*4);c=new(fade,fade*fade,fade*fade);
            }else b=Basis.FromEuler(p.Theta)*Basis.FromScale(p.Size);
            Store(data,j,b,p.X);data[j+12]=c.R;data[j+13]=c.G;data[j+14]=c.B;data[j+15]=1;
        }
        for(int i=0;i<Clouds;i++){
            ref var p=ref puffs[i];int j=i*20;
            if(p.Life<=0)continue;
            p.Age+=dt;
            if(p.Age>=p.Life){p.Life=0;Array.Clear(puffData,j,20);continue;}
            p.V*=Exp(-dt*2.1f);p.V+=(Y*p.Lift+V(.18f,0,.07f))*dt;
            p.X+=p.V*dt;
            float a=p.Age/p.Life,size=p.Size+p.Grow*(1-Exp(-1.9f*p.Age));
            if(p.X.Y<size*.3f)p.X.Y=size*.3f;
            Store(puffData,j,Basis.FromScale(Vector3.One*size),p.X);
            puffData[j+12]=p.Tint.R;puffData[j+13]=p.Tint.G;puffData[j+14]=p.Tint.B;
            puffData[j+15]=p.Alpha*S(0,.06f,a)*Pow(1-a,1.4f);
            puffData[j+16]=p.Seed;puffData[j+17]=p.Turn*(.4f+p.Age*.3f);puffData[j+18]=a;puffData[j+19]=0;
        }
        Wreckage.Watch?.Invoke("fly");
        chips.Buffer=shardData;sparks.Buffer=sparkData;haze.Buffer=puffData;clods.Buffer=clodData;
        // A shower of sparks lights its surroundings.
        glint=Damp(glint,Sat(lit/46f),lit>0?40:14,dt);flare.Visible=glint>.02f;
        if(lit>0)flare.Position=flare.Position.Lerp(glow/lit+Y*.2f,flare.LightEnergy>.01f?.5f:1);
        flare.LightEnergy=glint*(.5f+4.2f*dark)*(.7f+.3f*Sin(clock*61)*Sin(clock*23));
    }
    static void Store(float[] d,int j,Basis b,Vector3 p)
    {
        d[j]=b.X.X;d[j+1]=b.Y.X;d[j+2]=b.Z.X;d[j+3]=p.X;
        d[j+4]=b.X.Y;d[j+5]=b.Y.Y;d[j+6]=b.Z.Y;d[j+7]=p.Y;
        d[j+8]=b.X.Z;d[j+9]=b.Y.Z;d[j+10]=b.Z.Z;d[j+11]=p.Z;
    }
    // Locked wheels draw their path on the asphalt, bent when the wreck swings round.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Skid(Wreck w)
    {
        bool grown=false;
        while(traces.Count<w.Treads.Length)traces.Add(new());
        for(int i=0;i<w.Treads.Length;i++){
            var t=w.Treads[i];var s=traces[i];
            bool on=!t.Lost&&t.Lock>.45f&&t.Force>2500&&t.Slip.Length()>.4f;
            var at=V(t.At.X,.029f,t.At.Z);
            if(on&&(!s.On||s.Last.DistanceTo(at)>.14f)){
                var dir=s.On?at-s.Last:t.Slip;dir.Y=0;
                if(dir.LengthSquared()<1e-6f)continue;
                var side=Y.Cross(dir.Normalized())*(t.Semi?.17f:t.Steering?.15f:.29f);
                if(!s.On){s.L.Add(at+side);s.R.Add(at-side);s.A.Add(-1);}
                s.L.Add(at+side);s.R.Add(at-side);s.A.Add(Sat(t.Force/26000));s.Last=at;grown=true;
            }
            s.On=on;
        }
        if(!grown||clock-drawn<.05f)return;
        drawn=clock;
        var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);int n=0;
        foreach(var s in traces){
            float along=0;
            for(int i=1;i<s.L.Count;i++){
                if(s.A[i]<0)continue;
                float len=s.L[i].DistanceTo(s.L[i-1]),a0=Max(0,s.A[i-1]),a1=s.A[i];
                void P(Vector3 p,float u,float v,float a){tool.SetNormal(Y);tool.SetUV(new(u,v));tool.SetColor(new Color(1,1,1,a));tool.AddVertex(p);}
                P(s.L[i-1],0,along,a0);P(s.L[i],0,along+len,a1);P(s.R[i],1,along+len,a1);
                P(s.L[i-1],0,along,a0);P(s.R[i],1,along+len,a1);P(s.R[i-1],1,along,a0);
                along+=len;n++;
            }
        }
        if(n==0)return;
        var mesh=tool.Commit();mesh.SurfaceSetMaterial(0,mats.ShaderMat("wreckskid"));skid.Mesh=mesh;
    }
    /// <summary>Behind the loading page every kind of debris is drawn once.</summary>
    void Dress(Dynamics car)
    {
        debris.Visible=true;debris.GlobalTransform=car.Site;
        var at=car.Site.AffineInverse()*(car.Pose*V(0,1.5f,car.Truck.Front-1));
        for(int i=0;i<N;i++){
            var data=i%3==0?shardData:i%3==1?sparkData:clodData;Store(data,i*16,Basis.FromScale(Vector3.One*.004f),at+V(i%40*.02f,i/40*.02f,0));
            for(int k=12;k<16;k++)data[i*16+k]=1;
        }
        for(int i=0;i<Clouds;i++){Store(puffData,i*20,Basis.FromScale(Vector3.One*.05f),at);puffData[i*20+15]=.02f;}
        chips.Buffer=shardData;sparks.Buffer=sparkData;haze.Buffer=puffData;clods.Buffer=clodData;
        pool.Visible=spill.Visible=flare.Visible=blaze.Visible=true;pool.Position=V(at.X,.031f,at.Z);spill.Position=V(at.X,.033f,at.Z);wet.SetShaderParameter("spread",.4f);
        flare.LightEnergy=blaze.LightEnergy=.01f;blaze.Position=flare.Position=at;
        for(int i=0;i<Tongues;i++){Store(fireData,i*16,Basis.FromScale(Vector3.One*.03f),at);fireData[i*16+14]=.1f;}
        fire.Buffer=fireData;
        if(skid.Mesh==null){
            var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);
            foreach(var p in new[]{V(-.2f,.03f,0),V(.2f,.03f,0),V(0,.03f,.4f)}){tool.SetNormal(Y);tool.SetUV(new(p.X+.5f,p.Z));tool.SetColor(Colors.White);tool.AddVertex(V(at.X,0,at.Z)+p);}
            var mesh=tool.Commit();mesh.SurfaceSetMaterial(0,mats.ShaderMat("wreckskid"));skid.Mesh=mesh;
        }
        dressed=true;
    }
    bool dressed;
    void Scatter(float dt,Dynamics car,Atmosphere air,Wreckage body)
    {
        if(body?.Rehearsing==true){Dress(car);return;}
        if(dressed){dressed=false;Clear();}
        var w=car.Wreck;
        if(w==null||!w.Struck){
            if(event_!=null)Clear();
            debris.Visible=false;return;
        }
        if(event_!=w){Clear();event_=w;Paint(car);}
        debris.Visible=true;debris.GlobalTransform=car.Site;
        clock+=dt;
        wetness=Sat(air.Wet*1.2f)*(1-Sat(air.Snow*1.4f));snowing=Sat(air.Snow*1.4f);dark=Max(air.Night,.35f*air.Rain);
        Emit(car,w,dt,body);Wreckage.Watch?.Invoke("emit");
        Fly(w,dt);Wreckage.Watch?.Invoke("glint");
        Skid(w);Wreckage.Watch?.Invoke("skid");
        Fold(w,car.Site);
        float flow=S(1.2f,24,w.Since)*Sat((w.Depth-.4f)*1.6f);
        pool.Visible=flow>.01f;
        if(pool.Visible){
            if(w.Since<3){
                var p=w.Tractor.At(w.Body.Move(V(w.Hit==Strike.Offset?-.4f:.1f,.5f,w.Datum+.35f)));pool.Position=V(p.X,.031f,p.Z);
            }
            wet.SetShaderParameter("spread",flow);
        }
    }
}
