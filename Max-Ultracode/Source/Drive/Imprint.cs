using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Fine print of the concrete on one side of a vehicle. It only remembers how far the
/// wall has travelled past the datum plane and never springs back. The metal model, the glass and
/// the tests all read the smoothed copy, so nothing can stand inside the block.</summary>
public sealed class Imprint
{
    public readonly bool Front;
    public readonly float Side,Datum,U0,H0,Du,Dh;
    public readonly int Nu,Nh;
    readonly float[] raw,wide;
    public readonly float[] Field;
    readonly Vector3 dir;
    public float Most {get;private set;}
    public int Version {get;private set;}
    public Imprint(bool front,float side,float datum,float u0,float u1,int nu,float h0,float h1,int nh)
    {
        Front=front;Side=side;Datum=datum;U0=u0;H0=h0;Nu=nu;Nh=nh;
        Du=(u1-u0)/(nu-1);Dh=(h1-h0)/(nh-1);
        raw=new float[nu*nh];wide=new float[nu*nh];Field=new float[nu*nh];
        dir=front?-Z:X*side;
    }
    Vector3 Rest(int i,int j)=>Front?V(U0+i*Du,H0+j*Dh,Datum):V(Side*Datum,H0+j*Dh,U0+i*Du);
    const float Deep=2.5f;
    /// <summary>Least cosine between the panel and the face it runs into. A wreck which has turned
    /// also meets the flank of the block with its front.</summary>
    public float Graze=.5f;
    /// <summary>Cast every node from inside the vehicle and keep the deepest travel.</summary>
    public bool Track(Mass body,Slab[] walls,Imprint nose,float step)
    {
        bool grown=false;
        float reach=Front?Deep:.95f;
        var ray=body.R*dir;
        foreach(var wall in walls){
            if(wall.Rail&&Front)continue;
            for(int j=0;j<Nh;j++)for(int i=0;i<Nu;i++){
                int k=j*Nu+i;
                var p=Rest(i,j);
                var from=body.At(p-dir*reach);
                if(!wall.Enter(from,ray,out float range,out var normal))continue;
                float travel=reach-range;
                if(travel<=raw[k]+.0004f||-normal.Dot(ray)<Graze)continue;
                if(wall.Rail)travel=Min(travel,.045f);
                if(!Front){
                    // A flank yields gradually. A sudden deep hit is the face of the block seen from inside.
                    if(travel>raw[k]+step)continue;
                    if(nose!=null&&p.Z<nose.Datum+nose.Raw(Side*1.05f,p.Y)+.02f)continue;
                }
                raw[k]=travel;grown=true;
            }
        }
        if(grown){Version++;Spread();}
        return grown;
    }
    float Raw(float u,float h)
    {
        int i=Math.Clamp((int)Round((u-U0)/Du),0,Nu-1),j=Math.Clamp((int)Round((h-H0)/Dh),0,Nh-1);
        return raw[j*Nu+i];
    }
    // Sheet metal drags its neighbours. One full cell around the contact follows the
    // wall exactly, the next ones fall off. Above the block the roof hangs on the header.
    void Spread()
    {
        Most=0;
        for(int j=0;j<Nh;j++)for(int i=0;i<Nu;i++){
            int k=j*Nu+i;float d=raw[k];
            if(i>0)d=Max(d,raw[k-1]);
            if(i<Nu-1)d=Max(d,raw[k+1]);
            wide[k]=d;Most=Max(Most,d);
        }
        for(int j=0;j<Nh;j++)for(int i=0;i<Nu;i++){
            float d=wide[j*Nu+i];
            if(j>0)d=Max(d,wide[(j-1)*Nu+i]*(Front&&H0+j*Dh>2.9f?.985f:.4f));
            if(j<Nh-1)d=Max(d,wide[(j+1)*Nu+i]);
            Field[j*Nu+i]=d;
        }
        float slack=Front?.66f:.5f;
        for(int pass=0;pass<3;pass++){
            for(int j=0;j<Nh;j++){
                for(int i=1;i<Nu;i++)Field[j*Nu+i]=Max(Field[j*Nu+i],Field[j*Nu+i-1]*slack);
                for(int i=Nu-2;i>=0;i--)Field[j*Nu+i]=Max(Field[j*Nu+i],Field[j*Nu+i+1]*slack);
            }
            for(int i=0;i<Nu;i++){
                for(int j=1;j<Nh;j++){
                    float hold=Front?H0+j*Dh>2.95f?.93f:.72f:.5f;
                    Field[j*Nu+i]=Max(Field[j*Nu+i],Field[(j-1)*Nu+i]*hold);
                }
                for(int j=Nh-2;j>=0;j--)Field[j*Nu+i]=Max(Field[j*Nu+i],Field[(j+1)*Nu+i]*(Front?.8f:.5f));
            }
        }
    }
    public float Sample(float u,float h)
    {
        float a=(u-U0)/Du,b=(h-H0)/Dh;
        a=Math.Clamp(a,0,Nu-1.001f);b=Math.Clamp(b,0,Nh-1.001f);
        int i=(int)a,j=(int)b,k=j*Nu+i;
        a-=i;b-=j;
        float p=Field[k]+(Field[k+1]-Field[k])*a,q=Field[k+Nu]+(Field[k+Nu+1]-Field[k+Nu])*a;
        return p+(q-p)*b;
    }
}

/// <summary>Dents of a tank or a container. Each one is the flat print of what it struck, with
/// buckles round it. Places are on the undamaged semitrailer.</summary>
public sealed class Hull
{
    public Vector3 Home;public float Roof=3.96f,Rack,Foot=1.365f;
    /// <summary>The thick plate of a tank takes wide bends without the small folds of thin sheet.</summary>
    public bool Plate;
    public readonly Chunk.Dent[] Dents=new Chunk.Dent[Chunk.MostDents];public int Count;
    readonly Fold relief=new(null,null,null,0,3.96f);
    public void Take(Chunk c,Vector3 home,float rack)
    {
        Home=home;Rack=rack;Count=c.Dented;
        for(int i=0;i<Count;i++){Dents[i]=c.Dents[i];Dents[i].At+=home;}
    }
    public Vector3 Move(Vector3 p,float crease,out float lost)
    {
        lost=0;var q=p;
        q.X+=Rack*(p.Y-Foot);
        for(int i=0;i<Count;i++){
            var d=Dents[i];float push=d.Depth;
            var o=p-d.At;float s=o.Dot(d.In),zone=Max(push*1.25f,push*1.2f+.42f),t=s/zone;
            if(t>=1)continue;
            float far=(o-d.In*s).Length(),reach=(.75f+push*2.6f)*d.Wide,here=S(reach+.75f*d.Wide,reach*.55f,far);
            if(here<=0)continue;
            push*=here;
            float k=Min(1.45f,.88f*zone/Max(.01f,push)),left=t<=0?1:1-t;
            float r=1-Min(.9f,push*k/zone*Pow(Max(left,.0001f),k-1));
            q+=d.In*(t<=0?push-s*.93f*here:push*Pow(left,k));
            float l=Sqrt(1-r*r)*S(.02f,.2f,push)*S(1,.6f,t);
            if(crease>0&&l>.01f){
                float h=relief.Relief(p,out _,out var way,Plate?0:1)*(Plate?.45f:1);way-=d.In*way.Dot(d.In);
                q+=way*(h*l*.8f*crease);
            }
            lost=Max(lost,l);
        }
        return q;
    }
}

/// <summary>Displacement of any point of a vehicle after the fold. Continuous in space, so trim
/// and sheet at the same place move together. The same arithmetic runs in Shaders/fold.kav for the
/// drawn vertices and in Shaders/crease.gdshaderinc for the pixels, keep the three alike.</summary>
public sealed class Fold
{
    public readonly Imprint Face,Left,Right;
    public readonly float Depth,Roof;
    public Fold(Imprint face,Imprint left,Imprint right,float length,float roof)
    {
        Face=face;Left=left;Right=right;Depth=length;Roof=roof;
    }
    public int Version=>Face.Version*7+Left.Version*3+Right.Version;
    // Sheet under pressure breaks into flat facets between straight creases. The height of the
    // facets is given at the nodes of a mirrored lattice, the creases are the edges of its cells.
    public const int Ni=16,Nk=32;
    public static readonly float[] Net=Weave();
    static float[] Weave()
    {
        var net=new float[Ni*Ni*Nk];Dice r=new(90417);
        for(int k=0;k<Nk;k++)for(int j=0;j<Ni;j++)for(int i=0;i<Ni;i++)
            net[(k*Ni+j)*Ni+i]=(((k+j)&1)==0?1:-1)*r.Range(.3f,1);
        return net;
    }
    public static float Facet(Vector3 u,out Vector3 slope)
    {
        float fx=Floor(u.X),fy=Floor(u.Y),fz=Floor(u.Z);
        int i=(int)fx,j=(int)fy,k=(int)fz;
        float x=u.X-fx,y=u.Y-fy,z=u.Z-fz;
        int di=1,dj=1,dk=1;
        if((i&1)!=0){x=1-x;i++;di=-1;}
        if((j&1)!=0){y=1-y;j++;dj=-1;}
        if((k&1)!=0){z=1-z;k++;dk=-1;}
        static float At(int i,int j,int k)=>Net[((k&Nk-1)*Ni+(j&Ni-1))*Ni+(i&Ni-1)];
        float a=At(i,j,k),d=At(i+di,j+dj,k+dk),b,c;
        float sx,sy,sz;
        if(x>=y){
            if(y>=z){b=At(i+di,j,k);c=At(i+di,j+dj,k);sx=b-a;sy=c-b;sz=d-c;}
            else if(x>=z){b=At(i+di,j,k);c=At(i+di,j,k+dk);sx=b-a;sz=c-b;sy=d-c;}
            else{b=At(i,j,k+dk);c=At(i+di,j,k+dk);sz=b-a;sx=c-b;sy=d-c;}
        }else{
            if(x>=z){b=At(i,j+dj,k);c=At(i+di,j+dj,k);sy=b-a;sx=c-b;sz=d-c;}
            else if(y>=z){b=At(i,j+dj,k);c=At(i,j+dj,k+dk);sy=b-a;sz=c-b;sx=d-c;}
            else{b=At(i,j,k+dk);c=At(i,j+dj,k+dk);sz=b-a;sy=c-b;sx=d-c;}
        }
        slope=V(sx*di,sy*dj,sz*dk);
        return a+sx*x+sy*y+sz*z;
    }
    /// <summary>Height of the buckled sheet over its smooth course at a place on the undamaged
    /// vehicle, for metal which has lost all of its length, and the slope of that height.</summary>
    public static float Buckle(Vector3 p,out Vector3 slope,float fine=1)
    {
        // Curved creases: the lattice itself is bent a little.
        float s0=2.3f*p.Y+1.1f*p.X+.6f,s1=1.9f*p.Z+.7f*p.Y+2.1f;
        float wz=.055f*Sin(s0),wy=.07f*Sin(s1);
        var big=Facet(V(p.X*2.1f+7.3f+.25f*p.Y,(p.Y+wy)*2.05f+3.1f,(p.Z+wz)*3.7f+.45f*p.Y+9.2f),out var g);
        var small=Facet(V(p.X*6.3f+2.2f,p.Y*5.1f-p.Z*.9f+5.7f,p.Z*8.1f+p.Y*1.7f+3.4f),out var f);
        const float A=.104f;float B=.017f*fine;
        float cz=.055f*Cos(s0),cy=.07f*Cos(s1);
        slope=A*V(g.X*2.1f+g.Z*3.7f*cz*1.1f,g.X*.25f+g.Y*2.05f*(1+cy*.7f)+g.Z*(3.7f*cz*2.3f+.45f),g.Y*2.05f*cy*1.9f+g.Z*3.7f)
            +B*V(f.X*6.3f,f.Y*5.1f+f.Z*1.7f,-.9f*f.Y+f.Z*8.1f);
        return A*big+B*small;
    }
    /// <summary>Buckles of the sheet at a place: height, its slope over the undamaged vehicle and
    /// the way it goes. The flanks move in and out, the roof only rises, the front is only dented.
    /// Nothing moves along the sheet, so the lines of doors and window frames stay sharp.</summary>
    public float Relief(Vector3 p,out Vector3 slope,out Vector3 way,float fine=1)
    {
        float h=Buckle(p,out slope,fine);
        float x=S(.5f,1.04f,Abs(p.X)),y=S(Roof-.6f,Roof-.08f,p.Y),flat=1-x*(1-y);
        // Pillars and window frames are boxes and bend far less than the skin of a door.
        float frame=1-.62f*S(Roof*.5f,Roof*.56f,p.Y)*(1-y);
        float turn=M.Lerp(1,h<0?-1:1,flat)*frame;
        h*=turn;slope*=turn;
        way=V(x*Sign(p.X)*(1-.4f*y),y,(1-x)*(1-y)*.85f);
        return h;
    }
    const float Pad=.05f;
    /// <summary>Where a point of the undamaged vehicle has gone. Vehicle axes in and out. The
    /// height of the buckles is left out with crease 0, lost is the share of length they take up.</summary>
    public Vector3 Move(Vector3 p,float stiff,float crease,out float lost)
    {
        float z0=Face.Datum;lost=0;
        float c=Face.Most>.002f&&p.Z<z0+Depth?Face.Sample(p.X,p.Y):0;
        var q=p;
        if(c>.002f){
            float full=Sat(c*22),push=c+Pad*(1-Exp(-c*22));
            float zone=Max(push*1.13f,Min(Depth,c*1.22f+.52f)),t=(p.Z-z0)/zone;
            if(t<1){
                float k=Min(1.45f,.88f*zone/push),rest=t<=0?1:1-t;
                q.Z=p.Z+push*Pow(rest,k);
                // Everything ahead of the datum is pressed into one pack of thin layers.
                float layer=Pad*.8f*(1-Exp((p.Z-z0)*2.4f))*full;
                if(t<0)q.Z=z0+push-layer;
                float r=1-Min(.93f,push*k/zone*Pow(Max(rest,.0001f),k-1));
                lost=Sqrt(1-r*r)*S(.03f,.42f,c)*S(1,.72f,t)*stiff;
                if(crease>0){
                    float h=Relief(p,out _,out var way);
                    float skin=S(-.02f,.16f,q.Z-z0-push);
                    q+=way*(h*lost*crease*(.25f+.75f*Max(skin,way.Z)));
                    q.Y-=lost*.03f*S(1.1f,.2f,p.Y);
                    q.Z=Max(q.Z,z0+push-Pad*.8f*full);
                    // A buckle which swings sideways must not enter the block next to it.
                    float near=Face.Sample(q.X,q.Y);
                    if(near>c)q.Z=Max(q.Z,z0+near+.012f);
                }
            }
        }
        var side=p.X<0?Left:Right;
        if(side.Most>.002f){
            float e=side.Sample(q.Z,q.Y);
            if(e>.0015f){
                float s=Sign(p.X),x=Abs(q.X),wall=side.Datum-e;
                float zone=e*1.7f+.16f,u=(side.Datum-x)/zone;
                if(u<1){
                    float follow=u<=0?1:Pow(1-u,1.3f),into=x-e*follow;
                    if(crease>0){
                        float h=Buckle(p,out _);
                        into-=Abs(h)*.38f*S(.02f,.17f,e)*follow*S(0,.05f,wall-into+.05f)*stiff*crease;
                        lost=Max(lost,.42f*S(.015f,.15f,e)*follow*stiff);
                    }
                    q.X=s*Min(into,wall-.004f);
                    q.Z+=e*.26f*follow;
                }
            }
        }
        return q;
    }
    public Vector3 Move(Vector3 p,float stiff=1)=>Move(p,stiff,1,out _);
}
