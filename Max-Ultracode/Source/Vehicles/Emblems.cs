using Godot;
using System.IO;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class VehicleArt
{
    readonly record struct GlyphEdge(Vector2[] Points,int[] Index);
    static GlyphEdge[][] lettering;
    static GlyphEdge[][] Characters()
    {
        if(lettering!=null)return lettering;
        using var stream=new MemoryStream(Godot.FileAccess.GetFileAsBytes("res://Textures/relief.dat"));
        using var reader=new BinaryReader(stream);
        // Badges of several bodies are cut at once: publish the table only when it is complete.
        var words=new GlyphEdge[6][];
        for(int word=0;word<6;word++){
            int length=reader.ReadInt32();
            var parts=new GlyphEdge[length];
            for(int index=0;index<length;index++){
                int count=reader.ReadInt32(),n=reader.ReadInt32();
                var points=new System.Collections.Generic.List<Vector2>();
                var faces=new System.Collections.Generic.List<int>();
                // Closed contours share an orientation convention. TrueType's
                // material is on the right, including around counters.
                for(int k=0;k<count;k++){
                    int total=reader.ReadInt32();
                    int start=points.Count;
                    for(int i=0;i<total;i++)points.Add(new(reader.ReadSingle(),reader.ReadSingle()));
                    for(int i=start;i<points.Count;i++)faces.Add(i+1==points.Count?start:i+1);
                }
                for(int k=0;k<3*n;k++)faces.Add(reader.ReadInt32());
                parts[index]=new([..points],[..faces]);
            }
            words[word]=parts;
        }
        return lettering=words;
    }
    // X and Y in the plane of the badge. The plunge follows a bowed grille.
    internal static void Emblem(Model m,int id,Vector3 position,Vector3 across,float height,float curve=0,float rake=0,string material="crest",uint tone=0)
    {
        var rim=m[material];var face=m[material];
        Vector3 outwards=across.Cross(Y);
        var up=Y-outwards*rake;
        Vector3 Place(Vector2 at,float level)
        {
            float x=at.X*height;
            return position+across*x+up*(at.Y*height)+outwards*(height*level-curve*x*x);
        }
        foreach(var glyph in Characters()[id]){
            var v=glyph.Points;var ix=glyph.Index;
            int[] prior=new int[v.Length];
            Vector2[] bevel=new Vector2[v.Length];
            for(int j=0;j<v.Length;j++)prior[ix[j]]=j;
            for(int j=0;j<v.Length;j++){
                var a=(v[j]-v[prior[j]]).Normalized();var b=(v[ix[j]]-v[j]).Normalized();
                var side=(a+b).Normalized();
                Vector2 inset=new(side.Y,-side.X);
                bevel[j]=v[j]+inset*Min(.027f,.013f/Max(.001f,side.Dot(b)));
            }
            for(int j=0;j<v.Length;j++){
                int k=ix[j];
                var b=v[k]-v[j];
                Vector3 n=(up*b.Y+across*b.X);
                n=outwards.Cross(n).Normalized();
                rim.Quad(Place(v[j],-.036f),Place(v[k],-.036f),Place(v[k],.051f),Place(v[j],.051f),0x6b706c,n);
                rim.Quad(Place(v[j],.051f),Place(v[k],.051f),Place(bevel[k],.071f),Place(bevel[j],.071f),0xddddd5,n+outwards);
            }
            for(int j=v.Length;j<ix.Length;j+=3)
                face.FlatTri(Place(bevel[ix[j]],.071f),Place(bevel[ix[j+1]],.071f),Place(bevel[ix[j+2]],.071f),tone!=0?tone:id==1||id==4?0x989893u:0xe9e9e4u,outwards);
        }
    }
}
