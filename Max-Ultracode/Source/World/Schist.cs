using Godot;
using System;
using System.Collections.Generic;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    static readonly string[] Splinter={"sliver0","sliver1","sliver2","sliver3","sliver4","sliver5","sliver6","sliver7"};
    static readonly string[] Shards={"split0","split1","split2","split3","split4","split5","split6","split7"};
    // Intersect a bundle of skew joint planes with the planes of the bedding.
    // Neighbouring laminae share the same end angles but not the same fracture.
    // Split only the longest edge until the largest faces have enough samples
    // to show the fracture. Equal edge endpoints on adjacent faces stay welded.
    static Dictionary<(int,int),int> Delaminate(Surface f,int level,int seed,
        Surface coarse,Dictionary<(int,int),int> coarseEdges,List<int> outline)
    {
        float size=level==0?.318f:level==1?.666f:10;
        var mids=new Dictionary<(int,int),int>();
        var mates=new List<int>();
        var parents=new List<(int,int)>();
        for(int i=0;i<f.Count;i++)mates.Add(level==1?outline[i]:i);
        int start=f.Count;
        if(size<2){
            int[] original=f.Triangles.ToArray();
            f.Triangles.Clear();
            void Divide(int a,int b,int c){
                float ab=f.Points[a].DistanceSquaredTo(f.Points[b]),bc=f.Points[b].DistanceSquaredTo(f.Points[c]),ca=f.Points[c].DistanceSquaredTo(f.Points[a]);
                if(Max(Max(ab,bc),ca)<size*size){f.Tri(a,b,c);return;}
                if(bc>ab&&bc>=ca)(a,b,c)=(b,c,a);
                else if(ca>ab)(a,b,c)=(c,a,b);
                var edge=a<b?(a,b):(b,a);
                if(!mids.TryGetValue(edge,out int m)){
                    m=f.Vert((f.Points[a]+f.Points[b])*.5f,f.Normals[a],(f.Tex[a]+f.Tex[b])*.5f,f.Tints[a].Lerp(f.Tints[b],.5f));
                    mids.Add(edge,m);
                    int leader=mates[a],last=mates[b];
                    int twin=-1;
                    if(leader>=0&&last>=0&&coarseEdges.TryGetValue(leader<last?(leader,last):(last,leader),out int id))twin=id;
                    parents.Add((a,b));
                    mates.Add(twin);
                }
                Divide(a,m,c);Divide(m,b,c);
            }
            for(int i=0;i<original.Length;i+=3)Divide(original[i],original[i+2],original[i+1]);
        }
        for(int i=0;i<f.Count;i++){
            var v=f.Points[i];
            float offset=seed*7.61f;
            float scrape=Noise(v.X*2.88f+v.Z*.926f+offset,v.Y*3.41f+1.12f*v.Z)-.46f;
            float scallop=Noise(v.X*.98f+v.Z*.68f+offset,v.Y*2.11f+offset)-.49f;
            float slip=Noise(v.X*1.67f-v.Z*2.7f,v.Y*2.43f+offset)-.57f;
            bool worn=seed>=8;
            if(worn){
                // Rounding is shared by all vertices along the joint, including
                // its hidden reverse. Tidal blocks can be approached from both sides.
                float len=Sqrt(v.X*v.X*.69f+v.Z*v.Z*1.17f+v.Y*v.Y*1.35f);
                v*=Lerp(1,.721f/Max(.51f,len),.153f+.077f*(seed%4));
                v.Z+=scrape*.122f+scallop*.224f+slip*.092f-.037f*v.X*v.X;
                v.X+=-.13f*scallop+.107f*slip;
                v.Y+=scrape*.068f+.094f*slip+.174f*scallop;
            }else{
                v.Z+=scrape*.287f+scallop*.467f+slip*.11f-.157f*v.X*v.X;
                v.X+=-.18f*scallop+.14f*slip;
                v.Y+=scrape*.119f+.196f*slip+.246f*scallop;
            }
            f.Points[i]=v;
        }
        f.SmoothNormals();
        if(level==2)return mids;
        // A newly cut edge follows the same pair of endpoints after those
        // endpoints reach the next coarser rock. The bevel closes onto its rim.
        var position=new Vector3[f.Count];
        var normal=new Vector3[f.Count];
        for(int i=0;i<f.Count;i++){
            int partner=mates[i];
            if(partner>=0){
                position[i]=coarse.Points[partner];normal[i]=coarse.Normals[partner];
            }else{
                var (a,b)=parents[i-start];
                position[i]=(position[a]+position[b])*.5f;
                normal[i]=(normal[a]+normal[b])*.5f;
            }
            Vector3 n=normal[i];
            if(n.LengthSquared()<1e-8f)n=f.Normals[i];
            var diff=position[i]-f.Points[i];
            // Neither UV coordinate is used for texturing the world-space rock.
            float size1=Max(1e-6f,Abs(n.X)+Abs(n.Y)+Abs(n.Z));
            n/=size1;
            var oct=new Vector2(n.X,n.Y);
            if(n.Z<0)oct=new((1-Abs(n.Y))*(n.X>=0?1:-1),(1-Abs(n.X))*(n.Y>=0?1:-1));
            f.Tex[i]=new Vector2(diff.X,diff.Y);
            f.Data[i]=new Vector2(diff.Z,1+Round((1+oct.X)*511.5f)+Round((1+oct.Y)*511.5f)*1024f+level*1048576);
        }
        return mids;
    }
    static void Mica(Instances items,Proximity detail,bool worn=false)
    {
        Dice r=new(worn?3893418:8346912);
        for(int batch=0;batch<Shards.Length;batch++){
            Model m=new(),low=new();
            List<int> outline=[];
            Surface slab=m["schist"],rough=low["schist"];
            float shear=r.Range(-.57f,.37f),plane=r.Range(-.17f,.26f);
            int steps=worn?(batch is 1 or 2 or 4 or 5 or 7?2:1):1+(batch*7%5)/2;
            float bottom=-.53f;
            for(int j=0;j<steps;j++){
                float top=j==steps-1?.53f:Lerp(-.53f,.53f,(j+r.Range(.66f,1.26f))/steps);
                float lip=r.Range(.27f,.61f);
                float endL=-r.Range(.53f,1.09f),endR=r.Range(.51f,1.15f);
                float dip=r.Range(-.35f,.83f);
                var planes=new System.Collections.Generic.List<Plane>();
                void Cut(Vector3 axis,Vector3 centre){planes.Add(new(axis.Normalized(),centre));}
                Cut(Y+Z*plane+X*.027f,Y*top);
                Cut(-Y-Z*plane-X*.019f,Y*(bottom-.024f));
                Cut(-Z,-Z*.819f);
                Cut(X+Y*shear+Z*r.Range(-.08f,.51f),X*endR);
                Cut(-X-Y*shear+Z*r.Range(-.09f,.53f),X*endL);
                Cut(Z+X*r.Range(-.26f,.42f)+Y*dip,Y*((bottom+top)*.5f)+Z*lip);
                for(int sign=-1;sign<=1;sign+=2){
                    float border=sign<0?endL:endR;
                    Cut(X*sign+Z*r.Range(.73f,1.52f)+Y*r.Range(-.61f,.69f),
                        X*(border*r.Range(.33f,.92f))+Y*((bottom+top)*.5f)+Z*lip*.73f);
                    Cut(X*sign+Z*r.Range(.1f,.77f)+Y*(shear*sign+r.Range(-1.75f,1.69f)),
                        X*(border*.92f)+Y*((bottom+top)*.5f)+Z*lip);
                }
                float face=r.Range(-.17f,.07f);
                Cut(Z+Y*r.Range(1.34f,2.51f)+X*face,Y*top+Z*lip*.53f);
                Cut(Z-Y*r.Range(.78f,2.32f)+X*face,Y*bottom+Z*lip*.61f);
                if(worn){
                    // Opposed splits and two smaller glacial wear facets.
                    Cut(-Z+X*face+Y*r.Range(-.163f,.235f),Y*((top+bottom)*.5f)-Z*r.Range(.41f,.672f));
                    Cut(-Z+Y*r.Range(.8f,1.29f)+X*.127f,Y*top-Z*lip*.31f);
                    Cut(-Z-Y*r.Range(.85f,1.53f)-X*.18f,Y*bottom-Z*lip*.54f);
                    for(int sign=-1;sign<=1;sign+=2){
                        float border=sign<0?endL:endR;
                        var at=X*(border*r.Range(.55f,.867f));
                        Cut(X*sign-Z*r.Range(.72f,1.53f)+Y*(shear*sign),at+Y*((bottom+top)*.5f)-Z*lip*.64f);
                        Cut(Y+X*(sign*r.Range(.39f,.791f))+Z*.11f,Y*top+at*.831f);
                        Cut(-Y+X*(sign*r.Range(.79f,1.131f))-Z*.243f,Y*bottom+at*.921f);
                    }
                }
                var points=new System.Collections.Generic.List<Vector3>();
                for(int a=2;a<planes.Count;a++)for(int b=1;b<a;b++)for(int c=0;c<b;c++){
                    var test=planes[a].Intersect3(planes[b],planes[c]);
                    if(!test.HasValue)continue;
                    var pt=test.Value;bool good=true;
                    foreach(var pl in planes)if(pl.DistanceTo(pt)>.0001f){good=false;break;}
                    if(good)points.Add(pt);
                }
                float organic=r.Range(.67f,.99f);
                foreach(var pl in planes){
                    var ring=points.FindAll(x=>Abs(pl.DistanceTo(x))<.00012f);
                    if(ring.Count<3)continue;
                    var centre=Vector3.Zero;
                    foreach(var v in ring)centre+=v;
                    centre/=ring.Count;
                    var normal=pl.Normal;
                    var u=(Abs(normal.Y)<.95f?Y:X).Cross(normal).Normalized();
                    var vaxis=normal.Cross(u);
                    float Arg(Vector3 p)=>Atan2((p-centre).Dot(vaxis),(p-centre).Dot(u));
                    ring.Sort((a,b)=>Arg(a).CompareTo(Arg(b)));
                    float lifted=(worn?.044f:.025f)*r.Next();
                    float dt=r.Range(.847f,.993f);
                    int before=slab.Count,outer=rough.Count;
                    void At(Vector3 v,bool inner){
                        var e=v-centre;
                        var n=(normal+e*(inner?.04f:.214f)).Normalized();
                        var ambient=Min(1,.36f+.71f*S(-.47f,.37f,v.Z))*(1-.277f*S(.2f,-.79f,normal.Y));
                        if(worn)ambient=.67f+.326f*S(-.93f,.37f,normal.Y+.324f*v.Y);
                        var colour=new Color(organic,ambient*dt,1,worn?.36f:.73f);
                        outline.Add(outer+(slab.Count-before)%ring.Count);
                        slab.Vert(v,n,new(v.X,v.Y),colour);
                        if(!inner)rough.Vert(v,n,new(v.X,v.Y),colour);
                    }
                    foreach(var v in ring)At(v,false);
                    foreach(var v in ring)At(v.Lerp(centre,worn?.293f:.111f)+normal*lifted,true);
                    int count=ring.Count;
                    for(int i=2;i<count;i++)rough.Tri(outer,outer+i-1,outer+i);
                    for(int i=0;i<count;i++){
                        int k=before+i,l=before+(i+1)%count;
                        slab.Grid(k,l,l+count,k+count);
                    }
                    for(int i=2;i<count;i++)slab.Tri(before+count,before+count+i-1,before+count+i);
                }
                bottom=top;
            }
            string stem=worn?Breakstone[batch]:Shards[batch];
            Dictionary<(int,int),int> edges=null;
            Surface coarse=null;
            for(int i=2;i>=0;i--){
                Model level=new();level.Add(i==2?low:m,Vector3.Zero);
                edges=Delaminate(level["schist"],i,batch+(worn?8:0),coarse,edges,outline);
                coarse=level["schist"];
                items.Add(i==0?stem:stem+i,level,worn?821:361);
            }
            detail.Geode(stem,items,worn?777:342);
            if(!worn){
                string key=Splinter[batch];
                for(int l=0;l<=2;l++){
                    string tail=l==0?"":l.ToString();
                    items.Add(key+tail,items[stem+tail].Geometry,105,0,GeometryInstance3D.ShadowCastingSetting.On,VehicleArt.Fine);
                }
                detail.Geode(key,items,83);
            }
        }
        if(!worn)Mica(items,detail,true);
    }
    static Vector3 OutcropPos(in Section q,Vector3 rock,int side,float factor,float d)
    {
        // A broad fault, two steeper families of joints and many more closely
        // spaced seams. Each component varies continuously past the 200 m joins.
        float t=rock.Y+q.S*side*.17f+.16f*d;
        float inter=q.S+.39f*rock.Y+.17f*d;
        float pinch=Noise(t*.084f,inter*.067f);
        float fissure=Noise(inter*.265f+.7f*pinch,t*.121f);
        float slate=Noise(.21f*inter,.33f*t);
        float slip=Wrap(t*.287f+pinch*.548f+.301f*fissure,1);
        float boulder=Noise(.223f*inter-.391f*t,.424f*t+.612f*inter);
        float offset=Wrap(.373f*q.S-.116f*t+fissure*.77f+.59f*slate+.22f*boulder,1);
        float shear=S(.373f,.54f,slip)-slip;
        float lift=S(.34f,.579f,fissure)-.46f+.568f*(slate-.4f);
        float fold=.774f*lift+shear*.52f+.274f*(S(.27f,.64f,offset)-offset)+.45f*Abs(slate-.5f)+.41f*(boulder-.49f);
        float f=S(.05f,.53f,factor)*S(2.6f,4.2f,d)*S(36,15,d);
        return rock+f*((-q.R*side+Y*.24f)*fold+Y*(.266f*shear+.197f*(fissure-.53f)));
    }
    static void OutcropChip(Scatter group,in Section q,Vector3 pt,Vector3 n,int side,float size,ref Dice r,bool sound=false)
    {
        Vector3 inward=-side*q.R;
        Vector3 dir=(inward+Y*.516f+n*.559f).Normalized();
        var strike=Y.Cross(dir).Normalized();
        var axes=new Basis(strike,dir.Cross(strike).Normalized(),dir);
        float dip=.33f*Sin(q.S*.0418f)+.23f*Sin(q.S*.0068f)+.175f;
        axes*=Rot(r.Range(-.366f,.163f),r.Range(-.41f,.59f),dip+r.Range(-.44f,.56f));
        float width=r.Range(.83f,1.39f)*size;
        float height=r.Range(.68f,1.99f)*size*(sound?.71f:1f);
        if(sound)width*=1.33f;
        float depth=r.Range(.438f,.819f)*size;
        axes*=Basis.FromScale(V(width,height,depth));
        var origin=pt-dir*size*r.Range(-.014f,.193f);
        group.Place(Shards[r.Pick(Shards.Length)],new Transform3D(axes,origin),
            new Color(r.Range(.53f,.91f),r.Range(.72f,1.077f),sound?1:0,1));
    }
    static void SplitFace(Piece p,in Section q,Vector3 pt,Vector3 normal,float height,int side,float f,ref Dice r)
    {
        float near=S(2.36f,3.8f,height)*S(24,7,height);
        if(near==0||normal.Y<-.47f)return;
        float gap=Sat(.62f+.48f*normal.Dot(-q.R*side)-.56f*normal.Y);
        float crack=Noise(q.S*.152f+.106f*pt.Y,.37f*pt.Y-.08f*q.S);
        float leds=Sat(1.11f*crack+.69f*gap-.35f);
        if(r.Coin(.265f*near*(.283f+.76f*f)*leds)){
            float block=Min(.624f*(height-1.42f),r.Range(.28f,1.17f)*(.712f+.64f*leds));
            float cover=NetKeep(q.S,side,pt,q);
            block*=1-.965f*cover;
            if(block>.19f)OutcropChip(p.Group,q,pt,normal,side,block,ref r);
        }
        // Breaks in the rock hold water, which favours clusters of arched fronds.
        if(normal.Y<.095f)return;
        float damp=Sat(.89f*Noise(q.S*.178f,.32f*pt.Y)-.31f*(crack-.29f)-.206f);
        float lush=Sat(1.73f*(.57f+.43f*f)*near*(damp+.193f)*(1.78f-.95f*normal.Y));
        if(r.Coin(lush*.224f)){
            var axis=RY(Tau*r.Next());
            int choice=r.Pick(12);
            string id=choice<3?"polypody0":choice<=4?"polypody1":choice<7?"rush":choice<10?"curled1":"curled0";
            var size=choice<=4?r.Range(.78f,1.57f):r.Range(.86f,1.53f);
            var tilt=new Basis(new Quaternion(Y,normal.Lerp(Y,.614f).Normalized()));
            var hue=choice<=4?Blend(0xabc77f,0xf5ebca,r.Next()):Blend(0xb9ae8a,0xfff8d4,r.Next());
            p.Group.Place(id,pt-Y*.017f+normal*.026f,tilt*axis*Basis.FromScale(V(size*1.05f,size,size*1.071f)),hue);
        }
    }
}
