using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>Separate banks of low cloud along the valley walls. The hulls bound the volume
/// renderer. They never face the camera. The depth buffer clips wisps against trees and rocks.</summary>
public sealed class Stratus
{
    public const uint Veil=4096;
    readonly ShaderMaterial face;
    readonly MultiMeshInstance3D cloud;
    readonly ImageTexture3D field,cells;
    public Rid Cells=>cells.GetRid();
    public Rid Vapour=>this.field.GetRid();
    public Stratus(Node3D owner,Route way,Landscape ground,Materials mats)
    {
        field=Load("stratus",128,128,Image.Format.Rg8,2);
        cells=Load("cumulus",384,96,Image.Format.Rgba8,4);
        face=mats.Custom("stratus","stratus");
        face.SetShaderParameter(Word.Of("density_map"),field);face.RenderPriority=-6;
        Model proto=new();
        proto["stratus"].Box(Vector3.Zero,Vector3.One*2,White);
        Scatter scatter=new();
        var r=new Dice(30841);
        void Add(Vector3 position,Vector3 extents,float heading,float density,float threshold,float colour)
        {
            var b=RY(heading)*Basis.FromScale(extents);
            scatter.Place("stratus",new Transform3D(b,position),new Color(r.Next(),density,threshold,colour));
        }
        for(float s=0;s<Route.Len;s+=r.Range(68,163)){
            var q=way.Sample(s);
            bool alpine=q.Area==Region.Alps,fjord=q.Area==Region.Fjord;
            int number=fjord||alpine?3:1;
            for(int j=0;j<number;j++){
                int side=j==0?-1:j==1?1:r.Sign();
                float d=r.Range(211,861);
                if(fjord&&side>0)d=Landscape.Shore(s)*r.Range(.676f,1.284f);
                var p=ground.Sample(q,d,side).Position;
                float mix=r.Next();
                float h=r.Range(13,56)*(alpine||fjord?1:.322f);
                p.Y=Max(p.Y,3)+h*r.Range(.21f,1.29f);
                float course=Yaw(q.F)+r.Range(-.529f,.529f);
                float size=r.Range(162,461);
                var dim=V(r.Range(.23f,.57f)*size,h,size);
                float veil=r.Range(.51f,.98f);
                // Over the sound the cloud hangs along the slopes, the water below stays clear.
                if(fjord&&side>0){p.Y+=r.Range(24,168);veil*=.72f;}
                Add(p,dim,course,veil,alpine||fjord?mix*.67f:.45f+mix*.45f,r.Next());
                if(fjord&&side>0&&j==1&&r.Coin(.56f)){
                    p.Y=r.Range(7,21);p-=q.R*r.Range(85,240);
                    Add(p,V(size*.49f,h*.49f,.95f*size),course,.21f,.65f,r.Next());
                }
            }
        }
        // High veils cling to the distant peaks beyond the first forested rise.
        for(int i=0;i<251;i++){
            float s=Route.Mod(r.Range(-2380,12140));var q=way.Sample(s);
            float d=r.Range(1180,2900)*r.Sign();
            float y=r.Range(290,786);
            var p=q.O+q.R*d;p.Y=y;
            Add(p,V(r.Range(236,463),r.Range(57,182),r.Range(316,744)),Yaw(q.F)+r.Range(-.79f,.79f),.92f,r.Next()*.68f,.57f);
        }
        // Thin wafts above isolated cliff ledges on the warm side of the sound.
        for(int i=0;i<42;i++){
            float u=r.Range(-1980,4810);
            float e=r.Range(-356,246);
            float h=r.Range(88,526);
            var p=HighCoast.Out(u,e,h);
            float w=r.Range(124,448);
            Add(p,V(w,r.Range(26,79),w*.48f),.47f+r.Range(-.15f,.15f),r.Range(.44f,.98f),r.Range(-.12f,.25f),r.Next());
        }
        var values=scatter.Groups["stratus"];
        var batch=new MultiMesh{ TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,
            Mesh=proto.Bake(mats,"Banks"),InstanceCount=values.Count/16,Buffer=values.ToArray()};
        cloud=new(){Name="Stratus",Multimesh=batch,CastShadow=Shadow.Off,Layers=Veil};
        owner.AddChild(cloud);
    }
    static ImageTexture3D Load(string name,int n,int count,Image.Format format,int bpp)
    {
        var cloud=Godot.FileAccess.GetFileAsBytes($"res://Textures/{name}.dat");
        var layers=new Godot.Collections.Array<Image>();
        for(int k=0;k<count;k++)layers.Add(Image.CreateFromData(n,n,false,format,cloud.AsSpan(k*n*n*bpp,n*n*bpp)));
        var tex=new ImageTexture3D();
        var err=Larder.Alone(()=>tex.Create(format,n,n,count,false,layers));
        if(err!=Error.Ok)throw new Exception("Condensate field "+err);
        foreach(var layer in layers)layer.Dispose();
        return tex;
    }
    public void Tick(Atmosphere air,Camera3D camera)
    {
        if((camera.CullMask&Veil)==0)camera.CullMask|=Veil;
        float density=air.Mode switch{SkyMode.Sun=>.117f,SkyMode.Variable=>.316f,SkyMode.Cloud=>.60f,SkyMode.Fog=>.052f,
            SkyMode.Thunder=>1,SkyMode.Drizzle=>.70f,SkyMode.Snow=>.70f,_=>.974f};
        cloud.Visible=density>.072f&&air.Quality>0;
        if(!cloud.Visible)return;
        float gold=air.Time is Hour.Early or Hour.Sunset?1:0;
        float weight=air.Mode switch{SkyMode.Thunder=>.39f,SkyMode.Drizzle=>.74f,SkyMode.Snow=>1.018f,_=>.824f};
        float dawn=gold*(1-.83f*air.Rain);
        face.SetShaderParameter(Word.Of("strata"),new Vector4(density,dawn,weight,air.Quality));
    }
}
