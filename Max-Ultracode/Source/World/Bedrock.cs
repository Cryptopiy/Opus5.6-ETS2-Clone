using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

public sealed partial class Streaming
{
    // A continuous surface on the headland above Ravnvik tunnel. Relief is a stack
    // of dipping seams, jointed along a second family of roughly vertical cuts.
    void Bedrock(Piece p)
    {
        const int W=201,H=191;
        float[] occlusion=new float[W*H];
        Model sheet=new();
        var g=sheet["earth"];
        var dice=new Dice(p.First*569+2398211);
        for(int i=0;i<W;i++){
            float s=p.First+i;
            for(int j=0;j<H;j++){
                float d=9+j*.97f+j*j*.00243f;
                var origin=Plot(p,s,d,1).Position;
                float high=origin.Y;
                float ledge=S(9,24,d)*S(275,219,d)*Band(s,9740,10320,77);
                float low=Fbm(origin,56);
                float strata=high+.291f*s+.171f*d+5.33f*(low-.49f);
                float a=Fbm(s*.021f+.0096f*d,strata*.156f);
                float b=Fbm(s*.037f-.017f*high+.03f*d,strata*.045f);
                float fine=Fbm(origin,8.67f);
                float band=1-Abs(Noise(s*.029f,strata*.118f)*2-1);
                float crack=S(.52f,.13f,Abs(Noise(.064f*s+.039f*d,.013f*high)*2-1));
                float plane=S(.24f,.68f,b*.63f+a*.47f);
                float step=Sat(band*.92f+.22f*plane);
                float c=.47f*b+.28f*fine+.25f*low;
                float depth=.78f+5.87f*plane+2.6f*step-2.41f*crack+1.24f*(fine-.49f);
                depth+=12.55f*(low-.32f);
                depth=Max(.34f,depth)*ledge-(1-ledge)*.55f;
                float lift=Min(1,S(8.43f,36,d))*S(-18,-1,high);
                var pos=origin+Y*(depth*lift-.47f*(1-lift));
                float cover=S(.12f,.72f,.41f*low+.61f*fine+.27f*crack);
                int k=g.Vert(pos,Y,new(pos.X,pos.Z),new Color(cover,.22f,.96f,0),new(85,36800));
                occlusion[k]=.62f+.37f*c-.31f*crack;
                if(i*j>0)g.Grid(k-H-1,k-H,k,k-1);
            }
        }
        g.SmoothNormals();
        for(int i=1;i<W-1;i++)for(int j=1;j<H-1;j++){
            int k=i*H+j;
            var at=g.Points[k];var n=g.Normals[k];
            if(at.Y< -4)continue;
            float cup=(g.Points[k-1].Y+g.Points[k+1].Y+g.Points[k-H].Y+g.Points[k+H].Y)*.25f-at.Y;
            var col=g.Tints[k];
            float ao=clamp(occlusion[k]-.42f*cup,.31f,1);
            g.Tints[k]=new Color(col.R,ao,col.B,0);
            if(at.Y<1.38f||j<10||j>177||!dice.Coin(.045f))continue;
            float vigor=S(.27f,.77f,col.R*.72f+.24f*Fbm(at,27)+.14f*(n.Y-.5f));
            var pos=at-Y*.44f;
            if(dice.Coin(.09f*vigor)&&n.Y>.44f&&at.Y<78){
                float scale=dice.Range(.57f,1.34f);
                p.Group.Place(Botany.Salt[dice.Pick(4)],pos,RY(.74f+dice.Range(-.57f,.44f))*Basis.FromScale(Vector3.One*scale),0xadb29e);
            }else if(n.Y>.43f&&dice.Coin(vigor*.91f)){
                float h=dice.Range(3.21f,13.61f)*(.58f+.49f*vigor);
                Specimen(p.Group,dice.Coin(.86f)?dice.Pick(4):6,pos-Y*.28f,h,h*1.25f,dice.Range(-PI,PI),
                    Blend(0x9cad98,0xf5ffe0,dice.Next()),j>81);
            }
        }
        p.Built.Add(sheet,Vector3.Zero);
        static float clamp(float x,float a,float b)=>Max(a,Min(b,x));
    }
}
