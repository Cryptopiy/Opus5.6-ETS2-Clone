using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // The short windswept patch by the spit has low scrub. Scale only the
    // shrub variants on the seaward bank and keep the heather and grass.
    void Gorse(Piece p){
        if(p.First!=12000)return;
        foreach(var (id,group) in p.Group.Groups){
            bool sapling=Array.IndexOf(Rowan,id)>=0||Array.IndexOf(Botany.Salt,id)>=0;
            if(!sapling && id is not ("sambucus" or "sambucusLight" or "blackthorn" or "blackthornBroad" or "silverleaf" or "silverleafTall" or "dogrose" or "dogroseOpen"))continue;
            for(int j=0;j<group.Count;j+=16){
                var pos=V(group[j+3],group[j+7],group[j+11]);
                float s=route.Project(pos,12135);
                var q=route.Sample(s);
                float edge=(pos-q.O).Dot(q.R)-q.Half;
                if(edge<0||edge>17)continue;
                float stand=Band(s,12104,12194,21);
                float wind=Noise(s*.226f,edge*.18f);
                float pressure=stand*S(17,4,edge)*S(.195f,.85f,.74f+wind*.46f);
                var scale=V(1-pressure*.483f,1-pressure*(sapling?.774f:.689f),1-pressure*.501f);
                for(int k=0;k<12;k+=4){
                    group[j+k]*=scale.X;group[j+k+1]*=scale.Y;group[j+k+2]*=scale.Z;
                }
            }
        }
    }
}
