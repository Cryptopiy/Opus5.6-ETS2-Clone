using Godot;
using System;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

/// <summary>A continuously reprojected elevation mesh behind the navigation line.
/// A single draw surface is shared by all dashboard variants. Its rows are
/// painted far to near in the same display buffer as the instruments.</summary>
public sealed partial class MapRelief : MeshInstance2D
{
    const int Along=256,Across=216;
    internal const float Width=700,Height=400,Mid=319,H=1.94f,V=1.066f,P=.00388f;
    readonly ShaderMaterial face;
    public MapRelief()
    {
        Name="RoadBook";
        Position=new Vector2(0,Instruments.GaugeHeight);
        ShowBehindParent=true;
        TextureFilter=TextureFilterEnum.LinearWithMipmaps;
        face=new ShaderMaterial{Shader=GD.Load<Shader>("res://Shaders/chart.gdshader")};
        face.SetShaderParameter(Word.Of("chart"),GD.Load<Texture2D>("res://Textures/itinerary.jpg"));
        using var img=Image.CreateFromData(4096,4096,false,Image.Format.Rh,
            Godot.FileAccess.GetFileAsBytes("res://Textures/plate.dat"));
        face.SetShaderParameter(Word.Of("elevation"),Larder.Alone(()=>ImageTexture.CreateFromImage(img)));
        face.SetShaderParameter(Word.Of("projection"),new Vector4(H,V,P,Mid));
        Material=face;
        Mesh=Shell();
    }
    static ArrayMesh Shell()
    {
        const int pitch=Across+1;
        var vertices=new Vector2[pitch*(Along+1)];
        var offsets=new Vector2[vertices.Length];
        var tris=new int[6*Across*Along];
        int i=0;
        for(int j=0;j<=Along;j++){
            float v=j/(float)Along;
            float depth=(j==0?1:1-(j-1f)/(Along-1));
            // Reciprocal spacing provides more terrain triangles near the pointer.
            float d=1/(1+P*(-139))+(1/(1+P*4250)-1/(1+P*(-139)))*depth;
            float z=(1/d-1)/P;
            for(int k=0;k<=Across;k++){
                float u=k/(float)Across;
                int a=j*pitch+k;
                vertices[a]=new(u*Width,v*Height);
                offsets[a]=new((u-.5f)*(Width+15)/(H*d),j==0?10000:z);
                if(k<1||j<1)continue;
                tris[i++]=a-pitch-1;tris[i++]=a-pitch;tris[i++]=a;
                tris[i++]=a-pitch-1;tris[i++]=a;tris[i++]=a-1;
            }
        }
        var aMesh=new ArrayMesh();
        using var data=new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex]=vertices;
        data[(int)Mesh.ArrayType.TexUV]=offsets;
        data[(int)Mesh.ArrayType.Index]=tris;
        aMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data,flags:Mesh.ArrayFormat.FlagUse2DVertices);
        return aMesh;
    }
    public void Place(Vector3 eye,Vector3 forward,float dusk)
    {
        face.SetShaderParameter(Word.Of("eye"),eye);
        face.SetShaderParameter(Word.Of("aim"),new Vector2(forward.X,forward.Z));
        face.SetShaderParameter(Word.Of("night"),dusk);
    }
}
