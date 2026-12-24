using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    static void Tank(Model m,float tail)
    {
        float end=tail-.586f;
        Barrel(m,end);
        Tubes(m,end);
        Manifold(m,end);
        Placards(m,end);
        Catwalk(m,end);
        Handrail(m,end);
    }
}
