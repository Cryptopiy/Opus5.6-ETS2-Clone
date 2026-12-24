using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Side curtains of the semitrailer. Each one is a net of points, divided by rough tear
/// lines into sheets which are stitched together. Shifted reels push the net out, the stitches part
/// one after another and the sheets hang from the runners of the roof.</summary>
public sealed class Tarpaulin
{
    public const float Low=1.311f,High=3.904f,Front=-1.582f,Out=1.236f;
    const float Row=.1729f;const int Rows=15;
    sealed class Sheet{public float Z0,Z1,Y0,Y1;public int Top,Bottom,Left,Right;public int[] Map;}
    readonly float end,pitch;readonly int columns;
    readonly List<Sheet>[] sheets=[[],[]];
    public readonly Fabric[] Sides=[new(),new()];
    public bool Loose {get;private set;}
    public Tarpaulin(float tail)
    {
        end=tail-.123f;columns=(int)Round((end-Front)/.152f);pitch=(end-Front)/columns;
        // A reel which leans on the curtain bulges it, the cloth and its straps give way once it is
        // a hand's breadth out.
        foreach(var net in Sides){net.Thick=.026f;net.Spread=.82f;net.Bearing=p=>S(.05f,.2f,Abs((back*p).X)-Out);}
        for(int s=0;s<2;s++)Weave(s);
    }
    // One shaken line for both neighbours, so their rims fit.
    static float Rag(float along,int seed)=>.052f*Sin(along*7.3f+seed*2.1f)+.023f*Sin(along*23f+seed*1.3f)+.011f*Sin(along*61f+seed)+.005f*Sin(along*171f+seed*.7f);
    void Weave(int s)
    {
        Dice r=new(311+97*s);var list=sheets[s];
        float z=Front;int line=1+100*s;
        while(z<end-.01f){
            float width=z<4?r.Range(.72f,1.35f):r.Range(1.3f,2.4f),to=z+width;
            if(end-to<.8f)to=end;
            int a=z==Front?0:line,b=to==end?0:line+1;line++;
            if(r.Coin(z<5?.62f:.3f)){
                float y=r.Coin(.5f)?r.Range(1.72f,2.15f):r.Range(2.7f,3.35f);int cut=line+50;
                list.Add(new(){Z0=z,Z1=to,Y0=Low,Y1=y,Left=a,Right=b,Top=cut});
                list.Add(new(){Z0=z,Z1=to,Y0=y,Y1=High,Left=a,Right=b,Bottom=cut});
            }else list.Add(new(){Z0=z,Z1=to,Y0=Low,Y1=High,Left=a,Right=b});
            z=to;
        }
        var net=Sides[s];
        var first=new Dictionary<int,int>();var copies=new Dictionary<int,List<int>>();
        for(int k=0;k<list.Count;k++){
            var t=list[k];t.Map=new int[(columns+1)*(Rows+1)];Array.Fill(t.Map,-1);
            int i0=Math.Clamp((int)Floor((t.Z0-.1f*Sat(t.Left)-Front)/pitch),0,columns-1),i1=Math.Clamp((int)Ceiling((t.Z1+.1f*Sat(t.Right)-Front)/pitch),1,columns);
            int j0=Math.Clamp((int)Floor((t.Y0-.1f*Sat(t.Bottom)-Low)/Row),0,Rows-1),j1=Math.Clamp((int)Ceiling((t.Y1+.1f*Sat(t.Top)-Low)/Row),1,Rows);
            for(int j=j0;j<=j1;j++)for(int i=i0;i<=i1;i++){
                int id=net.Node(V((s==0?-1:1)*Out,Low+j*Row,Front+i*pitch));t.Map[j*(columns+1)+i]=id;
                int spot=j*(columns+1)+i;
                if(!copies.TryGetValue(spot,out var c))copies[spot]=c=[];
                c.Add(id);
            }
            int At(int i,int j)=>t.Map[j*(columns+1)+i];
            for(int j=j0;j<=j1;j++)for(int i=i0;i<=i1;i++){
                const float weave=.16f;
                if(i<i1)net.Tie(At(i,j),At(i+1,j),.35f,weave);
                if(j<j1)net.Tie(At(i,j),At(i,j+1),.35f,weave);
                if(i<i1&&j<j1){
                    if(s==0)net.Cell(At(i,j),At(i+1,j),At(i,j+1),At(i+1,j+1));else net.Cell(At(i+1,j),At(i,j),At(i+1,j+1),At(i,j+1));
                    net.Tie(At(i,j),At(i+1,j+1),.1f,.3f);net.Tie(At(i+1,j),At(i,j+1),.1f,.3f);}
                // The coated cloth is thick, it falls in wide folds and does not crumple like a rag.
                if(i+1<i1)net.Tie(At(i,j),At(i+2,j),.16f,9);
                if(j+1<j1)net.Tie(At(i,j),At(i,j+2),.16f,9);
            }
        }
        foreach(var c in copies.Values)for(int k=1;k<c.Count;k++)net.Stitch(c[0],c[k],r.Range(.01f,.034f));
        // Runners under the roof rail, straps along the floor, tubes at both ends.
        foreach(var (spot,c) in copies){
            int i=spot%(columns+1),j=spot/(columns+1);bool edge=i==0||i==columns;
            int host=i<4?1:0;
            if(j==Rows&&(i%3==0||edge))foreach(int id in c)net.Hang(id,host,r.Range(.16f,.5f));
            else if(j==0&&(i%4==2||edge))foreach(int id in c)net.Hang(id,host,r.Range(.035f,.1f));
            else if(edge)foreach(int id in c)net.Hang(id,host,r.Range(.08f,.2f));
        }
    }
    // The sheet leans on the slats and posts which still stand, from outside.
    void Lean(int s)
    {
        var net=Sides[s];float side=s==0?-1:1;const float at=Stakes.X0+.03f;
        float bay=(end-Front)/(Stakes.Posts+1);
        for(int i=0;i<net.X.Length;i++){
            var p=back*net.X[i];float x=p.X*side;
            if(x>at||x<at-.7f||p.Z<Front||p.Z>end||p.Y<Low-.05f||p.Y>High)continue;
            float f=(p.Z-Front)/bay;int k=(int)Round(f);
            bool held=k>0&&k<=Stakes.Posts&&Abs(f-k)*bay<.1f&&!frame.Down[s*Stakes.Posts+k-1];
            int row=Math.Clamp((int)Round((p.Y-Stakes.Heights[0])/.56f),0,3);
            if(!held&&Abs(p.Y-Stakes.Heights[row])<.12f){
                int n=s<<5|Math.Clamp((int)f,0,Stakes.Posts)<<3|row<<1;
                if(p.Z>Stakes.Slat(n,end).z1)n|=1;
                held=!gone[n];
            }
            if(!held)continue;
            p.X=at*side;net.X[i]=pose*p;net.Old[i]=net.Old[i].Lerp(net.X[i],.3f);
        }
    }
    /// <summary>True when the sheet which covered this place has moved away from it.</summary>
    public bool Torn(Vector3 p)
    {
        if(!Loose)return false;
        int s=p.X<0?0:1;var (a,b,c,d,_,_,_)=Bind(s,Find(s,p),p);var x=Sides[s].Shown;
        var m=(x[2*a]+x[2*b]+x[2*c]+x[2*d])*.25f;var q=V(m.X,m.Y,m.Z);
        return q.DistanceSquaredTo(V((s==0?-1:1)*Out,p.Y,p.Z))>.11f;
    }
    public int Count(int side)=>sheets[side].Count;
    /// <summary>Tear lines for the cutter. The numbers of the sheets start at the given piece.</summary>
    public void Seams(int from,List<(int piece,Func<Vector3,float> edge)> seams)
    {
        for(int s=0;s<2;s++){
            int side=s==0?-1:1;
            for(int k=0;k<sheets[s].Count;k++){
                var t=sheets[s][k];
                seams.Add((from+s*64+k,p=>{
                    float f=-side*p.X;
                    if(t.Left>0)f=Max(f,t.Z0+Rag(p.Y,t.Left)-p.Z);
                    if(t.Right>0)f=Max(f,p.Z-t.Z1-Rag(p.Y,t.Right));
                    if(t.Bottom>0)f=Max(f,t.Y0+Rag(p.Z,t.Bottom)*.8f-p.Y);
                    if(t.Top>0)f=Max(f,p.Y-t.Y1-Rag(p.Z,t.Top)*.8f);
                    return f;
                }));
            }
        }
    }
    public int Find(int side,Vector3 p)
    {
        for(int k=0;k<sheets[side].Count;k++){var t=sheets[side][k];if(p.Z>=t.Z0&&p.Z<t.Z1&&p.Y>=t.Y0-.2f&&p.Y<t.Y1)return k;}
        return p.Z<sheets[side][0].Z0?0:sheets[side].Count-1;
    }
    /// <summary>Four points round a place of the undamaged curtain and the share of each axis.</summary>
    public (int a,int b,int c,int d,float u,float v,float off) Bind(int side,int sheet,Vector3 p)
    {
        var t=sheets[side][sheet];
        float x=(p.Z-Front)/pitch,y=(p.Y-Low)/Row;
        int i=Math.Clamp((int)Floor(x),0,columns-1),j=Math.Clamp((int)Floor(y),0,Rows-1),w=columns+1;
        bool Whole(int i,int j)=>i>=0&&j>=0&&i<columns&&j<Rows&&t.Map[j*w+i]>=0&&t.Map[j*w+i+1]>=0&&t.Map[(j+1)*w+i]>=0&&t.Map[(j+1)*w+i+1]>=0;
        for(int r=0;r<4&&!Whole(i,j);r++){
            float best=99;int bi=i,bj=j;
            for(int dj=-1;dj<=1;dj++)for(int di=-1;di<=1;di++)if(Whole(i+di,j+dj)){
                float e=Abs(x-i-di-.5f)+Abs(y-j-dj-.5f);if(e<best){best=e;bi=i+di;bj=j+dj;}}
            if(best<99){i=bi;j=bj;break;}
            i=Math.Clamp((int)((t.Z0+t.Z1)*.5f/pitch-Front/pitch),0,columns-1);
        }
        return (t.Map[j*w+i],t.Map[j*w+i+1],t.Map[(j+1)*w+i],t.Map[(j+1)*w+i+1],x-i,y-j,(side==0?-p.X:p.X)-Out);
    }
    readonly float[] carry=new float[2];
    public void Start(Wreck w)
    {
        foreach(var net in Sides){net.Start(w.TrailerPose,w.Trailer.Speed,1/240f);net.Shade();net.Publish(w.TrailerPose);}
        carry[0]=carry[1]=0;Loose=true;
    }
    readonly Vector3 floorHalf=V(1.235f,.17f,0);
    /// <summary>Distance to the nearest tear line, up to a few centimetres.</summary>
    public float Rim(int side,int sheet,Vector3 p)
    {
        var t=sheets[side][sheet];float d=.1f;
        if(t.Left>0)d=Min(d,p.Z-t.Z0-Rag(p.Y,t.Left));
        if(t.Right>0)d=Min(d,t.Z1+Rag(p.Y,t.Right)-p.Z);
        if(t.Bottom>0)d=Min(d,p.Y-t.Y0-Rag(p.Z,t.Bottom)*.8f);
        if(t.Top>0)d=Min(d,t.Y1+Rag(p.Z,t.Top)*.8f-p.Y);
        return Max(0,d);
    }
    Transform3D pose,back;Stakes frame;readonly bool[] gone=new bool[Stakes.Slats];
    /// <summary>Takes over poses and obstacles. After this both sides can be solved on other threads.</summary>
    public void Load(Wreck w,Func<Vector3,Vector3> bent=null,Stakes posts=null,Func<int,bool> lost=null)
    {
        pose=w.TrailerPose;back=pose.AffineInverse();frame=posts;var now=pose;
        for(int i=0;i<gone.Length;i++)gone[i]=lost?.Invoke(i)??true;
        Transform3D Frame(int host)=>now;
        foreach(var net in Sides){
            net.Frame=Frame;net.Obstacles();
            if(bent!=null)net.Shift(1,bent);
            foreach(var c in w.Cargo)net.Add(c);
            net.Add(pose*new Transform3D(Basis.Identity,V(0,1.135f,(end+Front)*.5f)),V(floorHalf.X,floorHalf.Y,(end-Front)*.5f),w.Trailer.V);
            foreach(var wall in w.Walls)if(!wall.Rail)net.Add(wall.Pose,wall.Half,Vector3.Zero);
            // Sheets which fly ahead lie down over the cab and do not go through it.
            float nose=w.Datum+Min(w.Body.Face.Most,1.7f)+.1f,stern=-w.Truck.Base+1.1f+w.CabShift.Z,roof=w.Truck.Height+.05f;
            net.Add(w.TractorPose*new Transform3D(Basis.Identity,V(0,(1f+roof)*.5f,(nose+stern)*.5f)),V(1.27f,(roof-1f)*.5f,Max(.2f,(stern-nose)*.5f)),w.Tractor.V);
        }
    }
    public void Solve(int s,float dt,Vector3 wind)
    {
        const float h=1/240f;var net=Sides[s];
        carry[s]=Min(carry[s]+dt,.05f);
        while(carry[s]>=h){
            carry[s]-=h;
            net.Step(h,wind,3);net.Weigh();
            if(frame?.Loose==true)Lean(s);
        }
        net.Ahead=carry[s]*240;net.Shade();net.Publish(pose);
    }
    public void Step(Wreck w,float dt,Vector3 wind,Func<Vector3,Vector3> bent=null,Stakes posts=null,Func<int,bool> lost=null)
    {
        Load(w,bent,posts,lost);Solve(0,dt,wind);Solve(1,dt,wind);
    }
    public void Stop(){Loose=false;}
}
