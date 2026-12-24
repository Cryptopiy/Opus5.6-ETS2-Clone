using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class Port
{
    internal static void ShipPaint(Materials mats)
    {
        var face=mats.Custom("towmark","print");
        face.SetShaderParameter("ink",mats.Tex("towprint.png"));
        face.SetShaderParameter("dust",mats.Tex("noise.png"));
        face.SetShaderParameter("metal",.23f);
        var paint=mats.Custom("keel","tender");
        paint.SetShaderParameter("skin",mats.Tex("keel.png"));
        paint.SetShaderParameter("mask",mats.Tex("noise.png"));
        paint.SetShaderParameter("oxide",mats.Tex("oxidation.jpg"));
        paint.SetShaderParameter("nr",mats.Tex("pitted.png"));
        paint.SetShaderParameter("film",mats.Tex("beading.png"));
    }

    public static void Stamp(Model m,int index,Vector3 position,Vector3 right,Vector3 up)
    {
        m["towmark"].Rect(position,right,-up,White,right.Cross(up).Normalized(),.25f,.125f,new(index%4*.25f,index/4*.125f));
    }
}
