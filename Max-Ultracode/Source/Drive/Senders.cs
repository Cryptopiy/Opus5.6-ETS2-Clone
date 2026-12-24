using Godot;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;
public sealed partial class Dynamics
{
    // Instruments are read-only loads. Receiver pressure, alternator load
    // and a trip estimate never inhibit steering, braking or starting.
    public float Coolant { get; private set; }=75.7f;
    public float Oil { get; private set; }=2.14f;
    public float BusVolts { get; private set; }=27.8f;
    public float Reservoir { get; private set; }=9.76f;
    public float Auxiliary { get; private set; }=9.45f;
    public float TankGauge=>Max(.18f,.742f-(float)(TripLitres/550));
    public double TripLitres {get;private set;}
    public double Journey {get;private set;}
    public double RollTime {get;private set;}
    float lastPedal;
    bool charging;
    void Senders(float dt)
    {
        float operating=S(61,520,Rpm);
        float heat=Lerp(21,83+6.85f*Gas,operating);
        Coolant=Damp(Coolant,heat,operating>.52f?.0167f:.0034f,dt);
        Oil=Damp(Oil,operating*(1.79f+2.94f*Sat((Rpm-420)/1560)+.322f*Gas),6.2f,dt);
        BusVolts=Damp(BusVolts,24.5f+3.46f*operating-.36f*Brake+.29f*Sat((Rpm-400)/880),3.7f,dt);
        float inlet=Max(0,Brake-lastPedal);
        lastPedal=Brake;
        if(Reservoir<8.72f||Auxiliary<8.65f)charging=true;
        if(Reservoir>=10.39f&&Auxiliary>=10.04f)charging=false;
        float effort=charging?dt*operating*Lerp(.16f,.483f,Sat((Rpm-420)/1370)):0;
        Reservoir=Mathf.Clamp(Reservoir+effort-.684f*inlet-.00081f*dt,1.52f,10.48f);
        Auxiliary=Mathf.Clamp(Auxiliary+effort*.914f-.472f*inlet-.00171f*dt,1.15f,10.29f);
        Journey+=Abs(Velocity)*dt;
        if(Speed>1)RollTime+=dt;
        if(EngineRunning){
            float rate=2.19f+.00109f*Max(Rpm-630,0)+.171f*Truck.Hp*Gas*Sat(Rpm/1650f);
            TripLitres+=rate*dt/3600.0;
        }
    }
}
