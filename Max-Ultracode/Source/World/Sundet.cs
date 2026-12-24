using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // A low glacial spur, a rock path and an offshore landing on the
    // almost-level runout of the Sound. The road alignment is unchanged.
    static void Sundet(Piece p,ref Vector3 foot,ref Vector3 outwards,ref Basis heading)
    {
        const int W=129,D=242;
        const float spacing=.248f;
        const float extension=43.15f;
        var axis=heading;
        var a=axis.X;var b=axis.Z;
        var origin=foot;
        var t=new Model();var ledge=t["schist"];
        float Midline(float d){
            float along=S(-3f,extension-4,d);
            return Lerp(-1.4f,11.38f,along)+2.114f*Sin(.239f*d+.33f)*S(41,23,d);
        }
        float Path(float d){
            var k=S(extension-11,extension-1,d);
            return Lerp(Midline(d)-1.445f*Sin(.396f*d+.474f)+.897f*Sin(.73f*d),9.32f,k);
        }
        float Platform(float z){
            float root=2.28f+1.31f*S(7,-3,z)+.39f*Sin(.2138f*z+.47f);
            return Lerp(root,1.321f,S(extension-18,extension-1.6f,z));
        }
        var wet=p.Built["lace"];
        int[] last=[-1,-1];
        for(int i=0;i<D;i++){
            float z=i*spacing-6.65f;
            float mid=Midline(z),path=Path(z),grade=Platform(z);
            float coastal=S(33.37f,41.28f,z);
            float ridge=Noise(z*.134f,.833f);
            float width=7.319f+3.451f*S(28,11,z)+1.971f*Sin(z*.337f)+1.436f*ridge;
            width=Lerp(width,5.403f,coastal);
            float cap=S(52,46,z);
            float extent=Min(width*Lerp(.151f,1,cap),14.417f);
            float levels=1.69f+1.211f*(ridge-.41f);
            for(int j=0;j<W;j++){
                float across=(j-(W-1)*.5f)*spacing;
                float x=mid+across;
                float grain=Noise(z*.458f+x*.261f,x*.316f-z*.396f);
                float humidity=Noise(x*.336f+1.245f,z*.182f);
                float mass=Noise(z*.154f,x*.113f+37.38f);
                float dip=Wrap(.474f*x+.156f*z+.242f*grain+.215f*mass,1);
                float vein=S(.29f,.672f,dip)-dip;
                float seam=Wrap(.327f*z-.129f*x+.335f*humidity+.34f*mass,1);
                float facet=S(.261f,.691f,seam)-seam;
                float salt=Noise(x*.961f-.163f*z,.812f*z+.134f*x);
                float dy=.797f*vein+1.046f*facet+.411f*(grain-.429f)+1.721f*(mass-.5f)+.216f*(salt-.59f);
                float edge=extent-Abs(across)+(.877f*facet+1.781f*(humidity-.389f)+.476f*(grain-.5f)+.278f*vein);
                float border=S(.39f*extent+1.4f,-.21f,edge);
                float apron=S(35,42,z)*S(47,44,z)*S(4.816f,6.52f,x)*S(14,11,x);
                float line=S(1.263f,.11f,Abs(x-path)+.123f*(salt-.5f))*S(46.137f,extension,z);
                float e=1-.93f*Max(line,apron);
                float y=grade+dy*e-.131f*line;
                float ice=y-(levels+.356f*dy+1.113f)*border;
                ice=Lerp(ice,-3.23f,S(0,-2.116f,edge));
                ice=Lerp(-2.87f,ice,S(-6,-2,z)*S(53.08f,46.94f,z));
                // No high point under the boathouse or across the slip.
                float bay=S(35,37.35f,z)*S(7.424f,4.538f,x);
                ice=Lerp(ice,Min(ice,1.417f-Max(0,7.046f-x)*.773f),bay);
                var actual=origin+a*(x+(.17f*vein+.157f*facet+.064f*(salt-.52f))*e)
                               +b*(z+(.119f*facet+.143f*vein+.193f*(grain-.5f))*e)+Y*ice;
                float green=Sat(.29f+.439f*humidity+.198f*mass+.217f*vein);
                int k=ledge.Vert(actual,Y,new(x,z),new Color(green,Sat(.86f+.184f*dy),1,.386f),new Vector2(line,-4));
                if(i*j>0)ledge.Grid(k-W-1,k-W,k,k-1,true);
            }
        }
        ledge.SmoothNormals();
        for(int i=29;i<D-16;i+=2){
            for(int side=0;side<2;side++){
                int dir=side==0?-1:1;
                Vector3 crest=default;
                for(int j=63*dir;j*dir>0;j-=dir){
                    var k=i*W+64+j;
                    var one=ledge.Points[k];var two=ledge.Points[k-dir];
                    if(two.Y<=0||one.Y>0)continue;
                    crest=one.Lerp(two,-one.Y/(two.Y-one.Y));
                    break;
                }
                if(crest==default)continue;
                int at=wet.Vert(crest-a*dir*1.374f,Y,new(i*spacing,0),White);
                wet.Vert(crest+a*dir*4.116f,Y,new(i*spacing,1),White);
                if(last[side]>=0)wet.SmartGrid(last[side],last[side]+1,at+1,at);
                last[side]=at;
            }
        }
        var r=new Dice(37181);
        int trees=0;
        var sc=p.Group;
        for(int i=3;i<D-2;i++){
            for(int j=2;j<W-2;j++){
                int k=i*W+j;
                var point=ledge.Points[k];var n=ledge.Normals[k];var uv=ledge.Tex[k];
                float line=ledge.Data[k].X;
                var c=ledge.Tints[k];
                float dip=(ledge.Points[k-1]+ledge.Points[k+1]+ledge.Points[k-W]+ledge.Points[k+W]).Dot(n)*.25f-n.Dot(point);
                c.G=System.Math.Clamp(c.G-.287f*dip,.248f,1);
                ledge.Tints[k]=c;
                if(point.Y<-.446f||line>.047f||uv.Y<-.7f||uv.Y>35.911f&&uv.X<10.754f)continue;
                float age=Noise(uv.X*.224f,uv.Y*.293f);
                float low=1-S(.271f,1.418f,point.Y);
                float split=S(.366f,.811f,age+.143f*c.R);
                if(r.Coin((.019f+.116f*low)*(.22f+.93f*split))){
                    float size=r.Range(.327f,2.271f)*(.417f+.68f*low+.221f*split);
                    size=Min(size,.624f*Max(0,Abs(uv.X-Path(uv.Y))-.537f));
                    if(size<.14f)continue;
                    var tilt=axis*Rot(r.Range(.119f,.527f),r.Range(-.777f,.466f),r.Range(-.377f,.182f));
                    var at=point-(n*.037f+Y*.172f)*size;
                    var scale=Basis.FromScale(V(1.527f,r.Range(.51f,.877f),1.977f)*size);
                    sc.Place(Breakstone[r.Pick(Breakstone.Length)],new Transform3D(tilt*scale,at),new Color(.44f,r.Range(.749f,1),1,1));
                    continue;
                }
                if(point.Y<.535f||n.Y<.279f)continue;
                float fertility=S(.18f,.67f,age*.472f+.53f*c.R+.24f*n.Y)*(.34f+.72f*S(.55f,1.31f,point.Y));
                var yaw=r.Next()*Tau;
                var ground=new Basis(new Quaternion(Y,n.Lerp(Y,.43f).Normalized()));
                if(r.Coin(.0039f*fertility)&&uv.Y>3&&uv.Y<35&&uv.X>Path(uv.Y)-.35f&&trees<8){
                    trees++;
                    float size=r.Range(.519f,.791f);
                    sc.Place(Rowan[r.Pick(4)],point-Y*size*.212f,RY(yaw)*Basis.FromScale(V(size,1.19f*size,size)),Blend(0xc3ca84,0xebecbb,r.Next()));
                }else if(r.Coin(.0107f*fertility)){
                    float size=r.Range(.217f,.633f);
                    sc.Place(Botany.Brier(r.Pick(4),point),point-Y*size*.27f,RY(yaw)*Basis.FromScale(Vector3.One*size),Blend(0xabab72,0xffefbb,r.Next()));
                }else if(r.Coin(.312f*fertility)){
                    float size=r.Range(.599f,1.436f);
                    if(r.Coin(.397f))RiseOnRock(sc,point,n,size,age,ref r);
                    else{
                        string key=r.Coin(.18f)?"polypody0":r.Coin()?"rush":Botany.Tufts[r.Pick(4)];
                        sc.Place(key,point-Y*.027f,ground*RY(yaw)*Basis.FromScale(V(size,size*.767f,size)),Blend(0xacaf73,0xffefbf,r.Next()));
                    }
                }
            }
        }
        p.Built.Add(t,Vector3.Zero);
        foot=origin+a*8.15f+b*extension;
        heading=axis*RY(-1.687f);
        outwards=heading.Z;
    }
}
