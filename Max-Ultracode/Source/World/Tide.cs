using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

/// <summary>Sea surface at datum zero and a mirrored perspective camera below it.
/// The reflected view is reprojected from the last acquired camera pose. It can therefore
/// be captured at a lower rate while the truck and the normal field continue to move.</summary>
public sealed class Tide
{
    const uint Sea=64;
    readonly MeshInstance3D water,tarn;
    readonly SubViewport returnView;
    readonly Camera3D mirror;
    readonly ShaderMaterial face,brook,soil;
    readonly Vector3[] ripples=new Vector3[155];
    readonly Atmosphere air;
    bool enabled,high,rural;
    int quality=-1;
    public Tide(Node3D owner,Materials mats,Atmosphere atmosphere,Landscape land)
    {
        air=atmosphere;
        returnView=new SubViewport{Name="FjordReflection",UseHdr2D=true,Size=new(512,288),OwnWorld3D=false,
            PositionalShadowAtlasSize=0,RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled,MeshLodThreshold=2};
        owner.AddChild(returnView);
        mirror=new Camera3D{Name="BelowSurface",Near=.53f,Far=6830,
            Environment=air.Optic,CullMask=(VehicleArt.WorldMask&~Sea)|VehicleArt.Outside|VehicleArt.Load|VehicleArt.Puddle|Stratus.Veil};
        returnView.AddChild(mirror);mirror.MakeCurrent();
        brook=mats.ShaderMat("rill");
        soil=mats.ShaderMat("earth");
        brook.SetShaderParameter(Word.Of("reflected"),returnView.GetTexture());
        for(int i=0;i<ripples.Length;i++){
            int station=24668+8*i;
            var ch=Linden.Creek(station);
            var pos=land.Sample(station,ch.Offset).Position;
            pos.Y=ch.Surface;
            ripples[i]=pos;
        }
        face=mats.Custom("tide","tide");
        face.SetShaderParameter(Word.Of("reflected"),returnView.GetTexture());
        face.SetShaderParameter(Word.Of("wave_tex"),mats.Tex("swell.png"));
        face.SetShaderParameter(Word.Of("noise_tex"),mats.Tex("noise.png"));
        Model sheet=new();var plane=sheet["tide"];
        // Denser tessellation in the first few metres, generous coverage at the horizon.
        float Dim(int n)=>Sign(n)*(Abs(n)*.54f+Pow(Abs(n)/116f,4.7f)*7300);
        const int half=116;
        for(int i=-half;i<=half;i++)for(int j=-half;j<=half;j++){
            int k=plane.Vert(V(Dim(i),0,Dim(j)),Y,new(i,j),White);
            if(i!=-half&&j!=-half)plane.Grid(k-2*half-2,k-2*half-1,k,k-1);
        }
        water=sheet.Put(owner,mats,"Water",default,Sea);
        water.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        water.ExtraCullMargin=2;water.Visible=false;
        // Kesselbach ends in a tarn above datum. Only one water body is in view
        // in either watershed, so the two projections share one capture buffer.
        Model reservoir=new();
        var level=reservoir["tide"];
        for(int x=3410;x<=4210;x+=8)for(int z=-2060;z<=-780;z+=8){
            int k=level.Vert(V(x,Kesselbach.Tarn,z),Y,new(x,z),White);
            if(x>3410&&z> -2060)level.SmartGrid(k-162,k-161,k,k-1);
        }
        tarn=reservoir.Put(owner,mats,"Eissee",default,Sea);
        tarn.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        tarn.ExtraCullMargin=1;tarn.Visible=false;
    }
    internal void Inspect(string path,float pickX,float pickY,Node root)
    {
        if(!enabled)return;
        using var sample=returnView.GetTexture().GetImage();
        sample?.Convert(Image.Format.Rgba8);sample?.SavePng(System.IO.Path.ChangeExtension(path,"pool.png"));
        if(pickX>=0)Pick.At(root,mirror,pickX,pickY);
    }
    static Vector3 Flip(Vector3 p)=>V(p.X,-p.Y,p.Z);
    static bool TarnInView(Camera3D eye,Vector3 position)
    {
        var f=-eye.GlobalBasis.Z;
        float edge=Cos(Min(1.48f,(10+eye.Fov*.988f)*Deg));
        for(int j=0;j<=8;j++){
            float t=j/8f;
            Vector3 p=V(Lerp(3611,3955,t),Kesselbach.Tarn,Lerp(-1824,-1339,t));
            Vector3 delta=p-position;
            if(delta.LengthSquared()<135*135||f.Dot(delta.Normalized())>edge)return true;
        }
        return false;
    }
    public void Tick(float s,Camera3D lens)
    {
        bool show=s>6070&&s<16770;
        bool lake=s<3980||s>28920;
        bool rill=s>23600&&s<27200;
        if(lake!=high||rill!=rural){
            rural=rill;
            high=lake;enabled=false;
            mirror.CullMask=(mirror.CullMask&~(524288u|262144u))|(lake?524288u:0)|(rural?262144u:0);
            mirror.Far=rural?658:6830;
        }
        tarn.Visible=lake;
        if(!show&&!lake&&!rill){
            water.Visible=enabled=false;
            return;
        }
        Vector3 p=lens.GlobalPosition;
        water.Visible=show;
        float y=lake?Kesselbach.Tarn:0;
        if(rill){
            Vector3 axis=-lens.GlobalBasis.Z;
            float best=209;
            bool available=false;
            foreach(var centre in ripples){
                Vector3 v=centre-p;
                float r=v.Length();
                if(r>207)continue;
                float forward=v.Dot(axis)/Max(.02f,r);
                if(forward<.23f&&r>12.5f)continue;
                float weight=r+19*(1-forward);
                if(weight>=best)continue;
                y=centre.Y;best=weight;available=true;
            }
            if(!available){brook.SetShaderParameter(Word.Of("capture"),0f);enabled=false;water.Visible=false;return;}
            brook.SetShaderParameter(Word.Of("haze"),air.World.FogLightColor);
        }
        var target=rill?brook:face;
        Vector3 position=Flip(p)+2*y*Y;
        var k=water.Position;
        if(!enabled||(Flat(p)-k).LengthSquared()>9*9)water.Position=V(Floor(p.X/7)*7,0,Floor(p.Z/7)*7);
        face.SetShaderParameter(Word.Of("haze"),air.World.FogLightColor);
        face.SetShaderParameter(Word.Of("density"),air.Fog);
        face.SetShaderParameter(Word.Of("sunlight"),air.Sun.LightColor);
        bool jump=!enabled || position.DistanceSquaredTo(mirror.Position)>36 || (-Flip(lens.GlobalBasis.Z)).Dot(-mirror.GlobalBasis.Z)<.996f;
        enabled=true;
        int detail=air.Quality;
        if(detail!=quality){
            quality=detail;jump=true;
            returnView.Size=detail switch{0=>Waterline.Size(288,162),1=>Waterline.Size(440,248),2=>Waterline.Size(640,360),_=>Waterline.Size(832,468)};
        }
        bool active=air.Tunnel<.96f&&p.Y>y+.24f&&(!lake||TarnInView(lens,p));
        target.SetShaderParameter(Word.Of("capture"),active?1f:0f);
        if(!active){enabled=false;return;}
        target.SetShaderParameter(Word.Of("pupil"),position);
        if(jump||Rota.Turn((quality==3?2:quality==2?Runoff.Active?4:3:quality==1?4:6)+(lake?2:0),1)){
            Basis source=lens.GlobalBasis;
            Vector3 eye=position;
            var b=new Basis(Flip(source.X),-Flip(source.Y),Flip(source.Z));
            const float aspect=16f/9;
            float wide=Min(119,lens.Fov+16),h=Tan(.5f*wide*Deg),w=h*aspect;
            target.SetShaderParameter(Word.Of("window"),Waterline.Aim(mirror,b,eye,Y,wide,aspect,.06f));
            if(rill){
                brook.SetShaderParameter(Word.Of("height"),y);
                soil.SetShaderParameter(Word.Of("stream_level"),y);
            }
            target.SetShaderParameter(Word.Of("extent"),new Vector2(.5f/w,-.5f/h));
            target.SetShaderParameter(Word.Of("mirror"),b);
            target.SetShaderParameter(Word.Of("eye"),eye);
            returnView.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
        }
    }
}
