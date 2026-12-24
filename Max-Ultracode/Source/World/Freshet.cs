using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Gravity-fed fringes of meltwater drop from an outward lip and land
    // against the next ledge. Find an exposed fall by intersecting the vertical
    // with the same design section used to build the irregular rock mesh.
    static bool DropAt(Surface face,int i,int j,Vector3 outwards,out Vector3 lower,out float height)
    {
        lower=default;height=0;
        int m=i*Ledge;
        Vector3 start=face.Points[m+j];
        float offset=start.Dot(outwards);
        float previous=0;
        for(int u=j-1;u>=0;u--){
            var step=face.Points[m+u];
            float dx=step.Dot(outwards)-offset;
            float limit=.075f+.064f*S(0,1.36f,start.Y-step.Y);
            if(dx>limit&&dx>previous+.0002f){
                var last=face.Points[m+u+1];
                lower=last.Lerp(step,Sat((limit-previous)/(dx-previous)));
                height=start.Y-lower.Y;
                return height>.544f&&height<6.57f&&lower.Y>.12f;
            }
            if(step.Y>start.Y+.15f)return false;
            previous=dx;
        }
        return false;
    }

    void Weep(Piece p,Surface face,float[] relief)
    {
        var water=p.Close["trickle"];
        var r=new Dice(6511+p.First*513);
        for(int from=5;from<2*Block-5;from+=21+r.Pick(14)){
            int best=0;
            float score=0;
            Vector3 foot=default;
            for(int i=from;i<Math.Min(2*Block-4,from+19);i++){
                float s=p.First+i*.5f;
                var q=route.Sample(s);
                for(int j=13;j<=34;j++){
                    int k=i*Ledge+j;
                    var pt=face.Points[k];
                    if(relief[k]<.36f||pt.Y>q.O.Y+12||pt.Y<q.O.Y+.426f)continue;
                    if(!DropAt(face,i,j,q.R,out Vector3 target,out float height))continue;
                    float fit=height*S(13,5,face.Tex[k].Y)*(.67f+.374f*face.Normals[k].Y);
                    if(fit<=score)continue;
                    best=k;score=fit;foot=target;
                }
            }
            if(best==0||score<.27f)continue;
            int x=best/Ledge,y=best%Ledge;
            var section=route.Sample(p.First+x*.5f);
            float offset=r.Range(.62f,.93f);
            int threads=r.Pick(13)+7;
            for(int n=0;n<threads;n++){
                float d=r.Range(-.57f,.57f)*offset;
                var start=OnGrain(face,x+d*2,y);
                var edge=OnGrain(face,x+d*2,y+1);
                var end=foot+(start-face.Points[best]);
                float h=start.Y-end.Y;
                float width=r.Range(.0038f,.0148f)*(n<3?1.64f:1);
                Vector3 side=(section.F+section.R*r.Range(-.58f,.57f)).Normalized();
                float run=r.Range(.013f,.18f);
                float rate=r.Range(.88f,1.12f);
                float phase=r.Next()*39;
                for(int j=-1;j<=9;j++){
                    float u=j/9f;
                    Vector3 pt;
                    if(j==-1)pt=edge-Y*.037f;
                    else if(j==9)pt=end-Y*.111f+section.R*run;
                    else pt=start.Lerp(end,u*u)+section.R*(.041f+run*u+.094f*Sin(u*PI))+Y*.032f;
                    float extra=width*(j==9?3.81f:1-.59f*Max(u,0));
                    float factor=j==9?1f:Sat(.12f+.874f*u);
                    float dist=u*Sqrt(h*.2041f)*rate;
                    int k=water.Vert(pt-side*extra,section.R,new(0,factor),White,new(phase,dist));
                    water.Vert(pt+side*extra,section.R,new(1,factor),White,new(phase,dist));
                    if(j>=0)water.Grid(k-2,k-1,k+1,k);
                }
            }
        }
    }

    void ShingleFan(Piece p)
    {
        var r=new Dice(p.First*37+316497);
        // Washed shingle at the toe and weathered, partially buried, slabs
        // in the ditch. Keep broad channels with no growth between fans.
        for(int i=0;i<741;i++){
            float s=p.First+r.Range(.02f,199.98f);
            if(Route.Depth(Route.Tunnels,s)>-12||BuildZone(s,4,-1))continue;
            if(Route.Depth(Route.Bridges,s)>-.45f)continue;
            float mask=SoundMask(s);
            float d=r.Range(.78f,4.83f);
            var ground=Plot(p,s,d,-1);
            if(ground.Position.Y<.043f)continue;
            float channel=Noise(s*.188f+.13f*d,d*.83f);
            float patch=S(.21f,.66f,channel*.89f+mask*.27f);
            if(!r.Coin(patch*.85f+.063f))continue;
            var q=route.Sample(s);
            if(q.O.Y-ground.Position.Y>6)continue;
            var root=RootPlane(p,s,d,-1,ground.Position);
            if(d>1.75f&&r.Coin(.514f)){
                float scale=r.Range(.207f,.845f)*(.471f+.534f*patch);
                float l=r.Range(.12f,.72f);
                var basis=root*Rot(r.Range(-.327f,.533f),r.Next()*Tau,r.Range(-.272f,.218f));
                var pose=basis*Basis.FromScale(V(scale,scale*l,r.Range(.464f,.986f)*scale));
                p.Group.Place(Shards[r.Pick(Shards.Length)],new Transform3D(pose,ground.Position-Y*.039f),
                    new Color(r.Range(.21f,.72f),r.Range(.746f,1.1f),1,1));
            }
            for(int j=0;j<4;j++){
                float t=Math.Clamp(s+r.Range(-.417f,.492f),p.First+.03f,p.First+199.97f);
                float b=Max(.542f,d+r.Range(-.435f,.414f));
                var shore=Plot(p,t,b,-1);
                var tilt=RootPlane(p,t,b,-1,shore.Position);
                float small=r.Range(.68f,1.69f);
                string name=r.Pick(11) switch{
                    0 when b>1.56f=>"polypody0",1 when b>1.1f=>"curled0",2 when b>1.1f=>"rush",
                    3 or 4 or 5 or 6=>"chips",_=>"autumn"};
                uint tone=Blend(0x9a8f7a,0xfffcf8,r.Next());
                if(name=="autumn")tone=Blend(0x9f8461,0xffffb1,r.Next());
                if(name=="chips")small*=1.33f;
                if(name=="polypody0")small*=.738f;
                var mat=tilt*RY(r.Next()*Tau)*Basis.FromScale(Vector3.One*small);
                p.Group.Place(name,shore.Position+Y*.006f,mat,tone);
            }
        }
    }
}
