using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    // A standard height forty-foot dry freight box. The locking pins and
    // outriggers remain on the underframe if the box shifts under impact.
    const float BoxBase=1.365f,BoxRise=2.591f,BoxTop=BoxBase+BoxRise,BoxWidth=1.219f;
    const uint BoxFrame=0xe28628,BoxSeam=0xedec28,BoxPost=0xd4b223,BoxLip=0xf8fa2a;
    static void BoxFreight(Model under,Model m,float tail)
    {
        float rear=tail-.119f,front=rear-12.192f,mid=(front+rear)*.5f,y=BoxBase+BoxRise*.5f;
        const float span=12.192f-.319f;
        Surface steel=m["containersteel"];
        for(int d=-1;d<=1;d+=2){
            float edge=d==1?rear:front;
            float a=edge-d*.089f;
            for(int i=-1;i<=1;i+=2){
                float x=(BoxWidth-.081f)*i;
                var column=V(x,y,a);
                steel.Round(column,V(.145f,2.369f,.17f),.012f,BoxPost,3);
                steel.Round(column+X*(i*.071f),V(.013f,2.354f,.027f),.004f,BoxSeam,2);
                for(int j=-1;j<=1;j+=2){
                    var corner=V(x,j>0?BoxTop-.059f:BoxBase+.059f,a);
                    CastSocket(m,corner,i,j,d);
                    steel.Round(corner-Y*(j*.06f),V(.153f,.013f,.173f),.005f,BoxSeam,2);
                }
                Twistlock(under,V(x,BoxBase,a),i,d);
            }
            steel.Round(V(0,BoxTop-.062f,a),V(2.127f,.112f,.146f),.009f,BoxFrame,3);
            steel.Round(V(0,BoxBase+.067f,a),V(2.127f,.124f,.144f),.012f,BoxFrame,3);
            for(int k=-1;k<=1;k+=2){
                float t=k<0?BoxBase+.067f:BoxTop-.062f;
                for(int v=-1;v<=1;v+=2){
                    var ridge=V(0,t+v*.046f,a+.077f*d);
                    steel.Round(ridge,V(2.128f,.014f,.02f),.005f,BoxLip,2);
                }
            }
        }
        steel.Box(V(0,BoxBase+.081f,mid),V(2.286f,.076f,11.938f),0xb47129);
        steel.Round(V(0,BoxTop-.047f,mid),V(2.344f,.034f,11.952f),.007f,0xe0448e,2);
        // Longitudinal channels with proud flanges and an open return.
        for(int i=-1;i<=1;i+=2){
            Vector3 n=X*i;
            steel.Round(V(i*1.173f,BoxTop-.046f,mid),V(.079f,.084f,span),.011f,BoxFrame,3);
            steel.Round(V(i*1.169f,BoxBase+.074f,mid),V(.043f,.131f,span),.004f,BoxFrame,2);
            for(int k=-1;k<=1;k+=2){
                var lip=V(i*1.18f,BoxBase+.073f+.061f*k,mid);
                steel.Round(lip,V(.074f,.017f,span),.004f,k<0?BoxSeam:BoxLip,2);
                steel.Round(V(i*1.206f,BoxTop-.047f+k*.033f,mid),V(.018f,.012f,span),.004f,BoxSeam,2);
                float e=(k<0?front:rear)-k*.212f;
                steel.Round(V(1.185f*i,y,e),V(.046f,2.397f,.093f),.006f,BoxFrame,2);
                for(int j=-1;j<=1;j+=2)
                    steel.Round(V(1.207f*i,y,e+.041f*j),V(.009f,2.39f,.014f),.004f,BoxSeam,2);
            }
            var begin=V(i*1.203f,BoxBase+.124f,front+.245f);
            Corrugate(steel,begin,Z,n,11.702f,2.391f,42,.038f,i,true);
            for(int k=-1;k<=1;k+=2){
                int cell=k<0?2:40;
                float z=begin.Z+cell*11.702f/42;
                SideVent(m,V(1.203f*i,k<0?BoxTop-.361f:BoxBase+.341f,z),i);
            }
            // Lashing recesses on the lower rail.
            for(int h=0;h<4;h++){
                float s=front+.733f+h*3.59f;
                var p=V(i*1.192f,BoxBase+.069f,s);
                steel.Round(p,V(.016f,.103f,.158f),.006f,BoxSeam,2);
                m["enclosure"].Disk(p+n*.01f,n,.039f,0x141618,17);
                steel.Torus(p+n*.013f,n,.034f,.005f,BoxLip,16,5);
                for(int k=-1;k<=1;k+=2)Rivet(m,p+n*.009f+Z*(.062f*k),n,.007f,0x676863);
            }
        }
        Corrugate(steel,V(-1.106f,BoxBase+.115f,front+.013f),X,-Z,2.212f,2.369f,9,.044f,7,false);
        for(int i=0;i<38;i++){
            float z=Lerp(front+.344f,rear-.349f,i/37f);
            var tool=new Die(V(0,BoxTop-.031f,z),X,Z,Y);
            var rim=Die.Rectangle(-1.108f,-.101f,1.108f,.101f);
            tool.Roll(steel,rim,0xf2a48f,[(0,-.002f,.067f),(.014f,.003f,.06f),(.029f,.018f,.047f),(.04f,.02f,.042f)],4);
            tool.Fill(steel,rim,.04f,.02f,.041f,0xf3508f,4);
        }
        DryDoors(m,rear);
        if(m.Parts.Remove("brushed",out var moving))m.Parts.Add("exposed",moving);
        if(m.Parts.Remove("tow_iron",out var fixedIron))
            m["exposed"].Append(fixedIron,Transform3D.Identity,Colors.White);
    }

    static void Corrugate(Surface f,Vector3 start,Vector3 u,Vector3 outwards,
        float length,float height,int folds,float depth,int seed,bool side)
    {
        float pitch=length/folds;
        ReadOnlySpan<(float along,float back,float rust)> bend=[
            (0,0,.15f),(.152f,0,.26f),(.17f,.046f,.76f),(.292f,.929f,.27f),
            (.317f,1,.169f),(.683f,1,.162f),(.708f,.929f,.32f),(.83f,.046f,.87f),
            (.848f,0,.217f),(1,0,.15f)];
        const int steps=11;
        for(int i=0;i<folds;i++){
            for(int k=0;k<bend.Length;k++){
                var (along,back,rust)=bend[k];
                float z=(i+along)*pitch;
                float light=.931f+.042f*Sin(z*4.55f+seed)+.024f*Sin(z*12.69f)-.048f*back;
                float ang=0;
                if(k>0&&k+1<bend.Length){
                    float slope0=Atan2((back-bend[k-1].back)*depth,(along-bend[k-1].along)*pitch);
                    float slope1=Atan2((bend[k+1].back-back)*depth,(bend[k+1].along-along)*pitch);
                    ang=(slope0+slope1)*.5f;
                }
                var e=outwards*Cos(ang)+u*Sin(ang);
                var a=start+u*z-outwards*(back*depth);
                float q=side?.021f:.011f;
                for(int j=0;j<=steps;j++){
                    float y=height*j/steps;
                    float warp=S(0,.35f,y)*S(height,height-.244f,y)*S(0,.18f,z)*S(length,length-.24f,z);
                    float dent=D(z,y)*q*warp;
                    float dz=(D(z+.012f,y)-D(z-.012f,y))*q*warp/.024f;
                    float dy=(D(z,y+.012f)-D(z,y-.012f))*q*warp/.024f;
                    float flow=Min(1,rust+Max(S(.334f,0,y),S(height-.398f,height,y))*.4f);
                    var rgb=new Color(light,flow,side?1:.378f);
                    int t=f.Vert(a+Y*y-outwards*dent,(e+u*dz+Y*dy).Normalized(),new Vector2(z,y),rgb);
                    if(k>0&&j>0)f.SmartGrid(t-steps-2,t-1,t,t-steps-1);
                }
            }
        }
        float D(float z,float v){
            float notch=Sin(z*17.53f-seed)*.171f+Sin(z*7.274f)*.164f;
            float row=v-.361f-notch;
            float impact=Sin(z*3.56f+seed)-.448f;
            float roll=Sin(z*11.5f-v*1.677f)*Cos(v*5.49f-.824f*z);
            return .071f*roll+.107f+Max(0,impact)*1.76f*Exp(-row*row*18)+
                .691f*Exp(-Pow((z%4-2.861f)*1.757f,2)-Pow((v-1.397f+notch)*3.625f,2));
        }
    }

    static void SideVent(Model m,Vector3 p,int i)
    {
        Vector3 n=X*i,u=-Z*i;
        var iron=m["tow_iron"];
        iron.Round(p+n*.009f,V(.024f,.159f,.186f),.01f,0x57534a,3);
        for(int j=-3;j<=3;j++){
            for(int k=-1;k<=1;k++){
                var a=p+n*.024f+u*(k*.044f)+Y*(j*.016f);
                m["enclosure"].Round(a,V(.009f,.01f,.041f),.004f,0x171816,2);
                m["brushed"].Round(a+n*.004f+Y*.006f,V(.009f,.004f,.041f),.0014f,0x77746b,1);
            }
        }
        for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2)
            Rivet(m,p+n*.023f+u*(j*.078f)+Y*(k*.063f),n,.006f);
    }
}
