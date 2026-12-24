using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

public static class Palette
{
    // Geometry stores gamma-coded colours in RGBA8. Surfaces doing their own decoding use COLOR.
    public const uint White=0xffffff, Charcoal=0x202327, Rubber=0x282725, Black=0x0d1013, Iron=0x505559, Steel=0x979b9d;
    public static Color C(uint v,float alpha=1) => new(((v>>16)&255)*(1/255f),((v>>8)&255)*(1/255f),(v&255)*(1/255f),alpha);
    public static uint Pack(Color s) => new Color(Sat(s.R),Sat(s.G),Sat(s.B),1).ToRgba32()>>8;
    public static uint Tint(uint v,float k)=> Pack(C(v)*k);
    public static uint Blend(uint a,uint b,float t) => Pack(C(a).Lerp(C(b),t));
}

/// <summary>Single static geometry surface, no rendering server calls until upload.
/// Input vertex order follows the right-hand rule. Reverse the triangles when sent to Godot.</summary>
public sealed partial class Surface
{
    public readonly Strip<Vector3> Points=[], Normals=[];
    public readonly Strip<Vector2> Tex=[], Data=[];
    public readonly Strip<Color> Tints=[];
    public readonly Strip<int> Triangles=[];
    // Four optional bytes per vertex, read as CUSTOM0.
    public readonly Strip<byte> Extra=[];
    public int Count=>Points.Count;
    public int Vert(Vector3 p,Vector3 n,Vector2 uv,Color color,Vector2 data=default)
    {
        int i=Count;Points.Add(p);Normals.Add(n);Tex.Add(uv);Tints.Add(color);Data.Add(data);return i;
    }
    public int Vert(Vector3 p,Vector3 n,Vector2 uv,uint rgb,Vector2 data=default) => Vert(p,n,uv,Palette.C(rgb),data);
    public void Tri(int a,int b,int c)
    {
        Triangles.Add(a);Triangles.Add(c);Triangles.Add(b);
    }
    public void Grid(int a,int b,int c,int d,bool reverse=false)
    {
        if(reverse){Tri(a,d,c);Tri(c,b,a);}
        else {Tri(a,b,c);Tri(c,d,a);}
    }
    public void SmartGrid(int a,int b,int c,int d)
    {
        bool flip=(Points[b]-Points[a]).Cross(Points[d]-Points[a]).Dot(Normals[a]+Normals[b]+Normals[c]+Normals[d])<0;
        Grid(a,b,c,d,flip);
    }
    public void FlatTri(Vector3 a,Vector3 b,Vector3 c,uint rgb,Vector3 n=default)
    {
        Vector3 normal=(b-a).Cross(c-a).Normalized();
        bool reverse=normal.Dot(n)<0;
        if(reverse)normal=-normal;
        int i=Count;
        Vert(a,normal,new(0,0),rgb);
        Vert(b,normal,new(1,0),rgb);
        Vert(c,normal,new(.5f,1),rgb);
        Tri(i,i+(reverse?2:1),i+(reverse?1:2));
    }
    public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,uint rgb,Vector3 facing=default,float u=1,float v=1,Vector2 uv0=default)
    {
        Vector3 n=(c-a).Cross(d-b).Normalized();
        bool reverse=n.Dot(facing)<0; if(reverse)n=-n;
        int i=Count; Color col=Palette.C(rgb);
        Vert(a,n,uv0,col);
        Vert(b,n,uv0+new Vector2(u,0),col);
        Vert(c,n,uv0+new Vector2(u,v),col);
        Vert(d,n,uv0+new Vector2(0,v),col);
        Grid(i,i+1,i+2,i+3,reverse);
    }
    public void Rect(Vector3 p,Vector3 right,Vector3 down,uint rgb,Vector3 n=default,float u=1,float v=1,Vector2 uv0=default)
    {
        var a=p-(right+down)*.5f;
        Quad(a,a+right,a+right+down,a+down,rgb,n==default?down.Cross(right):n,u,v,uv0);
    }
    public void Box(Vector3 p,Vector3 size,uint rgb,Basis basis=default,float tile=0)
    {
        if(basis==default)basis=Basis.Identity;
        var x=basis.X*size.X;var y=basis.Y*size.Y;var z=basis.Z*size.Z;
        float u=tile>0?size.X/tile:1, v=tile>0?size.Y/tile:1, w=tile>0?size.Z/tile:1;
        Rect(p+z*.5f,x,-y,rgb,z,u,v);Rect(p-z*.5f,-x,-y,rgb,-z,u,v);
        Rect(p+x*.5f,-z,-y,rgb,x,w,v);Rect(p-x*.5f,z,-y,rgb,-x,w,v);
        Rect(p+y*.5f,x,z,rgb,y,u,w);Rect(p-y*.5f,x,-z,rgb,-y,u,w);
    }
    public void Beam(Vector3 a,Vector3 b,float w,float h,uint rgb,Vector3 up=default,float tile=0)
    {
        Vector3 d=b-a; float len=d.Length(); if(len<.00005f)return; d/=len;
        if(up==default)up=Y;if(Abs(up.Dot(d))>.9998f)up=Abs(d.Dot(Z))<.95f?Z:X;
        Box((a+b)*.5f,V(w,h,len),rgb,Frame(d,up),tile);
    }
    public void Round(Vector3 p,Vector3 size,float radius,uint rgb,int steps=2,Basis basis=default,float tile=0)
    {
        if(radius<=.00001f){Box(p,size,rgb,basis,tile);return;}
        if(basis==default)basis=Basis.Identity;
        var half=size*.5f;
        float r=Min(radius,.999f*Min(half.X,Min(half.Y,half.Z)));
        var core=half-Vector3.One*r;
        int count=2*steps+2;
        for(int k=0;k<3;k++){
            int u=(k+1)%3,v=(k+2)%3;
            for(int sign=-1;sign<=1;sign+=2){
                for(int j=0;j<count;j++){
                    float y=BevelCoord(j,steps,half[v],r);
                    for(int i=0;i<count;i++){
                        float x=BevelCoord(i,steps,half[u],r);
                        Vector3 a=default;a[k]=sign*half[k];a[u]=x;a[v]=y;
                        Vector3 b=a.Clamp(-core,core),n=(a-b).Normalized();
                        Vector2 uv=tile>0?new((x+half[u])/tile,(half[v]-y)/tile):new(.5f+x/size[u],.5f-y/size[v]);
                        int id=Vert(p+basis*(b+n*r),basis*n,uv,rgb);
                        if(i*j>0)Grid(id-count-1,id-count,id,id-1,sign<0);
                    }
                }
            }
        }
    }
    static float BevelCoord(int i,int steps,float extent,float radius)
        => i<=steps ? -extent+radius*i/steps : extent-radius*(2*steps+1-i)/steps;
    public void Ellipsoid(Vector3 p,Vector3 radius,uint rgb,int sides=16,int rings=10,Basis basis=default)
    {
        if(basis==default)basis=Basis.Identity;
        for(int j=0;j<=rings;j++){
            float a=PI*(j/(float)rings-.5f); float sa=Sin(a),ca=Cos(a);
            for(int i=0;i<=sides;i++){
                float b=Tau*i/sides;
                Vector3 v=V(ca*Cos(b),sa,-ca*Sin(b));
                int k=Vert(p+basis*(v*radius),basis*(v/radius).Normalized(),new Vector2((float)i/sides,1f-(float)j/rings),rgb);
                if(i*j>0)Grid(k-sides-2,k-sides-1,k,k-1);
            }
        }
    }
    public static void Axes(Vector3 axis,out Vector3 u,out Vector3 v)
    {
        u=(Abs(axis.Y)<.95f?Y:Z).Cross(axis).Normalized();
        v=axis.Cross(u);
    }
    public void Disk(Vector3 p,Vector3 n,float radius,uint rgb,int sides=16,float inside=0)
    {
        Axes(n,out Vector3 u,out Vector3 v);
        int start=Count; Color tint=Palette.C(rgb);
        if(inside==0)Vert(p,n,new Vector2(.5f,.5f),tint);
        for(int i=0;i<=sides;i++){
            float t=Tau*i/sides;var r=Cos(t)*u+Sin(t)*v;Vector2 uv=new(Cos(t)*.5f,-Sin(t)*.5f);
            int k=Vert(p+r*radius,n,new Vector2(.5f,.5f)+uv,tint);
            if(inside>0){
                Vert(p+r*inside,n,new Vector2(.5f,.5f)+uv*(inside/radius),tint);
                if(i>0)Grid(k-2,k,k+1,k-1);
            }
            else if(i>0)Tri(start,k-1,k);
        }
    }
    public void Rod(Vector3 a,Vector3 b,float r,uint rgb,int sides=12,bool caps=true,float end=-1,float tile=0)
    {
        float len=a.DistanceTo(b);if(len<.00001f)return;
        if(end<0)end=r;
        Vector3 n=(b-a)/len;
        Axes(n,out Vector3 u,out Vector3 v);
        float slope=(r-end)/len;
        Color col=Palette.C(rgb);
        for(int i=0;i<=sides;i++){
            float t=Tau*i/sides;var p=Cos(t)*u+Sin(t)*v;
            float f=tile>0?t*r/tile:(float)i/sides;
            Vector3 normal=slope==0?p:(p+slope*n).Normalized();
            int k=Vert(a+p*r,normal,new(f,tile>0?len/tile:1),col);
            Vert(b+p*end,normal,new(f,0),col);
            if(i>0)Grid(k-2,k,k+1,k-1);
        }
        if(caps){Disk(a,-n,r,rgb,sides);if(end>0)Disk(b,n,end,rgb,sides);}
    }
    public void Lathe(Vector3 p,Vector3 axis,ReadOnlySpan<(float d,float r)> profile,uint rgb,int sides=32,bool smooth=true,float start=0,float angle=Tau)
    {
        Axes(axis,out var x,out var y);
        float dist=0;
        for(int j=1;j<profile.Length;j++){
            var (d0,r0)=profile[j-1];var (d1,r1)=profile[j];
            if(Abs(d0-d1)+Abs(r0-r1)<.000001f)continue;
            var (d2,r2)=profile[smooth?Math.Min(j+1,profile.Length-1):j];
            var (db,rb)=profile[smooth?Math.Max(j-2,0):j-1];
            float width=new Vector2(d1-d0,r1-r0).Length();
            for(int i=0;i<=sides;i++){
                float f=(float)i/sides,rad=start+angle*f;
                var dir=x*Cos(rad)+y*Sin(rad);
                var n0=(dir*(d1-db)+axis*(rb-r1)).Normalized();
                var n1=(dir*(d2-d0)+axis*(r0-r2)).Normalized();
                int k=Vert(p+axis*d0+dir*r0,n0,new(f,dist),rgb);
                Vert(p+axis*d1+dir*r1,n1,new(f,dist+width),rgb);
                if(i>0)Grid(k-2,k,k+1,k-1,angle<0);
            }
            dist+=width;
        }
    }
    public void Torus(Vector3 p,Vector3 axis,float r,float tube,uint rgb,int sides=40,int rings=9,float start=0,float angle=Tau)
    {
        Axes(axis,out Vector3 x,out Vector3 y);
        for(int i=0;i<=sides;i++){
            float f=(float)i/sides,a=start+angle*f;
            var dir=x*Cos(a)+y*Sin(a);
            for(int j=0;j<=rings;j++){
                float b=Tau*j/rings;
                Vector3 normal=dir*Cos(b)+axis*Sin(b);
                int k=Vert(p+dir*r+tube*normal,normal,new(f*r*angle,(float)j/rings),rgb);
                if(i*j>0)Grid(k-rings-2,k-1,k,k-rings-1,angle<0);
            }
        }
    }
    public void Tube(ReadOnlySpan<Vector3> line,float radius,uint rgb,int sides=8,bool caps=false)
    {
        if(line.Length<2)return;
        var n=(line[1]-line[0]).Normalized();
        Axes(n,out var u,out var v);
        float len=0;
        for(int j=0;j<line.Length;j++){
            var p=line[j];
            if(j>0)len+=p.DistanceTo(line[j-1]);
            Vector3 axis=(line[Math.Min(j+1,line.Length-1)]-line[Math.Max(0,j-1)]).Normalized();
            if(axis.LengthSquared()<.1f)axis=n;
            v=axis.Cross(u).Normalized();if(v.LengthSquared()<.1f)Axes(axis,out u,out v);else u=v.Cross(axis);
            for(int i=0;i<=sides;i++){
                float t=Tau*i/sides;Vector3 dir=Cos(t)*u+Sin(t)*v;
                int k=Vert(p+radius*dir,dir,new((float)i/sides,len),rgb);
                if(i*j>0)Grid(k-sides-2,k-sides-1,k,k-1);
            }
            if(caps && j==line.Length-1){Disk(line[0],-n,radius,rgb,sides);Disk(p,axis,radius,rgb,sides);}
        }
    }
    public void Polygon(ReadOnlySpan<Vector3> outline,Vector3 normal,uint rgb,float tile=0)
    {
        if(outline.Length<3)return;
        Vector3 center=default;
        foreach(var p in outline)center+=p;
        center/=outline.Length;
        bool flip=(outline[1]-outline[0]).Cross(center-outline[0]).Dot(normal)<0;
        Axes(normal,out var u,out var v);
        float scale=tile>0?1/tile:1;
        int id=Vert(center,normal,new Vector2(.5f,.5f),rgb);
        for(int i=0;i<outline.Length;i++){
            Vector3 p=outline[i];
            Vert(p,normal,new(.5f+(p-center).Dot(u)*scale,.5f-(p-center).Dot(v)*scale),rgb);
            int a=id+1+i,b=id+1+(i+1)%outline.Length;
            if(flip)Tri(id,b,a);else Tri(id,a,b);
        }
    }
    public void Plate(ReadOnlySpan<Vector3> outline,Vector3 depth,uint rgb,float tile=0)
    {
        if(outline.Length<3)return;
        Vector3 n=depth.Normalized(),center=default;
        Span<Vector3> back=stackalloc Vector3[outline.Length];
        for(int i=0;i<outline.Length;i++){back[i]=outline[i]+depth;center+=outline[i];}
        center/=outline.Length;
        Polygon(outline,-n,rgb,tile);Polygon(back,n,rgb,tile);
        for(int i=0;i<outline.Length;i++){
            int j=(i+1)%outline.Length;
            Quad(outline[i],outline[j],back[j],back[i],rgb,(outline[i]+outline[j])*.5f-center);
        }
    }
    public void Append(Surface src,Transform3D xf,Color col)
    {
        int offset=Count;
        Points.EnsureCapacity(offset+src.Count);
        Basis normals=xf.Basis.Inverse().Transposed();
        for(int i=0;i<src.Count;i++){
            Vert(xf*src.Points[i],(normals*src.Normals[i]).Normalized(),src.Tex[i],src.Tints[i]*col,src.Data[i]);
        }
        bool flip=xf.Basis.Determinant()<0;
        var idx=CollectionsMarshal.AsSpan(src.Triangles);
        Triangles.EnsureCapacity(Triangles.Count+idx.Length);
        for(int i=0;i<idx.Length;i+=3)Tri(idx[i]+offset,idx[i+(flip?1:2)]+offset,idx[i+(flip?2:1)]+offset);
    }
    public void SmoothNormals()
    {
        Span<Vector3> list=CollectionsMarshal.AsSpan(Normals);list.Clear();
        var idx=CollectionsMarshal.AsSpan(Triangles);
        for(int i=0;i<idx.Length;i+=3){
            int a=idx[i],b=idx[i+2],c=idx[i+1];
            var n=(Points[b]-Points[a]).Cross(Points[c]-Points[a]).Normalized();
            list[a]+=n;list[b]+=n;list[c]+=n;
        }
        for(int i=0;i<Count;i++)list[i]=list[i].Normalized();
    }
    float[] Tangents(){var packed=new float[Count*4];Tangents(packed);return packed;}
    void Tangents(float[] packed)
    {
        var uv=CollectionsMarshal.AsSpan(Tex);
        var idx=CollectionsMarshal.AsSpan(Triangles);
        var t=Stock<Vector3>.Rent(Count);var b=Stock<Vector3>.Rent(Count);
        Array.Clear(t,0,Count);Array.Clear(b,0,Count);
        for(int i=0;i<idx.Length;i+=3){
            int a=idx[i],c=idx[i+1],d=idx[i+2];
            Vector2 du=uv[c]-uv[a],dv=uv[d]-uv[a];
            float k=du.Cross(dv);if(Abs(k)<1e-8f)continue;
            Vector3 ab=Points[c]-Points[a],ac=Points[d]-Points[a];
            var tx=(ab*dv.Y-ac*du.Y)/k;
            var ty=(ac*du.X-ab*dv.X)/k;
            t[a]+=tx;t[c]+=tx;t[d]+=tx;
            b[a]+=ty;b[c]+=ty;b[d]+=ty;
        }
        for(int i=0;i<Count;i++){
            Vector3 n=Normals[i],a=(t[i]-n*n.Dot(t[i])).Normalized();
            if(a.LengthSquared()<.01f)Axes(n,out a,out _);
            packed[i*4]=a.X;packed[i*4+1]=a.Y;packed[i*4+2]=a.Z;
            packed[i*4+3]=n.Cross(a).Dot(b[i])<0?-1:1;
        }
        Stock<Vector3>.Return(t);Stock<Vector3>.Return(b);
    }
    // The defaults of the binding are temporaries, the collector may take them during the call.
    static readonly Godot.Collections.Array<Godot.Collections.Array> NoShapes=[];
    static readonly Godot.Collections.Dictionary NoLods=[];
    public void Upload(ArrayMesh mesh,Material mat,bool tangent,Func<Vector3,Vector3> shape=null)
    {
        if(Triangles.Count==0)return;
        using var a=new Godot.Collections.Array();
        a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex]=Points.ToArray();
        a[(int)Mesh.ArrayType.Normal]=Normals.ToArray();
        if(tangent||shape!=null)a[(int)Mesh.ArrayType.Tangent]=Tangents();
        a[(int)Mesh.ArrayType.TexUV]=Tex.ToArray();
        a[(int)Mesh.ArrayType.TexUV2]=Data.ToArray();
        a[(int)Mesh.ArrayType.Color]=Tints.ToArray();
        a[(int)Mesh.ArrayType.Index]=Triangles.ToArray();
        if(Extra.Count==Count*4)a[(int)Mesh.ArrayType.Custom0]=Extra.ToArray();
        if(shape==null)mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a,NoShapes,NoLods);
        else {
            var bent=new Surface();
            bent.Append(this,Transform3D.Identity,Colors.White);
            for(int i=0;i<Count;i++)bent.Points[i]=shape(Points[i]);
            bent.SmoothNormals();
            for(int i=0;i<Count;i++){
                if(bent.Normals[i].LengthSquared()<.1f)bent.Normals[i]=Normals[i];
                else if(bent.Normals[i].Dot(Normals[i])<-.87f)bent.Normals[i]=-bent.Normals[i];
            }
            using var target=new Godot.Collections.Array();
            target.Resize((int)Mesh.ArrayType.Max);
            target[(int)Mesh.ArrayType.Vertex]=bent.Points.ToArray();
            target[(int)Mesh.ArrayType.Normal]=bent.Normals.ToArray();
            target[(int)Mesh.ArrayType.Tangent]=bent.Tangents();
            var stages=new Godot.Collections.Array<Godot.Collections.Array>{target};
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a,stages);
        }
        mesh.SurfaceSetMaterial(mesh.GetSurfaceCount()-1,mat);
    }
}
public sealed partial class Model
{
    public readonly Dictionary<string,Surface> Parts=new();
    public Surface this[string key] {
        get{if(!Parts.TryGetValue(key,out var geo))Parts[key]=geo=new();return geo;}
    }
    public void Add(Model part,Transform3D xf,Color? tint=null)
    {
        foreach(var (mat,g) in part.Parts)this[mat].Append(g,xf,tint??Colors.White);
    }
    public void Add(Model part,Vector3 p,Basis basis=default) => Add(part,new Transform3D(basis==default?Basis.Identity:basis,p));
    /// <summary>Hand the storage of all surfaces to the next model. The mesh is already on its way.</summary>
    public void Release()
    {
        foreach(var s in Parts.Values){s.Points.Release();s.Normals.Release();s.Tex.Release();s.Data.Release();s.Tints.Release();s.Triangles.Release();s.Extra.Release();}
        Parts.Clear();
    }
    internal int Weight{get{int n=0;foreach(var s in Parts.Values)n+=s.Count+s.Triangles.Count;return n;}}
    public int Faces {get {int n=0;foreach(var s in Parts.Values)n+=s.Triangles.Count/3;return n;}}
    public ArrayMesh Bake(Materials mats,string label="",Func<Vector3,Vector3> shape=null,bool levels=false)
    {
        Levels|=levels;
        if(shape==null){
            LodStudy.Try(this,label.TrimEnd("0123456789 ".ToCharArray()));
            var pressed=Press(mats,label);
            if(Verify)Compare(pressed,mats,label);
            return pressed;
        }
        var m=new ArrayMesh{ResourceName=label};
        if(shape!=null){m.BlendShapeMode=Mesh.BlendShapeMode.Normalized;m.AddBlendShape("Pressure");}
        foreach(var (key,s) in Parts){
            if(s.Triangles.Count==0)continue;
            s.Upload(m,mats[key],mats.Tangents.Contains(key),shape);
            m.SurfaceSetName(m.GetSurfaceCount()-1,key);
        }
        return m;
    }
    public MeshInstance3D Put(Node3D parent,Materials mats,string name,Vector3 at=default,uint layer=1)
    {
        var obj=new MeshInstance3D{Name=name,Mesh=Bake(mats,name),Position=at,Layers=layer};
        parent.AddChild(obj);return obj;
    }
}
