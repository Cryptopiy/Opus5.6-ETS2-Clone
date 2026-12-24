using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;
namespace Kammweg;

public sealed partial class Streaming
{
    static bool BuildZone(float s,float d,int side)
    {
        if(d>176)return false;
        if(s>3775&&s<(side<0?3917:3898)&&d<53)return true;
        if(s>12400&&s<16080)return true;
        if(Route.Depth(Route.Interchanges,s)>-134&&d<(side>0?134:57))return true;
        if(Route.Depth(Route.Streets,s)>-15&&d<26)return true;
        return false;
    }
    static void Specimen(Scatter group,int type,Vector3 position,float h,float w,float yaw,uint color,bool distant=false)
    {
        // The birch is slim by itself, narrowed further it would turn into a poplar.
        if(type==5)w=Max(w,h*.88f);
        var b=RY(yaw)*Basis.FromScale(V(w,h,w)*(1f/16));
        var t=new Transform3D(b,position-Y*.18f);
        int form=Botany.Form(type,position);
        if(!distant)group.Place(Botany.Crown(type,form),t,C(color));
        group.Place(Botany.Soft[type],t,C(color,(distant?1:.5f)-form*.125f));
    }
    void Woodland(Piece p)
    {
        Dice r=new(p.First*13+5703);
        var all=p.Group;
        for(int side=-1;side<=1;side+=2){
            bool inlet=p.First>=6800&&p.First<=12400;
            for(float b=5.1f;b<(inlet&&side==1?1820:839);){
                float spacing=b>840?15.7f:b>400?(inlet?10.3f:13.6f):b>166?(inlet?7.4f:9.45f):b>89?7.16f:5.72f;
                for(float a=0;a<Block-.02f;a+=spacing){
                    float s=p.First+a+r.Range(.01f,.978f)*Min(spacing,Block-.013f-a);
                    float d=b+r.Range(.017f,.99f)*spacing;
                    if(BuildZone(s,d,side))continue;
                    if(s>23586&&s<27970&&Linden.Field(s,side*(d+route.Sample(s).Half))!=0)continue;
                    if(s>16065&&s<23585&&!Arable.Wood(s,d+route.Sample(s).Half,side))continue;
                    if(side>0&&s>6270&&s<7030){
                        float funnel=Band(s,6445,6910,148);
                        float group=Noise(s*.016f+.007f*d,d*.024f);
                        float openness=S(.18f,.44f,group+.21f*funnel)*funnel;
                        openness*=1-S(37,103,d)*(.85f+.14f*Sin(.02158f*s));
                        if(Hash((int)(s*36.7f+d*66.3f))<openness)continue;
                    }
                    if(side<0&&s<2810&&d>268&&Alp.Clear(s,d+route.Sample(s).Half))continue;
                    float bridge=Route.Depth(Route.Bridges,s),tunnel=Route.Depth(Route.Tunnels,s);
                    if(tunnel>-23&&d<21||bridge>0&&d<5||d<22&&Burs(s,side)>.4f)continue;
                    bool alps=s<6900||s>28050,coast=s>6900&&s<12500;
                    if(side>0&&coast&&d<Shore(s)-135&&tunnel<0&&bridge<0||s>12490&&s<16100&&side>0)continue;
                    var g=Plot(p,s,d,side);
                    Vector3 pos=g.Position;
                    if(!Land.Links.Clear(s,pos,8))continue;
                    if(pos.Y<1.6f||g.Crop>.45f||pos.Y>539)continue;
                    if(s<2200&&side<0&&pos.Y<Kesselbach.Tarn+1.6f)continue;
                    float fringe=Noise(pos.X*.039f,pos.Z*.039f);
                    float intensity=S(.16f,.72f,g.Forest+.34f*(fringe-.51f));
                    if(alps||coast){
                        intensity=.18f+intensity*.78f;
                        if(d<16)intensity*=.71f;
                        if(coast&&d>110)intensity=Min(.98f,.38f+intensity*.89f);
                        if(alps&&side<0&&s>420&&s<3490){
                            float cut=S(460,786,s)*S(3340,2450,s);
                            intensity*=1-cut*(1-S(.12f,.45f,g.Forest+.22f*(fringe-.51f)))*S(36,135,d)*.943f;
                            intensity*=1-cut*S(1690,1450,s)*S(86,12,d);
                        }
                    }else{
                        intensity*=.84f;
                        if(d<30)intensity*=.56f;
                    }
                    intensity*=S(535,341,pos.Y);
                    if(!r.Coin(intensity))continue;
                    float h=r.Range(9.7f,23.3f)*(alps||coast?1.06f:.78f);
                    // Stands of different age give the skyline of a wood its waves.
                    h*=StandAge(pos);
                    if(d>170)h*=1.17f+S(170,620,d)*.26f;
                    if(coast&&d>410)h*=1.13f;
                    bool spruce=r.Coin((alps||coast?.84f:.18f)+.16f*fringe);
                    int species=spruce?(r.Coin(.33f)?r.Coin(.25f)?2:1:r.Coin(.71f)?3:0):r.Coin(.50f)?4:r.Coin(.5f)?5:6;
                    if(species==3){
                        float match=Noise(pos.X*.0127f,pos.Z*.014f)+.217f*(Hash((int)(s*572.3f+d*171.9f))-.5f);
                        if(coast||match<.638f)species=0;
                    }
                    float aff=species==4?.89f:1;
                    float w=h*r.Range(.74f,1.26f)*aff*(1+S(140,310,d)*.33f);
                    if(d<13)w=Min(w,spruce?d*2.7f:d*1.52f);
                    uint color=spruce?Blend(0x9eb09e,0xfafff4,r.Next()):Blend(0xa6bd98,0xfff2d5,r.Next());
                    if(d>160)color=Blend(color,spruce?0x82968eu:0x93a176u,S(135,430,d)*.51f);
                    float spin=r.Range(-PI,PI);
                    if(side<0&&s>6500&&s<12400&&d<10.5f&&SoundMask(s)>.32f)continue;
                    Specimen(all,species,pos,h,w,spin,color,d>151);
                    if(d<262)Mantle(p,s,d,side,h,g.Forest,(int)(s*713.3f+d*1291.7f));
                }
                b+=spacing;
            }
        }
        Understory(p);
    }
    static float StandAge(Vector3 at)=>.66f+.70f*S(.18f,.82f,Noise(at.X*.0121f+7,at.Z*.0103f));
    // Light reaches the ground only at the edge of a wood. There the shrubs and the young
    // trees close the gap under the crowns down to the grass.
    void Mantle(Piece p,float s,float d,int side,float tall,float inside,int seed)
    {
        var r=new Dice(seed+4711);
        float half=route.Sample(s).Half;
        bool plain=s>16065&&s<23585,valley=s>23586&&s<27970;
        float open=d-8.5f;
        if(open<3.2f)return;
        if(plain?Arable.Wood(s,open+half,side):valley?Linden.Field(s,side*(open+half))==0:Plot(p,s,open,side).Forest>Min(.52f,inside*.9f))return;
        int count=1+r.Pick(3);
        for(int i=0;i<count;i++){
            float along=s+r.Range(-4.6f,4.6f),away=d-r.Range(1.6f,6.4f);
            if(!p.Contains(along)||away<4.2f||BuildZone(along,away,side)||GapForSlip(along)&&side>0&&away<9)continue;
            if(Route.Depth(Route.Bridges,along)>-3||Route.Depth(Route.Tunnels,along)>-22)continue;
            if(plain&&(Arable.Crop(along,side*(away+half)) is 1 or 9||Abs(away+half-Arable.Lane(along,side))<4.2f))continue;
            if(valley&&Abs(away+half-Linden.Lane(along,side))<4.2f)continue;
            var g=Plot(p,along,away,side);
            if(g.Position.Y<1.6f||g.Crop>.36f||!Land.Links.Clear(along,g.Position,4.5f))continue;
            uint tone=Blend(0x9fb088,0xfbf3d8,r.Next());
            if(!plain&&!valley&&r.Coin(.38f)){
                // Young spruces stand in front of the old ones.
                float h=r.Range(1.9f,6.3f);
                Specimen(p.Group,r.Coin(.8f)?0:1,g.Position,h,h*r.Range(.86f,1.22f),r.Next()*Tau,Blend(0xa8b8a4,0xfafff4,r.Next()),away>151);
            }else if(r.Coin(.70f)){
                float size=r.Range(.95f,2.15f),wide=size*r.Range(.92f,1.34f);
                p.Group.Place(Botany.Brier(r.Pick(4),g.Position),g.Position-Y*.10f*size,RY(r.Next()*Tau)*Basis.FromScale(V(wide,size,wide)),tone);
            }else{
                float h=Min(tall*.62f,r.Range(3.8f,8.2f));
                Specimen(p.Group,r.Coin(.6f)?4:6,g.Position,h,h*r.Range(.92f,1.3f),r.Next()*Tau,tone,away>151);
            }
        }
    }
    Basis RootPlane(Piece p,float s,float beyond,int side,Vector3 centre)
    {
        // The stems occupy a patch rather than a single point on the sloping bank.
        // Match the root plane to both triangle tangents so its uphill edge is buried.
        Vector3 u=Plot(p,s,beyond+.24f,side).Position-centre;
        bool ahead=s<p.First+Block-.28f;
        Vector3 t=(ahead?1:-1)*(Plot(p,s+(ahead?.24f:-.24f),beyond,side).Position-centre);
        var normal=(u.Cross(t)*side).Normalized();
        if(normal.Y<.32f||normal.Y>.99986f||!normal.IsFinite())return Basis.Identity;
        return new Basis(new Quaternion(Y,normal));
    }
    void Understory(Piece p)
    {
        Dice r=new(143854+p.First);
        for(int side=-1;side<=1;side+=2){
            for(int i=0;i<3200;i++){
                float s=p.First+r.Range(0,199.996f);
                if(s>12490&&s<16000||Route.Depth(Route.Bridges,s)>-2||Route.Depth(Route.Tunnels,s)>-20)continue;
                bool clump=i<810;
                if(clump&&s>16000&&s<23600)continue; 
                float d=clump?r.Range(1.69f,22.58f):r.Range(.54f,5.91f);
                if(clump&&s>23586&&s<27970&&d>4.18f&&Linden.Field(s,side*(d+route.Sample(s).Half))!=0)continue;
                if(BuildZone(s,d,side)||GapForSlip(s)&&side>0)continue;
                var g=Plot(p,s,d,side);if(g.Position.Y<.33f||g.Crop>.45f)continue;
                float gathering=Noise(s*.042f,d*.86f+side*17);
                if(!r.Coin(.04f+gathering*1.12f))continue;
                float position=Noise(s*.36f,d*.64f+side*373);
                float vigor=S(.27f,1.53f,d)*(.49f+.94f*position);
                float w=r.Range(.118f,.53f);
                float h=w*r.Range(.54f,.97f)*vigor;
                int type=r.Coin(.55f)?0:r.Coin(g.Dry+.18f)?1:r.Coin(.36f)?2:r.Coin(.47f)?3:5;
                if(clump){
                    h=r.Range(.52f,1.39f)*(.65f+g.Forest*.91f);
                    h*=.81f;w=h*r.Range(.92f,1.69f);
                    type=r.Coin(d<4?.81f:.34f)?4:r.Coin(.27f)?6:7;
                }
                var basis=RY(r.Range(0,PI))*Basis.FromScale(V(w,h,w));
                uint color=Blend(0x829668,0xfff6df,r.Range(.0f,1));
                if(s<12500||s>23540){
                      if(s>24800&&s<27000&&d<5.118f&&GateRun((int)s,side))continue;
                      float m=Hash((int)(s*131.54f+d*728.419f));
                      if(clump&&s>27038&&s<27344&&d>5.316f){
                          float line=Noise(s*.078f+side*.366f,d*.0742f);
                          if(m < .362f+.731f*S(.813f,.37f,line))continue;
                          h*=.8f;
                      }
                      Basis frame=RootPlane(p,s,d,side,g.Position);
                      bool cut=Burs(s,side)>.4f&&d<6.66f;
                      if(clump){
                          if(cut&&m<.49f)continue;
                          if(type==4)p.Group.Place(m>.4f?"polypody0":"polypody1",g.Position,frame*basis,Blend(color,0xf6efcf,.45f));
                          else if(!cut&&s>12500&&d is >2.5f and <4.6f&&m>.72f){
                              float tall=r.Range(.55f,1.05f);
                              p.Group.Place(Botany.Urtica[(int)(m*83)%3],g.Position-Y*.03f,frame*RY(m*431)*Basis.FromScale(V(tall*1.2f,tall,tall*1.2f)),Blend(color,0xe9ecd2,.5f));
                          }else if(!cut&&(s<12500||d>4.6f||m<.07f)){
                              // On the mown verge of the valley a row of low bushes looked planted.
                              int shrub=(int)Min(3,Floor(m*4));
                              float height=(.58f+h*.475f)*(.73f+.71f*position);
                              var spread=new Vector3(w*.737f,height,w*.657f);
                              basis=RY(m*29.455f)*Basis.FromScale(spread);
                              p.Group.Place(Botany.Brier(shrub,g.Position),g.Position-Y*.123f*height,basis,Blend(color,0xe3e6ba,.34f));
                          }
                      }else if(!cut||d<1.967f||gathering>.36f&&m<.307f){
                          if(type==5){
                              if(m>.62f&&d<1.7f)continue;
                              bool dock=m<.50f;float wide=Max(dock?.26f:.34f,w*1.35f);
                              p.Group.Place((dock?Botany.Rumex:Botany.Lappa)[(int)(m*97)%2],g.Position-Y*.01f,
                                  frame*RY(m*431)*Basis.FromScale(V(wide,wide*(.55f+.5f*position),wide)),Blend(color,0xf4f4dc,.5f));
                          }
                          else if(m<.35f)p.Group.Place(m<.24f?"filament":"fescue",g.Position-Y*.014f,frame*basis,Blend(color,0xe5e4d1,.43f));
                          else if(m<.61f){
                              float rise=Max(.129f,h*1.72f);float width=Min(.94f,w*1.72f);
                              string id=type==1?"curled0":"curled1";
                              p.Group.Place(id,g.Position,frame*RY(m*756.77f)*Basis.FromScale(V(width,rise,width)),color);
                          }
                      }
                  }else p.Group.Place(Botany.Grass[type],g.Position,basis,color);
            }
        }
    }
}
