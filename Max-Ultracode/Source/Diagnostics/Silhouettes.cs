using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using static Kammweg.M;
using static System.MathF;
using Env=Godot.Environment;
namespace Kammweg;

// Render the conifers of the live road for the distant atlas: colour, slope with openness and
// the numbers of the twigs, three azimuths each. This command uses only a separate viewport
// during authoring, Resources/claude-flora/baum.py --forest joins the sheets with the
// broadleaf trees. Weather, sun and shade are evaluated on the road at runtime.
public static partial class Botany
{
    internal const int Cells=9, Rows=6, Tile=448;
    internal const float Width=20.48f, Centre=8.39f;

    public sealed class Silhouettes
    {
        const int Fine=2,Strips=3;
        readonly SubViewport paper;
        readonly string file;
        readonly List<ShaderMaterial> inks=new();
        readonly HashSet<Shader> seen=[];
        int frame;
        public Silhouettes(Node3D owner,string location)
        {
            file=location;
            var materials=new Materials();
            var models=new Instances(materials);
            Register(materials,models);
            var ambient=new Env{BackgroundMode=Env.BGMode.Color,BackgroundColor=new Color(.03f,.05f,.02f,0),
                 AmbientLightSource=Env.AmbientSource.Disabled,TonemapMode=Env.ToneMapper.Linear,
                 ReflectedLightSource=Env.ReflectionSource.Disabled};
            paper=new SubViewport{
                Name="Arboretum",Size=new(Cells*Tile*Fine,Strips*Tile*Fine),OwnWorld3D=true,TransparentBg=true,
                PositionalShadowAtlasSize=0,Msaa3D=Viewport.Msaa.Disabled,
                RenderTargetUpdateMode=SubViewport.UpdateMode.Once
            };
            owner.AddChild(paper);
            var camera=new Camera3D{Name="Colour",Environment=ambient,Position=Z*31};
            camera.SetOrthogonal(Strips*Width,.125f,64);
            paper.AddChild(camera);
            camera.MakeCurrent();
            int id=0;
            foreach(var family in Whorls)foreach(var key in family){
                var mesh=models[key].Geometry;
                for(int surface=0;surface<mesh.GetSurfaceCount();surface++){
                    var mat=(ShaderMaterial)mesh.SurfaceGetMaterial(surface);
                    if(!inks.Contains(mat))inks.Add(mat);
                    var program=mat.Shader;
                    if(!seen.Add(program))continue;
                    string code=program.Code;
                    int mode=code.IndexOf("render_mode",StringComparison.Ordinal);
                    int end=code.IndexOf(';',mode);
                    bool leaf=code.Contains("crown_share");
                    code=code[..mode]+"render_mode unshaded, fog_disabled, shadows_disabled, cull_disabled;\n"+
                        "uniform int plate=0;\n"+code[(end+1)..];
                    // Whole crowns without wind, retirement and quality reductions.
                    code=code.Replace("float far=distance(base,km_lens);","float far=0.;r=0.;")
                        .Replace("distance(o,km_lens)","0.")
                        .Replace("km_motion.y","0.")
                        .Replace("#include \"","#include \"res://Shaders/");
                    code=code[..code.LastIndexOf('}')]+@"
                        vec3 v=plate==1?vec3(normalize(NORMAL).xy*.5+.5,AO):vec3("+(leaf?"texture(relief,UV,-.62).a":".5")+@");
                        EMISSION=vec3(0.);BACKLIGHT=vec3(0.);
                        if(plate>0)ALBEDO=mix(v/12.92,pow((v+.055)/1.055,vec3(2.4)),step(.04045,v));
                    }";
                    program.Code=code;
                }
                for(int side=0;side<3;side++){
                    int col=id%Cells,row=id/Cells;
                    var centre=V((col-(Cells-1)*.5f)*Width,((Strips-1)*.5f-row)*Width-Centre,0);
                    var x=new MeshInstance3D{ Name=key+side,Mesh=mesh,Transform=new(RY(-side*PI/3),centre) };
                    paper.AddChild(x);
                    id++;
                }
            }
            GD.Print("Crown views ",id);
            if(id!=Cells*Strips)throw new InvalidOperationException("Grove array");
        }
        public bool Step()
        {
            ++frame;
            if(frame%6!=5)return false;
            int plate=frame/6;
            var image=paper.GetTexture().GetImage();
            var outName=Path.Combine(file,"nadel"+plate+".png");
            var error=image.SavePng(outName);
            GD.Print("Tree atlas ",outName," ",error," ",image.GetSize());
            image.Dispose();
            if(error!=Error.Ok)throw new IOException(outName);
            if(plate==2)return true;
            foreach(var mat in inks)mat.SetShaderParameter("plate",plate+1);
            paper.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
            return false;
        }
    }
}
