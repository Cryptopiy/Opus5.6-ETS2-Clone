using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;
using Update=Godot.SubViewport.UpdateMode;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>Cabin model coordinates put the origin at the driver's eyes.
/// The steering column and lens share x=0 on every seat. No horizontal camera offset.</summary>
public sealed partial class Cabin
{
    readonly Materials mats;
    readonly Rig unit;
    Dynamics car;
    readonly Atmosphere air;
    readonly Node3D root;
    readonly SubViewport dash;
    readonly SeatShade sunlight;
    const uint Indirect=1u<<16;
    readonly System.Collections.Generic.List<(MeshInstance3D node,Aabb box)> lining=[];
    readonly SubViewport[] returns=new SubViewport[2];
    readonly Camera3D[] mirror=new Camera3D[2];
    public readonly Instruments Instruments;
    public const float DefaultFov=62f;
    public const float DefaultPitch=-9.2f;
    public Vector3 Hub=>hub;
    public Vector3 HubPosition=>root.GlobalTransform*hub;
    public Transform3D Seat=>root.GlobalTransform;
    public float HeadHeight;
    Vector3 flung;
    public bool Motion=true;
    public bool Enabled {get;private set;}
    public int Lights=0;
    TruckSpec t;
    Vector3 hub;
    Basis wheelBase;
    float center;
    bool luxury,classic;
    uint accent,leather,vinyl,cloth,baseColor,seam,switches;
    float rim;
    MeshInstance3D wheel,body,greave;
    readonly MeshInstance3D[] upper=new MeshInstance3D[2];
    OmniLight3D fill,reading,brow;
    readonly MeshInstance3D[] hands=new MeshInstance3D[2],coats=new MeshInstance3D[2];
    int frame,activeQuality=-1;
    float lastDial,jitter,motionHeight,rollHead,nod,depth;
    public Cabin(Node3D owner,Materials library,Rig rig,Dynamics dynamics,Route road,Atmosphere atmosphere)
    {
        mats=library;car=dynamics;unit=rig;air=atmosphere;
        root=new(){Name="EyeLevelCab",Visible=false};owner.AddChild(root);
        dash=new(){Name="GaugeFaces",Size=new(Kammweg.Instruments.Width,Kammweg.Instruments.Height),Disable3D=true,
            RenderTargetUpdateMode=Update.Disabled,UseHdr2D=false};
        Instruments=new Instruments{Driver=car,Air=air,Path=road,
            Type=GD.Load<Font>("res://Fonts/BarlowCondensed-SemiBold.ttf"),
            Standard=GD.Load<Font>("res://Fonts/GolosText.ttf")};
        owner.AddChild(dash);dash.AddChild(Instruments);
        for(int i=0;i<2;i++){
            var view=returns[i]=new(){Name=i==0?"MirrorL":"MirrorR",UseHdr2D=true,Size=new(360,576),OwnWorld3D=false,
                PositionalShadowAtlasSize=0,RenderTargetUpdateMode=Update.Disabled,MeshLodThreshold=1.6f};
            owner.AddChild(view);
            var camera=mirror[i]=new(){Name="Rear",Near=.148f,Far=3290,Fov=62,
                CullMask=WorldMask|Load|Outside|16384u|Return,Environment=air.Optic};
            view.AddChild(camera);camera.MakeCurrent();
        }
        Materials();
        sunlight=new(owner,mats);
        Build();
    }
    void Materials()
    {
        void Surface(string name,float gloss,float metal,float depth,float repeat,float pattern,string finish="hide.jpg")
        {
            var s=mats.Custom(name,"trim");
            s.SetShaderParameter(Word.Of("spec"),new Vector4(gloss,metal,depth,repeat));
            s.SetShaderParameter(Word.Of("pattern"),pattern);
            s.SetShaderParameter(Word.Of("hide_tex"),mats.Tex(finish));
            s.SetShaderParameter(Word.Of("hide_nr"),mats.Tex("hide_nr.png"));
            s.SetShaderParameter(Word.Of("speck"),mats.Tex("noise.png"));
        }
        Surface("nappa",.55f,.012f,1.67f,3.35f,0);
        Surface("wrapped",.41f,.053f,1.91f,3.85f,4);
        Surface("skin",.47f,0,.74f,14.5f,15);
        Surface("tpe",.548f,.044f,.225f,2.4f,1);
        Surface("keycap",.458f,.081f,.121f,3.7f,1);
        Surface("suit",.76f,.021f,.245f,4.9f,2);
        Surface("cabmetal",.34f,.78f,.073f,1.92f,3);
        Surface("ash",.305f,.067f,.046f,1.72f,8,"spalt.png");
        Surface("antique",.424f,.044f,.352f,5.47f,6,"collar.png");
        Surface("milled",.43f,.023f,.419f,3.54f,5,"collar.png");
        Surface("machined",.395f,.756f,.081f,4.144f,7,"swarf.png");
        Surface("dungaree",.827f,0,.298f,4.35f,9,"dungaree.png");
        Surface("canvas",.826f,0,.233f,6.12f,10,"oxford.png");
        foreach(var name in new[]{"movements","luminous"}){
            var plate=mats.Custom(name,"horology");
            plate.SetShaderParameter(Word.Of("scale_sheet"),mats.Tex("movements.png"));
            plate.SetShaderParameter(Word.Of("index_hand"),name=="luminous");
        }
        mats.Custom("crystal","crystal").SetShaderParameter(Word.Of("speck"),mats.Tex("noise.png"));
        var glyph=mats.Custom("glyph","glyph");
        glyph.SetShaderParameter(Word.Of("atlas"),mats.Tex("switches.png"));
        mats.Custom("pictogram","telltale").SetShaderParameter(Word.Of("atlas"),mats.Tex("telltale.png"));
        mats.Custom("shades","shades").SetShaderParameter(Word.Of("dust"),mats.Tex("noise.png"));
        Surface("purl",.894f,.002f,.273f,3.37f,13,"purl.png");
        Surface("checked",.882f,0,.319f,1f,14);
        Surface("grates",.56f,.185f,.219f,1f,12);
        Surface("documents",.738f,.008f,.13f,.997f,11,"dispatch.jpg");
        var lcd=mats.Custom("lcd","lcd");
        lcd.SetShaderParameter(Word.Of("image"),dash.GetTexture());
        lcd.SetShaderParameter(Word.Of("speck"),mats.Tex("noise.png"));
        for(int i=0;i<2;i++){
            var back=silvered[i]=mats.Custom("return"+i,"rearview");
            back.SetShaderParameter(Word.Of("beads"),mats.Tex("beading.png"));
            back.SetShaderParameter(Word.Of("image"),returns[i].GetTexture());
            back.SetShaderParameter(Word.Of("dust"),mats.Tex("noise.png"));
        }
    }
    public void Connect(Dynamics driver,bool rebuild)
    {
        car=driver;
        Instruments.Driver=driver;
        if(rebuild)Build();
    }
    public void EmptySeat(bool empty)
    {
        body.Visible=greave.Visible=!empty;
        for(int i=0;i<2;i++)upper[i].Visible=hands[i].Visible=coats[i].Visible=!empty;
        if(watch!=null)watch.Visible=!empty;
    }
    Cabin(Tractor type){Fit(type);}

    // Offline and runtime meshes are assembled by the same pattern cutters.
    void Fit(Tractor type)
    {
        t=Catalog.Vehicle(type);
        center=-t.DriverX;
        luxury=type==Tractor.Rovant;
        classic=type==Tractor.Brannar;
        accent=classic?0xb7b2a1u:luxury?0xdec89cu:0xa8afb4u;
        leather=classic?0x282521u:luxury?0x462e23u:0x1d1c1bu;
        vinyl=classic?0x2a2926u:luxury?0x473328u:0x2c2b2au;
        cloth=classic?0x43403cu:luxury?0xae8761u:0x3b3a39u;
        baseColor=classic?0x1f2021u:luxury?0xb39576u:0x262524u;
        seam=luxury?0xc7ab85u:classic?0x787167u:0x737576u;
        switches=classic?0xff9a34u:luxury?0xd4e6f4u:0xd9e1ddu;
        rim=classic?.228f:luxury?.216f:.221f;
        hub=V(0,classic?-.352f:luxury?-.314f:-.334f,classic?-.579f:luxury?-.533f:-.556f);
        wheelBase=RX((classic?-34:luxury?-27:-31)*Deg);
    }
    Model[] Cut(bool extra,Model[] sections=null)
    {
        var m=new Model();
        dials.Clear();
        Envelope(m,sections);
        Fascia(m);
        BackWall(m,sections);
        Rearviews(m);
        var tray=new Model();
        if(extra)Accessories(tray);
        return [m,tray,Helm(),Grip(-1),Grip(1),Sleeve(-1),Sleeve(1),DriverGear(),Bicep(-1),Bicep(1),Leg(true)];
    }
    internal static Model[] CutBench(Tractor type)
    {
        var seat=new Cabin(type);
        return seat.Cut(true);
    }
    public void Build()
    {
        // The wreck keeps cut copies of these panels. Names must be free for the new parts as well.
        unit.Remains?.Dismantle();
        foreach(Node n in root.GetChildren()){root.RemoveChild(n);n.QueueFree();}
        sunlight.Clear();lining.Clear();
        Fit(car.Build.Tractor);
        gloves=car.Build.Gloves;
        // The beds, roof lockers, foot well and doors are separate culling volumes.
        // CutBench emits the identical panel vertices together for offline sampling.
        Model[] panels=[new(),new(),new(),new(),new(),new(),new()];
        var pieces=Cut(car.Build.Personal,panels);
        var sunShape=SeatShade.Section(pieces[0],panels);
        Transfer.Study(pieces,car.Build.Tractor,panels);
        var inner=pieces[0].Put(root,mats,"CabLining",default,Inside);
        inner.CastShadow=Shadow.Off;
        sunlight.Add(inner,sunShape);
        string[] labels=["RightDoor","LeftDoor","Bunk","Seats","RoofStowage","Footwell","Passenger"];
        for(int i=0;i<panels.Length;i++){
            var section=panels[i].Put(root,mats,labels[i],default,Inside);
            section.CastShadow=Shadow.Off;
            lining.Add((section,section.GetAabb()));
        }
        if(car.Build.Personal)Put(pieces[1],"CabAccessories");
        wheel=Put(pieces[2],"SteeringWheel");
        for(int j=0;j<2;j++){
            hands[j]=Put(pieces[3+j],"Hand"+j);
            coats[j]=Put(pieces[5+j],"Sleeve"+j);
            upper[j]=Put(pieces[8+j],"UpperArm"+j);
        }
        watch=gloves||classic?null:Put(strap,"Watch");
        body=Put(pieces[7],"Driver");
        greave=Put(pieces[10],"RightLeg");
        footBlend=0;
        FitWatch();
        MountNeedles();
        Glass();
        fill=new(){Name="WindowBounce",LightCullMask=Inside|Indirect,OmniRange=2.57f,OmniAttenuation=.53f,
            LightIndirectEnergy=0,LightVolumetricFogEnergy=0,LightSpecular=.54f,ShadowEnabled=false,
            Position=V(-.284f,.159f,-.328f)};
        root.AddChild(fill);
        OmniLight3D Light(string label,Vector3 position,float reach,uint rgb){
            var bulb=new OmniLight3D{Name=label,LightCullMask=Inside|Indirect,OmniRange=reach,OmniAttenuation=.626f,
                LightIndirectEnergy=0,LightVolumetricFogEnergy=0,LightSpecular=.282f,ShadowEnabled=false,
                Position=position,LightColor=C(rgb),LightEnergy=0};
            root.AddChild(bulb);
            return bulb;
        }
        reading=Light("Bedside",V(center+.501f,-.075f,.716f),.944f,classic?0xffab5au:0xffcb8cu);
        brow=Light("CabLighting",V(center-.241f,.313f,-.468f),1.004f,luxury?0xffca8fu:classic?0xffb565u:0xffddaau);
        frame=0;lastDial=1;
    }
    MeshInstance3D Put(Model m,string label,bool cast=false)
    {
        var node=m.Put(root,mats,label,default,Inside);
        sunlight.Add(node);
        if(!cast)node.CastShadow=Shadow.Off;
        return node;
    }
    // The two glasses of a mirror look at the middle of one wide view. The rim that neither of them
    // shows, more than a third of the pixels, stays outside the frustum.
    static readonly Rect2[] shown=[new(.120f,.190f,.880f,.720f),new(0,.190f,.880f,.720f)];
    void RegisterView()
    {
        var size=air.Quality switch{0=>new Vector2(304,360),1=>new(448,532),2=>new(656,780),_=>new(928,1102)};
        for(int j=0;j<2;j++){
            var cut=shown[j];
            var lens=mirror[j];
            var window=new Vector2I((int)Round(size.X*cut.Size.X*.5f)*2,(int)Round(size.Y*cut.Size.Y*.5f)*2);
            returns[j].Size=window;
            float high=lens.Near*Tan(31*Deg),wide=high*size.X/size.Y;
            var middle=cut.Position+cut.Size*.5f;
            lens.SetFrustum(2*high*cut.Size.Y,new Vector2((middle.X*2-1)*wide,(1-middle.Y*2)*high),lens.Near,lens.Far);
            silvered[j].SetShaderParameter(Word.Of("window"),new Vector4(cut.Position.X,cut.Position.Y,1/cut.Size.X,1/cut.Size.Y));
            returns[j].ScreenSpaceAA=air.Quality>=2?Viewport.ScreenSpaceAAEnum.Fxaa:Viewport.ScreenSpaceAAEnum.Disabled;
            var clouds=air.Quality>=2?Stratus.Veil:0;
            mirror[j].CullMask=WorldMask|Load|Outside|16384u|Return|clouds;
        }
        activeQuality=air.Quality;
    }
    public void Tick(float dt,bool active,float look=0)
    {
        if(active!=Enabled){
            root.Visible=Enabled=active;
            if(!active){
                foreach(var tile in returns)tile.RenderTargetUpdateMode=Update.Disabled;
                dash.RenderTargetUpdateMode=Update.Disabled;
            }
            frame=0;lastDial=1;
        }
        Wipe(dt,active);
        if(!active)return;
        if(activeQuality!=air.Quality)RegisterView();
        frame++;
        var eye=V(t.DriverX,t.Eye,t.EyeZ+t.Base);
        // The forward pillars follow the deformed windshield instead of extending
        // through the block on peak rebound.
        var seat=!Motion&&!car.Impacted?car.Pose.TranslatedLocal(-Z*t.Base):unit.Bulkhead.GlobalTransform;
        root.Transform=seat.TranslatedLocal(eye);
        unit.Interior=root;unit.InteriorEye=eye;
        unit.Helm=(wheel.Mesh,new(wheelBase,hub));
        // The seat goes back with the cab and the crushed front pushes the head off its place.
        var home=eye-Z*t.Base;
        body.Visible=greave.Visible=true;body.Transform=greave.Transform=Transform3D.Identity;
        for(int i=0;i<2;i++)hands[i].Visible=coats[i].Visible=upper[i].Visible=true;
        if(watch!=null)watch.Visible=true;
        flung=unit.Remains?.Active==true?unit.Remains.CabPoint(home)-home:Vector3.Zero;
        float factor=(1-air.Night*.94f)*(1-air.Tunnel*.91f);
        fill.LightColor=C(0xffcc98).Lerp(C(0xc0d2df),factor);
        fill.LightEnergy=.136f+factor*(air.Rain*.041f+.911f);
        reading.LightEnergy=.484f+.353f*air.Night;
        brow.LightEnergy=.078f+.099f*air.Night;
        float unweight=Motion?1:0;
        jitter=Wrap(jitter+dt*car.Rpm*.092f,Tau);
        float idle=car.EngineRunning?.00083f*Sin(jitter):0;
        rollHead=Damp(rollHead,unweight*(-car.Lateral*.0029f),5.5f,dt);
        nod=Damp(nod,unweight*(car.Acceleration*.0028f+car.RoadFeedback*.12f),8.8f,dt);
        depth=Damp(depth,unweight*(car.Acceleration*.005f),5.9f,dt);
        motionHeight=unweight*(idle+car.Vertical*.17f+car.RoadFeedback*.49f);
        Trace.Lap("cab seat");
        Readings(dt);
        Trace.Lap("cab readings");
        Arms();
        Feet(dt);
        Trace.Lap("cab limbs");
        if(unit.Remains?.Active==true)Dislocate();
        RunWatch();
        sunlight.Tick(air,root.GlobalTransform);
        Trace.Lap("cab sun");
        opticalDelta=dt;
        PaneReflections(look);
        Trace.Lap("cab panes");
        lastDial+=dt;
        if(lastDial>=.032f||frame<=2||dt<=0){
            dash.RenderTargetUpdateMode=Update.Once;
            Instruments.LightMode=Lights;
            Instruments.Refresh();
            lastDial=0;
        }
        mats.ShaderMat("glyph").SetShaderParameter(Word.Of("lamps"),car.EngineRunning?1f:0f);
        PowerBus();
        mats.ShaderMat("lcd").SetShaderParameter(Word.Of("ignition"),car.EngineRunning||car.Impacted?1f:0f);
    }
    public void Position(Camera3D camera,float yaw=0,float pitch=0,float lean=0,float fov=DefaultFov)
    {
        var seat=root.GlobalTransform;
        var swing=Motion?RX(nod)*RZ(rollHead):Basis.Identity;
        // The aligned rest pose stays pinned to the column even with the suspension tilted.
        camera.Near=.031f;camera.Fov=fov;
        camera.CullMask=WorldMask|Load|(lean>.783f?Outside:Inside|Lamination);
        Vector3 offset=V(-lean*1.024f,HeadHeight+motionHeight+lean*.026f,(Motion?depth:0)+lean*.076f)+flung;
        // Lean to look past the right bolster only beyond the passenger window.
        // At rest and when checking a mirror the viewpoint stays on the column axis.
        float glance=S(92*Deg,144*Deg,-yaw)*(1-lean);
        offset+=V(.255f,.027f,-.044f)*glance;
        pane.SetShaderParameter(Word.Of("viewpoint"),offset);
        var struck=Struck();offset+=struck.Origin;
        var local=new Transform3D(swing*struck.Basis*RY(yaw)*RX(DefaultPitch*Deg+pitch),offset);
        camera.GlobalTransform=seat*local;
        var viewport=camera.GetViewport().GetVisibleRect().Size;
        float height=Tan(fov*.5f*Deg);
        var inverse=local.Inverse();
        float width=height*viewport.X/Max(viewport.Y,1);
        UpdateMirrors(opticalDelta,inverse,width,height,lean<.784f);
        // Frustum planes in the driver's frame. A world-space AABB of the bunk
        // otherwise intersects the lens whenever the tractor is turned at 45 degrees.
        // Clipped panels remain visible in the glass and cast their complete shadows.
        foreach(var (panel,box) in lining){
            int common=31;
            for(int i=0;i<8&&common!=0;i++){
                var p=inverse*box.GetEndpoint(i);
                float z=-p.Z,u=width*z+.009f,v=height*z+.009f;
                common&=(z<.016f?1:0)|(p.X< -u?2:0)|(p.X>u?4:0)|(p.Y< -v?8:0)|(p.Y>v?16:0);
            }
            uint layer=common==0?Inside:Indirect;
            if(panel.Layers!=layer)panel.Layers=layer;
        }
    }
    // Each side renders one wide overscanned view through the actual road,
    // with separate angular windows for motorway vision and the lower convex glass.
    readonly Vector3[,] edges=new Vector3[2,8];
    float opticalDelta;
    int previous;
    internal int Drawn{get;private set;}
    internal int VisibleReturns=>previous;
    internal Camera3D Looking(int side)=>mirror[side];
    // Clip the two physical glass rectangles in eye space. Using yaw alone misses
    // the passenger mirror at wide aspect ratios and wastes a camera when zoomed.
    bool CheckReturn(int id,Transform3D toEye,float width,float height)
    {
        for(int j=0;j<2;j++){
            int flags=31;
            for(int i=0;i<4;i++){
                var p=toEye*edges[id,j*4+i];
                float z=-p.Z;
                float u=width*z+.014f,v=height*z+.014f;
                int outcode=(z<.016f?1:0)|(p.X< -u?2:0)|(p.X>u?4:0)|(p.Y< -v?8:0)|(p.Y>v?16:0);
                flags&=outcode;
            }
            if(flags==0)return true;
        }
        return false;
    }
    void UpdateMirrors(float dt,Transform3D inverse,float wide,float high,bool inside)
    {
        int active=0;Drawn=0;
        bool proximity=RoadUsers!=null&&car.EngineRunning&&!car.Impacted;
        int adjacent=0;
        if(proximity){
            var cab=car.Pose.AffineInverse();
            foreach(var u in RoadUsers.Near){
                var pos=cab*u.Pose.Origin;
                if(Abs(pos.Y)>2.72f||Abs(pos.X)>5.27f||Abs(pos.X)<1.17f)continue;
                int dir=u.Driver.Dir;
                float lo=pos.Z-(dir>0?u.Driver.Front:u.Driver.Tail);
                float hi=pos.Z+(dir>0?u.Driver.Tail:u.Driver.Front);
                if(lo<15.6f&&hi> -4.26f)adjacent|=pos.X>0?2:1;
            }
        }
        for(int j=0;j<2;j++){
            int i=2*j-1;
            float offset=car.FrameCrush;
            var point=V(i*((luxury?1.497f:1.524f)+.123f*offset),t.Eye+.028f,-.811f+.38f*offset);
            var axis=V(i*.107f,-.196f,1).Normalized();
            mirror[j].GlobalTransform=unit.Bulkhead.GlobalTransform*new Transform3D(Frame(axis,Y),point);
            float aim=(adjacent&(1<<j))!=0?1:0;
            warning[j]=dt==0?aim:Damp(warning[j],aim,aim==1?23:6,dt);
            int flag=1<<j;
            bool seeing=inside&&CheckReturn(j,inverse,wide,high);
            if(seeing)active|=flag;
            bool run=seeing&&(frame<=2||air.Quality>=2||frame%2==j||(previous&flag)==0||dt==0);
            if(!run)continue;
            Drawn|=flag;
            silvered[j].SetShaderParameter(Word.Of("unit"),new Vector4(warning[j],moisture,motionHeight,air.Night));
            returns[j].RenderTargetUpdateMode=Update.Once;
        }
        previous=active;
    }
}
