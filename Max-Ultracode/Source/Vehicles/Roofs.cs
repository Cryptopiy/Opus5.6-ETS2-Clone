using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;

public static partial class VehicleArt
{
    static void Roof(Model m,TruckSpec t,float baseH,Garage g)
    {
        bool a=g.Tractor==Tractor.Veldra,b=g.Tractor==Tractor.Rovant,c=g.Tractor==Tractor.Brannar;
        float z=-t.Tip+(a?.206f:b?.17f:.091f);
        float h=t.Height,curve=c?.109f:.228f;
        var body=m["coach"];var gaps=m["black"];var trim=m["poly"];var metal=m["chrome"];
        Loft(body,[
            new(baseH-.054f,1.136f,z+.011f,1.046f,.151f),
            new(baseH+.016f,1.207f,z-.013f,1.064f,.204f),
            new(baseH+.096f,1.222f,z-.008f,1.073f,.234f),
            new(Lerp(baseH,h,.44f),1.207f,z+.083f,1.095f,.27f),
            new(Lerp(baseH,h,.70f),1.159f,z+curve,1.101f,.305f),
            new(Lerp(baseH,h,.88f),1.112f,z+curve+.171f,1.089f,.351f),
            new(h-.022f,1.036f,z+curve+.316f,1.07f,.368f),
            new(h,.966f,z+curve+.492f,1.031f,.374f)],White,8);
        var visor=c?body:trim;
        Loft(visor,[
            new(baseH-.071f,1.116f,z-.119f,z+.31f,.125f,.052f),
            new(baseH-.046f,1.178f,z-.123f,z+.335f,.141f,.053f),
            new(baseH+.08f,1.197f,z-.085f,z+.33f,.175f,.048f),
            new(baseH+.123f,1.157f,z-.003f,z+.345f,.166f,.054f)
        ],c?White:0x21272du,6);
        Horizon(m,g,h,z);
        WorkBow(m,g,h,z);
        Visor(m,baseH,z,g.Tractor);
    }
}
