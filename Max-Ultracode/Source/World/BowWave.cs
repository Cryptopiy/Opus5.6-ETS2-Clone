using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.HighCoast;
namespace Kammweg;

/// <summary>Interpolated history follows the swept path of the bow and propeller,
/// independent of the heave and pitch of the hull. The wash rides the water surface.</summary>
public sealed class BowWave
{
    readonly ShaderMaterial material;
    readonly MeshInstance3D strip;
    readonly Channel course;
    const int Rows=73;
    readonly Vector4[] spine=new Vector4[Rows];
    readonly float[] station=new float[Rows];
    readonly float[] extent=new float[Rows];
    public BowWave(Node3D parent,Materials mats,Channel path,float length,float width,float stream,string id)
    {
        course=path;
        Model model=new();
        material=mats.Custom(id,"propwash");
        material.SetShaderParameter(Word.Of("noise_tex"),mats.Tex("noise.png"));
        material.SetShaderParameter(Word.Of("wave_tex"),mats.Tex("swell.png"));
        material.SetShaderParameter(Word.Of("vessel"),new Vector4(length,width,stream,path.Rate));
        Surface white=model[id];
        for(int j=0;j<Rows;j++){
            float t=j/(Rows-1f);
            float s=t*(.35f+.65f*t)*(length+stream);
            float z=-length*.492f+s;
            station[j]=z;
            extent[j]=.69f*width+Min(s*.338f,66);
            for(int i=0;i<=24;i++){
                float across=(i-12)/12f;
                int v=white.Vert(V(across*extent[j],0,z),Y,new(across,j),White,new(s,extent[j]));
                if(i*j!=0)white.Grid(v-26,v-25,v,v-1);
            }
        }
        strip=model.Put(parent,mats,"Water_"+id,default,16);
        strip.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        strip.VisibilityRangeEnd=2850;
        float span=stream+length*.76f;
        strip.CustomAabb=new Aabb(V(-span,-3,-span),V(span*2,6,span*2));
        Update(path.Pose(0),0);
    }
    public void Update(Transform3D pose,float clock)
    {
        strip.Position=pose.Origin;
        float from=course.Initial+clock*course.Rate;
        for(int j=0;j<Rows;j++){
            float z=station[j];
            var v=course.At(from-z,out var direction);
            var traced=Out(v.X,v.Y)-pose.Origin;
            var aft=pose.Basis.Z*z;
            float t=S(-7,60,z);
            var at=aft.Lerp(traced,t);
            var transverse=pose.Basis.X.Lerp((U*direction.X+D*direction.Y).Cross(Y),t).Normalized();
            spine[j]=new(at.X,at.Z,transverse.X,transverse.Z);
        }
        material.SetShaderParameter(Word.Of("keel"),spine);
    }
}
