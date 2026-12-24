using Godot;
using static Kammweg.M;
using static System.MathF;
namespace Kammweg;

/// <summary>Local reflection of geometry above the wet road. Re-use the latest valid image
/// in world space. Capture a new image if the driver looks round, or the tangent changes.</summary>
public sealed partial class Runoff
{
    readonly SubViewport buffer;
    readonly Camera3D mirror;
    readonly Atmosphere sky;
    readonly Route route;
    readonly ShaderMaterial[] surfaces;
    int detail=-1;
    bool valid;
    // The road has taken its picture in one of the last frames, other cameras keep out of its way.
    public static bool Active{get;private set;}
    const float Aspect=16f/9;
    Vector3 focus,direction,normal,level;
    float fov;
    public Runoff(Node3D root,Route road,Atmosphere air,Materials mats)
    {
        route=road;sky=air;library=mats;
        buffer=new SubViewport{Name="WaterFilm",UseHdr2D=true,Size=new(448,252),OwnWorld3D=false,PositionalShadowAtlasSize=0,
            RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled,MeshLodThreshold=2};
        root.AddChild(buffer);
        mirror=new Camera3D{Name="BelowRoad",Near=.27f,Far=610,Environment=air.Optic,
            CullMask=(1|64|VehicleArt.Outside|VehicleArt.Load|VehicleArt.Puddle|16)};
        buffer.AddChild(mirror);mirror.MakeCurrent();
        surfaces=[mats.ShaderMat("road"),mats.ShaderMat("basin"),mats.ShaderMat("drain")];
        static ImageTexture Read(string name,int w,int h,bool mipmaps)
        {
            var pixels=Godot.FileAccess.GetFileAsBytes("res://Textures/"+name+".dat");
            using var image=Image.CreateFromData(w,h,false,Image.Format.Rgba8,pixels);
            if(mipmaps)image.GenerateMipmaps();
            return Larder.Alone(()=>ImageTexture.CreateFromImage(image));
        }
        var soak=Read("soak",1536,4800,true);
        var ripple=Read("dimple",768,768,false);
        foreach(var m in surfaces){
            m.SetShaderParameter(Word.Of("puddle_tex"),buffer.GetTexture());
            m.SetShaderParameter(Word.Of("soak_field"),soak);
            m.SetShaderParameter(Word.Of("dimple_field"),ripple);
        }
    }
    internal void Inspect(string image)
    {
        if(!valid)return;
        using var sample=buffer.GetTexture().GetImage();
        sample?.Convert(Image.Format.Rgba8);sample?.SavePng(System.IO.Path.ChangeExtension(image,"ref.png"));
    }
    public void Tick(float s,Camera3D lens,Motorcade traffic,Dynamics driver,Cabin interior,Lighting street,Closure closure)
    {
        Following(traffic,driver);
        bool enabled=sky.Quality>0&&sky.Wet>.105f&&sky.Tunnel<.94f;
        Vector3 p=lens.GlobalPosition;
        if(!enabled){
            if(valid)foreach(var m in surfaces)m.SetShaderParameter(Word.Of("puddle_mix"),0f);
            Active=valid=false;return;
        }
        Active=true;
        bool update=!valid||detail!=sky.Quality;
        if(detail!=sky.Quality){
            detail=sky.Quality;
            buffer.Size=detail switch{1=>Waterline.Size(352,198),2=>Waterline.Size(576,324),_=>Waterline.Size(864,486)};
        }
        var dir=-lens.GlobalBasis.Z;
        float at=route.Project(p,s);
        var q=route.Sample(at);
        Refractions(lens,p,dir,q,traffic,driver,interior,street,closure);
        float offset=ClampF(Flat(dir).Dot(q.F)*10,-10,10);
        var plane=route.Sample(at+offset);
        var n=plane.U;
        if(!update)update=direction.Dot(dir)<.994f || normal.Dot(n)<.99996f || p.DistanceSquaredTo(focus)>22 ||
                      Abs(fov-lens.Fov)>2 || Rota.Turn(detail==3?1:detail==2?2:4,0);
        if(!update){
            var pupil=level+(p-level)-normal*2*(p-level).Dot(normal);
            foreach(var m in surfaces)m.SetShaderParameter(Word.Of("puddle_pupil"),pupil);
            return;
        }
        focus=p;direction=dir;normal=n;valid=true;fov=lens.Fov;
        Vector3 Flip(Vector3 v)=>v-n*2*v.Dot(n);
        var ground=level=plane.O;
        Vector3 eye=ground+Flip(p-ground);
        var source=lens.GlobalBasis;
        var view=new Basis(Flip(source.X),-Flip(source.Y),Flip(source.Z));
        float wide=Min(128,lens.Fov+16),h=Tan(.5f*wide*Deg),w=h*Aspect;
        var window=Waterline.Aim(mirror,view,eye,n,wide,Aspect);
        foreach(var m in surfaces){
            m.SetShaderParameter(Word.Of("puddle_mix"),1f);
            m.SetShaderParameter(Word.Of("puddle_eye"),eye);
            m.SetShaderParameter(Word.Of("puddle_pupil"),eye);
            m.SetShaderParameter(Word.Of("puddle_camera"),p);
            m.SetShaderParameter(Word.Of("puddle_extent"),new Vector2(.5f/w,-.5f/h));
            m.SetShaderParameter(Word.Of("puddle_view"),view);
            m.SetShaderParameter(Word.Of("puddle_window"),window);
        }
        buffer.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
    }
    static float ClampF(float x,float min,float max)=>System.Math.Clamp(x,min,max);
}
