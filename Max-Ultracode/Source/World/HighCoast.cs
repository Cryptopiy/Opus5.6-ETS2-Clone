using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>Fictional shore profiled from two laser surveys of Norway, © Kartverket.
/// A shared error pyramid over both legs of a triangle prevents T-junctions where
/// the more detailed cliff meshes touch a metre-scale patch of moorland.</summary>
public sealed partial class HighCoast
{
    const int Size=128;
    readonly float[] height;
    readonly byte[] stand;
    readonly float[] errors;
    readonly int w,h;
    readonly float unit,u0,v0;
    internal static readonly Vector3 O=V(-1170,0,-5980);
    internal static readonly Vector3 U=V(-.851f,0,.525f).Normalized(),D=V(-.525f,0,-.851f).Normalized();
    public static Vector3 Out(float u,float v,float altitude=0)=>O+U*u+D*v+Y*altitude;
    public static float Along(Vector3 p)=>(p-O).Dot(U);
    public static float Inward(Vector3 p)=>(p-O).Dot(D);
    readonly bool inland;
    public HighCoast(bool inner=false)
    {
        inland=inner;
        byte[] raw=Godot.FileAccess.GetFileAsBytes(inner?"res://Textures/headland.dat":"res://Textures/kyst.dat");
        using var r=new System.IO.BinaryReader(new System.IO.MemoryStream(raw));
        w=r.ReadInt32();h=r.ReadInt32();unit=r.ReadSingle();u0=r.ReadSingle();v0=r.ReadSingle();
        int n=w*h;
        height=new float[n];
        errors=new float[n];
        stand=new byte[n];
        var values=MemoryMarshal.Cast<byte,ushort>(raw.AsSpan(20,2*n));
        for(int i=0;i<n;i++)height[i]=values[i]/64f-64;
        Array.Copy(raw,20+2*n,stand,0,n);
        if(!inland){Ravines();Bore();SurveyLanding();}
        Hierarchy();
    }
    public bool Inside(float u,float v)=>u>=u0&&u<u0+(w-1)*unit&&v>=v0&&v<v0+(h-1)*unit;
    public float Elevation(float u,float v)
    {
        if(!Inside(u,v))return -38;
        float a=(u-u0)/unit,b=(v-v0)/unit;
        int x=(int)a,y=(int)b;int l=x+w*y;
        a-=x;b-=y;
        return Lerp(Lerp(height[l],height[l+1],a),Lerp(height[l+w],height[l+w+1],a),b);
    }
    public Vector3 Shore(float u)
    {
        float a=v0,b=1150;
        for(float t=-875;t<1150;t+=19){
            if(Elevation(u,t)>.51f){a=t-19;b=t;break;}
        }
        for(int n=0;n<16;n++){
            float v=(a+b)*.5f;
            if(Elevation(u,v)>0)b=v;else a=v;
        }
        return Out(u,(a+b)*.5f);
    }
    Vector3 Point(int i)=>Out(u0+i%w*unit,v0+i/w*unit,height[i]);
    float Local(int i,int delta,int y)
    {
        float deviation=Abs(height[i]-.5f*(height[i-delta]+height[i+delta]));
        float scale=.82f+1.62f*S(760,2080,v0+unit*y);
        float edge=S(-2,-24,height[i]);
        return deviation/(scale+edge*6);
    }
    void Hierarchy()
    {
        for(int d=1;d<Size;d*=2){
            int line=w*d;
            // Each axis-aligned hypotenuse has four diagonal children at half step,
            // two in each adjoining square. Resolve all four before the parent diagonal.
            float Descendants(int i,int dx,int dy){
                if(d==1)return 0;
                return Max(errors[i+dx+dy],errors[i-dx+dy]);
            }
            for(int y=0;y<h;y+=2*d)for(int x=d;x<w-1;x+=2*d){
                int i=y*w+x;
                float above=y>0?Descendants(i,d/2,-line/2):0;
                float below=y<h-1?Descendants(i,d/2,line/2):0;
                errors[i]=Max(Local(i,d,y),Max(above,below));
            }
            for(int y=d;y<h-1;y+=2*d)for(int x=0;x<w;x+=2*d){
                int i=y*w+x;
                float left=x>0?Descendants(i,line/2,-d/2):0;
                float right=x<w-1?Descendants(i,line/2,d/2):0;
                errors[i]=Max(Local(i,line,y),Max(left,right));
            }
            for(int y=d;y<h-1;y+=2*d)for(int x=d;x<w-1;x+=2*d){
                int i=y*w+x;
                int diag=d==Size/2||((x^y)&(2*d))==0?line+d:line-d;
                float r=Local(i,diag,y);
                r=Max(r,Max(Max(errors[i-d],errors[i+d]),Max(errors[i-line],errors[i+line])));
                errors[i]=r;
            }
        }
    }
    sealed class Shelf
    {
        public Vector3[] Points;
        public int[] Indices;
        public Model Spruce;
    }
    Shelf Patch(int x0,int y0)
    {
        // Keep only vertices actually referenced by the two binary triangle trees.
        var vertices=new List<Vector3>(4200);
        var index=new List<int>(24000);
        const int pitch=Size+1;
        int[] remap=new int[pitch*pitch];
        int Vertex(int v)
        {
            int k=(v/w-y0)*pitch+v%w-x0;
            if(remap[k]==0){
                vertices.Add(Point(v));remap[k]=vertices.Count;
            }
            return remap[k]-1;
        }
        void Child(int a,int b,int c)
        {
            int m=(a+b)>>1;
            if(Abs(a%w-b%w)+Abs(a/w-b/w)>1&&
                    ((a%w+b%w)&1)==0&&((a/w+b/w)&1)==0&&errors[m]>1f){
                Child(c,a,m);Child(b,c,m);return;
            }
            if(Max(height[a],Max(height[b],height[c]))<-3.1f)return;
            index.Add(Vertex(a));index.Add(Vertex(b));index.Add(Vertex(c));
        }
        int nw=x0+w*y0,ne=nw+Size,sw=nw+w*Size,se=sw+Size;
        Child(nw,se,sw);Child(se,nw,ne);
        return new(){Points=vertices.ToArray(),Indices=index.ToArray(),Spruce=Canopy(x0,y0)};
    }
    static void CheckSeams(Shelf[] cells)
    {
        var open=new HashSet<(Vector3,Vector3)>();
        int count=0;
        foreach(var part in cells){
            var verts=part.Points;
            var ids=part.Indices;
            void Edge(Vector3 a,Vector3 b){
                if(Max(a.Y,b.Y)<-1.6f)return;
                count++;
                if(!open.Remove((b,a))&&!open.Add((a,b)))throw new InvalidOperationException("Duplicate coast edge");
            }
            for(int i=0;i<ids.Length;i+=3){
                var a=verts[ids[i]];var b=verts[ids[i+1]];var c=verts[ids[i+2]];
                Edge(a,b);Edge(b,c);Edge(c,a);
            }
        }
        GD.Print($"Solvik seams: {count} directed edges, {open.Count} unmatched above -1.6m");
    }
    public void Build(Node3D owner,Materials mats)
    {
        var rock=mats.Custom(inland?"dalsrock":"highcoast","highcoast");
        string Name(string name)=>(inland&&name.StartsWith("ky")?"dal"+name.Substring(2):name)+".png";
        var area=new Vector4(-u0,-v0,(w-1)*unit,(h-1)*unit);
        rock.SetShaderParameter("coastal_bounds",area);
        foreach(var name in new[]{"kycover","kyfield","kysun","noise","strata","pegmatite"})
            rock.SetShaderParameter(name,mats.Tex(Name(name)));
        foreach(var name in new[]{"lichen","granite","quartz","scree"})
            rock.SetShaderParameter(name,mats.Tex(name+".jpg"));
        if(!inland){
            using var gardens=Image.CreateFromData(w,h,false,Image.Format.R8,clearings);
            gardens.GenerateMipmaps();
            rock.SetShaderParameter("terraces",ImageTexture.CreateFromImage(gardens));
        }
        var trees=mats.Custom(inland?"dalsforest":"coastal","coastal");
        trees.SetShaderParameter("coastal_bounds",area);
        trees.SetShaderParameter("crown",mats.Tex("spruces.png"));
        trees.SetShaderParameter("kysun",mats.Tex(Name("kysun")));
        int columns=(w-1)/Size,count=columns*((h-1)/Size);
        Shelf[] parts=new Shelf[count];
        var shapes=new ArrayMesh[count];var stands=new ArrayMesh[count];
        Parallel.For(0,count,new ParallelOptions{MaxDegreeOfParallelism=Math.Max(3,System.Environment.ProcessorCount-3)},i=>{
            parts[i]=Patch(i%columns*Size,i/columns*Size);
        });
        // The survey is cut into tiles for its own sake. Four of them make one piece of the scene.
        Parallel.For(0,count,i=>{
            int x=i%columns,y=i/columns;
            if((x&1)!=0||(y&1)!=0)return;
            List<Vector3> points=[];List<int> index=[];int first=-1;
            var grove=new Model();
            foreach(int k in new[]{i,x+1<columns?i+1:-1,i+columns<count?i+columns:-1,x+1<columns&&i+columns<count?i+columns+1:-1}){
                if(k<0||parts[k].Indices.Length==0)continue;
                int bias=points.Count;
                if(first<0)first=k;
                points.AddRange(parts[k].Points);
                foreach(int v in parts[k].Indices)index.Add(v+bias);
                grove.Add(parts[k].Spruce,Transform3D.Identity);
            }
            if(first<0)return;
            using var arrays=new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex]=points.ToArray();
            arrays[(int)Mesh.ArrayType.Index]=index.ToArray();
            var mesh=shapes[first]=new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
            mesh.SurfaceSetMaterial(0,rock);
            if(grove.Faces>0)stands[first]=grove.Bake(mats,"Treeline");
        });
        if(Array.IndexOf(OS.GetCmdlineUserArgs(),"cliffs")>=0)CheckSeams(parts);
        int faces=0,plants=0;
        for(int i=0;i<count;i++){
            var model=parts[i];
            if(model.Indices.Length==0)continue;
            faces+=model.Indices.Length/3;plants+=model.Spruce.Faces;
            parts[i]=null;
            if(shapes[i]==null)continue;
            var piece=new MeshInstance3D{Name="Shelf"+i,Mesh=shapes[i],Layers=16,CastShadow=Shadow.Off};
            owner.AddChild(piece);
            if(stands[i]!=null)piece.AddChild(new MeshInstance3D{Name="Treeline",Mesh=stands[i],Layers=16,CastShadow=Shadow.Off});
        }
        if(!inland){Cascade(owner,mats);FishingCommunities(owner,mats);}
        GD.Print($"Solvik {faces} earth faces, {plants/4} windward crowns");
    }
}
