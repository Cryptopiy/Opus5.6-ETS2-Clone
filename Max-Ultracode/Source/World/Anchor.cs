using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Each retaining shoe sits on its own precast block. Local +X faces traffic.
    // The channel, drop bracket and sole plate have separate thicknesses.
    static void Supports(Materials mats,Instances items)
    {
        foreach(string role in new[]{"bracket","plinth","fixing"}){
            var surface=mats.Custom(role,"anchor");
            surface.SetShaderParameter("kind",role=="bracket"?0:role=="plinth"?1:2);
            surface.SetShaderParameter("coating",mats.Tex("zinc.png"));
            surface.SetShaderParameter("oxidised",mats.Tex("oxidation.jpg"));
            surface.SetShaderParameter("speck",mats.Tex("pitted.png"));
            surface.SetShaderParameter("form",mats.Tex("slab.jpg"));
            surface.SetShaderParameter("water",mats.Tex("beading.png"));
            surface.SetShaderParameter("freckle",mats.Tex("noise.png"));
        }
        Model anchor=new();
        var leg=anchor["bracket"];
        // The pad goes through the 43 mm difference in level between the finished
        // course and its subgrade. Bushes are seated above the heel of the weld.
        anchor["plinth"].Round(V(0,-.045f,.0f),V(.317f,.147f,.368f),.012f,0xaeaca1,1);
        leg.Round(V(0,.044f,.0f),V(.257f,.031f,.309f),.004f,0x959995,1);
        leg.Box(V(.067f,.419f,0),V(.012f,.724f,.126f),0x969b9a);
        for(int i=-1;i<=1;i+=2){
            leg.Box(V(.001f,.419f,.067f*i),V(.145f,.724f,.012f),0x8c9394);
            leg.Box(V(-.066f,.419f,.053f*i),V(.011f,.724f,.027f),0x747a7b);
        }
        leg.Box(V(.088f,.674f,0),V(.05f,.172f,.111f),0x797e7a);
        items.Add("anchor",anchor,606);
        Model kit=new();
        var nuts=kit["fixing"];
        var zinc=kit["bracket"];
        // Shared backing plate is clamped between the web of the rolled
        // barrier and its channel. The lower anchor bolts have deformed tips.
        zinc.Round(V(.080f,.659f,0),V(.019f,.241f,.263f),.006f,0x959b99,1);
        for(int i=-1;i<=1;i+=2){
            for(int j=-1;j<=1;j+=2){
                var seat=V(.071f,.659f+.05f*i,.092f*j);
                nuts.Rod(seat-X*.021f,seat+X*.069f,.0118f,0x746c5d,9);
                nuts.Lathe(seat,-X,[(-.001f,.024f),(.0038f,.025f),(.0051f,.024f),(.0051f,.011f)],0x696759,13);
                nuts.Lathe(seat,-X,[(.005f,.0164f),(.007f,.0199f),(.018f,.0199f),(.02f,.0176f),(.02f,.008f)],0xb1a598,6,false);
                nuts.Lathe(seat,-X,[(.0198f,.0123f),(.0274f,.0117f),(.0293f,.0095f),(.0293f,.0009f)],0xaaa79c,10);
            }
            // The dark slit under the folded lip has a rolled edge on either side.
            float yc=i<0?.524f:.719f;
            var back=V(-.067f,yc,0);
            zinc.Box(back,V(.0117f,.111f,.086f),0x9ea39e);
            var line=back-X*.00616f;
            nuts.Box(line,V(.002f,.049f,.016f),0x181816);
            for(int j=-1;j<=1;j+=2){
                var edge=line+Y*.0245f*j;
                nuts.Disk(edge-X*.0011f,-X,.008f,0x141413,10);
                zinc.Rod(line+V(-.001f,-.024f,.008f*j),line+V(-.001f,.024f,.008f*j),.0014f,0x958e83,6);
            }
        }
        for(int i=-1;i<=1;i+=2){
            var edge=V(-.069f,.06f,.067f*i);
            zinc.Rod(edge,edge+X*.137f,.0095f,0x8c8d89,7,false);
            for(int j=-1;j<=1;j+=2){
                var p=V(.077f*j,.0589f,.112f*i);
                nuts.Lathe(p,Y,[(0,.029f),(.0038f,.029f),(.0054f,.027f),(.0054f,.006f)],0x69675f,14,false);
                nuts.Lathe(p,Y,[(.004f,.0189f),(.0061f,.0216f),(.0228f,.0216f),(.0261f,.0186f),(.0261f,.009f)],0x9b9586,6,false);
                nuts.Lathe(p,Y,[(.024f,.0125f),(.042f,.0125f),(.045f,.0109f),(.045f,.0002f)],0x908978,12);
            }
        }
        zinc.Rod(V(.067f,.061f,-.062f),V(.067f,.061f,.063f),.009f,0x818682,8,false);
        items.Add("anchor_nuts",kit,91,0,Godot.GeometryInstance3D.ShadowCastingSetting.On,VehicleArt.Fine);
        const int slots=Route.Len/4;
        byte[] strip=new byte[slots*4];
        for(int i=0;i<slots;i++){
            int s=i*4;
            static byte Plate(int t,int side,bool divider)=>RailAt(t+1,divider,side)&&RailAt(Route.Mod(t-1),divider,side)?(byte)255:(byte)0;
            strip[4*i]=Plate(s,1,false);
            strip[4*i+1]=Plate(s,-1,false);
            strip[4*i+2]=Precast(s+1)?(byte)0:Plate(s,1,true);
            strip[4*i+3]=Route.Depth(Route.Tunnels,s)<-12&&Route.Depth(Route.Bridges,s)<-3&&Route.Depth(Route.Streets,s)<-3&&!Spur.Mouth(s)?(byte)255:(byte)0;
        }
        using var img=Image.CreateFromData(slots,1,false,Image.Format.Rgba8,strip);
        mats.ShaderMat("road").SetShaderParameter("posts",ImageTexture.CreateFromImage(img));
    }
}
