using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

/// <summary>Working yard beside the brick bakery at 25,640 m: a cobbled path under the gable,
/// a herb bed and trained vines, a half-timbered cart shed, and the paling that keeps the meadow out.
/// Local axes of the house: +X towards the approaching driver, +Z towards the road.</summary>
public sealed partial class Streaming
{
    void Backhof(Piece p,float s,int side,Transform3D pose,Town.Design plan)
    {
        var inv=pose.AffineInverse();
        float wall=plan.Breadth*.5f+.02f;
        Model lot=new(),near=new();
        Dice r=new(256611);
        Vector3 G(float x,float z,float up=0)
            =>V(x,(inv*OnSlope(p,pose*V(x,0,z),s-side*x)).Y+up,z);
        void Put(string key,float x,float z,float yaw=0,float k=1,uint tint=White,float up=0,float high=1)
            =>p.Group.Place(key,pose*G(x,z,up),pose.Basis*RY(yaw)*Basis.FromScale(V(k,k*high,k)),tint);

        // Metres inside the laid stones, negative on the grass. The edge wanders by half a stone.
        float Laid(float x,float z)
        {
            float edge=(Noise(x*1.31f+11,z*1.31f+4)-.5f)*.74f+(Noise(x*3.7f,z*3.7f+9)-.5f)*.22f;
            float centre=wall+2.13f+.19f*Sin(z*.81f);
            float path=Min(1.05f-Abs(x-centre),Min(3.05f-z,z+9.6f));
            float yard=Min(Min(x-(wall+.62f),21.2f-x),Min(-5.35f-z,z+11.25f));
            return Max(path,yard)+edge;
        }
        void Carpet(Surface ground,float grow,float lift,float tile,uint inner,uint rim)
        {
            const float step=.385f;
            const int nx=40,nz=41;
            var index=new int[(nx+1)*(nz+1)];
            var inside=new float[index.Length];
            for(int j=0;j<=nz;j++)for(int i=0;i<=nx;i++){
                float x=wall+.08f+i*step,z=3.5f-j*step;
                float a=Laid(x,z)+grow;
                int k=j*(nx+1)+i;
                inside[k]=a;
                float sunk=Lerp(-.052f,lift,S(-.17f,.21f,a));
                float worn=(Noise(x*2.3f,z*2.3f)-.5f)*.021f;
                var here=G(x,z);
                var normal=V(G(x-.3f,z).Y-G(x+.3f,z).Y,.6f,G(x,z-.3f).Y-G(x,z+.3f).Y).Normalized();
                float patina=Noise(x*.77f+3,z*.77f);
                index[k]=ground.Vert(here+Y*(sunk+worn),normal,new(x/tile+.07f*Sin(z),z/tile),
                    Blend(Blend(rim,inner,S(-.05f,.62f,a)),0x9ea084,.38f*S(.55f,.8f,patina)));
            }
            for(int j=0;j<nz;j++)for(int i=0;i<nx;i++){
                int k=j*(nx+1)+i;
                if(Max(Max(inside[k],inside[k+1]),Max(inside[k+nx+1],inside[k+nx+2]))<-.16f)continue;
                ground.SmartGrid(index[k],index[k+1],index[k+nx+2],index[k+nx+1]);
            }
        }
        Carpet(lot["gravel"],.39f,.012f,1.9f,0xa79c82,0x7d7d56);
        Carpet(lot["stones"],0,.044f,1.83f,0xfff3dc,0xa7a786);

        // Tussocks come up through the edge of the stones and along the foot of every wall.
        for(int n=0;n<430;n++){
            float x=r.Range(wall+.1f,22.6f),z=r.Range(-12.4f,3.5f);
            float a=Laid(x,z);
            bool joint=a>.12f&&r.Coin(.10f);
            if(!joint&&(a>.09f||a<-1.35f))continue;
            if(x<wall+1.1f&&z<-6.95f&&z>-8.7f)continue;
            float size=joint?r.Range(.11f,.19f):r.Range(.22f,.52f)*(1+.25f*a);
            Put(r.Coin(.7f)?Botany.Grass[r.Pick(5)]:r.Coin(.6f)?"tuftG":"daisy",x,z,r.Next()*Tau,size,
                Blend(0xc3c78f,0xeeeccb,r.Next()),joint?.012f:-.02f,r.Range(.72f,1.24f));
        }

        // Bed under the gable: lavender, marguerites and tall hollyhocks at the corner.
        for(float z=-.32f;z>-6.6f;z-=.335f){
            bool seat=z<-3.72f&&z>-5.63f;
            float x=wall+(seat?.23f:.39f);
            int kind=(int)(Hash((int)(z*97)+4)*5);
            Put(kind switch{0 or 3=>"lavender",1=>"daisy",2=>"rose",_=>"boxwood"},x+r.Range(-.07f,.12f),z,r.Next()*Tau,
                seat?.31f:r.Range(.52f,.83f),0xf1f3dc,.03f,kind==4?.56f:r.Range(.77f,1.1f));
        }
        for(int k=0;k<5;k++)
            Put("rose",wall+.33f+.09f*(k%2),.16f-.31f*k,k*1.31f,.47f,Blend(0xffe1e4,0xfff5ec,Hash(k+77)),.05f,3.35f+.55f*Hash(k*7+1));
        var curb=near["form"];
        for(float z=.62f;z>-6.6f;z-=.415f)
            curb.Round(G(wall+.86f+.03f*Sin(z*5),z,.055f),V(.13f,.19f,.385f),.036f,Blend(0xc7baa2,0x9c937f,Hash((int)(z*51))),1,RY(.07f*Sin(z*9)),.7f);

        Espalier(near,wall,-.63f,.72f,4.6f,3101);
        Espalier(near,wall,-3.11f,.98f,5.35f,3102);
        Espalier(near,wall,-6.13f,.83f,4.75f,3103);

        // Seat under the middle window, clay pots on both sides of the steps.
        p.Group.Place("bank",pose*G(wall+.61f,-4.67f,.02f),pose.Basis*RY(PI*.5f),0xe8dcc8);
        foreach(var (x,z,k,flower) in new (float,float,float,int)[]{
            (.52f,-6.72f,1.24f,3),(.93f,-6.55f,.93f,5),(.63f,-6.38f,.78f,0),(.55f,-9.02f,1.32f,2),(.97f,-8.94f,.9f,3),(1.24f,-6.77f,.71f,1),
            (5.47f,-9.9f,1.17f,0),(5.95f,-10.02f,.96f,3)}){
            Put("pot",wall+x,z,k*3,k,0xfff4ea,.035f);
            Put(Town.Flowers[flower],wall+x,z,k*5,.59f*k,White,.31f*k,r.Range(.84f,1.2f));
        }
        Cask(near,G(wall+.48f,-9.98f),.33f,.93f,0x8f9ea4,true);
        Cask(near,G(13.35f,-9.86f),.31f,.86f,0x82929a,false);
        Pail(near,G(wall+1.21f,-9.62f),.17f,.31f);
        Trough(lot,near,p,pose,G(11.6f,-5.78f,.02f),.11f);

        // The cart shed closes the yard towards the orchard.
        var hall=G(16.05f,-10.72f);
        float level=Max(G(12.2f,-11).Y,Max(G(20,-11).Y,G(16,-13).Y))+.055f;
        var placed=new Transform3D(RY(-.045f),hall with {Y=level});
        Model shell=new(),joinery=new();
        Town.CartShed(shell,joinery);
        lot.Add(shell,placed);near.Add(joinery,placed);
        void Inside(string key,Vector3 at,float yaw,uint tint=White)
            =>p.Group.Place(key,pose*placed*at,pose.Basis*placed.Basis*RY(yaw),tint);
        Inside("timber",V(-3.05f,.06f,-3.35f),0,0xf1dfc5);
        Inside("timber",V(-.92f,.06f,-3.41f),.02f,0xe2cfb6);
        Inside("timber",V(-4.02f,.06f,-1.71f),PI*.5f,0xead6bb);
        Inside("handcart",V(-1.35f,.03f,1.74f),.93f,0xaab4b6);
        Inside("pot",V(4.05f,.02f,.41f),.4f,0xfff1e6);
        lot["contact_foot"].Rect(placed*V(0,.05f,-1.9f),X*17.5f,Z*10.3f,White,Y);
        lot["contact_foot"].Rect(V(wall+.45f,G(wall+.45f,-4.6f).Y+.085f,-4.6f),X*3.1f,Z*13.4f,White,Y);

        // Chestnut paling. The gate stands ajar on a leaning stone post.
        void Paling(float x0,float z0,float x1,float z1,int seed)
        {
            var pale=near["spalt"];var rail=near["spalt"];
            float run=new Vector2(x1-x0,z1-z0).Length();
            var dir=V(x1-x0,0,z1-z0)/run;
            var face=RY(Atan2(-dir.Z,dir.X));
            int n=(int)(run/.137f);
            for(int j=0;j<=n;j++){
                float t=(j+.5f)/(n+1);
                float q=Hash(seed+j*17);
                if(q<.035f)continue;
                float h=.93f+.13f*Hash(seed+j*5)+.05f*Sin(t*run*.6f);
                var a=G(x0+dir.X*run*t,z0+dir.Z*run*t,-.03f);
                var lean=face*RZ((Hash(seed+j*3)-.5f)*.13f)*RX((Hash(seed+j*11)-.5f)*.07f);
                uint tone=Blend(0xb3a899,0xeee0c9,q);
                pale.Box(a+lean.Y*(h*.5f),V(.083f,h,.021f),tone,lean,.48f);
                pale.Rod(a+lean.Y*h,a+lean.Y*(h+.062f),.056f,tone,4,true,.007f,.7f);
            }
            int bays=Math.Max(1,(int)Round(run/2.35f));
            Vector3 old=default;
            for(int j=0;j<=bays;j++){
                float t=(float)j/bays;
                var foot=G(x0+dir.X*run*t,z0+dir.Z*run*t);
                near["spalt"].Rod(foot-Y*.3f+face.Z*-.055f,foot+Y*(1.12f+.09f*Hash(seed+j))+face.Z*-.055f,.064f,0xd9ccb6,8,true,.057f,.48f);
                if(j>0)foreach(float y in new[]{.29f,.78f})Stave(rail,old+Y*y+face.Z*-.026f,foot+Y*y+face.Z*-.026f,.031f,.072f,seed+j*3+(int)(y*9));
                old=foot;
            }
            for(float t=.2f;t<run;t+=r.Range(.27f,.71f)){
                float x=x0+dir.X*t,z=z0+dir.Z*t;
                Put(r.Coin(.55f)?Botany.Grass[r.Pick(5)]:r.Coin()?"daisy":"tuftG",x+r.Range(-.2f,.2f),z+r.Range(-.22f,.22f),r.Next()*Tau,r.Range(.33f,.76f),
                    Blend(0xbfc389,0xf0edcf,r.Next()),-.02f,r.Range(.8f,1.45f));
            }
        }
        Paling(10.35f,2.05f,21.9f,1.42f,90);
        Paling(21.9f,1.42f,22.35f,-9.1f,400);
        var stone=lot["keuper"];
        foreach(var (x,z,h) in new (float,float,float)[]{(8.35f,2.21f,1.23f),(10.22f,2.09f,1.19f)}){
            var lean=RZ(x>9?-.033f:.027f);
            stone.Box(G(x,z,h*.5f-.12f),V(.31f,h+.24f,.29f),0xe1d5bf,lean,1.7f);
            lot["form"].Round(G(x,z,h+.03f)+X*(x>9?.041f:-.033f),V(.37f,.085f,.35f),.026f,0xb3aa95,1,lean,.9f);
        }
        var hinge=G(8.52f,2.2f,.05f);
        var swing=RY(-.86f);
        for(int j=0;j<11;j++){
            float h=.9f+.11f*Sin(j*.31f+.02f);
            var a=hinge+swing.X*(.07f+j*.146f);
            near["spalt"].Box(a+Y*h*.5f,V(.089f,h,.02f),Blend(0xb3a899,0xe8dac2,Hash(j*7)),swing*RZ((Hash(j)-.5f)*.05f),.8f);
            near["spalt"].Rod(a+Y*h,a+Y*(h+.06f),.059f,0xb9ac94,4,true,.007f,.8f);
        }
        Stave(near["spalt"],hinge+Y*.23f-swing.Z*.024f,hinge+Y*.23f+swing.X*1.57f-swing.Z*.024f,.033f,.079f,31);
        Stave(near["spalt"],hinge+Y*.72f-swing.Z*.024f,hinge+Y*.72f+swing.X*1.57f-swing.Z*.024f,.033f,.079f,33);
        Stave(near["spalt"],hinge+Y*.24f-swing.Z*.026f,hinge+Y*.71f+swing.X*1.55f-swing.Z*.026f,.029f,.07f,35);
        foreach(float y in new[]{.23f,.72f})near["iron"].Box(hinge+Y*y+swing.X*.16f+swing.Z*.016f,V(.36f,.036f,.009f),0x4a3a2d,swing);

        // Old fruit trees behind the shed and by the paling.
        foreach(var (x,z,h,kind) in new (float,float,float,int)[]{(23.4f,-7.2f,6.7f,5),(12.1f,-18.3f,8.4f,4),(20.9f,-19.6f,7.3f,5)})
            Specimen(p.Group,kind,pose*G(x,z),h,h*.93f,x*2.1f,0xe9ecc8);

        Season(near,0);
        p.Built.Add(lot,pose);p.Near.Add(near,pose);
    }
    // The weathered timber shader reads open sky from UV2. Parts near the soil stay darker.
    static void Season(Model m,float ground)
    {
        if(!m.Parts.TryGetValue("spalt",out var wood))return;
        for(int i=0;i<wood.Count;i++)if(wood.Data[i]==Vector2.Zero)
            wood.Data[i]=new(.52f+.48f*S(ground-.05f,ground+.62f,wood.Points[i].Y),0);
    }

    // Lath trellis on iron spacers with a vine trained through it. Leaf sprays come from the atlas
    // drawn for this wall, small and overlapping, so that the laths show between them.
    static void Espalier(Model m,float wall,float z,float width,float height,int seed)
    {
        var wood=m["spalt"];var iron=m["iron"];var stem=m["bark"];var leaf=m["spalier"];
        Dice r=new(seed);
        float face=wall+.092f;
        int posts=width>.8f?4:3;
        for(int j=0;j<posts;j++){
            float at=z+width*((float)j/(posts-1)-.5f);
            wood.Box(V(face,.31f+height*.5f,at),V(.022f,height,.036f),Blend(0xbbafa4,0xeedbc0,r.Next()),RX(r.Range(-.006f,.006f)),.48f);
            iron.Rod(V(wall,1.1f,at),V(face,1.1f,at),.009f,0x4d4238,5);iron.Rod(V(wall,height-.6f,at),V(face,height-.6f,at),.009f,0x4d4238,5);
        }
        for(float y=.52f;y<height+.22f;y+=.436f)
{
            float reach=width*.5f+r.Range(.03f,.1f),tip=r.Range(-.014f,.014f);
            Stave(wood,V(face+.021f,y-tip,z-reach),V(face+.021f,y+tip,z+reach),.02f,.031f,seed+(int)(y*100));
        }
        // Two leaders wind up through the laths.
        for(int k=0;k<2;k++){
            var line=new Vector3[22];
            float phase=r.Next()*Tau;
            for(int j=0;j<22;j++){
                float t=j/21f;
                line[j]=V(face+.034f+.027f*Sin(j*1.3f+phase),.03f+t*(height+.12f)*(k==0?1:.79f),
                    z+(k*.36f-.18f)*width+width*.31f*Sin(t*5.7f+phase)*Sat(t*3));
            }
            for(int j=1;j<22;j++)stem.Rod(line[j-1],line[j],Lerp(.033f,.009f,(j-1)/21f),0xa79277,7,false,Lerp(.033f,.009f,j/21f),.31f);
            int sprays=(int)(height*(k==0?19:13));
            for(int j=0;j<sprays;j++){
                float t=Pow(r.Next(),.8f);
                int at=Math.Min(20,(int)(t*21));
                var root=line[at].Lerp(line[at+1],r.Next());
                float size=r.Range(.27f,.49f)*(1.08f-.27f*t);
                float spread=width*.47f*(.55f+.6f*Sin(t*PI));
                root+=V(r.Range(-.005f,.085f),r.Range(-.09f,.12f),r.Range(-1,1)*spread);
                float roll=r.Range(-1.05f,1.05f);
                var outward=(X+Y*r.Range(-.05f,.55f)+Z*r.Range(-.62f,.62f)).Normalized();
                var up=(Y*Cos(roll)+Z*Sin(roll)+X*r.Range(.02f,.33f)).Normalized();
                var across=up.Cross(outward).Normalized();outward=across.Cross(up);
                int cell=r.Coin(.55f)?3:r.Pick(3);
                float u0=cell%2*.5f+.012f,v0=cell/2*.5f+.012f;
                uint tint=r.Coin(.08f)?Blend(0xe3bd74,0xd9a35c,r.Next()):Blend(0xc0c993,0xf6f5d4,r.Next());
                for(int y=0;y<=2;y++)for(int x=0;x<=2;x++){
                    float a=x*.5f-.5f,b=y*.5f;
                    float bow=.17f*(1-4*a*a)-.21f*b*b;
                    var at3=root+across*(a*size)+up*(b*size)+outward*(bow*size);
                    var normal=(outward+across*(a*.9f)+Y*.28f).Normalized();
                    int ix=leaf.Vert(at3,normal,new(u0+(a+.5f)*.476f,v0+(1-b)*.476f),tint,new(.24f+.3f*b,b));
                    if(x*y>0)leaf.SmartGrid(ix-4,ix-3,ix,ix-1);
                }
            }
        }
    }
    static void Cask(Model m,Vector3 foot,float radius,float height,uint wood,bool full)
    {
        var oak=m["oak"];var hoop=m["steel"];
        const int staves=18;
        float Bulge(float t)=>radius*(1+.17f*Sin(t*PI));
        for(int j=0;j<staves;j++){
            float a=Tau*j/staves,b=Tau*(j+.93f)/staves;
            uint tone=Tint(wood,.86f+.31f*Hash(j*19));
            for(int k=0;k<6;k++){
                float t0=k/6f,t1=(k+1)/6f;
                Vector3 P(float ang,float t)=>foot+Heading(ang)*Bulge(t)+Y*(t*height);
                oak.Quad(P(a,t0),P(b,t0),P(b,t1),P(a,t1),tone,Heading((a+b)*.5f),.09f,.17f,new(Hash(j)*.8f,t0));
            }
        }
        foreach(float t in new[]{.05f,.23f,.77f,.95f})
            hoop.Lathe(foot+Y*(t*height-.019f),Y,[(0,Bulge(t)+.0045f),(.038f,Bulge(t)+.0055f)],0x5b5048,28);
        if(full)m["window"].Disk(foot+Y*(height*.93f),Y,radius*.97f,0x2b2f2a,24);
        else m["oak"].Disk(foot+Y*(height*.96f),Y,radius*.98f,Tint(wood,.8f),24);
    }
    static void Pail(Model m,Vector3 foot,float radius,float height)
    {
        m["galva"].Lathe(foot,Y,[(.004f,radius*.02f),(.006f,radius*.72f),(.022f,radius*.76f),(height*.96f,radius),(height,radius*1.05f),(height*.985f,radius*.95f),(.06f,radius*.74f)],0xa9afae,22);
        Vector3[] bow=new Vector3[13];
        for(int j=0;j<13;j++)bow[j]=foot+Y*(height*.94f)+V(Cos(PI*j/12)*radius*1.03f,-Sin(PI*j/12)*.045f,Sin(PI*j/12)*radius*.97f);
        m["steel"].Tube(bow,.0045f,0x7d7f7b,6);
    }
    // Dressed stone trough, planted with lavender now that the horses have gone.
    static void Trough(Model lot,Model near,Piece p,Transform3D pose,Vector3 foot,float yaw)
    {
        var b=RY(yaw);var stone=lot["form"];
        const float w=1.92f,d=.71f,h=.52f,rim=.115f;
        for(int k=-1;k<=1;k+=2){
            stone.Round(foot+b*V(0,h*.5f,k*(d-rim)*.5f),V(w,h,rim),.028f,0xfdf3df,2,b,1.21f);
            stone.Round(foot+b*V(k*(w-rim)*.5f,h*.5f,0),V(rim,h,d),.028f,0xf4e8d2,2,b,1.21f);
            lot["form"].Box(foot+b*V(k*.62f,-.03f,0),V(.29f,.15f,d*.93f),0xa79d89,b,.8f);
        }
        near["plain"].Rect(foot+Y*(h*.86f),b.X*(w-rim*1.7f),b.Z*(d-rim*1.7f),0x4b3c2d,Y);
        for(int j=0;j<9;j++){
            float x=(j-4)*.194f;
            p.Group.Place(j%4==2?"daisy":"lavender",pose*(foot+b*V(x,h*.82f,.06f*Sin(j*2.1f))),pose.Basis*RY(j*1.7f)*Basis.FromScale(V(.52f,.55f+.13f*Hash(j),.52f)),0xf4f2e4);
        }
    }
}
