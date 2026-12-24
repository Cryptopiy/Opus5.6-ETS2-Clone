using Godot;
using static Kammweg.M;

namespace Kammweg;
public static partial class Town
{
    // Both clocks use the time preset selected in the director. X/Y are coordinates
    // relative to the axle, so the same material can drive clocks on all four walls.
    static void Hands(Model kit,Vector3 centre,Basis axes,float r,uint tint)
    {
        Surface needles=kit["clockhands"];
        Vector3 u=axes.X,v=axes.Z;
        for(int j=0;j<2;j++){
            Vector3 at=centre+v*(.063f+.062f*j);
            int k=needles.Count;
            float length=r*(j==0?.536f:.843f);
            needles.Beam(at-Y*r*.171f,at+Y*length,.054f,r*(j==0?.063f:.044f),tint,v);
            needles.Plate([at+Y*(length*.71f)-v*.021f,at+Y*(length*.845f)+u*.088f*r-v*.021f,
                at+Y*length*1.075f-v*.021f,at+Y*length*.845f-u*.088f*r-v*.021f],v*.042f,tint);
            needles.Rod(at-Y*r*.19f-v*.021f,at-Y*r*.19f+v*.025f,r*.062f,tint,10);
            for(int i=k;i<needles.Count;i++){
                var d=needles.Points[i]-at;
                needles.Tex[i]=new(u.Dot(d),d.Y);
                needles.Data[i]=new(j*4+v.X,v.Z);
            }
        }
        kit["alloy"].Rod(centre+v*.119f,centre+v*.208f,r*.082f,0x927341,14);
    }
}
