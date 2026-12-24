using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Landscape;
namespace Kammweg;

/// <summary>Station-space ambient occlusion, sampled once at load for the stationary
/// installations on the apron. The distance function has a narrow base contact core
/// and a broad shoulder for the solid angle of the skystop above it.</summary>
public sealed class ApronShadow
{
    const int Across=1024, Along=12800, Slot=4;
    readonly byte[] shade=new byte[Across*Along];
    public void Pad(float x,float s,float width,float depth,float height,float weight=1,float turn=0)
    {
        float a=width*.5f,b=depth*.5f;
        float reach=Min(11f,Max(.68f,height*.73f));
        float dx=Abs(Cos(turn))*a+Abs(Sin(turn))*b+reach;
        float dz=Abs(Sin(turn))*a+Abs(Cos(turn))*b+reach;
        int x0=System.Math.Max(0,(int)((160+x-dx)*Slot)),x1=System.Math.Min(Across,(int)((160+x+dx)*Slot)+1);
        int y0=System.Math.Max(0,(int)((s-12600-dz)*Slot)),y1=System.Math.Min(Along,(int)((s-12600+dz)*Slot)+1);
        float cs=Cos(turn),sn=Sin(turn);
        for(int j=y0;j<y1;j++){
            float v=12600+(j+.5f)/Slot-s;
            int k=j*Across+x0;
            for(int i=x0;i<x1;i++,k++){
                var u=(i+.5f)/Slot-160-x;
                float right=Max(0,Abs(u*cs+v*sn)-a);
                float forward=Max(0,Abs(v*cs-u*sn)-b);
                float distance=Sqrt(right*right+forward*forward);
                if(distance>=reach)continue;
                float gap=1-distance/reach;
                float penumbra=.46f/(1+8.7f*distance*distance)+.58f*gap*gap;
                float pen=Sat(penumbra*weight);
                float previous=shade[k]*(1/255f);
                float value=Max(previous,pen)+Min(previous,pen)*(1-Max(previous,pen))*.61f;
                shade[k]=(byte)Min(255f,.5f+255*value);
            }
        }
    }
    public ImageTexture Bake()
    {
        using var img=Image.CreateFromData(Across,Along,false,Image.Format.R8,shade);
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }
}
public sealed partial class Streaming
{
    ApronShadow under;
    void LayOutPort()
    {
        under=new();
        for(int i=12600;i<15800;i+=Block){Perimeter(i);merchandise[i/Block-63]=new();}
        Shipping.MarkUnits(under);
        CourtPlan();
        foreach(var (a,count,bays,back,type) in Sheds){
            float w=bays*5.61f;
            float depth=type==1?77:58;
            float height=type==1?13.9f:type==3?8.03f:10.18f;
            under.Pad(-back-depth*.5f,a+count*w*.5f,depth,count*w,height,.73f);
            for(int j=0;j<count;j++)for(int k=0;k<bays;k++){
                float s=a+w*j+5.61f*(k+.5f);
                var door=State(a,j,k,count,bays,back);
                Delivery(s,back,door,k,j,a);
                if(door==Shift.Work||door==Shift.Stock){
                    var open=route.Sample(a);
                    var point=open.P(-back,4.14f,s-a);
                    Lights.Add(s,point-open.R*1.12f,0xffd49f,3.221f,8.59f,true);
                    Lights.Add(s,point+open.R*1.81f,0xffdfb8,2.26f,8.89f,true);
                    continue;
                }
                if(door==Shift.Ramp){under.Pad(-back+1.91f,s,3.83f,1.66f,1.37f,.87f);continue;}
                bool docked=door==Shift.Van;
                if(docked){
                    float len=back>=27&&j%2==1?16.2f:j%2==0?8.1f:5.48f;
                    under.Pad(-back+len*.5f+.54f,s,len,2.4f,3.23f,.69f);
                }else if(door==Shift.Trailer)
                    under.Pad(-back+7.61f,s,13,2.53f,3.56f,.76f);
                under.Pad(-back+.16f,s,.29f,3.28f,4.91f,.6f);
            }
        }
        foreach(var (s,d,angle) in HandlingSites)
            under.Pad(d,s,3.73f,7.79f,3.91f,.83f,angle);
        mats.ShaderMat("basin").SetShaderParameter("apron_ao",under.Bake());
        under=null;
    }
}
