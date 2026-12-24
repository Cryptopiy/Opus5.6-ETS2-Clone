using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Landscape;
using static Kammweg.Palette;
namespace Kammweg;

public sealed partial class Streaming
{
    static void RegisterGate(Materials mats)
    {
        mats.Custom("springwater","springwater").SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        foreach(string name in new[]{"spalt","hurdle"}){
            var mat=mats.Custom(name,"gatter",true);
            mat.SetShaderParameter("timber",mats.Tex("pfahl.png"));
            mat.SetShaderParameter("metal",mats.Tex("zinc.png"));
            mat.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
            mat.SetShaderParameter("drops",mats.Tex("beading.png"));
            mat.SetShaderParameter("steel",name=="hurdle");
        }
    }

    // UV grain follows the axis of the post including its cant and the
    // slant cut at the top. Silhouette and splits do not repeat per fence.
    static void Stake(Surface wood,Vector3 start,Vector3 end,Vector3 facing,float size,int seed)
    {
        var r=new Dice(seed+94245);
        var up=(end-start).Normalized();
        var along=facing.Cross(up).Normalized();
        var right=up.Cross(along);
        float tilt=r.Range(-.265f,.267f)*size;
        float slide=r.Range(-.283f,.117f)*size;
        float top=start.DistanceTo(end);
        float split=r.Next();
        const int steps=12;
        float grain=r.Range(.297f,.563f);
        float offset=r.Next();
        int mark=r.Pick(9)+1;
        Span<float> widths=stackalloc float[steps];
        for(int i=0;i<steps;i++)widths[i]=r.Range(.912f,1.091f);
        uint colour=Blend(0xc5b6a2,0xf6f0e2,r.Range(.227f,.991f));
        int foot=wood.Count;
        for(int j=0;j<5;j++){
            for(int i=0;i<=steps;i++){
                float angle=i*Tau/steps;
                float a=Cos(angle),b=Sin(angle);
                float flat=Pow(Pow(Abs(a),3.7f)+Pow(Abs(b),3.7f),-.27f);
                float radial=size*flat*(j==4?.831f:j==0?1.013f:.977f)*widths[i%steps];
                float edge=top+tilt*a+slide*b+.096f*size*Sin(i%steps*3.1f+seed);
                float y=j switch{0=>0,1=>top*.27f,2=>top*.73f,3=>edge-size*.193f,_=>edge};
                if(i==mark&&j>=2){
                    radial*=1-.175f*split;
                    y-=.131f*size;
                }
                var local=right*a+along*b;
                var normal=(local+up*(j==4?1.43f:0)).Normalized();
                var point=start+up*y+radial*local;
                float u=i*Tau*size/steps;
                int id=wood.Vert(point,normal,new Vector2(offset+u/grain,y/grain),colour,new(y/top,0));
                if(i>0&&j>0)wood.SmartGrid(id-steps-2,id-steps-1,id,id-1);
            }
        }
        int rim=foot+4*(steps+1);
        int root=wood.Vert(end,up,new(offset,top/grain),colour,new(1,1));
        for(int i=0;i<steps;i++){
            int a=rim+i,b=a+1;
            var n=(wood.Points[a]-end).Cross(wood.Points[b]-end);
            if(n.Dot(up)<0)wood.Tri(root,b,a);else wood.Tri(root,a,b);
        }
    }

    static void Stave(Surface wood,Vector3 a,Vector3 b,float depth,float height,int seed)
    {
        var edge=b-a;
        var axis=Frame(edge.Normalized(),Y);
        var centre=(a+b)*.5f;
        int k=wood.Count;
        var tone=Blend(0xbbafa4,0xeedbc0,Hash(seed));
        var twirl=(seed%21-10)*.005f;
        axis*=RZ(twirl);
        wood.Round(centre,new(depth,height,edge.Length()+.011f),.006f,tone,1,axis);
        var offset=new Vector2(Hash(seed+879)*2,Hash(seed+187)*3);
        for(int i=k;i<wood.Count;i++){
            var local=(wood.Points[i]-centre)*axis;
            var n=wood.Normals[i]*axis;
            if(Abs(n.Z)>.641f){
                wood.Tex[i]=new Vector2(.57f,.44f)+new Vector2(local.X,local.Y)/.482f;
                wood.Data[i]=new(1,3);
            }else{
                float u=Abs(n.X)>Abs(n.Y)?local.Y:local.X;
                wood.Tex[i]=offset+new Vector2(u,local.Z)/.482f;
                wood.Data[i]=new(1,.0f);
            }
        }
    }

    // Opening in the timber rails on the field side of Lindenau and Oberwald.
    static bool GateRun(int s,int side)
        =>side>0?s>=25056&&s<25062||s>=25510&&s<25516:s>=26928&&s<26934;

    void StockGate(Piece p,int s,int side)
    {
        var r=new Dice(s*433+53);
        var q=route.Sample(s);
        Vector3 u=Flat(q.F).Normalized(),v=-Flat(q.R).Normalized()*side;
        var post=Plot(p,s,2.874f,side).Position;
        var wood=p.Built["spalt"];var zinc=p.Near["hurdle"];var bolt=p.Close["hurdle"];
        var iron=p.Close["iron"];
        var chain=p.Close["galva"];
        for(int k=-1;k<=1;k+=2){
            var foot=Plot(p,s+3*k,2.874f,side).Position;
            var dir=u*k;
            var basis=Frame(Flat(-v).Normalized(),Y);
            uint steel=Blend(0xdcdad4,0xfffcf8,r.Next());
            Stake(wood,foot-Y*.245f,foot+Y*r.Range(1.389f,1.489f),v,.126f,s+677*k);
            Vector3 Centre(float x,float h,float z=0)
                =>post.Lerp(foot,x/3)+v*z+Y*h;
            // Each return bend joins four straight tubes tangentially.
            const float edge=2.752f,nose=.071f,low=.211f,high=1.264f,radius=.122f;
            var loop=new Vector3[29];
            for(int j=0;j<4;j++){
                float cx=j==0||j==3?edge-radius:nose+radius;
                float cy=j<2?high-radius:low+radius;
                for(int l=0;l<=6;l++){
                    float a=PI*.5f*(j+l/6f);
                    loop[j*7+l]=Centre(cx+Cos(a)*radius,cy+Sin(a)*radius);
                }
            }
            loop[^1]=loop[0];
            zinc.Tube(loop,.029f,steel,12);
            for(int j=1;j<=3;j++){
                float y=Lerp(low,high,j*.25f);
                zinc.Rod(Centre(nose,y),Centre(edge,y),.021f,steel,9,false);
                foreach(float d in new[]{nose,edge}){
                    var at=Centre(d,y);
                    bolt.Torus(at+dir*(d==nose?.023f:-.023f),dir,.021f,.005f,0x928982,12,5);
                }
            }
            zinc.Rod(Centre(edge-.189f,low,.039f),Centre(nose+.258f,high,.039f),.024f,steel,10);
            foreach(float h in new[]{.331f,1.08f}){
                var hinge=Centre(2.84f,h,.083f);
                bolt.Box(foot+Y*h+v*.144f,V(.197f,.116f,.023f),steel,basis);
                for(int j=-1;j<=1;j+=2){
                    var pin=foot+Y*h+v*.154f+dir*(j*.063f);
                    iron.Rod(pin,pin+v*.009f,.021f,0x76746d,13);
                    bolt.Rod(pin+v*.009f,pin+v*.024f,.014f,0xcacac5,6);
                }
                bolt.Rod(hinge-Y*.114f,hinge+Y*.114f,.021f,0x726053,12);
                bolt.Rod(hinge-Y*.068f,hinge+Y*.068f,.034f,0xe7dcd1,12);
                bolt.Rod(hinge+Y*.099f,hinge+Y*.12f,.025f,0x784c38,12);
                bolt.Beam(foot+v*.148f+Y*h-dir*.082f,hinge,.035f,.09f,steel,Y);
                var join=Centre(edge,h);
                bolt.Beam(hinge,join,.042f,.086f,steel,Y);
                bolt.Rod(join-Y*.058f,join+Y*.058f,.037f,steel,14);
            }
            for(int j=0;j<127;j++){
                float shift=(s+3*k)+r.Range(-.77f,1.02f);
                float d=r.Range(2.018f,4.114f);
                if(Abs(shift-s)<2.57f)continue;
                var at=Plot(p,shift,d,side).Position;
                float h=r.Range(.221f,.74f)*(1-S(.341f,.946f,Abs(d-2.874f))*.71f);
                var t=RY(r.Next()*PI)*Basis.FromScale(V(h*1.41f,h,h*1.48f));
                var kind=j%14==2?Botany.Flowers[1+r.Pick(3)]:j%6==1?Botany.Tufts[r.Pick(8)]:"filament";
                p.Group.Place(kind,at,t,Blend(0xae996d,0xf6eec9,r.Next()));
            }
        }
        // Linked chain with a loose loop, retaining pin and enamel warning disc.
        var latch=post+Y*.831f;
        for(int j=0;j<22;j++){
            float a=j*Tau/22f;
            var centre=latch+u*(.128f*Cos(a))+v*(.074f*Sin(a))-Y*(.039f*Sin(a)*Sin(a));
            var face=j%2==0?Y:(u*Cos(a)+v*Sin(a)).Normalized();
            chain.Torus(centre,face,.021f,.0047f,0x694e37,11,5);
        }
        for(int j=0;j<6;j++){
            var pos=latch+v*.081f+u*.039f+Y*(-.049f-.032f*j);
            chain.Torus(pos,j%2==0?u:v,.021f,.0049f,0x63442d,11,5);
        }
        iron.Torus(latch+v*.086f-u*.032f-Y*.063f,v,.024f,.006f,0xa99f8c,13,6);
        bolt.Round(latch+v*.088f-u*.031f-Y*.099f,V(.054f,.056f,.032f),.005f,0xe7b259,2,Frame(-v,Y));
        var disc=post.Lerp(Plot(p,s+3,2.874f,side).Position,.886f)+v*.038f+Y*1.112f;
        zinc.Rod(disc-v*.038f,disc,.086f,0xfffaf4,19);
        var sign=p.Near["plain"];
        sign.Disk(disc+v*.001f,v,.086f,0x9b221b,24);
        sign.Disk(disc+v*.003f,v,.061f,0xffecdf,24);
    }
}
