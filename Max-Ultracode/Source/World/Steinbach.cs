using Godot;
using static Kammweg.M;
using static Kammweg.Palette;
using static System.MathF;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public sealed partial class Streaming
{
    // At a bend the cross section sweeps obliquely to the axis of the water.
    // Use the surveyed slope cosine to conserve the width of the bed.
    void Steinbach()
    {
        var water=mats.Custom("rill","rill");
        water.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        water.SetShaderParameter("wave_tex",mats.Tex("swell.png"));
        water.SetShaderParameter("rapid_tex",mats.Tex("rapids.png"));
        water.SetShaderParameter("bed_tex",mats.Tex("gravel.jpg"));
        var model=new Model();
        var reach=model["rill"];
        float routeD=0;
        const int strips=24;
        Vector3 last=default;
        for(int i=0;i<=2760;i++){
            float s=24611+i*.5f;
            var q=route.Sample(s);
            var ch=Linden.Creek(s);
            var down=Linden.Creek(s+.5f);
            var centre=Land.Sample(q,ch.Offset,1).Position;
            var tip=Land.Sample(s+.5f,down.Offset).Position;
            centre.Y=ch.Surface;tip.Y=down.Surface;
            float grade=Sat((ch.Surface-down.Surface)/Max(.33f,(tip-centre).Length())*11);
            if(i>0)routeD+=centre.DistanceTo(last);
            var right=Flat(tip-centre).Cross(Y).Normalized();
            last=centre;
            float width=ch.Radius+2.69f;
            for(int j=0;j<=strips;j++){
                float b=(2*j-strips)/(float)strips;
                float cross=b*width;
                var pos=Land.Sample(q,ch.At(cross),1).Position;
                float rock=Fbm(pos.X*.53f,pos.Z*.59f);
                float ripple=Fbm(pos.X*1.29f,pos.Z*1.16f);
                float edge=S(ch.Radius-2.23f,width-1.42f,Abs(cross));
                pos.Y=ch.Surface+(.036f+.065f*grade)*(rock-.5f)+(.0116f+.045f*edge)*(ripple-.57f);
                pos.Y-=S(ch.Radius+.59f,width,Abs(cross))*1.36f;
                pos.Y-=S(24662,24612,s)*19+S(25914,25988,s)*13;
                var uv=new Vector2(cross,routeD*.864f+s*.136f-3300);
                Color strength=new(grade,rock,edge,Sat(ripple+.16f*grade));
                int ix=reach.Vert(pos,Y,uv,strength,new(right.X,right.Z));
                if(i>0&&j>0)reach.SmartGrid(ix-strips-2,ix-strips-1,ix,ix-1);
            }
        }
        reach.SmoothNormals();
        var node=model.Put(root,mats,"Steinbach",default,64);
        node.CastShadow=Shadow.Off;node.VisibilityRangeEnd=2850;
    }

    void Riverbank(Piece p)
    {
        if(p.First<24600||p.First>=26000)return;
        var r=new Dice(371007+p.First*73);
        float limit=p.First+199.998f;
        for(float s=p.First+r.Range(.02f,.33f);s<limit;s+=r.Range(.28f,.47f)){
            var ch=Linden.Creek(s);
            var q=route.Sample(s);
            float bed=ch.Surface;
            bool bridge=Abs(s-25336)<2.06f;
            if(s<24649||s>25964||ch.Offset>853)continue;
            for(int side=-1;side<=1;side+=2){
                int n=ch.Offset<94?3:ch.Offset<260?2:1;
                for(int j=0;j<n;j++){
                    float a=r.Range(-.337f,.49f);
                    if(r.Coin(.091f))a=r.Range(-3.1f,1.28f);
                    if(r.Coin(.24f+.19f*Sin(.113f*s+.284f))||Abs(s-25336)<17.6f&&a<-.4f)continue;
                    float lateral=ch.At((ch.Radius+a)*side);
                    var soil=Plot(p,s,lateral-q.Half,1).Position;
                    bool exposed=a<.15f;
                    if(!exposed&&soil.Y<bed-.35f)continue;
                    float size=r.Range(.15f,.84f)*(1.02f+.62f*Sin(.246f*s+.62f));
                    if(ch.Offset>131)size*=1.68f;
                    if(bridge)size*=.388f;
                    var point=exposed?V(soil.X,bed-size*.224f,soil.Z):soil;
                    var ang=Rot(r.Range(-.411f,.25f),r.Range(-PI,PI),r.Range(-.24f,.361f));
                    uint rock=Blend(0x69634d,0xcac9a9,r.Next());
                    p.Group.Place(Rocks[r.Pick(Rocks.Length)],point-Y*size*.147f,
                       ang*Basis.FromScale(size*V(1.271f,.737f,1.02f)),rock);
                }
                if(bridge||Abs(s-25336)<2.63f||ch.Offset>350)continue;
                for(int j=0;j<(ch.Offset<79?19:3);j++){
                    float beyond=ch.Radius+r.Range(-.284f,4.35f);
                    float d=ch.At(side*beyond);
                    if(d<q.Half+2.55f||d>845)continue;
                    var soil=Plot(p,s,d-q.Half,1).Position;
                    if(soil.Y<bed-.58f)continue;
                    float shade=Noise(.131f*s,d*.171f);
                    float size=r.Range(.261f,.926f)*(.45f+.88f*shade);
                    float span=size*r.Range(.74f,1.07f);
                    var shape=Rot(r.Range(-.19f,.17f),r.Next()*PI,r.Range(-.154f,.23f))*Basis.FromScale(V(span*1.21f,size,span));
                    bool rush=beyond<ch.Radius+1.57f&&r.Coin(.46f);
                    if(rush)shape*=Basis.FromScale(V(.74f,1.87f,.82f));
                    uint tone=Blend(0x839159,0xe9e9a1,r.Next());
                    int id=r.Pick(5);
                    string name=rush?"rush":id==4?Botany.Flowers[1]:Botany.Tufts[id];
                    p.Group.Place(name,soil-Y*.036f,shape,tone);
                }
                if(r.Coin(.074f)){
                    float d=ch.At(side*(ch.Radius+r.Range(.78f,7.65f)));
                    if(d<q.Half+4||d>517)continue;
                    var soil=Plot(p,s,d-q.Half,1).Position;
                    float dark=Fbm(s*.031f,d*.1f);
                    if(dark<.49f&&ch.Offset<36)continue;
                    if(side>0&&s>25192&&s<25474){
                        float line=StreamFence(s);
                        if(Abs(line-d)<1.56f){
                            float near=ch.At(ch.Radius+.658f);
                            d=line-1.719f>near?line-1.719f:line+1.785f;
                            soil=Plot(p,s,d-q.Half,1).Position;
                        }
                    }
                    float rise=r.Range(5.68f,15.72f);
                    if(r.Coin(.51f)&&d>q.Half+6.9f)
                        Specimen(p.Group,r.Coin()?4:6,soil,rise,rise*.949f,r.Next()*PI,0xe9efca,d>152);
                    else Blackthorn(p.Group,r,soil,r.Range(.74f,2.52f),r.Range(.99f,1.79f),r.Pick(4),d<177);
                }
            }
        }
    }
}
