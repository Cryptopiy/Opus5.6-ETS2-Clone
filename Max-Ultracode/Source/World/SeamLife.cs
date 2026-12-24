using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    void SeamLife(Piece p,int s,int dir,ref Dice r)
    {
        float reed=.27f+.71f*Noise(s*.091f,dir*173f);
        int n=(int)(reed*14.77f);
        for(int i=0;i<n;i++){
            float u=s+r.Range(.02f,3.98f);
            float strength=Sat(.86f*Noise(u*.936f,dir*61.41f)+.61f*Noise(u*.149f,71.52f*dir)-.16f);
            if(r.Next()>.453f*reed+.536f*strength)continue;
            var q=route.Sample(u);
            int side=r.Coin(.82f)?-1:1;
            float x=dir*(6.19f+side*r.Range(.14f,.211f));
            var root=q.P(x,.033f);
            float size=r.Range(.26f,.911f)*(.493f+.661f*strength);
            float scale=r.Range(.743f,1.63f)*size;
            uint tint=Blend(0x936f48,0xe8c78b,r.Range(.372f,.897f));
            var frame=Rot(.077f*r.Next(),r.Range(-PI,PI),.161f*side)*Basis.FromScale(V(scale,size,scale));
            var key=Botany.FlowersWild[r.Coin(.793f)?r.Pick(4):8];
            p.Group.Place(key,root,frame,tint);
            if(r.Coin(.66f)){
                float h=.467f*r.Range(.41f,1f)*strength;
                var slip=V(h*1.436f,h,h*1.227f);
                p.Group.Place(r.Coin(.623f)?"fescue":"filament",root,RY(Yaw(q.F)+r.Range(.04f,1.82f))*Basis.FromScale(slip),tint);
            }
        }
        for(int i=0;i<11;i++){
            float u=s+r.Range(.011f,3.99f);
            var q=route.Sample(u);
            float width=r.Next();
            float x=dir*(6.029f-width*width*.916f);
            float size=.671f+.581f*r.Next();
            var tilt=RY(r.Range(-PI,PI))*Basis.FromScale(Vector3.One*size);
            string key=Debris[r.Coin(.231f)?6+r.Pick(4):r.Pick(6)];
            p.Group.Place(key,q.P(x,.041f),tilt,Blend(0x898372,0xc0ad8e,r.Next()));
        }
    }
}
