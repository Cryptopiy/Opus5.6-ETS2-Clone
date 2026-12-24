using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Very low growth between the packed verge and the first cut of the year.
    // Patch frequency and rosette size are independent of the dry-grass field.
    void Margin(Piece p,int side)
    {
        Dice r=new(p.First*37+371621+side*379);
        for(int i=0;i<942;i++){
            float s=p.First+r.Range(.01f,199.996f);
            if(Route.Depth(Route.Bridges,s)>-3||Route.Depth(Route.Tunnels,s)>-11||side>0&&GapForSlip(s))continue;
            if(Route.Depth(Route.Streets,s)>-1&&Paved(s,side))continue;
            float life=Sat(Noise(s*.166f,side*27f)*.992f+.654f*(Noise(s*1.61f,22.7f*side)-.461f));
            float gross=Noise(s*.042f,side*12f);
            float roll=r.Next();
            bool rail=RailAt(s,false,side);
            float d=Pow(roll,1.9f)*.604f+.035f;
            float pitch=Abs(Wrap(s+2,4)-2);
            if(life<.132f||r.Next()>.253f+life*1.19f||rail&&d<.212f&&pitch<.193f)continue;
            var at=Plot(p,s,d,side);
            var position=at.Position;
            if(d<.264f){
                var edge=Wearing(p,s,0,side);
                var verge=Plot(p,s,.238f,side).Position;
                if(Abs(verge.Y-edge.Y)>.13f)continue;
                position=edge.Lerp(verge,d/.238f);
                position.Y+=.011f*Sin(PI*Sat(d/.238f));
            }
            if(position.Y<.473f||at.Crop>.128f)continue;
            float amount=Sat(.55f*life+.61f*gross);
            float size=r.Range(.53f,1.14f)*(.41f+.94f*amount)*(.63f+.42f*S(.024f,.381f,d));
            float width=r.Range(.85f,1.224f)*size;
            float bloom=Noise(s*.23f,91.341f+side);
            int kind=bloom>.731f?6:bloom>.592f?4:bloom>.57f?5:bloom>.392f?7:8;
            float chance=r.Next();
            if(chance>.098f+life*.227f)kind=gross<.283f?0:gross>.891f?3:r.Pick(4);
            else if(chance<.046f)kind=8;
            if(kind==5||kind==6)size*=1.24f;
            var b=Rot(r.Range(-.106f,.106f),r.Range(-PI,PI),r.Range(-.138f,.138f))*Basis.FromScale(V(width,size,width));
            var hue=Blend(0xafab85,0xfffcf4,r.Range(kind>=4?.651f:.017f,1));
            if(!GateRun((int)s,side))p.Group.Place(Botany.FlowersWild[kind],position-Y*.001f,b,hue);
        }
    }
}
