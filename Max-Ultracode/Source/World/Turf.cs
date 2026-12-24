using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Landscape;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>One continuous sward for the whole loop. Cards of painted blades stand in
/// two densities: tight tufts within thirty metres and broad ones out to a hundred.
/// The ground material continues the same colours to the horizon.</summary>
public static partial class Botany
{
    // Lush, mixed, standing hay, lawn, trodden verge, flowering, sedge, upright edge of the road.
    internal const int Kinds=8;
    internal static readonly string[] Sod=["gras0","gras1","gras2","gras3","gras4","gras5","gras6","gras7"];
    internal static readonly string[] Flur=["flur0","flur1","flur2","flur3","flur4","flur5","flur6","flur7"];
    // Atlas tiles, height of the whole tile in metres and the share of dry, untinted straw.
    static readonly int[][] Tiles=[[0,1,0,2,7],[2,3,6,1,0],[4,5,4,3,2],[8,8,9,10],[11,8,11,0],[12,13,14,15,0,3],[7,7,1,0],[0,3,1,2,0,14]];
    static readonly float[] Tall=[.40f,.44f,.80f,.155f,.27f,.56f,.50f,.38f];
    static Model Meadow(int kind,int level)
    {
        Model m=new();
        var g=m["gras"];
        var r=new Dice(51287+kind*977+level*131);
        float size=level==0?1.34f:3.34f;
        // A quarter of the cards lies, so sixteen cover as much ground as more upright ones.
        int n=level==0?(kind is 3 or 7?5:4):kind==3?4:5;
        for(int i=0;i<n;i++)for(int j=0;j<n;j++){
            float x=((i+r.Range(.12f,.88f))/n-.5f)*size,z=((j+r.Range(.12f,.88f))/n-.5f)*size;
            var fan=RY((i+j*2)*1.27f+r.Range(-.55f,.55f));
            var set=Tiles[kind];
            int tile=set[r.Pick(set.Length)];
            float h=Tall[kind]*(level==0?r.Range(.80f,1.20f):r.Range(.66f,1.30f));
            if(tile is 4 or 5&&kind!=2)h*=1.3f;
            float w=h*1.30f*r.Range(.92f,1.16f);
            if(kind==3)w*=1.45f;
            // Wide low cards read as steps from a high cab.
            if(level>0){w*=kind==3?3.1f:1.78f;h*=1.08f;}
            float lean=r.Range(-.24f,.24f)*h;
            // Lodged stems: they lie across the gaps that a high camera would look into.
            bool lodged=kind is not (3 or 4 or 7)&&r.Coin(level==0?.27f:.20f);
            if(lodged){lean=r.Sign()*r.Range(.62f,.95f)*h;h*=r.Range(.52f,.70f);}
            float dry=tile is 4 or 5?.76f:tile is 2 or 3 or 11?.20f:tile>=12?.10f:0;
            float a=tile%4*.25f+.002f,b=tile/4*.25f+.002f;
            float u0=a,u1=a+.246f;
            // Broad cards show two neighbouring tufts instead of one stretched one.
            if(level>0){u0=(tile%4==3?tile%4-1:tile%4)*.25f+.002f;u1=u0+.496f;}
            if(r.Coin())(u0,u1)=(u1,u0);
            // The upper half of these numbers goes under in the snow.
            float seed=level+(lodged?.5f+.44f*r.Next():r.Next()*.94f);
            var up=(Y*.94f+fan.Z*r.Range(-.30f,.30f)+fan.X*r.Range(-.10f,.10f)).Normalized();
            var tone=new Color(1,Min(1,h*.5f),r.Range(.88f,1.0f),dry);
            int rows=level==0?2:1;
            for(int k=0;k<=rows;k++){
                float t=k/(float)rows;
                float y=t*h-.045f*(1-t);
                var c=V(x,y,z)+fan.Z*(lean*t*t);
                var side=fan.X*(w*.5f);
                int v=g.Vert(c-side,up,new(u0,b+.2455f*(1-t)),tone,new(t,seed));
                g.Vert(c+side,up,new(u1,b+.2455f*(1-t)),tone,new(t,seed));
                if(k>0)g.Grid(v-2,v-1,v+1,v);
            }
        }
        return m;
    }
    internal static void RegisterTurf(Materials mats,Instances items)
    {
        var mat=mats.Custom("gras","gras");
        mat.SetShaderParameter("sheet",mats.Tex("fl2_gras.res"));
        mat.SetShaderParameter("field_tex",mats.Tex("fl_feld.png"));
        mats.ShaderMat("earth").SetShaderParameter("field_tex",mats.Tex("fl_feld.png"));
        for(int i=0;i<Kinds;i++){
            items.Add(Sod[i],Meadow(i,0),60,0,Shadow.Off,VehicleArt.Fine,.6f);
            items.Add(Flur[i],Meadow(i,1),150,0,Shadow.Off,VehicleArt.Fine,.6f);
        }
        using var img=mats.Tex("fl_feld.png").GetImage();
        if(img.IsCompressed())img.Decompress();
        img.Convert(Image.Format.Rgba8);
        survey=img.GetData();surveyWidth=img.GetWidth();
    }
    static byte[] survey;static int surveyWidth;
    /// <summary>The shader's turf_state on the processor: dryness, growth, species, ripple.</summary>
    internal static Vector4 TurfState(float x,float z)
    {
        Vector4 Read(float u,float v){
            int i=(int)((u-Floor(u))*surveyWidth)%surveyWidth,j=(int)((v-Floor(v))*surveyWidth)%surveyWidth;
            int k=(i+j*surveyWidth)*4;
            return new Vector4(survey[k],survey[k+1],survey[k+2],survey[k+3])/255f;
        }
        var a=Read(x/204.8f,z/204.8f);
        var b=Read((x*.8f-z*.6f)*.00113f+.31f,(x*.6f+z*.8f)*.00113f+.77f);
        return new(a.X*.74f+b.X*.36f-.05f,a.Y*.83f+b.Z*.22f-.025f,a.Z,a.W);
    }
}

public sealed partial class Streaming
{
    // What grows on one square metre.
    readonly record struct Stand(int Kind,float Height,float Dry,float Density);
    static readonly Stand Bare=new(0,0,0,0);
    Stand Growing(float s,float d,int side,float half,in Ground g,in Vector4 field)
    {
        float signed=side*(d+half);
        float open=1-S(.40f,.80f,g.Forest);
        float height=1,dry=0,dense=.36f+.64f*open;
        bool alps=s<6900||s>=28000,coast=s>=6900&&s<12400,plain=s>=16080&&s<23586;
        float edge=S(.45f,2.1f,d);
        int kind=field.X>.60f?1:field.Z>.68f?5:field.Z<.27f?1:0;
        if(plain){
            int crop=Arable.Crop(s,signed);
            if(crop is 1 or 9||crop>=2&&crop<=7)return Bare;
            float lane=Arable.Lane(s,side)-half;
            if(Abs(d-lane)<2.7f)return Bare;
            height=crop==8?.92f:crop>=10?1.18f:Lerp(.62f,1.08f,S(1.4f,6f,d));
            if(crop!=8&&field.Z>.62f&&field.X>.42f&&d>1.7f)kind=2;
        }else if(s>=23586&&s<27970){
            int use=Linden.Field(s,signed);
            float lane=Linden.Lane(s,side)-half;
            if(use is 1 or 9||Abs(d-lane)<2.5f)return Bare;
            if(use is 2 or 7&&Linden.Edge(s,signed)>1.5f)return Bare;
            if(use==5)height=.74f;
            else if(use==8){height=s>25120&&s<25480?.50f:.86f;}
            else if(use==11)height=1.16f;
            else if(use==12){height=1.12f;dry-=.14f;if(field.Z>.55f)kind=6;}
            else if(use is 2 or 7){height=1.1f;kind=2;}
            height*=Lerp(.74f,1,S(.9f,2.3f,d));
            if(d>2.0f&&d<5.6f&&field.Z>.52f){kind=2;height=1.02f;}
            height*=1-.72f*(side<0?0:Linden.CattleTrail(s,d+half));
        }else if(coast){
            height=.86f;dry=.02f;
            if(field.Z>.60f)kind=6;else if(kind==5)kind=1;
        }else{
            height=.90f;
            if(s>3770&&s<3915&&d<53){
                float hoof=Print(s,d,side);
                height=.56f*(1-.75f*hoof);dense*=1-.8f*S(.45f,.9f,hoof);
                if(kind==2)kind=1;
            }else if(field.Z>.66f&&d>2.4f&&d<9)kind=2;
        }
        // The first metre beside the asphalt is salted, blown and driven over.
        if(d<.95f){kind=4;dense*=.30f+.7f*S(.38f,.95f,d);height*=.85f;}
        else if(d<1.55f&&field.Y<.52f)kind=4;
        // Nothing leans out over the asphalt.
        else if(d<2.4f&&kind!=3)kind=7;
        height*=Lerp(.66f,1,edge);
        dry+=.12f*S(1.6f,.4f,d);
        if(g.Forest>.42f)dry-=.10f*g.Forest;
        return new(kind,height,dry,dense);
    }
    // Where the closed sward stands, the older single plants would only darken it.
    static bool Sown(float s,float d)=>(s<12380||s>16080)&&(s>=23000||d>27||Route.Depth(Route.Streets,s)<=-2);
    void Turf(Piece p)
    {
        if(p.First>=12600&&p.First<15600)return;
        var r=new Dice(882451+p.First*31);
        for(int level=0;level<2;level++){
            float step=level==0?1.16f:2.72f,last=level==0?33:104;
            int along=(int)Ceiling(Block/step);
            for(int side=-1;side<=1;side+=2)
            for(float row=level==0?.42f:1.3f;row<last;row+=step){
                for(int i=0;i<along;i++){
                    float s=p.First+(i+r.Range(.08f,.92f))*Block/along;
                    float d=row+r.Range(-.40f,.40f)*step;
                    float pick=r.Next(),spin=r.Next()*Tau,size=r.Range(.90f,1.14f),vary=r.Next();
                    if(d<(level==0?.62f:2.15f)||!p.Contains(s))continue;
                    if(Route.Depth(Route.Bridges,s)>-5||Route.Depth(Route.Tunnels,s)>-(9+Min(d,30)))continue;
                    if(s>12585&&s<15785)continue;
                    float half=route.Sample(s).Half;
                    float street=Route.Depth(Route.Streets,s);
                    if(street>-2&&d<27&&(s<23000||Paved(s,side)))continue;
                    if(side>0&&s>18164&&s<22540){
                        var spur=Spur.At(route.Sample(s));
                        if(spur.Active&&d+half<spur.Outer+1.2f&&(d+half>spur.Center-Spur.Width-1.1f||!spur.Separate))continue;
                    }
                    var g=Plot(p,s,d,side);
                    // The valley has a finer map of its fields than the vertices of the soil.
                    if(g.Position.Y<.7f||g.Crop>.36f&&(s<23586||s>=27970))continue;
                    if(!Land.Links.Clear(s,g.Position,1.1f))continue;
                    var field=Botany.TurfState(g.Position.X,g.Position.Z);
                    var stand=Growing(s,d,side,half,g,field);
                    if(pick>=stand.Density)continue;
                    var up=SoilNormal(p,s,d,side,g.Position);
                    if(up.Y<.62f||pick>=stand.Density*S(.61f,.76f,up.Y))continue;
                    var frame=up.Y>.9998f?Basis.Identity:new Basis(new Quaternion(Y,up));
                    float high=stand.Height*size;
                    // Under the trees the tufts stay close to the dark floor, brighter ones look like dots.
                    float shade=Lerp(1,.60f,S(.22f,.78f,g.Forest));
                    var shape=frame*RY(spin)*Basis.FromScale(V(size,high,size));
                    var tint=new Color(.5f+stand.Dry+(vary-.5f)*.10f+TurfClimate(s),1,shade);
                    p.Group.Place((level==0?Botany.Sod:Botany.Flur)[stand.Kind],new Transform3D(shape,g.Position-Y*.012f),tint);
                }
            }
        }
    }
    Vector3 SoilNormal(Piece p,float s,float d,int side,Vector3 centre)
    {
        Vector3 u=Plot(p,s,d+.3f,side).Position-centre;
        bool ahead=s<p.First+Block-.34f;
        Vector3 t=(ahead?1:-1)*(Plot(p,s+(ahead?.3f:-.3f),d,side).Position-centre);
        var n=(u.Cross(t)*side).Normalized();
        return n.IsFinite()&&n.Y>0?n:X;
    }
    static float TurfClimate(float s)
    {
        float fjord=S(6700,7300,s)*S(12700,12100,s);
        float plain=S(15700,16300,s)*S(23800,23200,s);
        float valley=S(23200,23800,s)*S(28500,27900,s);
        return -.02f-.13f*fjord+.03f*plain+.07f*valley;
    }
}
