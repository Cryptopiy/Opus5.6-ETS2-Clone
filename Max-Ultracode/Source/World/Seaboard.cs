using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Norra Strand. Work in a pair of curvilinear coordinates along the
    // exposed gneiss rather than world x and z. A shallow shelf, the fracture
    // and its recessed foot have separate profiles, also at the bridge ends.
    const int Ledge=61;
    static float SoundMask(float s)
    {
        float reach=Band(s,6653,12273,141);
        float bridge=Route.Depth(Route.Bridges,s),bore=Route.Depth(Route.Tunnels,s);
        reach*=S(42,8,bridge)*S(7,-14,bore);
        float wave=Noise(.00794f*s,871.1f);
        float fjell=S(.18f,.61f,wave+.12f*(Noise(.019f*s,13.21f)-.5f));
        float verge=Max(Max(Band(s,11899,12036,56),Band(s,9681,9800,94)),
            Max(Band(s,7621,7733,114),Band(s,6710,6781,88)));
        return reach*Max(fjell,verge);
    }
    void Skerries(Piece p)
    {
        if(p.First<6400||p.First>=12400)return;
        Ling(p);
        ShingleFan(p);
        float strength=0;
        for(int i=0;i<=Block;i+=10)strength=Max(strength,SoundMask(p.First+i));
        if(strength<.027f)return;
        var plate=new Model();var g=plate["schist"];
        const int rows=Block*2+1;
        var relief=new float[rows*Ledge];
        for(int i=0;i<rows;i++){
            float s=p.First+i*.5f;
            var q=route.Sample(s);
            float strengthHere=SoundMask(s);
            float shoulder=Noise(.0117f*s,834.32f);
            float first=Noise(.0283f*s,718f);
            float second=Noise(.081f*s,328.411f);
            float seam=Noise(.271f*s,.8451f);
            float head=1.18f+shoulder*2.83f+.98f*second+1.97f*first;
            float skin=S(.19f,.34f,first+.34f*(shoulder-.37f));
            float mass=1.3f+6.11f*Noise(s*.0179f,127.71f)+3.49f*Noise(.0491f*s,481.3f);
            float start=1.13f+3.99f*Pow(1-first,2.1f)+.789f*shoulder;
            float tick=Noise(.125f*s,613.1f);
            for(int j=0;j<Ledge;j++){
                float d=.793f+j*.124f+.00357f*j*j+.0000617f*j*j*j;
                var bed=Plot(p,s,d,-1);
                var pos=bed.Position;
                float field=Noise(.247f*d+.017f*s,.081f*s+.173f*d);
                float rise=d-start+1.05f*(field-.52f)+.59f*(tick-.55f);
                float middle=S(0,head,rise);
                float terrace=S(.186f,.446f,middle)*.48f+S(.636f,.945f,middle)*.52f;
                float shelf=Lerp(middle,terrace,.432f+.27f*second);
                float core=strengthHere*shelf*S(31.3f,9.1f+7.61f*first,d);
                float broad=Noise(.025f*s+.031f*d,.073f*d+.009f*s);
                float ledge=S(.221f,.56f,field+.33f*second+.47f*(first-.517f));
                float crest=mass*(.166f+.41f*skin+.43f*ledge)*(.61f+.81f*broad);
                float level=pos.Y+core*crest;
                // Two cross-cutting joints produce angled runnels and local
                // drop-offs. The near-vertical facets have a slight overhang.
                float dip=level+.256f*s+.195f*d+.756f*(broad-.48f);
                float strike=.153f*s-.061f*level+.069f*d;
                float knot=Noise(strike+.21f*d,dip*.194f);
                float crack=S(.173f,.017f,Abs(Noise(strike*.87f,dip*.115f)-.5f));
                float pock=Noise(.335f*s+.148f*level,.671f*d-.093f*s);
                float bedding=Wrap(dip*.348f+.392f*(knot-.46f)+.126f*pock,1);
                float lip=S(.316f,.676f,bedding)-bedding;
                float cleft=Wrap(.1093f*s-.211f*d+.137f*level+.373f*second+.22f*field+.42f*seam,1);
                float joint=S(.345f,.715f,cleft)-cleft;
                float offset=lip*1.86f+joint*.78f+.676f*(pock-.5f)+1.08f*(knot-.51f)-1.04f*crack;
                float height=-.817f*(1-core)+core*(crest+offset+.38f*lip);
                float sway=core*((.23f+.58f*shelf)*offset+.742f*(field-.471f)+.39f*joint);
                pos+=Y*height+q.R*sway+q.F*(core*(.59f*(pock-.53f)+.39f*joint-.34f*crack));
                float biome=Sat(.48f+.51f*(field-.54f)+.22f*(seam-.321f)+.16f*crack);
                float occlusion=Sat(.73f+.35f*(knot-.31f)-.26f*crack+.16f*offset);
                int ix=g.Vert(pos,Y,new(s,d),new Color(biome,occlusion,1,1));
                relief[ix]=height;
                if(i*j!=0)g.Grid(ix-Ledge-1,ix-Ledge,ix,ix-1,true);
            }
        }
        g.SmoothNormals();
        Dice r=new(p.First*13577+3991);
        Dice ling=new(p.First*233+4577);
        for(int i=1;i<rows-1;i++){
            var q=route.Sample(p.First+i*.5f);
            for(int j=1;j<Ledge-1;j++){
                int k=i*Ledge+j;
                var pt=g.Points[k];var n=g.Normals[k];
                float d=g.Tex[k].Y;
                var c=g.Tints[k];
                float cavity=(g.Points[k+Ledge].Y+g.Points[k-Ledge].Y+g.Points[k+1].Y+g.Points[k-1].Y)*.25f-pt.Y;
                c.G=Math.Clamp(c.G-.339f*cavity,.293f,1);
                g.Tints[k]=c;
                if(relief[k]<.12f||pt.Y<.055f||d>22||n.Y<-.45f)continue;
                float fringe=S(19,5.7f,d);
                float seat=Noise(q.S*.269f+.08f*d,pt.Y*.391f-.09f*d);
                if(r.Coin(.138f*fringe*(.137f+S(.36f,.702f,seat)*1.31f)*S(1.7f,3.55f,d))){
                    float size=Min((d-.93f)*.41f,r.Range(.424f,1.369f)*(.61f+1.31f*seat));
                    if(size>.22f)OutcropChip(p.Group,q,pt,n,-1,size,ref r,true);
                }
                if(n.Y<.214f)continue;
                float cover=S(.257f,.83f,seat*.47f+c.R*.62f-.15f*cavity);
                float fertility=Sat(.17f+.78f*cover+.28f*n.Y);
                float density=fringe*fertility;
                if(ling.Coin(.104f*density*S(.381f,.67f,seat+.21f*c.R)))
                    RiseOnRock(p.Group,pt,n,ling.Range(.49f,1.44f),Noise(q.S*.119f,d*.251f),ref ling);
                if(r.Coin(.101f*density)){
                    float size=r.Range(.57f,1.38f);
                    uint hue=Blend(0x9cad73,0xebdebd,r.Next());
                    var pose=new Basis(new Quaternion(Y,n.Lerp(Y,.44f).Normalized()))*RY(r.Next()*Tau);
                    string name=r.Pick(6) switch {0=>"polypody0",1=>"polypody1",2=>"rush",3=>"curled1",_=>"curled0"};
                    p.Group.Place(name,pt-Y*.029f,pose*Basis.FromScale(Vector3.One*size),hue);
                }
            }
        }
        Barrows(p,g,relief);
        Outland(p,g,relief);
        Weep(p,g,relief);
        p.Built.Add(plate,Vector3.Zero);
    }
}
