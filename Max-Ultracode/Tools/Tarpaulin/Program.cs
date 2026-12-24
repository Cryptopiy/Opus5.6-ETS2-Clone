using System.Numerics;
using static System.MathF;

// Offline draping press. All units in metres; the simulation works in the
// unrolled coordinates of the canvas. We store the final creases, the film of
// water retained in each crease and the number of threads between the edges.
Parallel.Invoke(
    ()=>new Drape(.963f,1.281f,1.703f,.649f,1.12f,51,.745f).Run(),
    ()=>new Drape(.988f,1.306f,1.527f,.738f,1.095f,23,.642f).Run()
);

sealed partial class Drape
{
    const float h=.031f;
    readonly float w,d,roof,zBelt,zBase,length;
    readonly int id,nx,nz;
    readonly Vector3[] p,old;
    readonly float[] height;
    readonly List<Stitch> threads=new();
    readonly int[] chain;
    readonly record struct Stitch(int A,int B,float R,float K);

    static float S(float a,float b,float x){
        float t=Math.Clamp((x-a)/(b-a),0,1);
        return t*t*(3-2*t);
    }

    public Drape(float w,float d,float roof,float belt,float anchor,int id,float length)
    {
        this.w=w;this.d=d;this.roof=roof;this.id=id;this.length=length;
        zBelt=belt;zBase=anchor;
        nx=2*(int)Round((w+length)*1.018f/h)+1;
        nz=2*(int)Round((d+length)*1.012f/h)+1;
        int n=nx*nz;
        p=new Vector3[n];old=new Vector3[n];height=new float[n];
        chain=new int[n];
        var rng=new Random(id*1237);
        // Pulled slightly askew, with some surplus in the reinforced edges.
        for(int j=0;j<nz;j++)for(int i=0;i<nx;i++){
            int a=j*nx+i;
            float x=(i-(nx-1)*.5f)*h,z=(j-(nz-1)*.5f)*h;
            float x1=x*.973f+z*(id==23?.014f:-.018f)+(id==23?-.023f:.029f);
            float z1=z*.974f-x*(id==23?.014f:-.018f)+(id==23?.041f:-.027f);
            float slump=Max(0,Max(Abs(x1)-w,Abs(z1)-d));
            float seed=.0243f*Sin(18.47f*x1+13.11f*z1+id)+.0198f*Cos(15.11f*z1-9.17f*x1+2*id);
            float r=.002f*rng.NextSingle()+.006f*Sin(x*61.37f+1.844f*Sin(z*23.11f));
            var pos=new Vector3(x1,roof+.137f-.283f*slump+seed+r,z1);
            p[a]=pos;old[a]=pos;
            float x2=Abs(x),z2=Abs(z);
            // Wrinkled inner boards and battens give support to the membrane,
            // leaving an open span between the two rails of the lid.
            float lump=.02f*Sin(z*5.7f+x*.612f+id)+.035f*Cos(x*2.7f-z*2.36f+id*.43f);
            float crown=.027f*S(w*.983f,.34f,x2);
            float feather=S(.02f,.23f,Abs(z2-zBelt));
            float hill=.011f+feather*(.021f+.008f*Sin(z*6.4f+id)+crown+lump);
            float rail=.012f*S(w-.231f,w-.04f,x2)+.028f*S(d-.115f,d-.021f,z2);
            height[a]=roof+Max(-.011f,hill+rail-.021f);

            void Link(int dx,int dz,float k){
                if(i+dx>=nx||i+dx<0||j+dz>=nz)return;
                float r=h*Sqrt(dx*dx+dz*dz);
                bool reinforced=i<2||j<2||i>nx-3||j>nz-3;
                float slack=reinforced?.99f:1f;
                threads.Add(new(a,a+dz*nx+dx,r*slack,.5f*k));
            }
            Link(1,0,.974f);Link(0,1,.974f);
            Link(1,1,.523f);Link(-1,1,.523f);
            Link(2,0,.196f);Link(0,2,.196f);
            Link(3,0,.048f);Link(0,3,.048f);
        }
    }

    void Constraints(float tighten)
    {
        float a=w-.002f,b=d-.003f;
        for(int k=0;k<p.Length;k++){
            var v=p[k];int sx=Sign(v.X),sz=Sign(v.Z);
            float x=Abs(v.X),z=Abs(v.Z),y=v.Y;
            if(x<a&&z<b){
                float pinch=S(.04f,.213f,Abs(z-zBelt));
                float top=roof+.0045f+(Max(roof-.016f,height[k])-roof-.0045f)*pinch;
                float edge=Min(a-x,b-z);
                float y0=roof-.029f;
                top=y0+(top-y0)*S(-.014f,.037f,edge);
                float gap=top-y;
                if(gap>0){
                    float cx=a-x,cz=b-z;
                    if(cx<gap&&cx<=cz)x=a;
                    else if(cz<gap)z=b;
                    else y=top;
                }
            }
            float belt=S(.103f,.047f,Abs(z-zBelt));
            if(belt>0&&y>roof-.085f){
                float edge=S(w-.032f,w+.022f,x);
                float limit=roof+.005f-.032f*edge;
                y=Min(y,y+(limit-y)*belt*tighten);
            }
            // Two moving clamps along the four almost vertical spans.
            float drop=Math.Clamp((roof-y-.026f)/(roof-.085f),0,1);
            float band=zBelt+(zBase-zBelt)*drop;
            float arm=S(.118f,.054f,Abs(z-band))*tighten;
            float wall=w+.019f+(1.262f-w-.025f)*drop;
            if(y<roof-.019f&&x>wall)x+=arm*(wall-x);
            // The ring lanyards draw the two edges of the sheet towards
            // the runners under the crate. Broad pads share the force
            // between the eyelet and the second row of the folded hem.
            int ix=k%nx,iz=k/nx;
            if((iz<6||iz>=nz-6)&&tighten>0){
                int dx=Math.Abs(Math.Min(ix,nx-1-ix)-(int)Round(2+.30f*(nx-5)));
                int dz=Math.Abs(Math.Min(iz,nz-1-iz)-2);
                float load=tighten*.013f*S(5,.65f,Sqrt(dx*dx+dz*dz));
                x+=(.377f-x)*load;
                y-=load*.0421f;
                z-=load*.0417f;
                z=Max(z,b);
            }
            x+=tighten*Min(0,1.214f-x);
            z+=tighten*Min(0,1.532f-z);
            p[k]=new Vector3(x*sx,y,z*sz);
        }
    }

    const float cell=.048f;
    const int stride=112,deck=stride*stride;
    readonly int[] hash=new int[deck*69];
    int Cell(Vector3 v)=>(int)(v.X/cell+56)+(int)(v.Z/cell+56)*stride+(int)(v.Y/cell+19)*deck;

    // A thick hem cannot flip through the layer doubled underneath it.
    void Self()
    {
        const float gap=h*.719f;
        int count=p.Length;
        for(int a=0;a<count;a++){
            var v=p[a];int bucket=Cell(v);
            for(int i=bucket-deck;i<=bucket+deck;i+=deck)
            for(int j=i-stride;j<=i+stride;j+=stride)
            for(int k=j-1;k<=j+1;k++){
                for(int b=hash[k]-1;b>=0;b=chain[b]){
                    if(a-b==1||a-b==nx||a-b==nx+1||a-b==nx-1)continue;
                    var diff=p[b]-v;
                    float r2=diff.LengthSquared();
                    if(r2>=gap*gap||r2<.00000001f)continue;
                    var delta=.439f*(1-gap/Sqrt(r2))*diff;
                    v+=delta;p[b]-=delta;
                }
            }
            chain[a]=hash[bucket]-1;
            hash[bucket]=a+1;
            p[a]=v;
        }
        Array.Clear(hash);
    }

    public void Run()
    {
        var links=threads.ToArray();
        for(int step=0;step<342;step++){
            float tension=S(62,171,step);
            float push=S(100,136,step)*(1-S(136,189,step));
            float drag=.988f-.066f*S(129,249,step)-.132f*S(279,332,step);
            float phase=(id+step)*.0371f;
            float gravity=.00126f-.001138f*S(186,325,step);
            for(int i=0;i<p.Length;i++){
                var a=p[i];
                float wind=push*.00065f*Sin(a.Z*6.86f+a.X*4.12f+phase);
                var velocity=(a-old[i])*drag;
                if(a.Y>roof-.016f&&a.Y<Max(roof+.013f,height[i]+.007f)&&Abs(a.X)<w&&Abs(a.Z)<d){
                    velocity*=.717f;
                    if(step>=52&&Abs(a.Z)<d-.15f&&Abs(a.X)<w-.27f){
                        float rev=.0016f*S(45,133,step);
                        float dz=(i/nx-(nz-1)*.5f)*h*.996f+(id==23?.057f:-.036f);
                        velocity.Z+=rev*(dz-a.Z);
                    }
                }
                old[i]=a;
                p[i]=a+velocity+new Vector3(wind,-gravity,wind*.691f);
            }
            int passes=step>216?8:6;
            for(int pass=0;pass<passes;pass++){
                bool forwards=(pass&1)==0;
                for(int i=0;i<links.Length;i++){
                    var t=links[forwards?i:links.Length-1-i];
                    var diff=p[t.B]-p[t.A];
                    var delta=diff*((1-t.R/Max(.0001f,diff.Length()))*t.K);
                    p[t.A]+=delta;
                    p[t.B]-=delta;
                }
                if(step>=37&&(pass==1||pass==passes-1))Self();
                Constraints(tension);
            }
        }
        // Small compressible protective roll where the strap turns
        // through a right angle. The strap is 5.8 mm thick.
        for(int k=0;k<p.Length;k++){
            var v=p[k];int sx=Sign(v.X);
            float pressure=S(.124f,.032f,Abs(Abs(v.Z)-zBelt));
            if(pressure>0&&v.Y>roof-.134f){
                float shoulder=w-.012f,centre=roof-.026f;
                float px=Abs(v.X),py=v.Y;
                float padding=px<shoulder?roof+.0052f:
                    centre+Sqrt(Max(0,.031f*.031f-(px-shoulder)*(px-shoulder)));
                if(py>centre-.018f&&px<shoulder+.024f)py+=(padding-py)*pressure;
                else if(px>shoulder-.014f&&py<centre+.018f){
                    float wall=shoulder+Sqrt(.031f*.031f-Pow(Max(0,py-centre),2));
                    px+=(wall-px)*pressure*S(roof-.134f,centre,py);
                }
                p[k]=new Vector3(px*sx,py,v.Z);
            }
        }
        Bake();
    }
}
