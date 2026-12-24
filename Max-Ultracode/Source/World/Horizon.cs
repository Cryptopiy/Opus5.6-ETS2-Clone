using Godot;
using System;
using System.Runtime.InteropServices;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;
public static partial class Horizon
{
    static readonly byte[] values=Godot.FileAccess.GetFileAsBytes("res://Textures/limb.dat");
    static float Upper(Vector3 p,Vector3 direction)
    {
        float worst=0;
        var heights=MemoryMarshal.Cast<byte,ushort>(values.AsSpan());
        // The conventional cascades do the last 84 m. Blend rather than transfer
        // a shadow instantly when its caster leaves the local shadow volume.
        float x=(p.X-X0)/Cell,z=(p.Z-Z0)/Cell;
        float dx=direction.X/Cell,dz=direction.Z/Cell;
        for(float d=84;d<15120;d+=d<1080?7:d<4500?13:22){
            float a=x+dx*d,b=z+dz*d;
            int i=(int)a,j=(int)b;
            if((uint)i>Width-2||(uint)j>H-2)break;
            int q=j*Width+i;
            float lower=Lerp(heights[q],heights[q+1],a-i);
            float upper=Lerp(heights[q+Width],heights[q+Width+1],a-i);
            float y=Lerp(lower,upper,b-j)*.1f;
            float slope=(y-p.Y)/d;
            if(slope>worst)worst=Max(worst,slope*S(84,156,d));
        }
        return worst;
    }

    /// <summary>Direct solar irradiance incident on the local road segment.
    /// The extended disk, horizon sampling footprint and low cloud scatter
    /// admit a very soft penumbra even as the last part of the sun sets.</summary>
    public static float Incident(Vector3 p,Vector3 sun)
    {
        if(sun.Y>.581f||values.Length!=Width*H*2)return 1;
        var forward=Flat(sun).Normalized();
        var right=forward.Cross(Y);
        float slope=sun.Y/Max(.01f,Flat(sun).Length());
        float sum=0;
        for(int i=-2;i<=2;i++){
            float cone=i*.00754f;
            float highest=Upper(p,forward+right*cone);
            float visible=S(-.025f,.021f,slope-highest);
            sum+=(i==0?.358f:Abs(i)==1?.225f:.096f)*visible;
        }
        return Sat(sum);
    }
}
