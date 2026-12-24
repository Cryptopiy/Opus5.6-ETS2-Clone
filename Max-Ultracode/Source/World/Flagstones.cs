using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;
public sealed partial class Streaming
{
    // Match the irregular camber of each plot to the horizontal doorstep.
    void Flagstones(Piece p,float s,int side,float centre,float width,float depth,Transform3D pose,bool loose)
    {
        int count=(int)Ceiling(width*1.24f);
        float extent=depth-1.837f;
        int n=(int)Ceiling(extent*1.34f);
        var deck=p.Built[loose?"gravel":"pavement"];
        var edge=p.Near["slab"];
        for(int i=0;i<=count;i++)for(int j=0;j<=n;j++){
            float x=centre+(i/(float)count-.5f)*width;
            float t=(float)j/n;float z=Lerp(-.231f,extent,t);
            float at=s-side*x;
            float d=Max(1.817f,depth-z);
            var ground=p.Contains(at)?Plot(p,at,d,side).Position:Land.Sample(at,(route.Sample(at).Half+d)*side).Position;
            var point=pose*V(x,0,z);
            var here=route.Sample(at);
            float y=Max(ground.Y+.062f,here.P(here.Half*side).Y+.077f);
            if(j==n)y=here.P(here.Half*side).Y+.138f;
            float pad=pose.Origin.Y+.091f;
            point.Y=Lerp(Max(pad,y),y,S(.245f,.76f,t));
            point=point.Lerp(ground with {Y=point.Y},S(.15f,.96f,t));
            uint color=Blend(0x877b69,loose?0xc2b7a3u:0xf0eddeu,S(.04f,1.68f,z));
            int k=deck.Vert(point,Y,new(x*.72f,z*.72f),color);
            if(i>0&&j>0)deck.SmartGrid(k-n-2,k-1,k,k-n-1);
            if(j>0&&(i==0||i==count)){
                var prev=deck.Points[k-1];
                var normal=pose.Basis.X*(i==0?-1:1);
                edge.Quad(prev,point,point-Y*.74f,prev-Y*.74f,0x8c8275,normal,1,.729f);
                if(!loose)edge.Beam(prev,point,.097f,.065f,0xcac1b2,Y,1.6f);
            }
        }
        // Plant against the leeward walls even where a regular flower bed would not fit.
        for(int k=-1;k<=1;k+=2){
            var r=new Dice((int)(s*731)+k);
            float x=centre+k*(width*.5f+.21f);
            for(float z=.22f;z<extent-.09f;z+=r.Range(.177f,.429f)){
                float at=s-side*x;
                if(!p.Contains(at))continue;
                var patch=Plot(p,at,depth-z,side).Position;
                float size=r.Range(.172f,.361f);
                var b=RY(r.Next()*PI)*Basis.FromScale(V(size*1.53f,size,size*1.47f));
                p.Group.Place(r.Coin(.16f)?"daisy":"tuftG",patch,b,0xc4ca8e);
            }
        }
    }
}
