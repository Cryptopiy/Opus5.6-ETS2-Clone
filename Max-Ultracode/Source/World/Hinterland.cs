using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.HighCoast;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public sealed partial class Shipping
{
    // Low wooded moraine at the head of the port. Survey grid in metres.
    static Vector2 Moraine(float u,float v)
    {
        float inland=Fbm(u/637,v/421);
        float grove=Fbm(u/191,v/223);
        float massif=Fbm(u/884,v/1091);
        float coast=87*Sin(v*.0052f)+318*(inland-.5f)+89*(grove-.51f);
        float behind=S(-4560,-5130,v)*S(-6340,-5590,v);
        float crest=S(7880+coast,8540+coast,u)*S(10340,9510,u)*S(-2350,-3290,v);
        float terrace=S(7600+coast,8250+coast,u)*S(-2770,-3490,v);
        float tree=Sat(.44f+.83f*(grove-.45f)+.76f*(massif-.45f)+.27f*Sin(.0093f*u-.0133f*v));
        float valley=S(6820,7340,u)*S(10500,9460,u)*S(-6610,-5730,v)*S(-2080,-3320,v);
        float relief=47+68*Sin(1.196f+.006f*u+.003f*v)+78*Sin(.0026f*u-.006f*v)+291*massif+125*(inland-.56f)+36*(grove-.5f);
        float bank=69+143*inland+61*(grove-.5f);
        float height=behind*(23+95*inland)+Max(35,relief)*.68f*crest+bank*.89f*terrace+25*Fbm(u/98,v/134);
        return new(valley*height-27,tree);
    }
    void Hinterland()
    {
        Dice random=new(38802956);
        for(int t=0;t<3;t++){
            Model ridge=new();
            var m=ridge["earth"];var leaf=ridge["coastal"];
            int n=48,h=164;
            for(int j=0;j<=h;j++)for(int i=0;i<=n;i++){
                float u=6780+(i+n*t)*26,v=-6620+28*j;
                var datum=Moraine(u,v);
                var p=Out(u,v,datum.X);
                int k=m.Vert(p,Y,new(p.X,p.Z),new Color(datum.Y,.48f,.65f,0),new(1870,16200));
                if(i*j==0)continue;
                m.Grid(k-n-2,k-1,k,k-n-1);
                var a=m.Points[k-1];var b=m.Points[k-n-1];var c=m.Points[k-n-2];
                for(int l=0;l<9;l++){
                    float fx=(l%3+random.Next())/3,fz=(l/3+random.Next())/3;
                    var q=fx+fz>1?p+(a-p)*(1-fx)+(b-p)*(1-fz):c+(b-c)*fx+(a-c)*fz;
                    if(q.Y<2.1f||!random.Coin(S(.3f,.62f,datum.Y)*.93f))continue;
                    q.Y-=2.34f;
                    var (left,right,centre,top)=TreeUV[random.Pick(4)];
                    float height=random.Range(12.5f,24.6f),size=height*random.Range(.56f,.71f);
                    uint color=Blend(0x77977e,0xe3e2be,random.Next());
                    float theta=random.Range(.28f,2.13f);
                    for(int e=0;e<2;e++){
                        var along=Heading(theta+e*PI*.5f);
                        var start=q-along*size*((centre-left)/(right-left));var end=start+along*size;
                        int index=leaf.Vert(start,Y,new(left/1774,.995f),color,new(0,-1));
                        leaf.Vert(end,Y,new(right/1774,.995f),color,new(0,1));
                        leaf.Vert(end+Y*height,Y,new(right/1774,(887-top)/887),color,new(1,1));
                        leaf.Vert(start+Y*height,Y,new(left/1774,(887-top)/887),color,new(1,-1));
                        leaf.Grid(index,index+1,index+2,index+3);
                    }
                }
            }
            m.SmoothNormals();
            ridge.Put(root.GetParent<Node3D>(),mats,"Eiderwald "+t,default,16).CastShadow=Shadow.Off;
        }
    }
}
