using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;

namespace Kammweg;
public sealed partial class Streaming
{
    // Light long-range crowns for the horizon. Roots are reconstructed from the
    // triangles of each particular relief band instead of a coarser slope estimate.
    Model Backwoods(int block,int sign)
    {
        int start=block*Block;
        bool inlet=start>=6800&&start<=12600;
        bool mountains=start<7000||start>28000;
        bool docks=start>=12400&&start<16000;
        if(sign>0&&(docks||inlet))return null;
        var land=new Model();
        var needles=land["sylvan"];
        var dice=new Dice(7160452+block*9763+sign*74);
        float far=mountains?2370:inlet?2070:docks?1480:1730;
        var piece=new Piece{First=start};
        for(float off=116;off<far;){
            float pitch=off<776?15.6f:off<1500?12.58f:18.8f;
            if(!mountains&&!inlet)pitch*=1.24f;
            for(float q=0;q<200;q+=pitch){
                float s=start+q+dice.Range(.01f,.99f)*Min(pitch,Block-q);
                float d=off+dice.Range(.02f,.97f)*pitch;
                bool merge=d<834;
                if(d<272&&BuildZone(s,d,sign))continue;
                if(s>23586&&s<27970&&Linden.Field(s,sign*(d+route.Sample(s).Half))!=0)continue;
                if(s>16065&&s<23585&&!Arable.Wood(s,d+route.Sample(s).Half,sign))continue;
                if(s<2800&&sign<0&&d>271&&d<868&&Alp.Clear(s,d+route.Sample(s).Half))continue;
                var g=Plot(piece,s,d,sign);
                var point=g.Position;
                if(!Land.Links.Clear(s,point,8))continue;
                if(point.Y<2.8f||point.Y>551||g.Crop>.45f)continue;
                if(sign<0&&s<2443&&point.Y<Kesselbach.Tarn+2.113f)continue;
                float age=Noise(point.X*.01019f,point.Z*.01267f);
                float vigor=Noise(point.X*.0471f,point.Z*.0391f);
                float group=.49f*age+.19f*vigor+.39f*g.Forest;
                float density=mountains||inlet?S(.184f,.607f,group):S(.466f,.776f,group);
                if(d>684&&d<850&&sign<0&&s<2850)density*=S(.09f,.48f,g.Forest);
                density*=S(540,361,point.Y);
                if(!dice.Coin(density))continue;
                bool spruce=dice.Coin((mountains||inlet?.78f:.14f)+.167f*vigor);
                int type=spruce?dice.Pick(4):dice.Pick(3)+4;
                float size=dice.Range(10.941f,25.83f)*(mountains||inlet?1.12f:.877f);
                float rise=size*(.81f+vigor*.42f)*(.66f+.48f*S(538,333,point.Y))*StandAge(point);
                float span=rise*dice.Range(.85f,1.255f);
                uint rgb=spruce?Blend(0x779584,0xb6c1ac,dice.Next()):Blend(0x9ca369,0xcccba5,dice.Next());
                float baseTone=.634f+.43f*age+.284f*vigor;
                DistantCrown(needles,point-Y*1.46f,type,rise,span,Tint(rgb,baseTone),dice.Range(0,PI),merge);
            }
            off+=pitch;
        }
        return needles.Count>0?land:null;
    }

    internal static void DistantCrown(Surface crowns,Vector3 centre,int type,float rise,float span,uint rgb,float yaw,bool overlap)
    {
        ReadOnlySpan<float> edges=[5.01f,4.76f,8.314f,4.79f,8.14f,4.76f,6.95f];
        float w=edges[type];
        int start=3*(Botany.FamilyOffset[type]+Botany.Form(type,centre));
        float unit=(overlap?2:1)*(type<4?-1:1);
        Vector2 root=new(0,unit),top=new(1,unit);
        for(int i=0;i<2;i++){
            Vector3 right=Heading(yaw+i*.5f*PI);
            int cell=start+i;
            var baseP=centre-Y*(rise*.069f);
            var p=baseP-right*(span*w/16);var q=baseP+right*(span*w/16);
            var a=(Y*.619f-right*.56f).Normalized();
            var b=(Y*.619f+right*.56f).Normalized();
            int k=crowns.Vert(p,a,Botany.CrownUv(cell,-w,-1.104f),rgb,root);
            crowns.Vert(q,b,Botany.CrownUv(cell,w,-1.104f),rgb,root);
            crowns.Vert(q+Y*rise*1.2065f,b.Lerp(Y,.47f),Botany.CrownUv(cell,w,18.2f),rgb,top);
            crowns.Vert(p+Y*rise*1.2065f,a.Lerp(Y,.47f),Botany.CrownUv(cell,-w,18.2f),rgb,top);
            crowns.Grid(k,k+1,k+2,k+3);
        }
    }
}
