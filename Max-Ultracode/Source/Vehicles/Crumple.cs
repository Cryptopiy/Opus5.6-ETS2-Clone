using Godot;
using static Kammweg.M;
namespace Kammweg;

public sealed partial class Rig
{
    public Wreckage Remains {get;private set;}
    /// <summary>Root of the interior and the driver's eye in cab axes, given by the cabin.</summary>
    public Node3D Interior;public Vector3 InteriorEye;
    /// <summary>Steering wheel of the interior with its place in the axes of the eyes.</summary>
    public (Mesh Mesh,Transform3D Place) Helm;
    /// <summary>The proving lane is not ready for the run yet: the metal is still being cut.</summary>
    public bool Preparing(Dynamics car)=>car.InTest&&Remains?.Ready!=true;
    /// <summary>One frame of the preparation. In the tests all of the work is done at once.</summary>
    public void Prepare(Dynamics car,bool wait)
    {
        Remains??=new(this,mats);
        if(!Preparing(car))return;
        // The sheets inherit how the bodies cast their shade, so the bodies must cast it themselves by now.
        Eclipse(false);
        if(Remains.Rehearsing)Remains.Curtain(!Remains.Seen);
        else Remains.Prepare(car,Trim,Interior,InteriorEye,wait);
    }
    void Damage(Dynamics car,float dt,Vector3 wind)
    {
        Remains??=new(this,mats);
        if(operatorSpace!=null)operatorSpace.Visible=!car.InTest;
        Remains.Tick(car,dt,wind);
        float marks=Remains.Active?car.FrameCrush:0;
        if(marks==lastMarks)return;
        lastMarks=marks;
        mats.ShaderMat("windscreen").SetShaderParameter(Word.Of("damage"),marks);
    }
    float lastMarks=-1;
}
