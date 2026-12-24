using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

/// <summary>Adult Simmental cows. The major muscle groups are lofted in sections,
/// with a separate pastern on each leg. UV2 stores coat and joint information.
/// All of the herd can share one geometry buffer while grazing independently.</summary>
public static partial class Cattle
{
    const uint Brown=0x9d542c, Ivory=0xe6d9c4, Pink=0xc18774, Carbon=0x332421;

    public static void Register(Materials mats,Instances items)
    {
        var hair=mats.Custom("piebald","fleckvieh");
        hair.SetShaderParameter(Word.Of("noise_tex"),mats.Tex("noise.png"));
        hair.SetShaderParameter(Word.Of("coat"),mats.Tex("winterhaar.png"));
        var detailed=Near(0);
        items.Add("fleck1",Near(1),441,extra:1.75f);
        items.Add("fleck2",Near(2),441,extra:1.75f);
        var grazing=Build(8,false);
        items.Add("fleck",detailed,360,extra:1.75f);
        items.Add("herd",grazing,1250,extra:1.75f);
    }

    // Cross sections of the body and the head. X follows the spine, Z is the
    // left/right axis. Each section gives the top and the bottom separately.
    static void Contour(Surface a,int count,ReadOnlySpan<(float x,float top,float bottom,float half)> slices,uint rgb)
    {
        int start=a.Count;
        for(int i=0;i<slices.Length;i++){
            var (x,h,l,w)=slices[i];
            float mid=(h+l)*.5f,y=(h-l)*.5f;
            for(int j=0;j<count;j++){
                float angle=j*Tau/count;
                float z=Sin(angle),u=Cos(angle);
                float rise=u*(1+.121f*(1-u*u));
                float width=w*z*(1+.124f*(1-z*z)+.045f*u);
                var p=V(x,mid+rise*y,width);
                a.Vert(p,V(0,u,z),new(i*.13f,j*.1f),rgb);
            }
            if(i==0)continue;
            for(int j=0;j<count;j++){
                int u=start+(i-1)*count+j,v=start+(i-1)*count+(j+1)%count;
                a.SmartGrid(u,v,v+count,u+count);
            }
        }
        // Terminal faces have a very small radius but are closed at both ends.
        int last=start+(slices.Length-1)*count;
        for(int i=2;i<count;i++){
            a.Tri(start,start+i,start+i-1);
            a.Tri(last,last+i-1,last+i);
        }
    }
    static void Muscle(Surface a,int count,ReadOnlySpan<(float y,float x,float z,float rx,float rz)> rings,uint rgb)
    {
        int start=a.Count;
        for(int i=0;i<rings.Length;i++){
            var (y,x,z,rx,rz)=rings[i];
            for(int j=0;j<count;j++){
                float u=Cos(j*Tau/count),v=Sin(j*Tau/count);
                a.Vert(V(x+u*rx,y,z+v*rz),V(u,0,v),new(i*.1f,j*.1f),rgb);
            }
            if(i==0)continue;
            for(int j=0;j<count;j++){
                int b=start+(i-1)*count+j,d=start+(i-1)*count+(j+1)%count;
                a.SmartGrid(b,d,d+count,b+count);
            }
        }
    }
    static void Leg(Surface a,int n,bool front,int side,bool close)
    {
        float s=side;
        float slide=(front?-.11f:.081f)*side;
        float step=(front?.489f:-.75f)+slide;
        if(front)Muscle(a,n,[
            (1.353f,.335f,.161f*s,.102f,.06f),
            (1.273f,.368f,.194f*s,.177f,.112f),
            (.991f,.454f,.212f*s,.222f,.132f),
            (.791f,.371f,.205f*s,.173f,.128f),
            (.699f,.348f,.195f*s,.153f,.117f),
            (.551f,step-slide*.48f,.204f*s,.083f,.076f),
            (.466f,step-slide*.35f,.192f*s,.072f,.058f),
            (.404f,step-slide*.25f,.19f*s,.061f,.063f),
            (.287f,step-.012f,.177f*s,.043f,.038f),
            (.175f,step-.033f,.185f*s,.053f,.048f),
            (.127f,step-.011f,.185f*s,.052f,.05f),
            (.087f,step+.009f,.185f*s,.049f,.052f)
        ],Brown);
        else Muscle(a,n,[
            (1.36f,-.707f,.172f*s,.132f,.092f),
            (1.217f,-.707f,.218f*s,.188f,.111f),
            (.978f,-.699f,.203f*s,.22f,.13f),
            (.829f,-.655f,.199f*s,.211f,.114f),
            (.707f,-.612f+slide*.22f,.185f*s,.152f,.111f),
            (.596f,-.72f+slide*.52f,.19f*s,.131f,.086f),
            (.471f,step-.048f,.195f*s,.089f,.068f),
            (.409f,step-.057f,.204f*s,.061f,.051f),
            (.29f,step-.031f,.191f*s,.042f,.041f),
            (.189f,step-.021f,.186f*s,.048f,.047f),
            (.131f,step-.006f,.186f*s,.055f,.054f),
            (.083f,step+.011f,.186f*s,.052f,.047f)
        ],Brown);
        int start=a.Count;
        var dark=0x564537u;
        if(close){
            for(int k=-1;k<=1;k+=2){
                var pos=V(step+.022f,.051f,.185f*s+.032f*k);
                var feet=RY(-k*.032f);
                a.Round(pos,V(.143f,.111f,.059f),.021f,dark,2,feet*RZ(-.225f));
                a.Ellipsoid(V(step-.077f,.129f,.186f*s+.024f*k),V(.019f,.027f,.013f),0x6a5544,7,5,RZ(-.61f));
            }
        }else a.Box(V(step+.02f,.045f,.185f*s),V(.132f,.093f,.107f),dark,RZ(-.064f));
        Label(a,start,0,0);
    }
    static void Label(Surface a,int begin,float weight,float zone)
    {
        for(int i=begin;i<a.Count;i++)a.Data[i]=new Vector2(weight,zone);
    }
    static Model Build(int n,bool close)
    {
        Model model=new();
        var a=model["piebald"];
        Contour(a,n,[
            (-.92f,1.211f,1.186f,.06f),
            (-.9f,1.326f,.917f,.184f),
            (-.864f,1.395f,.771f,.23f),
            (-.789f,1.431f,.72f,.28f),
            (-.655f,1.443f,.719f,.303f),
            (-.561f,1.427f,.673f,.327f),
            (-.451f,1.418f,.602f,.345f),
            (-.286f,1.41f,.556f,.388f),
            (-.063f,1.402f,.564f,.382f),
            (.137f,1.397f,.593f,.356f),
            (.263f,1.428f,.656f,.31f),
            (.38f,1.449f,.69f,.286f),
            (.485f,1.447f,.699f,.259f),
            (.564f,1.427f,.757f,.231f),
            (.643f,1.411f,.891f,.174f),
            (.692f,1.31f,.945f,.052f)
        ],Brown);
        Label(a,0,0,1);
        for(int side=-1;side<=1;side+=2){
            for(int i=0;i<2;i++){
                int from=a.Count;
                Leg(a,close?11:6,i==0,side,close);
                for(int v=from;v<a.Count;v++)if(a.Tints[v]==C(Brown))a.Data[v]=new(0,1);
            }
        }
        a.SmoothNormals();
        int tail=a.Count;
        Muscle(a,close?8:5,[
            (1.405f,-.787f,0,.065f,.038f),
            (1.401f,-.874f,0,.037f,.031f),
            (1.36f,-.936f,0,.029f,.029f),
            (1.211f,-.969f,0,.025f,.022f),
            (.73f,-.937f,0,.019f,.018f),
            (.547f,-.949f,0,.037f,.034f),
            (.438f,-.958f,0,.047f,.051f),
            (.379f,-.97f,0,.027f,.033f),
            (.318f,-.956f,0,.011f,.01f)
        ],Ivory);
        Label(a,tail,0,3);
        if(close){
            a.Ellipsoid(V(-.551f,.614f,0),V(.241f,.194f,.187f),0xc88f76,14,9);
            for(int side=-1;side<=1;side+=2)for(int j=0;j<2;j++)
                a.Rod(V(-.571f+j*.094f,.495f,.061f*side),V(-.579f+j*.107f,.374f,.079f*side),.023f,0xb47d63,8,true,.015f);
        }
        var neck=new Surface();
        Contour(neck,n,[
            (.15f,1.235f,1.045f,.034f),
            (.327f,1.372f,.889f,.185f),
            (.466f,1.445f,.768f,.234f),
            (.607f,1.424f,.759f,.213f),
            (.667f,1.435f,.758f,.205f),
            (.742f,1.465f,.842f,.198f),
            (.804f,1.49f,.93f,.169f),
            (.877f,1.527f,.994f,.157f),
            (.957f,1.59f,1.134f,.146f),
            (1.049f,1.615f,1.231f,.13f),
            (1.163f,1.55f,1.268f,.109f),
            (1.216f,1.5f,1.37f,.032f)
        ],Brown);
        neck.SmoothNormals();
        for(int v=0;v<neck.Count;v++){
            var p=neck.Points[v];
            neck.Data[v]=new(S(.406f,.955f,p.X),1);
        }
        a.Append(neck,Transform3D.Identity,Colors.White);
        var head=new Surface();
        Contour(head,n,[
            (1.031f,1.644f,1.497f,.05f),
            (1.103f,1.705f,1.261f,.115f),
            (1.205f,1.718f,1.194f,.157f),
            (1.314f,1.685f,1.149f,.155f),
            (1.43f,1.544f,1.108f,.117f),
            (1.536f,1.378f,1.108f,.115f),
            (1.589f,1.288f,1.133f,.112f),
            (1.627f,1.258f,1.148f,.074f)
        ],Ivory);
        head.SmoothNormals();
        Label(head,0,1,2);
        a.Append(head,Transform3D.Identity,Colors.White);
        int joint=a.Count;
        a.Ellipsoid(V(1.598f,1.215f,0),V(.091f,.091f,.128f),Pink,n,7,RZ(-.45f));
        a.Ellipsoid(V(1.569f,1.126f,0),V(.077f,.046f,.105f),0xc1937c,n,5,RZ(-.19f));
        if(close)a.Tube([V(1.503f,1.142f,.107f),V(1.59f,1.149f,.106f),V(1.642f,1.142f,.075f),V(1.657f,1.141f,0),
            V(1.642f,1.142f,-.075f),V(1.59f,1.149f,-.106f),V(1.503f,1.142f,-.107f)],.007f,Carbon,5);
        for(int side=-1;side<=1;side+=2){
            float d=side;
            a.Ellipsoid(V(1.333f,1.492f,.147f*d),V(.039f,.031f,.022f),0x735039,n,6);
            a.Ellipsoid(V(1.35f,1.491f,.159f*d),V(.024f,.018f,.018f),0x191310,n,6);
            a.Ellipsoid(V(1.658f,1.239f,.073f*d),V(.014f,.018f,.038f),0x53332d,n,5,RY(-.68f*d)*RZ(-.29f));
            var ear=V(1.063f,1.549f,.235f*d);
            var tilt=RY(.29f*d)*RX(-.16f*d)*RZ(.26f);
            a.Ellipsoid(ear,V(.061f,.081f,.163f),0x955734,n,6,tilt);
            if(!close)continue;
            a.Ellipsoid(V(1.365f,1.498f,.17f*d),V(.006f,.004f,.003f),0xe1e2d4,6,4);
            a.Ellipsoid(ear+V(.041f,0,-.013f*d),V(.024f,.062f,.129f),0xb47153,9,6,tilt);
            var tag=V(1.115f,1.487f,.3f*d);
            a.Round(tag,V(.012f,.075f,.061f),.005f,0xf4af1c,1,tilt);
            a.Rod(tag+V(-.014f,.026f,0),tag+V(.019f,.026f,0),.007f,0x563209,6);
            for(int k=-1;k<=1;k++)a.Box(tag+V(.007f,-.008f,.009f*k),V(.005f,.017f,.004f),0x733211,tilt);
            var horn=V(1.174f,1.65f,.083f*d);
            var b=V(1.165f,1.705f,.164f*d);
            var tip=V(1.178f,1.761f,.215f*d);
            a.Rod(horn,b,.039f,0xc0ad89,9,false,.029f);
            a.Rod(b,tip,.029f,0xc9b892,9,false,.018f);
            a.Rod(tip,V(1.207f,1.843f,.229f*d),.019f,0xaa906c,9,true,.003f);
        }
        Label(a,joint,1,0);
        if(close){
            // Collar follows the same skin weights as the neck.
            int from=a.Count;
            for(int k=0;k<32;k++){
                float da=Tau*k/32f,db=Tau*(k+1)/32f;
                Vector3 Point(float x,float t)=>V(x,1.226f+.084f*(x-.85f)+.306f*Cos(t),.189f*Sin(t));
                var normal=V(0,Cos(da),Sin(da));
                a.Quad(Point(.794f,da),Point(.89f,da),Point(.89f,db),Point(.794f,db),0x883624,normal);
            }
            for(int v=from;v<a.Count;v++)a.Data[v]=new(S(.406f,.955f,a.Points[v].X),0);
            from=a.Count;
            a.Torus(V(.842f,.914f,0),X,.042f,.009f,0xaf8143,10,5);
            a.Lathe(V(.842f,.864f,0),-Y,[(0,.03f),(.017f,.063f),(.077f,.068f),(.101f,.081f),(.108f,.078f),(.091f,.065f),(.028f,.049f)],0xca9139,12);
            a.Rod(V(.842f,.84f,0),V(.842f,.739f,0),.015f,0x835727,7);
            Label(a,from,S(.406f,.955f,.842f),4);
        }
        return model;
    }
}
