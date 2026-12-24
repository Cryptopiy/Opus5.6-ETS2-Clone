using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Guard rails beside the block. They are part of the road, so the wreck does not touch their
/// meshes: the shaders of the rail and of its posts carry the vertices out and down where a vehicle
/// stands on them. What is bent stays bent until the next run.</summary>
public sealed partial class ImpactSite
{
    const int Knots=32;
    readonly Vector4[] knots=new Vector4[Knots];bool folded;
    ShaderMaterial[] Rails=>[mats.ShaderMat("zincbend")];
    void Straighten()
    {
        if(!folded)return;
        folded=false;Array.Clear(knots);
        foreach(var m in Rails)m.SetShaderParameter("bend_lane",Vector4.Zero);
    }
    void Fold(Wreck w,Transform3D site)
    {
        float left=0,right=0;
        foreach(var wall in w.Walls)if(wall.Rail){float x=wall.Pose.Origin.X;if(x<0)left=x+.21f;else right=x-.21f;}
        bool more=false;
        void Lean(Vector3 p)
        {
            for(int side=0;side<2;side++){
                float over=side==0?left+.07f-p.X:p.X-right+.07f;
                if(over<=0||Abs(p.Z)>29||p.Y>1.6f)continue;
                float away=Min(over,1.15f),down=.60f*S(.22f,1f,over);
                int station=Route.Impact-(int)Round(p.Z);
                for(int k=-3;k<=3;k++){
                    int s=(station&~1)+2*k;float far=Abs(Route.Impact-s-p.Z),share=S(5.4f,.8f,far);
                    if(share<=0)continue;
                    ref var q=ref knots[(s>>1)&31];
                    float a=away*share,b=down*share;
                    if(side==0){if(a>q.X+.004f){q.X=a;more=true;}if(b>q.Y+.004f){q.Y=b;more=true;}}
                    else{if(a>q.Z+.004f){q.Z=a;more=true;}if(b>q.W+.004f){q.W=b;more=true;}}
                }
            }
        }
        void Body(Transform3D pose,float half,float z0,float z1)
        {
            for(int i=0;i<=14;i++)for(int s=-1;s<=1;s++)Lean(pose*V(s*half,.6f,Lerp(z0,z1,i/14f)));
        }
        Body(w.TractorPose,1.25f,w.Datum+Min(1.6f,w.Body.Face.Most),w.Truck.Rear);
        Body(w.TrailerPose,1.27f,-1.2f,Catalog.Tail[(int)w.Load]);
        if(!more)return;
        folded=true;
        var f=-site.Basis.Z;var way=new Vector2(f.X,f.Z).Normalized();
        foreach(var m in Rails){
            m.SetShaderParameter("knots",knots);
            m.SetShaderParameter("bend_site",new Vector4(site.Origin.X,site.Origin.Z,way.X,way.Y));
            m.SetShaderParameter("bend_lane",new Vector4(left,right,Route.Impact%64,1));
        }
    }
}
