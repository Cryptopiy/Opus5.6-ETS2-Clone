using static System.MathF;
namespace Kammweg;

public sealed partial class Wreck
{
    /// <summary>Power which went into noise during the last frame: watts of the folding metal, of steel
    /// along concrete, along the rail and over the road, and the summed slip of the tyres in m/s.</summary>
    public struct Noise{public float Crush,Rub,Rail,Drag,Skid;}
    public Noise Din;Noise sum;
    public float Wetness {get;private set;}
    void Meter(float seconds)
    {
        float t=1/Max(.0005f,seconds);
        Din=new(){Crush=sum.Crush*t,Rub=sum.Rub*t,Rail=sum.Rail*t,Drag=sum.Drag*t,Skid=sum.Skid*t};
        sum=default;
    }
}
