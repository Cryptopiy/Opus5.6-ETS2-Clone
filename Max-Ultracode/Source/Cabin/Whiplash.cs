using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

public sealed partial class Cabin
{
    public Wreckage Remains=>unit.Remains;
    // The moving parts are not cut with the lining. They go where their mounts have gone.
    void Dislocate()
    {
        var w=unit.Remains;
        wheel.Transform=w.Carry(wheel.Transform);
        foreach(var d in dials)d.Needle.Transform=w.Carry(d.Needle.Transform);
        // The hands let the wheel go: they follow the head and drop beside the seat.
        var loot=w.Loot;float drop=S(.05f,.5f,car.ImpactTime)*S(5,9,car.ImpactSpeed);
        bool gone=car.FrameCrush>.5f;
        for(int i=0;i<2;i++){
            float s=i==0?-1:1;
            var away=new Transform3D(RZ(s*.5f*drop)*RX(-.35f*drop),flung+loot.Head*.6f+V(s*.16f,-.42f,.18f)*drop);
            foreach(var part in new[]{hands[i],coats[i],upper[i],i==0?watch:null})if(part!=null){part.Transform=away*part.Transform;part.Visible=!gone&&drop<.96f;}
        }
        body.Transform=greave.Transform=new(Basis.Identity,flung);body.Visible=greave.Visible=!gone;
    }
    /// <summary>Turn of the head and its way off the seat axis after a blow.</summary>
    Transform3D Struck()
    {
        var w=unit.Remains;
        if(w?.Active!=true)return Transform3D.Identity;
        var l=w.Loot;float calm=Motion?1:.3f,t=car.ImpactTime,shake=l.Shiver*l.Shiver*calm;
        // Bones and steel rattle, the picture trembles with several tones at once.
        var tremble=V(Sin(t*113)+.6f*Sin(t*187+1),Sin(t*131+2)+.6f*Sin(t*211),Sin(t*97+4)+.5f*Sin(t*173+3))*(.011f*shake);
        var turn=l.Nod*calm+V(Sin(t*121+1)+.5f*Sin(t*203),Sin(t*103+3),Sin(t*89+5)+.5f*Sin(t*167))*(.013f*shake);
        return new(RY(turn.Y)*RX(turn.X)*RZ(turn.Z),l.Head*calm+tremble);
    }
}
