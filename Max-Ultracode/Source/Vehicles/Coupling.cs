using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.VehicleArt;
namespace Kammweg;

public sealed partial class Rig
{
    ShaderMaterial coiled;
    void Umbilical(Body kind)
    {
        if(coiled==null){
            coiled=mats.Custom("coiled","coiled");
            coiled.SetShaderParameter(Word.Of("dust"),mats.Tex("noise.png"));
        }
        var model=new Model();
        var casing=model["coiled"];
        // The vertex stream contains the two factory fittings, travel along the
        // flexible hose and section angle. The GPU follows both suspended bodies.
        const int steps=212,ring=9;
        for(int j=0;j<3;j++){
            uint tone=j==0?0xc52c24u:j==1?0xe8a429u:0x282828u;
            var a=LinePort(j,false,kind);
            var b=LinePort(j,true,kind);
            for(int i=0;i<=steps;i++){
                for(int k=0;k<ring;k++){
                    float angle=Tau*k/ring;
                    var n=V(Cos(angle),Sin(angle),0);
                    var id=casing.Vert(a,n,new((float)i/steps,angle),tone,new(b.Y,b.Z));
                    if(i==0)continue;
                    int other=k==0?id+ring-1:id-1;
                    casing.Grid(other-ring,id-ring,id,other);
                }
            }
        }
        var flex=model.Put(Bulkhead,mats,"AirLines",default,Outside);
        flex.CustomAabb=new Aabb(V(-2.324f,.47f,.48f),V(4.648f,2.48f,3.8f));
    }
    void FollowTractor()
    {
        var relative=Bulkhead.GlobalTransform.AffineInverse()*LoadNode.GlobalTransform;
        coiled.SetShaderParameter(Word.Of("load_to_cab"),relative);
    }
}
