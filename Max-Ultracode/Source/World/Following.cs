using Godot;
using static Kammweg.M;
using static System.MathF;
namespace Kammweg;

public sealed partial class Runoff
{
    // At most the three nearest sets of headlamps can shine onto rear sheeting.
    // Positions are world space so the returns work in the wing mirrors as well.
    readonly Vector4[] eyes=new Vector4[3],headings=new Vector4[3];
    static readonly StringName PairCount="returning",Pupils="following",Axes="headings";
    readonly Materials library;
    ShaderMaterial[] tape;
    int countGlints=-1;
    void Following(Motorcade traffic,Dynamics driver)
    {
        if(driver==null)return;
        tape??=[library.ShaderMat("boards"),library.ShaderMat("curtain"),library.ShaderMat("prism")];
        int n=0;
        var tail=driver.TrailerPose;
        var center=tail*V(0,1.31f,Catalog.Tail[(int)driver.Build.Trailer]-1.322f);
        if(traffic!=null)foreach(var a in traffic.Near){
            if(a.Range>223)break;
            var t=a.Driver;
            if(!sky.AutoLights&&Route.Depth(Route.Tunnels,t.S)<-90)continue;
            var source=a.Pose*V(0,.698f,t.Size.Front-.168f);
            var axis=-a.Pose.Basis.Z;
            var d=center-source;
            float range=d.Length();
            float forward=d.Dot(axis);
            if(forward<.1f||range>173||forward<range*.72f)continue;
            float level=S(173,98,range)*(Fleet.Large(t.Kind)?1.07f:.882f)*S(.73f,.92f,forward/range);
            eyes[n]=new(source.X,source.Y,source.Z,level);
            headings[n]=new(axis.X,axis.Y,axis.Z,1);
            if(++n==eyes.Length)break;
        }
        foreach(var m in tape){
            if(countGlints!=n)m.SetShaderParameter(PairCount,n);
            if(n!=0){
                m.SetShaderParameter(Pupils,eyes);
                m.SetShaderParameter(Axes,headings);
            }
        }
        countGlints=n;
    }
}
