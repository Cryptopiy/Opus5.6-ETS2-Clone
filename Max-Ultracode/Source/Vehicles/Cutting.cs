using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>How a vertex takes part in the crash. Pressed sheet follows the fold point by point.
/// A small part keeps its shape and only turns with the metal it sits on. A strip, a pipe or a
/// slat keeps its section and bends along its length.</summary>
public enum Grip:byte { Sheet, Rigid, Strip }

/// <summary>One surface of an undamaged mesh in the axes of its own node.</summary>
public sealed class Blank
{
    public string Material="";
    public Vector3[] P=[],N=[];public Vector2[] A=[],B=[];public Color[] C=[];public float[] T=[];public int[] I=[];
    public static Blank From(string name,Surface s)=>new(){Material=name,P=s.Points.ToArray(),N=s.Normals.ToArray(),
        A=s.Tex.ToArray(),B=s.Data.ToArray(),C=s.Tints.ToArray(),I=s.Triangles.ToArray()};
}

/// <summary>Part of a surface which moves as one piece, ready for the video memory.</summary>
public sealed class Swatch
{
    public string Material="";
    public int Piece,Source;
    public Vector3[] P,N;public Vector2[] A,B;public Color[] C;public float[] T;public int[] I;
    /// <summary>Place on the whole vehicle, the point the vertex is carried by, and the direction of a strip.</summary>
    public Vector3[] Rest,Anchor,Axis;public Grip[] Hold;
    public int Count=>P.Length;
}

/// <summary>Cuts the meshes of a vehicle for the crash. Works on plain arrays, without calls to the
/// engine, so that it can run on worker threads while the loading page is shown.</summary>
public static class Cutting
{
    const float Small=.27f,Thin=.165f;
    sealed class Work
    {
        public readonly List<Vector3> P=[],N=[],R=[];public readonly List<Vector2> A=[],B=[];
        public readonly List<Color> C=[];public readonly List<float> T=[];public readonly List<int> I=[],Body=[];
        public bool HasA,HasB,HasC,HasT;
        public int Mid(int a,int b,float t,Dictionary<long,int> cache)
        {
            long key=a<b?(long)a<<32|(uint)b:(long)b<<32|(uint)a;
            if(cache.TryGetValue(key,out int k))return k;
            k=P.Count;cache[key]=k;
            P.Add(P[a].Lerp(P[b],t));R.Add(R[a].Lerp(R[b],t));
            var n=N[a].Lerp(N[b],t);N.Add(n.LengthSquared()>.001f?n.Normalized():N[a]);
            if(HasA)A.Add(A[a].Lerp(A[b],t));
            if(HasB)B.Add(B[a].Lerp(B[b],t));
            if(HasC)C.Add(C[a].Lerp(C[b],t));
            if(HasT){for(int i=0;i<3;i++)T.Add(M.Lerp(T[4*a+i],T[4*b+i],t));T.Add(T[4*a+3]);}
            Body.Add(Body[a]);
            return k;
        }
    }
    /// <summary>A connected body of the mesh: a rivet, a lamp glass, a door skin.</summary>
    public struct Item
    {
        public Vector3 Centre,Low,High,Axis,Side;public float Long,Wide,Thick;public Grip Hold;public int Count,Piece;public bool Chain;
    }
    public delegate float Spacing(Vector3 rest);
    public delegate int Sorting(in Item item,string material);
    public delegate void Tearing(string material,int piece,List<(int piece,Func<Vector3,float> edge)> seams);

    static int[] Weld(ReadOnlySpan<Vector3> p,out int count)
    {
        int n=p.Length,size=1;while(size<n*2)size*=2;
        var heads=new int[size];Array.Fill(heads,-1);var next=new int[n];var id=new int[n];var first=new int[n];
        count=0;
        for(int i=0;i<n;i++){
            var q=(p[i]*8000).Round();
            int x=(int)q.X,y=(int)q.Y,z=(int)q.Z;
            int slot=(int)(Mix((uint)(x*73856093^y*19349663^z*83492791))&(uint)(size-1));
            int k=heads[slot];
            for(;k>=0;k=next[k]){
                var o=(p[k]*8000).Round();
                if((int)o.X==x&&(int)o.Y==y&&(int)o.Z==z)break;
            }
            if(k>=0){id[i]=id[k];continue;}
            next[i]=heads[slot];heads[slot]=i;id[i]=count;first[count++]=i;
        }
        return id;
    }
    // Principal axes of a small cloud by a few Jacobi rotations.
    static void Principal(ref float xx,ref float yy,ref float zz,float xy,float xz,float yz,out Basis axes)
    {
        Span<float> m=[xx,xy,xz,xy,yy,yz,xz,yz,zz];
        Span<float> v=[1,0,0,0,1,0,0,0,1];
        for(int sweep=0;sweep<6;sweep++)for(int a=0;a<2;a++)for(int b=a+1;b<3;b++){
            float g=m[3*a+b];
            if(Abs(g)<1e-12f)continue;
            float t=(m[3*b+b]-m[3*a+a])/(2*g);
            t=(t>=0?1:-1)/(Abs(t)+Sqrt(t*t+1));
            float c=1/Sqrt(t*t+1),s=t*c;
            for(int k=0;k<3;k++){float p=m[3*k+a],q=m[3*k+b];m[3*k+a]=c*p-s*q;m[3*k+b]=s*p+c*q;}
            for(int k=0;k<3;k++){float p=m[3*a+k],q=m[3*b+k];m[3*a+k]=c*p-s*q;m[3*b+k]=s*p+c*q;}
            for(int k=0;k<3;k++){float p=v[3*k+a],q=v[3*k+b];v[3*k+a]=c*p-s*q;v[3*k+b]=s*p+c*q;}
        }
        xx=m[0];yy=m[4];zz=m[8];
        axes=new(V(v[0],v[3],v[6]),V(v[1],v[4],v[7]),V(v[2],v[5],v[8]));
    }
    static Item[] Bodies(List<Vector3> rest,List<int> index,List<int> body)
    {
        var id=Weld(CollectionsMarshal.AsSpan(rest),out int spots);
        var up=new int[spots];for(int i=0;i<spots;i++)up[i]=i;
        int Root(int a){while(up[a]!=a)a=up[a]=up[up[a]];return a;}
        for(int i=0;i+2<index.Count;i+=3){
            int a=Root(id[index[i]]),b=Root(id[index[i+1]]),c=Root(id[index[i+2]]);
            up[b]=a;up[Root(c)]=a;
        }
        var name=new int[spots];Array.Fill(name,-1);int count=0;
        body.Clear();
        for(int i=0;i<rest.Count;i++){
            int r=Root(id[i]);
            if(name[r]<0)name[r]=count++;
            body.Add(name[r]);
        }
        var items=Measure(rest,body,count);
        // A curved seal or pipe is drawn as a row of short boxes. Boxes of one section which
        // stand end to end are one strip.
        var link=new int[count];for(int i=0;i<count;i++)link[i]=i;
        int End(int a){while(link[a]!=a)a=link[a]=link[link[a]];return a;}
        var ends=new Dictionary<(int,int,int,int),int>();var joined=false;
        for(int k=0;k<count;k++){
            ref var t=ref items[k];
            if(t.Count>96||t.Long>.3f||t.Long<.012f)continue;
            // Short boxes can be wider than long, so the caps of all three axes are compared.
            for(int a=0;a<3;a++){
                var ax=a==0?t.Axis:a==1?t.Side:t.Axis.Cross(t.Side);float reach=(a==0?t.Long:a==1?t.Wide:t.Thick)*.5f;
                int sort=((int)Round(t.Wide*400)*1024+(int)Round(t.Thick*400))*3+a;
                for(int e=-1;e<=1;e+=2){
                    var tip=t.Centre+ax*(reach*e);
                    var cell=((int)Floor(tip.X*70),(int)Floor(tip.Y*70),(int)Floor(tip.Z*70),sort);
                    for(int n=0;n<27;n++){
                        var key=(cell.Item1+n%3-1,cell.Item2+n/3%3-1,cell.Item3+n/9-1,sort);
                        if(!ends.TryGetValue(key,out int o)||End(o)==End(k))continue;
                        ref var q=ref items[o];
                        var other=a==0?q.Axis:a==1?q.Side:q.Axis.Cross(q.Side);
                        if(Abs(other.Dot(ax))<.86f)continue;
                        link[End(k)]=End(o);joined=true;break;
                    }
                    ends[cell]=k;
                }
            }
        }
        if(!joined)return items;
        var again=new int[count];Array.Fill(again,-1);int fewer=0;var size=new int[count];
        for(int k=0;k<count;k++){int r=End(k);if(again[r]<0)again[r]=fewer++;size[again[r]]++;}
        for(int i=0;i<body.Count;i++)body[i]=again[End(body[i])];
        items=Measure(rest,body,fewer);
        for(int k=0;k<fewer;k++)if(size[k]>1){items[k].Chain=true;if(items[k].Long>=Small&&items[k].Wide<.36f)items[k].Hold=Grip.Strip;}
        return items;
    }
    static Item[] Measure(List<Vector3> rest,List<int> body,int count)
    {
        var items=new Item[count];
        for(int i=0;i<count;i++)items[i]=new(){Low=V(1e9f,1e9f,1e9f),High=V(-1e9f,-1e9f,-1e9f),Axis=X};
        for(int i=0;i<rest.Count;i++){
            ref var t=ref items[body[i]];t.Centre+=rest[i];t.Count++;t.Low=t.Low.Min(rest[i]);t.High=t.High.Max(rest[i]);
        }
        var second=new float[6*count];
        for(int i=0;i<count;i++)items[i].Centre=(items[i].Low+items[i].High)*.5f;
        for(int i=0;i<rest.Count;i++){
            int k=body[i];var d=rest[i]-items[k].Centre;
            second[6*k]+=d.X*d.X;second[6*k+1]+=d.Y*d.Y;second[6*k+2]+=d.Z*d.Z;
            second[6*k+3]+=d.X*d.Y;second[6*k+4]+=d.X*d.Z;second[6*k+5]+=d.Y*d.Z;
        }
        var frames=new Basis[count];var low=new Vector3[count];var high=new Vector3[count];
        for(int k=0;k<count;k++){
            float w=1f/Math.Max(1,items[k].Count),xx=second[6*k]*w,yy=second[6*k+1]*w,zz=second[6*k+2]*w;
            Principal(ref xx,ref yy,ref zz,second[6*k+3]*w,second[6*k+4]*w,second[6*k+5]*w,out frames[k]);
            low[k]=V(1e9f,1e9f,1e9f);high[k]=-low[k];
        }
        for(int i=0;i<rest.Count;i++){
            int k=body[i];var d=rest[i]-items[k].Centre;var f=frames[k];
            var q=V(d.Dot(f.X),d.Dot(f.Y),d.Dot(f.Z));low[k]=low[k].Min(q);high[k]=high[k].Max(q);
        }
        for(int k=0;k<count;k++){
            ref var t=ref items[k];var e=high[k]-low[k];var f=frames[k];
            float a=e.X,b=e.Y,c=e.Z;var x=f.X;var y=f.Y;var z=f.Z;
            if(b>a){(a,b)=(b,a);(x,y)=(y,x);}
            if(c>a){(a,c)=(c,a);(x,z)=(z,x);}
            if(c>b)(b,c)=(c,b);
            t.Long=a;t.Wide=b;t.Thick=c;t.Axis=x;t.Side=y;
            t.Hold=a<Small?Grip.Rigid:b<Thin&&a>b*2.1f?Grip.Strip:Grip.Sheet;
        }
        return items;
    }
    static void Split(Work g,Item[] items,Spacing fine)
    {
        var next=new List<int>(g.I.Count*2);var cache=new Dictionary<long,int>();
        for(int pass=0;pass<7&&g.P.Count<600000;pass++){
            next.Clear();cache.Clear();bool any=false;
            int Cut(int a,int b)
            {
                var p=g.R[a];var q=g.R[b];
                float d=p.DistanceTo(q);
                if(d<.05f)return -1;
                ref var item=ref items[g.Body[a]];
                if(item.Hold==Grip.Rigid)return -1;
                float limit=fine((p+q)*.5f)*1.32f;
                if(item.Hold==Grip.Strip){d=Abs((q-p).Dot(item.Axis));limit*=.8f;}
                return d>limit?g.Mid(a,b,.5f,cache):-1;
            }
            for(int i=0;i<g.I.Count;i+=3){
                int a=g.I[i],b=g.I[i+1],c=g.I[i+2];
                int ab=Cut(a,b),bc=Cut(b,c),ca=Cut(c,a);
                int n=(ab>=0?1:0)+(bc>=0?1:0)+(ca>=0?1:0);
                void F(int x,int y,int z){next.Add(x);next.Add(y);next.Add(z);}
                if(n==0){F(a,b,c);continue;}
                any=true;
                if(n==3){F(a,ab,ca);F(ab,b,bc);F(ca,bc,c);F(ab,bc,ca);continue;}
                if(n==1){
                    if(ab>=0){F(a,ab,c);F(ab,b,c);}
                    else if(bc>=0){F(a,b,bc);F(a,bc,c);}
                    else{F(a,b,ca);F(ca,b,c);}
                    continue;
                }
                if(ab<0){F(c,ca,bc);F(ca,a,b);F(ca,b,bc);}
                else if(bc<0){F(a,ab,ca);F(ab,b,c);F(ab,c,ca);}
                else{F(b,bc,ab);F(bc,c,a);F(bc,a,ab);}
            }
            g.I.Clear();g.I.AddRange(next);
            if(!any)break;
        }
    }
    // Separate the triangles of one piece along the line where the edge function is zero. The new
    // points lie on the line itself, the torn rim is smooth instead of following the triangles.
    static void Tear(Work g,List<int> from,List<int> keep,List<int> gone,Func<Vector3,float> edge,Dictionary<int,float> field,Dictionary<long,int> cache)
    {
        float At(int i){if(!field.TryGetValue(i,out float f)){f=edge(g.R[i]);if(Abs(f)<.0004f)f=.0004f;field[i]=f;}return f;}
        for(int i=0;i+2<from.Count;i+=3){
            int a=from[i],b=from[i+1],c=from[i+2];
            float fa=At(a),fb=At(b),fc=At(c);
            int inside=(fa<0?1:0)+(fb<0?1:0)+(fc<0?1:0);
            void F(List<int> to,int x,int y,int z){to.Add(x);to.Add(y);to.Add(z);}
            if(inside==0){F(keep,a,b,c);continue;}
            if(inside==3){F(gone,a,b,c);continue;}
            // Rotate so that a is the single corner on its side.
            bool lone=inside==1;
            if(fb<0==lone&&fa<0!=lone&&fc<0!=lone)(a,b,c)=(b,c,a);
            else if(fc<0==lone&&fa<0!=lone&&fb<0!=lone)(a,b,c)=(c,a,b);
            fa=At(a);fb=At(b);fc=At(c);
            int p=Point(a,b,fa,fb),q=Point(a,c,fa,fc);
            F(lone?gone:keep,a,p,q);
            F(lone?keep:gone,p,b,c);F(lone?keep:gone,p,c,q);
        }
        int Point(int a,int b,float fa,float fb)
        {
            if(a>b){(a,b)=(b,a);(fa,fb)=(fb,fa);}
            return g.Mid(a,b,fa/(fa-fb),cache);
        }
    }
    /// <summary>The whole treatment of one surface.</summary>
    public static List<Swatch> Run(Blank s,int source,Transform3D place,Spacing fine,Sorting sort,Tearing tear,Func<Vector3,Vector3?> mount)
    {
        var g=new Work{HasA=s.A.Length>0,HasB=s.B.Length>0,HasC=s.C.Length>0,HasT=s.T.Length>0};
        g.P.AddRange(s.P);g.A.AddRange(s.A);g.B.AddRange(s.B);g.C.AddRange(s.C);g.T.AddRange(s.T);g.I.AddRange(s.I);
        if(s.N.Length==s.P.Length)g.N.AddRange(s.N);else for(int i=0;i<s.P.Length;i++)g.N.Add(Y);
        for(int i=0;i<s.P.Length;i++)g.R.Add(place*s.P[i]);
        var items=Bodies(g.R,g.I,g.Body);
        for(int i=0;i<items.Length;i++)items[i].Piece=sort(items[i],s.Material);
        Split(g,items,fine);
        // Sections of the strips: the middle of the vertices in slices along the axis.
        var slices=new Vector3[items.Length][];
        for(int i=0;i<items.Length;i++)if(items[i].Hold==Grip.Strip)slices[i]=new Vector3[Math.Clamp((int)(items[i].Long/.05f)+1,2,400)];
        var weights=new int[items.Length][];
        for(int i=0;i<g.R.Count;i++){
            int k=g.Body[i];var bins=slices[k];
            if(bins==null)continue;
            var w=weights[k]??=new int[bins.Length];
            float u=((g.R[i]-items[k].Centre).Dot(items[k].Axis)/items[k].Long+.5f)*(bins.Length-1);
            int j=Math.Clamp((int)Round(u),0,bins.Length-1);bins[j]+=g.R[i];w[j]++;
        }
        for(int k=0;k<items.Length;k++){
            var bins=slices[k];if(bins==null)continue;
            var w=weights[k];int last=-1;
            for(int j=0;j<bins.Length;j++){
                if(w==null||w[j]==0)continue;
                bins[j]/=w[j];
                // Only the sideways place is an average, the place along the axis stays exact.
                float along=((float)j/(bins.Length-1)-.5f)*items[k].Long;
                bins[j]+=items[k].Axis*(along-(bins[j]-items[k].Centre).Dot(items[k].Axis));
                for(int e=last+1;e<j;e++)bins[e]=last<0?bins[j]:bins[last].Lerp(bins[j],(float)(e-last)/(j-last));
                last=j;
            }
            for(int e=last+1;e<bins.Length;e++)bins[e]=last<0?items[k].Centre:bins[last];
        }
        // Sort the triangles into pieces, then tear the large sheets along their seams.
        var parts=new SortedDictionary<int,List<int>>();
        List<int> Part(int id){if(!parts.TryGetValue(id,out var l))parts[id]=l=[];return l;}
        for(int i=0;i+2<g.I.Count;i+=3){
            var l=Part(items[g.Body[g.I[i]]].Piece);l.Add(g.I[i]);l.Add(g.I[i+1]);l.Add(g.I[i+2]);
        }
        if(tear!=null){
            var seams=new List<(int piece,Func<Vector3,float> edge)>();
            foreach(int id in new List<int>(parts.Keys)){
                seams.Clear();tear(s.Material,id,seams);
                foreach(var (piece,edge) in seams){
                    var from=parts[id];
                    if(from.Count==0)break;
                    var keep=new List<int>(from.Count);var gone=new List<int>();
                    Tear(g,from,keep,gone,edge,[],[]);
                    if(gone.Count==0)continue;
                    parts[id]=keep;Part(piece).AddRange(gone);
                }
                // Slivers between two rims go to the nearest neighbour.
                var rest=parts[id];
                if(id!=Piece.Unsorted||seams.Count==0||rest.Count==0)continue;
                for(int i=0;i+2<rest.Count;i+=3){
                    var c=(g.R[rest[i]]+g.R[rest[i+1]]+g.R[rest[i+2]])/3;
                    int best=0;float least=1e9f;
                    foreach(var (piece,edge) in seams){float f=edge(c);if(f<least){least=f;best=piece;}}
                    Part(best).AddRange([rest[i],rest[i+1],rest[i+2]]);
                }
                parts[id]=[];
            }
        }
        var result=new List<Swatch>();
        var map=new int[g.P.Count];
        foreach(var (id,list) in parts){
            if(list.Count==0)continue;
            Array.Fill(map,-1);var order=new List<int>();var index=new int[list.Count];
            for(int i=0;i<list.Count;i++){
                int v=list[i];
                if(map[v]<0){map[v]=order.Count;order.Add(v);}
                index[i]=map[v];
            }
            int n=order.Count;
            var o=new Swatch{Material=s.Material,Piece=id,Source=source,I=index,P=new Vector3[n],N=new Vector3[n],
                A=new Vector2[g.HasA?n:0],B=new Vector2[g.HasB?n:0],C=new Color[g.HasC?n:0],T=new float[g.HasT?4*n:0],
                Rest=new Vector3[n],Anchor=new Vector3[n],Axis=new Vector3[n],Hold=new Grip[n]};
            for(int i=0;i<n;i++){
                int v=order[i];ref var item=ref items[g.Body[v]];
                o.P[i]=g.P[v];o.N[i]=g.N[v];
                if(g.HasA)o.A[i]=g.A[v];if(g.HasB)o.B[i]=g.B[v];if(g.HasC)o.C[i]=g.C[v];
                if(g.HasT)for(int k=0;k<4;k++)o.T[4*i+k]=g.T[4*v+k];
                var r=o.Rest[i]=g.R[v];o.Hold[i]=item.Hold;o.Axis[i]=item.Axis;
                if(item.Hold==Grip.Sheet)o.Anchor[i]=r;
                else if(item.Hold==Grip.Rigid){o.Anchor[i]=item.Centre;o.Axis[i]=V(item.Centre.Z-item.Low.Z,item.High.X-item.Centre.X,0);}
                else{
                    var bins=slices[g.Body[v]];
                    float along=(r-item.Centre).Dot(item.Axis),u=Math.Clamp((along/item.Long+.5f)*(bins.Length-1),0,bins.Length-1.001f);
                    int j=(int)u;var c=bins[j].Lerp(bins[j+1],u-j);
                    o.Anchor[i]=c+item.Axis*(along-(c-item.Centre).Dot(item.Axis));
                }
                if(mount!=null&&item.Hold!=Grip.Sheet&&item.Long<.62f&&mount(item.Centre) is {} hub){o.Anchor[i]=hub;o.Hold[i]=Grip.Rigid;o.Axis[i]=V(.09f,.2f,0);}
            }
            result.Add(o);
        }
        return result;
    }
}
