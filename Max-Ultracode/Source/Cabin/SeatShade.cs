using Godot;
using System.Collections.Generic;
using static Kammweg.M;
using Env=Godot.Environment;
using Update=Godot.SubViewport.UpdateMode;

namespace Kammweg;

/// <summary>A metre-scale orthographic pass restricted to the cab. The terrain
/// cascades still give the road and mountain shadows in the main view.
/// The auxiliary world shares GPU meshes and never draws sky, glass or lights.</summary>
public sealed class SeatShade
{
    const float Span=3.401f;
    readonly SubViewport map;
    readonly ShaderMaterial mask;
    readonly Camera3D lens;
    readonly List<(MeshInstance3D master,MeshInstance3D shadow)> parts=[];
    readonly List<ShaderMaterial> interior=[];
    readonly Vector3 focus=V(.453f,-.187f,-.318f);
    int level=-1;
    bool drawn;
    Vector3 ray,eye;
    Basis basis;

    public SeatShade(Node3D owner,Materials paints){
        map=new(){Name="SunThroughWindows",Size=new(512,512),OwnWorld3D=true,
            PositionalShadowAtlasSize=0,RenderTargetUpdateMode=Update.Disabled,UseHdr2D=true};
        owner.AddChild(map);
        lens=new(){Name="CabRoofLight",Environment=new(){
            BackgroundMode=Env.BGMode.Color,BackgroundColor=Colors.Black,
            AmbientLightSource=Env.AmbientSource.Disabled,ReflectedLightSource=Env.ReflectionSource.Disabled,
            TonemapMode=Env.ToneMapper.Linear}};
        lens.SetOrthogonal(Span,.101f,6.45f);
        map.AddChild(lens);lens.MakeCurrent();
        mask=paints.Custom("shade_trim","suntrim");
        foreach(var name in new[]{"nappa","skin","wrapped","tpe","keycap","suit","cabmetal","ash","antique","milled","machined","dungaree","canvas","grates","documents","purl","checked"}){
            var mat=paints.ShaderMat(name);
            mat.SetShaderParameter(Word.Of("sun_trim"),map.GetTexture());
            interior.Add(mat);
        }
    }

    // Coloured vertices subdivide the upholstery for contact lighting. The actual
    // shadow outline is already complete before subdivision. Project that mesh once
    // with a single material to avoid shading the same surface a second time.
    internal static ArrayMesh Section(Model whole,Model[] panels)
    {
        int n=0,f=0;
        void Count(Model m){
            foreach(var s in m.Parts.Values){ n+=s.Count;f+=s.Triangles.Count; }
        }
        Count(whole);
        foreach(var m in panels)Count(m);
        var points=new Vector3[n];var index=new int[f];
        n=f=0;
        void Copy(Model m){
            foreach(var s in m.Parts.Values){
                s.Points.CopyTo(points,n);
                foreach(int v in s.Triangles)index[f++]=n+v;
                n+=s.Count;
            }
        }
        Copy(whole);
        foreach(var m in panels)Copy(m);
        using var a=new Godot.Collections.Array();
        a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex]=points;
        a[(int)Mesh.ArrayType.Index]=index;
        ArrayMesh shape=new(){ResourceName="CabSunBlock"};
        shape.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a);
        return shape;
    }
    public void Add(MeshInstance3D part,Mesh silhouette=null)
    {
        var node=new MeshInstance3D{Mesh=silhouette??part.Mesh,MaterialOverride=mask,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        map.AddChild(node);
        parts.Add((part,node));
    }
    public void Clear()
    {
        foreach(var (_,copy) in parts)copy.QueueFree();
        parts.Clear();level=-1;drawn=false;
    }

    public void Tick(Atmosphere air,Transform3D seat)
    {
        int quality=air.Time==Hour.Night||air.Sun.LightEnergy<.036f?0:air.Quality;
        if(level!=quality){
            int s=quality switch {3=>2048,2=>1536,1=>1024,_=>512};
            map.Size=new(s,s);
            level=quality;drawn=false;
            foreach(var m in interior)m.SetShaderParameter(Word.Of("trim_scale"),new Vector2(quality>0?Span:0,s));
        }
        if(quality==0)return;
        // The map belongs to the cab and travels with it. The sun moves in it only as the road
        // turns, and under rain clouds it hardly shows at all.
        Vector3 local=seat.Basis.Transposed()*air.LightDir;
        bool draw=!drawn||local.Dot(ray)<.9999f||(air.Overcast?Rota.Turn(4,3):Rota.Turn(2,1));
        if(draw){
            drawn=true;ray=local;
            basis=Frame(-local,Y);
            eye=focus+local*3.31f;
            lens.Transform=new(basis,eye);
            foreach(var (src,dst) in parts){
                dst.Transform=src.Transform;
                dst.Visible=src.Visible;
            }
            map.RenderTargetUpdateMode=Update.Once;
        }
        var orientation=seat.Basis*basis;
        var position=seat*eye;
        foreach(var mat in interior){
            mat.SetShaderParameter(Word.Of("trim_frame"),orientation);
            mat.SetShaderParameter(Word.Of("trim_eye"),position);
        }
    }
}
