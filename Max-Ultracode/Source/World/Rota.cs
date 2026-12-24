namespace Kammweg;

/// <summary>Turns of the auxiliary cameras. The wet road, the open water, the polished tank and the
/// inner faces of the glass take pictures in different frames, so that every frame costs the same.</summary>
public static class Rota
{
    const int Cycle=5040;
    public static int Frame{get;private set;}
    public static void Next()=>Frame=(Frame+1)%Cycle;
    public static bool Turn(int period,int phase)=>Frame%period==phase%period;
}
