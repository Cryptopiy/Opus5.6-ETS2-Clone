using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Narrow V-shaped drainage at the foot of the cut. In section the
    // trough rides on the actual triangles, so it remains sloped at the hill
    // and matches the approaches, even on the first strip beyond a bridge.
    static float Run(float s)=>1.091f+.179f*Sin(.723f*s)+.114f*Sin(.282f*s+.18f)+.073f*Sin(1.87f*s);
    void Drain(Piece p){
        if(p.First<6400||p.First>=12400)return;
        var g=p.Soil["drain"];
        var r=new Dice(147327+p.First*73);
        Span<float> dx=[-1,-.632f,-.41f,-.193f,0,.191f,.423f,.674f,1];
        const int steps=Block*4;
        for(int i=0;i<=steps;i++){
            float s=p.First+.25f*i;
            float cover=Band(s,6653,12273,141)*S(1,-13,Route.Depth(Route.Tunnels,s))*S(.113f,-2.61f,Route.Depth(Route.Bridges,s));
            float centre=Run(s);
            float width=.529f+.25f*Noise(s*.234f,.361f);
            float strength=Noise(s*.187f,4.876f);
            float dampness=cover*(.424f+.67f*strength+.141f*Sin(.428f*s+.33f));
            float level=Plot(p,s,centre,-1).Position.Y+.052f+.017f*Sin(.781f*s);
            for(int j=0;j<dx.Length;j++){
                float d=Max(.092f,centre+dx[j]*width);
                var pt=Plot(p,s,d,-1).Position;
                float high=pt.Y;
                float lip=Abs(dx[j]);
                float head=level-high;
                float depth=Lerp(.041f+.014f*Sin(s*3.12f+.348f*j),Math.Clamp(head,.013f,.092f),.836f);
                depth=depth*(1-.42f*lip)-.097f*S(.661f,1,lip);
                pt.Y+=depth-.156f*(1-cover);
                var hue=new Color(Sat(strength),Sat(dampness),1,1);
                int k=g.Vert(pt,Y,new(s,dx[j]),hue,new(d,head));
                if(i*j>0)g.Grid(k-dx.Length-1,k-dx.Length,k,k-1,true);
            }
        }
        g.SmoothNormals();
        for(int i=0;i<1112;i++){
            float s=p.First+r.Range(.021f,199.976f);
            if(Route.Depth(Route.Bridges,s)>-.028f||Route.Depth(Route.Tunnels,s)>-8)continue;
            var q=route.Sample(s);
            float ac=Noise(.357f*s,.431f);
            float patch=SoundMask(s);
            if(patch<.23f&&!r.Coin(.369f))continue;
            float sign=r.Coin(.458f)?1:-1;
            float d=Max(.156f,Run(s)+sign*r.Range(.143f,.817f));
            var pos=Plot(p,s,d,-1).Position;
            if(pos.Y<.119f||q.O.Y-pos.Y>2)continue;
            if(r.Coin(.914f)){
                float size=r.Range(.057f,.274f)*(.427f+ac*1.214f);
                var tilt=RootPlane(p,s,d,-1,pos)*Rot(r.Range(-.217f,.521f),Tau*r.Next(),r.Range(-.614f,.445f));
                var scale=Basis.FromScale(V(size*r.Range(.772f,1.636f),size*r.Range(.39f,1.149f),size));
                p.Group.Place(Splinter[r.Pick(Splinter.Length)],new Transform3D(tilt*scale,pos-Y*(size*.07f)),new Color(.31f,r.Range(.834f,1.1f),1,1));
            }
            if(r.Coin(.537f)){
                float size=r.Range(.76f,1.83f);
                var tilt=RootPlane(p,s,d,-1,pos)*RY(r.Next()*Tau);
                var chip=r.Pick(4)+6;
                p.Group.Place(Debris[chip],pos+Y*.006f,tilt*Basis.FromScale(Vector3.One*size),Blend(0xc39556,0xfff8a2,r.Next()));
            }
        }
    }
}
