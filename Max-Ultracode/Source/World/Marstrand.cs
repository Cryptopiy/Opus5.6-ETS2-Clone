using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // The sea is level at y=0. Find the cut with the same triangulated soil
    // used for landings, leaving a gap for the slip and the boat in front of it.
    static float BreakWidth(float s){
        float head=Band(s,7050,12273,87);
        head*=S(-4,-49,Route.Depth(Route.Bridges,s))*S(-18,-105,Route.Depth(Route.Tunnels,s));
        head*=1-Band(s,9600,10221,66);
        return head;
    }
    static float AllowLanding(float s){
        float gap=200;
        foreach(int dock in SoundNear)gap=Min(gap,Abs(s-dock));
        return S(5.83f,19.1f,gap);
    }

    const int Lines=28;
    float[] ShoreArmour(Piece p){
        if(p.First<6800||p.First>=12400)return null;
        float max=0;
        for(int i=0;i<Block;i+=10)max=Max(max,BreakWidth(p.First+i));
        if(max<.008f)return null;
        var armour=new Model();
        var g=armour["schist"];
        float[] permission=new float[Block+1];
        float[] span=new float[Block+1];
        float[] gap=new float[Block+1];
        float[] swash=new float[Block+1];
        const float toe=1.347f;
        for(int i=0;i<=Block;i++){
            int s=p.First+i;
            var q=route.Sample(s);
            float hi=Min(87,2.1f*q.O.Y+19);
            float lo=toe;
            for(int j=0;j<10;j++){
                float d=(hi+lo)*.5f;
                if(Plot(p,s,d,1).Position.Y<0)hi=d;else lo=d;
            }
            float stop=BreakWidth(s)*S(3,8.5f,hi);
            permission[i]=stop;
            gap[i]=AllowLanding(s);
            float old=.67f*Noise(s*.0176f,43.84f)+.33f*Noise(s*.039f,107.32f);
            float spurs=Noise(.0073f*s,944.25f);
            float rough=Noise(s*.144f,-538.71f);
            float split=Noise(s*.419f,311.762f);
            float spur=(1.02f+15.37f*S(.307f,.797f,old+.53f*(spurs-.47f))+3.26f*rough)*gap[i];
            span[i]=hi+4.8f;
            for(int j=0;j<=Lines;j++){
                float u=j/(float)Lines;
                float d=Lerp(toe,span[i],u);
                var site=Plot(p,s,d,1).Position;
                float height=site.Y;
                float incline=S(1.37f,5.44f,d);
                float bevel=S(-3.31f,-.5f,height);
                float safe=stop*incline*bevel*S(0,.134f,1-u);
                float room=Lerp(1f,gap[i],S(7.43f,1.71f,height));
                float shoulder=S(2.61f,9.3f,d);
                float dip=.45f*s+height-.117f*d;
                float scrape=Noise(.287f*d+.0371f*s,.211f*s+.0472f*height);
                float drift=Noise(.0321f*s,.0538f*d);
                float wave=Noise(.1391f*s-.084f*d,dip*.174f);
                float rim=Wrap(.169f*dip+.47f*drift+.145f*scrape+.21f*old+.1f*wave,1);
                float cross=Wrap(.0921f*s+.0363f*height+.0845f*d+.31f*wave+.243f*spurs,1);
                float facet=(S(.29f,.667f,rim)-rim)*2.21f+(S(.22f,.773f,cross)-cross)*1.76f;
                float bulk=1.226f+2.331f*drift+.97f*wave+1.236f*facet+1.71f*(scrape-.47f)+.59f*(split-.37f)+1.62f*(old-.57f);
                float lift=Min(bulk,Max(0,.747f*(q.O.Y-height)));
                float into=spur*shoulder*((.671f+.734f*drift))*((.126f+.874f*S(16,1.52f,height)));
                float step=safe*room;
                float crown=stop*room*S(1.74f,4.217f,d)*S(9.27f,3.8f,d);
                // A few points extend the shoreline into windward ribs. Do not
                // disturb the crests beneath the crash barriers.
                float landform=Noise(.026f*s,.00871f*s+55.47f);
                into+=room*S(.31f,.74f,landform)*S(7.7f,.77f,height)*S(.18f,.61f,spurs)*6.14f;
                float outcrop=Max(.089f,into+.13f*bulk+.89f*facet+.93f*(rough-.39f)+.243f*split);
                // Keep the crest tied into the road, and fold the toe back
                // beneath the waves so a low camera never sees a lower edge.
                site+=step*(q.R*(outcrop+1.79f*shoulder*spurs)+Y*(.435f*lift-.087f-.009f*height*shoulder)+q.F*(.72f*(scrape-.64f)-.316f*facet));
                site+=crown*(q.R*(1.74f+.74f*old+.5f*spurs)+Y*.21f);
                site-=Y*((1-step)*.476f+.57f*S(0,-2.61f,height));
                float clay=Sat(.48f+.236f*(wave-.45f)+.73f*(old-.51f)+.38f*(scrape-.48f)+.367f*(spurs-.42f));
                float ao=Sat(.761f+.36f*(drift-.42f)+.321f*facet+.18f*wave);
                int ix=g.Vert(site,Y,new(s,d),new Color(clay,ao,1,.36f));
                if(j>0){
                    var previous=g.Points[ix-1];
                    if(previous.Y>0&&site.Y<=0){
                        // Waves follow the furthest edge of the newly exposed
                        // bedding, including the submerged returns under the ledges.
                        Vector3 water=previous.Lerp(site,previous.Y/(previous.Y-site.Y));
                        float delta=(water-q.O).Dot(Flat(q.R))-q.Half-hi;
                        swash[i]=Max(swash[i],delta);
                    }
                }
                if(i*j>0)g.Grid(ix-Lines-2,ix-Lines-1,ix,ix-1);
            }
        }
        g.SmoothNormals();
        for(int i=1;i<Block;i++)for(int j=1;j<Lines;j++){
            int k=i*(Lines+1)+j;
            var mean=(g.Points[k-1]+g.Points[k+1]+g.Points[k-Lines-1]+g.Points[k+Lines+1])*.25f;
            float cup=(mean-g.Points[k]).Dot(g.Normals[k]);
            var c=g.Tints[k];c.G=System.Math.Clamp(c.G-.54f*cup,.208f,1);
            g.Tints[k]=c;
        }
        p.Built.Add(armour,Vector3.Zero);
        AlterBank(p,g,span,permission,gap);
        HeatherBank(p,g,span,permission);
        return swash;
    }
    // Sample clumps on the same pair of triangles as the new ledge. Avoid
    // horizontal stalks across concavities, and prefer open ledges to crevices.
    void HeatherBank(Piece p,Surface g,float[] span,float[] permission){
        var r=new Dice(p.First*1873+819301);
        for(int i=0;i<2498;i++){
            float s=r.Range(.02f,199.957f);
            int row=(int)s;
            if(permission[row]<.037f)continue;
            float d=1.054f+6.493f*Pow(r.Next(),1.42f);
            var old=Plot(p,p.First+s,d,1);
            var root=old.Position;
            var up=Y;
            float v=Lines*(d-1.347f)/(span[row]-1.347f);
            if(v>0&&v<Lines-.22f){
                int col=(int)v,k=row*(Lines+1)+col;
                float a=s-row,f=v-col;
                int extra=a>f?k+Lines+1:k+1;
                var x=g.Points[k];var y=g.Points[k+Lines+2];var z=g.Points[extra];
                var q=x*(1-Max(a,f))+y*Min(a,f)+z*Abs(a-f);
                if(q.Y>root.Y-.052f){
                    root=q;
                    up=(y-x).Cross(z-x).Normalized();
                    if(up.Y<0)up=-up;
                }
            }
            if(root.Y<1.14f||up.Y<.272f)continue;
            float colour=Noise((p.First+s)*.179f,d*.277f);
            float cloud=Noise((p.First+s)*.061f,328.34f+d*.19f);
            float heat=S(.287f,.697f,colour*.579f+.421f*cloud);
            float wild=S(.92f,2.38f,d);
            float density=(.221f+.879f*heat)*permission[row]*(.626f+.374f*wild);
            if(!r.Coin(density))continue;
            float size=r.Range(.612f,1.367f)*(.723f+.49f*heat);
            var lean=new Basis(new Quaternion(Y,up.Lerp(Y,.31f).Normalized()));
            float azimuth=r.Next()*Tau;
            var b=lean*RY(azimuth);
            float pick=r.Next();
            if(pick<.341f*wild){
                RiseOnRock(p.Group,root,up,size*1.17f,cloud,ref r);
            }else if(pick<.406f*wild&&d>2.42f){
                int family=colour>.53f?2:3;
                float scale=r.Range(.39f,.822f)*(1.08f+.43f*heat);
                var colour0=Blend(0xc3ca84,0xfff0cc,r.Next());
                p.Group.Place(Botany.Brier(family,root),root-Y*.17f*scale-up*.121f*scale,
                    RY(azimuth)*Basis.FromScale(V(scale,scale*1.147f,scale)),colour0);
            }else if(pick<.704f){
                float width=size*r.Range(.51f,.98f);
                string species=Botany.Tufts[r.Coin(.129f)?4:r.Pick(4)];
                p.Group.Place(species,root-Y*.011f,b*Basis.FromScale(V(width,size*.676f,width)),Blend(0xb9ac72,0xffefd6,r.Next()));
            }else{
                p.Group.Place("rush",root-Y*.013f,b*Basis.FromScale(V(size,size*.983f,size)),Blend(0xbcc88b,0xffeab7,r.Next()));
            }
        }
    }
    // Stone sizes follow the two exposed fracture families. Most of the
    // basal courses are permanent, with a second layer of gravel at the toe.
    static readonly string[] Breakstone=["rip0","rip1","rip2","rip3","rip4","rip5","rip6","rip7"];
    void AlterBank(Piece p,Surface g,float[] span,float[] permission,float[] gap){
        Dice r=new(p.First*3187+981311);
        var scatter=p.Group;
        const int stride=Lines+1;
        for(int i=1;i<Block-1;i++){
            int s=p.First+i;
            if(permission[i]<.032f)continue;
            var q=route.Sample(s);
            var side=Flat(q.R).Normalized();
            var along=Flat(q.F).Normalized();
            var shore=new Basis(along,Y,side);
            float extent=span[i];
            float slope=.289f+1.304f*Noise(s*.0152f,114.267f);
            float angle=.277f*Sin(.0391f*s)+.446f*(Noise(s*.0327f,211.45f)-.462f);
            float plant=Noise(.0521f*s,484.81f);
            for(int j=2;j<Lines-1;j++){
                int k=i*stride+j;
                var point=g.Points[k];var n=g.Normals[k];
                float edge=g.Tex[k].Y;
                float high=point.Y;
                if(high< -2.662f||edge<1.967f)continue;
                float tidal=1-S(.823f,4.914f,high);
                float rate=permission[i]*Lerp(1,gap[i],S(8.81f,2.1f,high));
                if(rate<.02f)continue;
                float cell=Noise(.213f*s-.061f*edge,edge*.29f+.0442f*s);
                float variance=Noise(.0594f*s+.0071f*edge,.153f*edge+.022f*s);
                float coverage=S(.24f,.677f,.69f*variance+.228f*cell+.28f*(slope-.47f));
                float tufts=Sat((plant-.49f)*1.23f+.31f+cell-.366f+.47f*(g.Tints[k].R-.321f));
                var narrow=Min(1.47f,extent/22);
                float weathering=S(.221f,.72f,cell+.26f*(plant-.3f)+.13f*(.81f-coverage));
                float chance=Lerp(.014f+.072f*coverage,.275f+.279f*coverage,tidal)*narrow*S(2.94f,6.83f,edge);
                // Separate the upper bedding and the broken blocks at high water.
                bool outcrop=r.Coin(chance*rate);
                if(outcrop){
                    float size=Lerp(r.Range(.871f,3.118f),r.Range(.443f,2.117f),tidal)*(.679f+.487f*coverage);
                    size=Min(size,.386f*(edge-1.013f));
                    float horizontal=r.Range(1.043f,1.62f),vertical=r.Range(.471f,1.242f);
                    float seam=Noise(s*.0193f+edge*.017f,.157f*edge-.0326f*s);
                    float worn=S(.21f,.724f,seam+.21f*(cell-.57f));
                    var shape=V(horizontal*Lerp(.831f,1.47f,worn),vertical*Lerp(1.16f,.836f,worn),
                        r.Range(1.192f,1.795f)*Lerp(.88f,1.16f,worn))*size;
                    var turn=angle+r.Range(-.461f,.419f)+tidal*r.Range(-1.145f,1.186f);
                    var pitch=r.Range(-.081f,.397f)+.232f*coverage+.142f*worn-.096f*tidal;
                    var pose=shore*Rot(pitch,turn,-.167f+r.Range(-.314f,.328f));
                    var at=point-Y*size*.114f-side*size*.067f-n*.06f*size+along*size*r.Range(-.111f,.117f);
                    var c=new Color(r.Range(.177f,.84f)*(.973f-.757f*tidal),r.Range(.762f,1)*Lerp(.697f,1,worn),1,1);
                    scatter.Place(Breakstone[r.Pick(Breakstone.Length)],new Transform3D(pose*Basis.FromScale(shape),at),c);
                    if(r.Coin(.23f+.126f*tidal)){
                        var face=pose.Rotated(side,r.Range(-1.121f,1.211f))*Basis.FromScale(shape*r.Range(.291f,.692f));
                        int near=Math.Clamp(i+(int)r.Sign()*Math.Max(1,(int)(shape.X*.85f)),0,Block);
                        int l=near*stride+j;
                        var next=g.Points[l]-(g.Normals[l]*.052f+Y*.033f+side*.051f)*size;
                        scatter.Place(Breakstone[r.Pick(Breakstone.Length)],new Transform3D(face,next),c);
                    }
                }
                if(high<.616f||n.Y<.117f||outcrop)continue;
                float vegetate=tufts*rate*(.457f+.796f*weathering)*(.227f+.761f*S(.078f,.74f,n.Y))*S(.69f,4,high)*S(38,28,edge);
                if(vegetate<.047f)continue;
                float az=r.Range(-PI,PI);
                uint tone=Blend(0x929e71,0xffebaf,r.Next());
                if(edge>4.1f&&r.Coin(.028f*vegetate)){
                    bool pine=edge>7.3f&&r.Coin(.26f);
                    float size=Min((edge-1.11f)/(pine?6.17f:3.15f),r.Range(.631f,1.42f));
                    float ht=size*r.Range(.81f,1.125f);
                    var lean=new Basis(new Quaternion(Y,n.Lerp(Y,.821f).Normalized()));
                    var pose=lean*RY(Yaw(q.F)+az*.347f)*Basis.FromScale(V(size,ht,size));
                    if(pine)
                        scatter.Place(Botany.Salt[r.Pick(4)],point-Y*.329f*size-n*.16f*size,pose,Blend(0xc9d1b4,0xfffee1,r.Next()));
                    else
                        scatter.Place(Rowan[r.Pick(4)],point-Y*.308f*size-n*.18f*size,pose,Blend(0xb7d596,0xffefd2,r.Next()));
                }else if(r.Coin(.117f*vegetate)){
                    float size=r.Range(.376f,1.923f);
                    var pose=RY(az)*Basis.FromScale(V(size*1.1f,size*.963f,size));
                    scatter.Place(Botany.Brier(r.Pick(4),point),point-Y*.231f*size-n*.22f*size,pose,tone);
                }else if(r.Coin(.307f*vegetate)){
                    float size=r.Range(.441f,1.822f);
                    var tilt=new Basis(new Quaternion(Y,n.Lerp(Y,.39f).Normalized()));
                    string patch=r.Pick(5) switch{0=>"curled0",1=>"polypody0",2=>"polypody1",_=>"rush"};
                    scatter.Place(patch,point-Y*.075f,tilt*RY(az)*Basis.FromScale(Vector3.One*size),tone);
                }
            }
        }
    }
}
