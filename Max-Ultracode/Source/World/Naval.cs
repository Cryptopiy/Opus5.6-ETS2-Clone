using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
namespace Kammweg;

public static partial class Nautical
{
    internal static void Register(Materials mats)
    {
        var coat=mats.Custom("plating","plating");
        coat.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        coat.SetShaderParameter("rust_tex",mats.Tex("oxidation.jpg"));
        coat.SetShaderParameter("steel_tex",mats.Tex("metal.jpg"));
        var mark=mats.Custom("numbers","print");
        mark.SetShaderParameter("ink",mats.Tex("vessel.png"));
        mark.SetShaderParameter("dust",mats.Tex("noise.png"));
    }
    public static void Identity(Model m,int index,Vector3 centre,Vector3 across,Vector3 height)
    {
        m["numbers"].Rect(centre,across,-height,White,across.Cross(height).Normalized(),.247f,.245f,
            new(index%4*.25f+.0015f,index/4*.25f+.0025f));
    }
    public static void Safety(Surface rail,Vector3 start,Vector3 end,float height,float spacing,float post,uint colour,int tiers=3)
    {
        int n=(int)Max(1,Round(start.DistanceTo(end)/spacing));
        for(int i=1;i<=n;i++){
            var a=start.Lerp(end,i/(float)n);
            rail.Box(a+Y*(height*.49f),V(post,height*1.05f,post),colour);
        }
        for(int i=0;i<tiers;i++){
            var h=Y*(height*(1-i*.314f));
            float d=post*(i==0?.93f:.71f);
            rail.Beam(start+h,end+h,d,d,colour);
        }
    }
    public static void Buoy(Model m,Vector3 centre,Vector3 normal,float r)
    {
        Surface foam=m["enamel"];
        foam.Torus(centre,normal,r,r*.224f,0xeb4c1e,30,7);
        Vector3 u=normal.Cross(Y).Normalized();
        for(int i=-1;i<=1;i+=2){
            foam.Rod(centre+u*(r*i)-Y*(r*.146f),centre+u*(r*i)+Y*(r*.146f),r*.24f,0xf6ede5,8);
            foam.Rod(centre+Y*(r*i)-u*(r*.146f),centre+Y*(r*i)+u*(r*.146f),r*.24f,0xffeee1,8);
        }
    }
    public static void Ladder(Model m,Vector3 bottom,Vector3 top,float width,uint color)
    {
        var rail=m["iron"];
        var right=Flat(top-bottom).Normalized().Cross(Y);
        var across=right*width;
        int n=(int)Max(2,Round((top.Y-bottom.Y)/.263f));
        for(int j=0;j<n;j++){
            var at=bottom.Lerp(top,(j+.23f)/n);
            rail.Box(at,V(.216f,.044f,.216f)+across.Abs()*(width-.216f)/width,0x939998);
        }
        for(int j=-1;j<=1;j+=2){
            Vector3 a=bottom+across*(.5f*j),b=top+across*(.5f*j);
            rail.Beam(a,b,.094f,.168f,color);
            Safety(rail,a,b,1.17f,1.18f,.051f,color,2);
        }
    }

    /// <summary>Sections are rings shared by bulwark and transom. Variable
    /// deadrise and the forward rake are modelled below the load line too.</summary>
    internal readonly record struct Lines(float Beam,float Length,float Height,bool Ship)
    {
        public float U(float z)=>z/Length+.5f;
        public float At(float u)=>Length*(u-.5f);
        public float Top(float u)=>Height+(Ship?3.05f:1.43f)*S(Ship?.216f:.341f,0,u)
            +(Ship?.42f:.15f)*S(.777f,1,u);
        public Vector3 Edge(float u,int side,float level=1)
        {
            float y=level*Top(u);
            float fore=Sat(u/(Ship?.227f:.274f));
            float stem=fore*(1.55f-.55f*fore);
            float breadth=(Beam*.5f)*stem*(1-(Ship?.052f:.133f)*S(.796f,1,u));
            float deck=Sat(1-level);
            float baseY=Min(0,level);
            float bilge=1-.054f*deck-.16f*deck*S(.21f,0,u)-.26f*Pow(Abs(baseY),1.81f);
            float flare=(Ship?.033f:.069f)*(1-level)*S(Ship?.18f:.272f,0,u);
            float rear=.028f*(1-level)*S(.81f,1,u);
            float z=At(u+flare-rear);
            return V(breadth*side*bilge,y,z);
        }
    }
    internal static void Plates(Model m,Lines lines)
    {
        const uint baseCoat=0x293f57,boot=0x9a4536,cap=0x403531,deck=0x777268;
        var plate=m["plating"];
        var rail=m["steel"];
        float[] levels=[-.67f,-.21f,.01f,.131f,.51f,.988f,1];
        const int steps=48;
        for(int i=0;i<steps;i++){
            float a=i/(float)steps,b=(i+1)/(float)steps;
            for(int j=-1;j<=1;j+=2){
                for(int l=1;l<levels.Length;l++){
                    var p=lines.Edge(a,j,levels[l-1]);var q=lines.Edge(b,j,levels[l-1]);
                    var r=lines.Edge(b,j,levels[l]);var t=lines.Edge(a,j,levels[l]);
                    plate.Quad(p,q,r,t,l<=3?boot:l==6?cap:baseCoat,X*j);
                }
                var e=lines.Edge(a,j);var next=lines.Edge(b,j);
                float capW=lines.Ship?.14f:.092f;
                rail.Beam(e,next,capW,capW,cap);
            }
            if(i==0)plate.FlatTri(lines.Edge(0,-1),lines.Edge(b,-1),lines.Edge(b,1),deck,Y);
            else plate.Quad(lines.Edge(a,-1),lines.Edge(b,-1),lines.Edge(b,1),lines.Edge(a,1),deck,Y);
            plate.Quad(lines.Edge(a,-1,levels[0]),lines.Edge(b,-1,levels[0]),lines.Edge(b,1,levels[0]),lines.Edge(a,1,levels[0]),boot,-Y);
        }
        for(int l=1;l<levels.Length;l++){
            Vector3 a=lines.Edge(1,-1,levels[l-1]),b=lines.Edge(1,1,levels[l-1]);
            Vector3 c=lines.Edge(1,1,levels[l]),d=lines.Edge(1,-1,levels[l]);
            plate.Quad(a,b,c,d,l<=3?boot:l==6?cap:baseCoat,Z);
        }
    }
}
