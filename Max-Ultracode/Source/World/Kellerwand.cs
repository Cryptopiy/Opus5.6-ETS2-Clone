using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;

namespace Kammweg;

public sealed partial class Streaming
{
    static void RegisterStone(Materials mats)
    {
        mats.Custom("catchnet","catchnet");
        var stream=mats.Custom("drain","drain");
        stream.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        stream.SetShaderParameter("wrack",mats.Tex("wrack.png"));
        stream.SetShaderParameter("gravel",mats.Tex("gravel.jpg"));
        var fall=mats.Custom("trickle","trickle");
        fall.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        var cement=mats.Custom("catchpit","catchpit",true);
        cement.SetShaderParameter("form",mats.Tex("form.jpg"));
        cement.SetShaderParameter("cement",mats.Tex("slab_nr.png"));
        cement.SetShaderParameter("gravel",mats.Tex("gravel.jpg"));
        cement.SetShaderParameter("scale_tex",mats.Tex("limescale.png"));
        cement.SetShaderParameter("stone",mats.Tex("lichen.jpg"));
        cement.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        foreach(bool root in new[]{true,false}){
            var surface=mats.Custom(root?"rootstem":"cushion","mossfall",true);
            surface.SetShaderParameter("cambium",root);
            surface.SetShaderParameter("flecks",mats.Tex(root?"rhytidome.png":"bryum.png"));
            surface.SetShaderParameter("forest",mats.Tex(root?"pine.jpg":"woods.jpg"));
            surface.SetShaderParameter("rough",mats.Tex(root?"pine_nr.png":"gravel_nr.png"));
            surface.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        }
        ShaderMaterial sh=mats.Custom("schist","schist");
        sh.SetShaderParameter("bryum",mats.Tex("bryum.png"));
        sh.SetShaderParameter("jetty",mats.Tex("pegmatite.png"));
        sh.SetShaderParameter("trail",mats.Tex("wrack.png"));
        sh.SetShaderParameter("slab",mats.Tex("drystone.png"));
        sh.SetShaderParameter("bedding",mats.Tex("bedding.png"));
        sh.SetShaderParameter("micro",mats.Tex("quartz.jpg"));
        sh.SetShaderParameter("crags",mats.Tex("strata.png"));
        sh.SetShaderParameter("flake",mats.Tex("granite.jpg"));
        sh.SetShaderParameter("mat",mats.Tex("lichen.jpg"));
        sh.SetShaderParameter("worn",mats.Tex("meadow.jpg"));
        sh.SetShaderParameter("hedge",mats.Tex("woods.jpg"));
        sh.SetShaderParameter("bump",mats.Tex("quartz_nr.png"));
        sh.SetShaderParameter("relief",mats.Tex("rk_strata_nr.png"));
        sh.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
    }

    static float Burs(float s,int side)
    {
        // The road cuts through several bedding planes. Each bluff wraps back
        // down into the existing soil instead of terminating with vertical ends.
        if(side>0)return Max(Max(Band(s,260,338,59),Band(s,726,808,82)),Max(Band(s,902,1095,108),
            Max(Band(s,1187,1364,68),Max(Band(s,1522,1566,53),Band(s,2760,2930,118)))));
        return Max(Band(s,3430,3672,122),Max(Band(s,4898,5160,78),Band(s,5834,6034,123)));
    }
    void Uplift(Piece p)
    {
        int start=p.First,last=p.First+Block;
        foreach(var tube in Route.Tunnels){
            if(tube.B+2<=start||tube.A-2>=last)continue;
            int first=Math.Max(start,tube.A+8),end=Math.Min(last,tube.B-8);
            if(end>first)Carve(p,first,end,0);
        }
        if(start>6500)return;
        for(int side=-1;side<=1;side+=2){
            bool active=false;
            for(int s=start;s<=last;s+=10)if(Burs(s,side)>.004f){active=true;break;}
            if(active)Carve(p,start,last,side);
        }
    }

    // The sward follows the soil, which lies buried under a bluff. The shelves and the back of the
    // bluff get grass of their own, thin on a steep edge and closed on the flat.
    void Shelves(Piece p,Surface face,int n,int count,int density,int first,int side,float[] strength)
    {
        var r=new Dice(551903+first*17+side);
        float length=(count-1)/(float)density;
        for(int level=0;level<2;level++){
            float step=level==0?1.16f:2.72f,last=level==0?31:72;
            for(float along=.6f;along<length-.6f;along+=step)for(float d=2.9f;d<last;d+=step){
                float u=along+r.Range(-.42f,.42f)*step,x=d+r.Range(-.42f,.42f)*step;
                float pick=r.Next(),spin=r.Next()*Tau,size=r.Range(.90f,1.14f),vary=r.Next();
                // The columns of the sheet stand at 2.34 + .212 j + .00691 j² metres from the kerb.
                int i=(int)Round(u*density),j=(int)Round((Sqrt(.212f*.212f+4*.00691f*Max(0,x-2.34f))-.212f)/(2*.00691f));
                if(i<1||i>=count-1||j<1||j>=n-1)continue;
                int k=i*n+j;
                var up=face.Normals[k];var at=face.Points[k];
                if(strength[k]<.10f||up.Y<.58f||at.Y<3)continue;
                float rich=face.Tints[k].R;
                if(pick>S(.56f,.80f,up.Y)*(.38f+.62f*S(.22f,.58f,rich)))continue;
                var field=Botany.TurfState(at.X,at.Z);
                int kind=field.X>.60f?1:field.Z>.68f?5:field.Z<.27f?1:0;
                var shape=new Basis(new Quaternion(Y,up))*RY(spin)*Basis.FromScale(V(size,size*r.Range(.60f,.98f),size));
                var tint=new Color(.5f+(vary-.5f)*.12f+.05f*(1-rich)+TurfClimate(first+u),1,.95f);
                p.Group.Place((level==0?Botany.Sod:Botany.Flur)[kind],new Transform3D(shape,at-up*.03f),tint);
            }
        }
    }
    void Carve(Piece p,int first,int end,int side)
    {
        bool tunnel=side==0;
        bool ocean=first>8000;
        int n=tunnel?139:88;
        int density=tunnel?1:2;
        int count=(end-first)*density+1;
        var shade=new float[n*count];
        var strength=new float[n*count];
        var random=new Dice(232901+17*p.First+side*2371291);
        var rift=new Dice(412477+93*p.First+side*317);
        Model sheet=new();var g=sheet["schist"];
        for(int i=0;i<count;i++){
            float s=first+(float)i/density;
            var q=route.Sample(s);
            float bore=tunnel?Route.Depth(Route.Tunnels,s):0;
            var l=Plot(p,s,0,-1).Position;
            var r=Plot(p,s,0,1).Position;
            for(int j=0;j<n;j++){
                float x=tunnel?(j-n/2)*.82f:side*(q.Half+2.34f+j*.212f+.00691f*j*j);
                int dir=x<0?-1:1;
                float d=Abs(x)-q.Half;
                Vector3 bed;
                if(d<0){
                    float u=.5f+.5f*x/q.Half;
                    bed=l.Lerp(r,u);
                    bed.Y+=3.1f*Sin(PI*u)*(.68f+.38f*Fbm(bed,12)+.44f*(Fbm(bed,3)-.47f));
                }else bed=Plot(p,s,d,dir).Position;
                float chi=.37f*x+.168f*s;
                float broad=Fbm(bed,41);
                float y=bed.Y+3.46f*(broad-.51f);
                float dip=y-.584f*x+s*.38f;
                float skew=Fbm(chi*.271f,dip*.14f);
                float scallop=Noise(chi*.17f+.47f*skew,dip*.26f);
                float line=S(.49f,.31f,Abs(scallop-.5f));
                float cracks=S(.112f,.012f,Abs(Noise(s*.081f+x*.036f,y*.085f+x*.031f)-.54f));
                float sector=Noise(s*.033f+x*.029f,dip*.135f);
                float fine=Fbm(bed,5.8f);
                float bands=Min(3.43f,2.4f*sector+.96f*line+.54f*fine);
                float mask;
                float shell;
                float biome;
                if(tunnel){
                    float spine=1-S(21,62,Abs(x)+16*skew);
                    mask=S(8,16,bore)*spine;
                    float nose=S(120,54,bore);
                    float plane=Noise(chi*.084f,dip*.055f+.43f*broad);
                    float cut=S(.33f,.71f,plane);
                    shell=1.44f+6.6f*broad+1.48f*bands-2.96f*cracks+4.62f*cut;
                    mask*=.61f+.39f*cut;
                    shell*=.38f+.88f*nose;
                    biome=Sat(.44f+.57f*broad+.45f*(fine-.5f)-nose*.32f);
                }else{
                    float height=S(2.4f,9.52f+11*broad,d);
                    float prominence=Burs(s,side);
                    float strike=Fbm(s*.017f+x*.019f,dip*.023f);
                    float lip=5.1f+strike*5.79f;
                    float breakoff=S(64,24,d);
                    float block=Noise(s*.0294f+x*.005f,dip*.021f);
                    float cut=Noise(s*.011f-x*.0072f,dip*.089f);
                    float ledge=Noise((s-.41f*x)*.118f,y*.061f);
                    float splay=.61f*block+.39f*strike;
                    mask=prominence*S(2.6f,lip,d)*breakoff*Sat(.14f+.91f*S(.28f,.61f,splay));
                    shell=(2.84f+11.6f*broad+1.81f*bands-2.43f*cracks+2.85f*S(.35f,.72f,cut))*(.4f+.62f*height);
                    shell+=1.34f*S(.41f,.59f,ledge)-1.48f;
                    float layers=(shell+bed.Y-.39f*x-.18f*s)/2.6f;
                    float fract=Wrap(layers,1);
                    shell+=.31f*(S(.34f,.69f,fract)-fract);
                    biome=Sat(.28f+.47f*skew+.37f*(broad-.38f)+.21f*S(7,29,d));
                }
                float wrinkled=mask*((fine-.53f)*.96f+Sin(dip*3.86f)*.16f);
                var pos=bed+Y*(shell*mask-1.11f*(1-mask)+wrinkled);
                pos+=q.R*(.67f*(skew-.5f)+.63f*(line-.5f))*mask;
                pos+=q.F*(.66f*(fine-.5f)+.38f*cracks)*mask;
                float fissure=.61f*(bands-1.6f)-1.5f*cracks+.92f*(sector-.5f);
                if(!tunnel){
                    pos-=q.R*(.86f*side*mask*fissure);
                    pos=OutcropPos(q,pos,side,mask,d);
                }
                else pos+=q.F*(mask*fissure*2.7f*(s<2200||s>5100&&s<5400||s>9600&&s<10010?-1:1)*S(94,35,bore));
                int k=g.Vert(pos,Y,new(pos.X,pos.Z),new Color(biome,.9f,ocean?1:0,1));
                shade[k]=.62f+.27f*S(1.13f,3.35f,bands)+.19f*fine-.29f*cracks;
                strength[k]=mask;
                if(i*j>0)g.Grid(k-n-1,k-n,k,k-1,side<0);
            }
        }
        g.SmoothNormals();
        for(int i=1;i<count-1;i++)for(int j=1;j<n-1;j++){
            int k=i*n+j;
            float depth=strength[k];
            var pt=g.Points[k];var normal=g.Normals[k];var col=g.Tints[k];
            float groove=(g.Points[k+n].Y+g.Points[k-n].Y+g.Points[k+1].Y+g.Points[k-1].Y)*.25f-pt.Y;
            col.G=Math.Clamp(shade[k]-.48f*groove,.28f,1);
            g.Tints[k]=col;
            if(!tunnel&&depth>.033f){
                var section=route.Sample(first+(float)i/density);
                SplitFace(p,section,pt,normal,section.R.Dot(pt-section.O)*side-section.Half,side,S(.11f,.79f,depth),ref rift);
            }
            if(depth<.24f||normal.Y<.235f||pt.Y<7)continue;
            float growth=Sat(col.R*.49f+.94f*(normal.Y-.27f));
            float nearMouth=S(115,44,Route.Depth(Route.Tunnels,first+(float)i/density));
            if(random.Coin((tunnel?.0205f:.0062f)*growth*(1-.59f*nearMouth))){
                float h=random.Range(tunnel?5.84f:4.57f,19.21f)*(.862f+.32f*col.R);
                Specimen(p.Group,random.Coin(.83f)?random.Pick(4):6,pt-Y*.65f,h,h*random.Range(.84f,1.31f),
                    random.Range(-PI,PI),Blend(0x9ca986,0xd4e1b8,random.Next()));
            }else if(random.Coin((tunnel?.083f:.041f)*growth)){
                var h=tunnel?random.Range(.93f,2.8f):random.Range(.51f,1.58f);
                var pose=RY(Tau*random.Next())*Basis.FromScale(V(h*1.14f,h,h*1.09f));
                if(tunnel)p.Group.Place(random.Coin()?"briar":"hedge",pt-Y*.19f,pose,Blend(0x6d855d,0xc0c693,random.Next()));
                else{
                    string bush=Botany.Brake[random.Pick(Botany.Brake.Length)];
                    p.Group.Place(bush,pt-Y*.147f,pose*Basis.FromScale(V(.66f,.52f,.59f)),Blend(0x96a788,0xd4e5ac,random.Next()));
                }
            }
        }
        if(!tunnel){Restraint(p,g,n,first,end,side);Shelves(p,g,n,count,density,first,side,strength);}
        p.Built.Add(sheet,Vector3.Zero);


    }
}
