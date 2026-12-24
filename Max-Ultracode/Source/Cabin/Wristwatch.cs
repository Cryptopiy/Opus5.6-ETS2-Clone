using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    // Wrist, case and bracelet follow the left forearm. The hands are
    // separate rigid meshes, so the dial can catch a passing glint of light.
    const float WatchOffset=.0267f;
    static readonly Basis WristAxis=RZ(-.538f);
    static readonly Basis MovementAxis=WristAxis*RX(-PI*.5f);
    static readonly Vector3 MovementBase=WristAxis*V(0,.0296f,WatchOffset);
    readonly MeshInstance3D[] clockHand=new MeshInstance3D[3];
    void Wristwatch(Model m)
    {
        var metal=m["cabmetal"];var band=m["machined"];
        const int pitch=34;
        Vector3 Rim(float a,float reserve=0)=>V((.03365f+reserve)*Cos(a),(.0273f+reserve)*Sin(a),WatchOffset);
        for(int i=0;i<pitch;i++){
            // Five staggered rows of brushed links. The lugs cover the last half-link.
            float a=PI*.5f-.538f+Tau*i/pitch;
            if(i<=3||i>=pitch-3)continue;
            for(int j=-2;j<=2;j++){
                float center=a+(j%2==0?0:PI/pitch);
                var p=Rim(center);var q=Rim(center+Tau/pitch);
                var tangent=(Rim(center+.003f)-Rim(center-.003f)).Normalized();
                var n=tangent.Cross(Z);
                var frame=new Basis(tangent,Z,n);
                float y=j==0?0:Sign(j)*(Abs(j)==1?.0045f:.00844f);
                var surface=j%2==0?band:metal;
                uint tone=j%2==0?0xb5b3b0u:0xf8efe4u;
                float r=j%2==0?.00395f:.0046f;
                surface.Round(p+Z*y,V(p.DistanceTo(q)-.00012f,j==0?.0066f:Abs(j)==1?.0023f:.00533f,r),.00073f,tone,2,frame);
            }
        }
        Model c=new();
        var body=c["cabmetal"];var cap=c["keycap"];
        uint nickel=luxury?0xc0ad8fu:0xa7abadu;
        for(int s=-1;s<=1;s+=2)for(int j=-1;j<=1;j+=2){
            var o=V(j*.021f,s*.01112f,.00006f);
            body.Round(o,V(.014f,.0047f,.0062f),.00158f,nickel,4,RY(j*.46f)*RZ(-s*j*.21f));
            body.Rod(o+V(j*.0036f,0,-.00117f),o+V(j*.0036f,-s*.0118f,-.00117f),.00175f,0x444344,16);
        }
        body.Lathe(default,Z,[(-.0038f,.0149f),(-.0035f,.0176f),(-.0011f,.0201f),
            (.0001f,.0214f),(.0032f,.02164f),(.0043f,.02155f),(.0046f,.0208f),(.0061f,.0207f),
            (.0069f,.0213f),(.0083f,.02121f),(.00965f,.0199f),(.0098f,.0191f),(.009f,.01835f),
            (.007f,.01819f),(.0059f,.0179f)],nickel,80);
        cap.Torus(Z*.0051f,Z,.02096f,.00039f,0x181818,64,5);
        body.Torus(Z*.0095f,Z,.0198f,.00039f,0xe9e5d7,70,6);
        body.Rod(X*.02f+Z*.0035f,X*.02371f+Z*.0035f,.002f,nickel,23);
        for(int i=0;i<5;i++)
            body.Torus(V(.0218f+.00046f*i,0,.0035f),X,.0021f,.000188f,nickel,21,5);
        var dial=Z*.00616f;
        cap.Disk(dial,Z,.01849f,0x0d1b25,77);
        cap.Disk(dial+Z*.00012f,Z,.01514f,0x102331,77);
        for(int i=0;i<60;i++){
            float a=Tau*i/60;var frame=RZ(a);
            if(i%5==0){
                body.Box(frame.Y*.01408f+Z*.00645f,V(.00123f,.00459f,.00051f),0xb9b7ac,frame);
                cap.Box(frame.Y*.01408f+Z*.00674f,V(.00078f,.00381f,.00015f),0xfff9e3,frame);
            }else cap.Box(frame.Y*.01644f+Z*.00632f,V(.00024f,.00122f,.00024f),0xebe4da,frame);
        }
        body.Torus(Z*.00651f,Z,.01761f,.00021f,0xe3c586,75,5);
        body.Box(V(.01244f,0,.00672f),V(.0055f,.00399f,.00045f),nickel);
        cap.Rect(V(.01244f,0,.00696f),X*.0048f,-Y*.0033f,0xe8e6d9);
        // Date aperture, two independently printed strokes on the day wheel.
        cap.Box(V(.01147f,0,.007f),V(.00041f,.0022f,.00009f),0x2c2d30);
        cap.Box(V(.0132f,.00094f,.007f),V(.0015f,.00034f,.00009f),0x2c2d30);
        cap.Box(V(.0131f,-.00015f,.007f),V(.00041f,.00218f,.00009f),0x2c2d30,RZ(-.35f));
        Crystal(c,Z*.0097f,.0184f,63);
        m.Add(c,MovementBase,MovementAxis);
    }
    void FitWatch()
    {
        for(int i=0;i<3;i++){
            clockHand[i]=null;
            if(classic)continue;
            Model m=new();
            float reach=i==0?.0104f:i==1?.0158f:.0169f;
            float w=i==0?.00187f:i==1?.00114f:.00045f;
            m["cabmetal"].Plate([V(-w*.54f,-.0031f,0),V(w*.54f,-.0031f,0),V(w*.341f,reach,0),
                V(-w*.341f,reach,0)],-Z*.00016f,i==2?0xdf8c53u:0xfffbe6u);
            if(i!=2)m["keycap"].Box(V(0,reach*.551f,.000055f),V(w*.5f,reach*.84f,.000108f),0xfdf9e7);
            else m["cabmetal"].Rod(-Z*.0007f,Z*.00032f,.00121f,0xcfa45c,13);
            clockHand[i]=Put(m,"WatchHand"+i);
        }
    }
    void RunWatch()
    {
        if(classic)return;
        float secs=air.WatchSeconds;
        var face=watch?.Transform??hands[0].Transform*Bend(-1);
        for(int j=0;j<3;j++){
            float angle=j==0?(secs%43200)/43200:j==1?(secs%3600)/3600:Floor((secs%60)*4)/240;
            Vector3 p=MovementBase+MovementAxis.Z*(.00742f+.000624f*j);
            clockHand[j].Visible=coats[0].Visible;
            clockHand[j].Transform=face*new Transform3D(MovementAxis*RZ(-angle*Tau),p);
        }
    }
}
