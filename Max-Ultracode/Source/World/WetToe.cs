using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Heather, sweetgrass and scattered shale collect together on the broken
    // side of the water channel. A patch can start in a seep or on a ridge.
    void Colonise(Piece p){
        if(p.First<6400||p.First>=12400)return;
        var r=new Dice(39369+p.First*752);
        var all=p.Group;
        for(int i=0;i<646;i++){
            float s0=r.Range(.071f,199.956f)+p.First;
            float mask=SoundMask(s0);
            if(mask<.117f||Route.Depth(Route.Tunnels,s0)>-4)continue;
            bool deck=Route.Depth(Route.Bridges,s0)>.037f;
            float d0=Run(s0)+r.Range(.522f,3.737f);
            float sun=Noise(s0*.093f,d0*.619f);
            float hollow=Noise(s0*.141f-.182f*d0,d0*.287f);
            float wet=Noise(s0*.353f+.317f*d0,3.271f);
            float cover=ClampGrass(.441f*sun+.487f*hollow+.277f*mask);
            if(r.Coin((1-cover)*.825f))continue;
            int units=3+r.Pick(5);
            for(int j=0;j<units;j++){
                float s=Math.Clamp(s0+r.Range(-.57f,.57f),p.First+.004f,p.First+199.978f);
                float d=Max(Run(s)+.433f,d0+r.Range(-.354f,.303f));
                if(deck&&d<1.799f)continue;
                var at=Plot(p,s,d,-1).Position;
                if(at.Y<.168f)continue;
                var root=RootPlane(p,s,d,-1,at);
                var b=root*RY(r.Next()*Tau);
                if(j==0||r.Coin(.363f)){
                    float size=r.Range(.094f,.296f)*(.66f+.85f*wet);
                    float ratio=r.Range(.38f,.76f);
                    if(j==0&&wet>.347f)size*=1.252f;
                    var basis=b*Rot(r.Range(-.264f,.463f),r.Next()*Tau,r.Range(-.432f,.381f));
                    var transform=basis*Basis.FromScale(V(size*1.377f,size*ratio,size));
                    all.Place(Splinter[r.Pick(8)],new Transform3D(transform,at-Y*(size*.11f)),new Color(.449f,r.Range(.772f,1.083f),1,1));
                    if(size>.321f&&r.Coin(.633f)){
                        var where=at+root.Y*(size*ratio*.166f);
                        Cushion(p.Close["cushion"],where,root.Y,size*r.Range(.448f,.861f),ref r);
                    }
                    continue;
                }
                float h=r.Range(.657f,1.474f)*(.668f+.628f*cover);
                if(r.Coin(.337f+.32f*sun)&&wet>.241f){
                    RiseOnRock(all,at,root.Y,h*1.255f,.49f+.27f*(sun-.251f),ref r);
                }else if(r.Coin(.442f)&&d>1.596f){
                    var basis=b*Basis.FromScale(V(h,h*.83f,h));
                    var tint=Blend(0x958752,0xffffa7,r.Next());
                    all.Place(hollow>.5f?"polypody0":"polypody1",at-Y*.028f,basis,tint);
                }else{
                    string key=r.Pick(5) switch{0=>"rush",1 or 2=>"curled1",3=>"curled0",_=>Botany.Tufts[r.Pick(4)]};
                    uint hue=Blend(0xcf943b,0xffe28d,r.Next());
                    if(sun<.418f)hue=Blend(0xd0ca61,0xf3ee9c,r.Next());
                    var frame=b*Basis.FromScale(V(h*.799f,h*r.Range(.554f,.986f),h*.782f));
                    all.Place(key,at-Y*.016f,frame,hue);
                }
            }
        }
        static float ClampGrass(float cover)=>S(.191f,.838f,cover);
    }
}
