using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // The tarmac is 25 vertices across at two-metre stations. A bevel of
    // broken aggregate connects its rim to the sampled verge, including cuttings.
    void Ravel(Piece p,int side)
    {
        if(p.First>=12400&&p.First<16000)return;
        var edge=p.Near["granular"];
        bool last=false;
        for(int i=0;i<=Block*6;i++){
            float s=p.First+i*(1f/6f);
            if(Route.Depth(Route.Bridges,s)>-.74f||Route.Depth(Route.Tunnels,s)>-6||
                    side>0&&GapForSlip(s)||Route.Depth(Route.Streets,s)>-1&&Paved(s,side)){last=false;continue;}
            var at=Wearing(p,s,0,side);
            float small=Hash((int)Round(6*s)+826*side);
            float wave=Noise(s*.94f,31*side);
            float width=.092f+.154f*wave+.084f*small;
            var ground=Plot(p,s,width,side).Position;
            if(Abs(ground.Y-at.Y)>.18f){last=false;continue;}
            var point=at.Lerp(ground,.41f)+Y*(.013f*wave+.014f*small-.003f);
            int k=edge.Vert(at-Y*.002f,Y,new(0,s),0x726660,new(0,0));
            edge.Vert(point,Y,new(width*.41f,s),0x978573,new(.41f,0));
            edge.Vert(ground-Y*.0086f,Y,new(width,s),0x978e7e,new(1,0));
            if(last){
                edge.Grid(k-3,k-2,k+1,k,side<0);edge.Grid(k-2,k-1,k+2,k+1,side<0);
            }
            last=true;
        }
        edge.SmoothNormals();
        Dice r=new(p.First*524+10136+side*337);
        for(int i=0;i<1112;i++){
            float s=p.First+r.Range(.02f,199.996f);
            if(Route.Depth(Route.Bridges,s)>-4||Route.Depth(Route.Tunnels,s)>-7||side>0&&GapForSlip(s))continue;
            var q=route.Sample(s);
            bool town=Route.Depth(Route.Streets,s)>0;
            bool paved=town&&Paved(s,side);
            bool leaf=r.Coin(town?.663f:.116f);
            float patch=Noise(.73f*s,47*side);
            float grit=Sat(.27f+.71f*patch+.329f*(Noise(s*3.48f,88)-.43f));
            float field=r.Next();
            if(field>grit*.967f||paved&&!leaf||paved&&field>.32f)continue;
            float a=r.Next();
            float limit=leaf?.247f+.85f*q.Shoulder:Min(.661f,q.Shoulder*.921f);
            float inward=.047f+Pow(a,2.77f)*limit*(.34f+.95f*patch);
            float pitch=Wrap(s+2,4)-2;
            if(inward<.29f&&Abs(pitch)<.29f&&RailAt(s,false,side))continue;
            float size=r.Range(.62f,1.127f)*(.77f+.37f*grit);
            int id=leaf?6+r.Pick(4):r.Pick(field>.453f&&inward<.158f?6:4);
            var position=Wearing(p,s,inward,side);
            var b=Camber(p,s,inward,side);
            var frame=b*RY((r.Coin(.5f)?PI:0)+r.Range(-.57f,.57f))*Basis.FromScale(Vector3.One*size);
            var colour=Blend(0xababab,0xfffcf4,r.Next());
            p.Group.Place(Debris[id],position,frame,colour);
        }
        for(int i=0;i<649;i++){
            float s=p.First+r.Range(.003f,199.99f);
            if(Route.Depth(Route.Bridges,s)>-5||Route.Depth(Route.Tunnels,s)>-14||side>0&&GapForSlip(s))continue;
            if(Route.Depth(Route.Streets,s)>-1&&Paved(s,side))continue;
            float strength=Noise(.137f*s,291.7f*side);
            if(strength<.259f||r.Next()>.205f+strength*.859f)continue;
            float d=r.Range(.163f,.817f);
            if(d<.299f&&Abs(Wrap(s+2,4)-2)<.253f&&RailAt(s,false,side))continue;
            var q=Plot(p,s,d,side);
            if(q.Position.Y<1||q.Crop>.06f)continue;
            float sprawl=Noise(s*.695f,d+113.13f);
            float size=r.Range(.132f,.467f)*(.442f+.793f*strength)*(.38f+.86f*sprawl);
            var tint=Blend(0x947b54,0xffefbf,r.Range(.519f,1));
            float width=size*r.Range(.899f,1.647f);
            float z=r.Next();
            int flower=strength>.541f?1:sprawl>.44f?3:2;
            string name=z<.058f?Botany.Flowers[flower]:z<.42f?"oat":z<.65f?"filament":z<.814f?"fescue":Botany.Tufts[r.Pick(5)];
            var frame=Rot(r.Range(-.13f,.13f),r.Range(-PI,PI),r.Range(-.174f,.174f))*Basis.FromScale(V(width,size,width));
            if(!GateRun((int)s,side))p.Group.Place(name,q.Position-Y*.013f,frame,tint);
        }
    }
}
