using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;
public sealed partial class Streaming
{
    void Stiftsgarten(Piece p)
    {
        const float station=3941;
        var q=route.Sample(station);
        var b=Frame(-Flat(q.R).Normalized(),Y);
        var home=q.P(-q.Half-9.574f,.118f);
        Vector3 Pos(float x,float y,float z)=>home+b*V(x,y,z);
        var g=p.Group;
        home.Y=Plot(p,station,9.574f,-1).Position.Y+.014f;
        g.Place("zwiebel",home,b);
        g.Place("zwiebelFein",home,b);
        var stones=p.Built["stones"];var caps=p.Built["form"];var pave=p.Built["pavement"];
        var iron=p.Near["iron"];
        var ground=p.Built["contact_foot"];
        ground.Rect(Pos(-.54f,.286f,-4.75f),b.X*33.8f,b.Z*19.72f,White,Y);
        var west=Plot(p,station-1.383f,2.436f,-1).Position;
        Vector3 axis=west-Pos(-1.36f,.225f,1.95f);
        var sign=axis.Cross(Y).Normalized();
        var tile=Pos(-1.36f,.199f,1.75f);
        var end=west+Y*.078f;
        pave.Quad(tile+sign*1.72f,tile-sign*1.72f,end-sign*1.29f,end+sign*1.29f,0xccc6be,Y,3.71f,6.212f);
        for(int i=-1;i<=1;i+=2){
            Vector3 v1=tile+sign*1.72f*i,v2=end+sign*1.29f*i;
            caps.Quad(v1,v2,v2-Y*.427f,v1-Y*.652f,0x998e7c,sign*i,2.32f,.423f);
            caps.Beam(v1,v2,.106f,.098f,0xab9e8a,Y,1.3f);
        }
        for(int i=0;i<2;i++){
            int side=i*2-1;
            var gate=west+sign*side*1.364f;
            stones.Box(gate+Y*.6f,V(.553f,1.93f,.567f),0xd2c7af,b,1.754f);
            caps.Box(gate+Y*1.566f,V(.691f,.163f,.671f),0xb6b29a,b,.996f);
            p.Built["metal"].Rod(gate+Y*1.635f,gate+Y*1.992f,.482f,0x635c50,4,true,.023f);
            for(int j=0;j<2;j++){
                var foot=gate-sign*side*.265f;
                var frame=RY(Yaw(axis)+side*.791f);
                var edge=foot+frame.Z*1.171f;
                var bar=Y*(.171f+.932f*j);
                iron.Beam(foot+bar,edge+bar,.063f,.074f,0x444441);
                if(j==1)continue;
                for(int l=0;l<=7;l++){
                    var pin=foot.Lerp(edge,l/7f);
                    float high=1.181f+.158f*Cos(l*PI/14);
                    iron.Rod(pin+Y*.155f,pin+Y*high,.019f,0x41403a,6);
                    iron.Rod(pin+Y*(high-.023f),pin+Y*(high+.079f),.048f,0x404039,6,true,.004f);
                }
            }
        }
        Dice r=new(39857);
        Vector3 Ground(float along,float d)=>Plot(p,along,d,-1).Position;
        for(int j=0;j<2;j++){
            float s0=j==0?3913.22f:3940.93f,s1=j==0?3938.365f:3967.83f;
            for(int i=0;i<15;i++){
                float s=Lerp(s0,s1,i/15f),e=Lerp(s0,s1,(i+1)/15f);
                var from=Ground(s,2.553f);var next=Ground(e,2.553f);
                stones.Beam(from+.323f*Y,next+.323f*Y,.469f,1.056f,0xc0ad98,Y,1.578f);
                caps.Beam(from+.87f*Y,next+.87f*Y,.557f,.12f,0xc7bca9,Y,1.133f);
                if(i==0&&j==0||i==14&&j==1){
                    var tip=j==0?from:next;
                    stones.Box(tip+Y*.443f,V(.65f,1.349f,.65f),0xd0bda6,b,1.54f);
                    caps.Box(tip+Y*1.13f,V(.767f,.164f,.748f),0xaca68f,b,1.42f);
                }
                if(r.Coin(.48f)){
                    float tall=r.Range(1.196f,1.74f);
                    var centre=Ground(s,3.44f);
                    for(int t=0;t<6;t++){
                        float phi=t*2.293f;
                        g.Place(Town.Flowers[r.Coin(.5f)?2:1],centre+Heading(phi)*.361f,RY(phi)*Basis.FromScale(V(1.26f,tall*r.Range(.878f,1.12f),1.37f)),0xfff6df);
                    }
                }
            }
        }
        foreach(var (s,d,h,kind) in new (int,float,float,int)[]{
            (3911,8,16.3f,4),(3918,17.4f,11.38f,5),(3925,8,9.3f,6),(3958,9,12.51f,4),(3964,20,19.36f,0),
            (3969,6.5f,14.4f,5),(3913,24,16.43f,4),(3937,23.4f,8.85f,5)})
                Specimen(g,kind,Ground(s,d),h,h*.925f,r.Next()*PI,0xe9efcd);
        for(int i=0;i<140;i++){
            float x=r.Range(3910,3970);if(Abs(x-3939.58f)<2.57f)continue;
            var patch=Ground(x,r.Range(3.43f,7.23f));
            float k=r.Range(.263f,.762f);
            g.Place(Town.Flowers[1+r.Pick(3)],patch,RY(PI*r.Next())*Basis.FromScale(V(1,k,1)),0xbcbd90);
        }
    }
}
