using Godot;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

public sealed partial class Rig
{
    // Project the loss of indirect light onto the surface beneath the convoy.
    // A translucent quad at nominal ride height can darken the actual tyres when
    // viewed from the kerb, most noticeably on the far side of the wheel.
    void GroundFrame(Dynamics drive,TruckSpec t)
    {
        static Vector4 Axis(Transform3D pose,float z=0)
        {
            Vector3 p=pose*(Z*z);
            var axis=new Vector2(pose.Basis.Z.X,pose.Basis.Z.Z).Normalized();
            return new Vector4(p.X,p.Z,axis.X,axis.Y);
        }
        RenderingServer.GlobalShaderParameterSet(Word.Of("km_tractor"),Axis(TractorNode.GlobalTransform));
        RenderingServer.GlobalShaderParameterSet(Word.Of("km_semi"),Axis(LoadNode.GlobalTransform,Catalog.PivotRear[(int)Trim.Trailer]));
        RenderingServer.GlobalShaderParameterSet(Word.Of("km_axle"),new Vector4(t.Base-drive.FrameCrush*.25f,
            t.Tandem?.67f:0,TractorNode.GlobalPosition.Y,LoadNode.GlobalPosition.Y));
    }
    // The cab pushes the air into the verge, the trailer drags it along.
    void Slipstream(Dynamics drive,TruckSpec t)
    {
        var pose=TractorNode.GlobalTransform;
        var nose=pose*(-Z*(t.Base+t.Tip));var ahead=-pose.Basis.Z*(drive.Speed/3.6f);
        RenderingServer.GlobalShaderParameterSet("km_gale",new Vector4(nose.X,nose.Z,ahead.X,ahead.Z));
    }
    Texture2D penumbra,contact;
    static Texture2D ShapeFoot(bool axle)
    {
        const int n=128;
        var raw=new byte[n*n*4];
        for(int i=0;i<n;i++)for(int j=0;j<n;j++){
            float s=Abs((i+.5f)*2/n-1),t=Abs((j+.5f)*2/n-1);
            float light=axle?S(.995f,.24f,s)*S(1,.17f,t):
                S(.998f,.513f,s)*S(.997f,.683f,t);
            float hot=S(.693f,.31f,s)*S(.54f,.216f,t);
            int k=(i+j*n)*4;
            raw[k]=raw[k+1]=6;raw[k+2]=8;
            raw[k+3]=(byte)(255*Sat(axle?.412f*light+.587f*hot:light));
        }
        using var img=Image.CreateFromData(n,n,false,Image.Format.Rgba8,raw);
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }
    void Footprint(Node3D owner,WheelSet wheels,float z,float length,float shade)
    {
        penumbra??=ShapeFoot(false);contact??=ShapeFoot(true);
        Decal Patch(Vector3 p,float w,float l,float strength,Texture2D texture){
            var decal=new Decal{Name="Penumbra",CullMask=1|128|1024,Position=p,
                Size=V(w,1.08f,l),TextureAlbedo=texture,Modulate=new Color(1,1,1,strength),
                NormalFade=.503f,LowerFade=.97f,UpperFade=1.006f,
                DistanceFadeEnabled=true,DistanceFadeBegin=87,DistanceFadeLength=27};
            owner.AddChild(decal);return decal;
        }
        Patch(Z*z,3.55f,length+.528f,shade,penumbra);
        foreach(var wheel in wheels.All){
            Vector3 p=wheel.Position;p.Y=0;
            bool pair=wheel.Type==Axle.Power;
            if(pair)p.X-=wheel.Side*.164f;
            wheel.Shade=Patch(p,pair?1.325f:.936f,1.065f,.967f,contact);
        }
    }
}
