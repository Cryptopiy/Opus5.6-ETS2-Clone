using Godot;
using System;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

/// <summary>Paired CPU and GPU pasture maps. A small version is read here once;
/// full-resolution mowing, wheel ruts and boundaries live in the surface shader.</summary>
public static partial class Alp
{
    static byte[] cover;
    public static void Read()
    {
        cover??=Godot.FileAccess.GetFileAsBytes("res://Textures/paddock.dat");
        if(cover.Length!=311296)throw new InvalidOperationException("Alp survey");
    }
    public static Vector3 Layer(float s,float d)
    {
        float x=(s-722)*.25f,z=(d-286)*.25f;
        if(x<0||x>=510.98f||z<0||z>=190.98f)return Vector3.Zero;
        int i=(int)x,j=(int)z;
        int k=(i+j*512)*3;
        float a=x-i,b=z-j;
        Vector3 Cell(int index)=>V(cover[index],cover[index+1],cover[index+2]);
        return Cell(k).Lerp(Cell(k+3),a).Lerp(Cell(k+1536).Lerp(Cell(k+1539),a),b)*(1/255f);
    }
    public static float Lane(float s,int route)
    {
        int i=(int)s;
        int a=3*512*192+4*(Math.Clamp(i,720,2766)-720+2048*route);
        return Lerp(BitConverter.ToSingle(cover,a),BitConverter.ToSingle(cover,a+4),s-i);
    }
    static float BaseLine(float s)
    {
        ReadOnlySpan<(float s,float h)> path=[(765,115),(974,121),(1130,135),(1320,148),
            (1500,142),(1660,154),(1849,171),(2050,169),(2210,156),(2390,152),(2545,137),(2680,138)];
        var a=path[0];
        foreach(var b in path[1..]){
            if(s<=b.s)return Lerp(a.h,b.h,S(a.s,b.s,s));
            a=b;
        }
        return a.h;
    }
    public static void Level(float s,float d,Vector3 position,ref float y,ref float trees,ref float dry)
    {
        if(s<740||s>2750||d<300||d>859)return;
        var field=Layer(s,d);
        float mask=field.X;
        float belt=Band(s,926,2470,176)*Band(d,441,704,137);
        if(mask<.001f&&belt<.0001f)return;
        float m=Fbm(position,105);
        float b=Fbm(position,21);
        float k=d-500;
        float profile=BaseLine(s)+k*(.239f+.049f*Sin(.0084f*s)+.000133f*k);
        float crooked=12*(m-.46f)+2.75f*(b-.55f)+2.3f*Sin(d*.061f-s*.034f);
        float height=profile+crooked;
        y=Lerp(y,height,belt*.82f);
        trees*=1-S(.1f,.88f,mask);
        dry=Lerp(dry,.22f+.73f*field.Y,mask);
        float weight=0,level=0,maximum=0;
        foreach(var site in Homesteads){
            float along=s-site.Chain;
            if(Abs(along)>71)continue;
            float offset=d-site.D;
            float reach=S(70,21,Abs(along))*S(52,13.7f,Abs(offset));
            if(reach>0){
                float yard=site.Base+offset*.012f+along*.0045f;
                float value=reach/(.004f+1.01f-reach);
                weight+=value;level+=value*yard;maximum=Max(maximum,reach);
                trees*=1-reach;
            }
        }
        if(weight>0)y=Lerp(y,level/weight,maximum);
    }
    // The lake cuts across beds of limestone dipping to the south. The fans
    // are intentionally not parallel to the highway or the edge of the fields.
    public static void Talus(float s,float d,Vector3 p,ref float y,ref float woodland)
    {
        if(s<830||s>2530||d<171||d>449)return;
        float limit=Band(s,1070,2290,240)*S(172,232,d)*S(449,369,d)*S(28,53,y);
        if(limit<1e-4f)return;
        var field=Layer(s,d);
        limit*=1-S(.09f,.89f,field.X);
        float mass=Fbm(p,112);
        float facet=Fbm(s*.0327f+d*.0114f,d*.0220f-s*.0081f);
        float chips=Fbm(p,11.4f);
        float stream=s+(d-320)*.29f+54*(mass-.51f)+16*(facet-.53f);
        float chute=Max(Max(S(43,5,Abs(stream-1198)),S(54,4,Abs(stream-1525))),
                    Max(S(36,5,Abs(stream-1743)),S(64,7,Abs(stream-2069))));
        float reach=Min(1,S(237,333,d)+.47f);
        float band=d-.067f*s+62*(mass-.5f)+8*(facet-.5f);
        float lip=5.7f*(S(-.52f,.42f,Sin(.1233f*band+2.31f*mass))-.52f);
        float spur=25*Sin(.023f*stream+1.63f)*.39f+(mass-.47f)*65+(facet-.48f)*23;
        float fan=S(325,231,d)*S(24,62,y);
        float cut=chute*Lerp(-21,9,fan);
        float rough=lip*(.5f+.69f*mass)+7.53f*(chips-.51f);
        float floor=Min(y,36.3f+3.46f*mass);
        y=Lerp(y,Max(floor,y+spur*reach+cut+rough),limit);
        float trees=Sat(.69f+.65f*(mass-.49f)+.73f*(facet-.50f)-chute*.72f+.19f*fan);
        woodland=Lerp(woodland,trees,limit);
    }
    public static bool Clear(float s,float d)
    {
        var f=Layer(s,d);
        if(f.Z>.023f||f.X>.56f)return true;
        if(f.X>.2f&&Abs(d-Lane(s,0))<9.5f)return true;
        return false;
    }
}
