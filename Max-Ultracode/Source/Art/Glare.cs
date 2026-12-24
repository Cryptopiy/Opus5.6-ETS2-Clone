using Godot;
using static Kammweg.M;
namespace Kammweg;

public static class Glare
{
    // A streak at the waterline and its visible source share the same position.
    // The projected surface follows the eye, even on a translated floating hull.
    public static void Quay(Model m,Vector3 position,float radius,uint rgb,int pattern=-12,float seen=.48f)
    {
        Sprite(m["glare"],position,Y,radius,rgb,pattern);
        if(seen<=0)return;
        var s=m["sea_glint"];
        var uv2=new Vector2(radius,pattern==-13?-seen:seen);
        int start=s.Count;
        for(int j=0;j<4;j++){
            float x=j is 0 or 3?0:1,y=j<2?0:1;
            s.Vert(position+V(.001f*x,.001f*y,0),Y,new(x,y),rgb,uv2);
        }
        s.Grid(start,start+1,start+2,start+3);
    }
    public static void Sprite(Surface s,Vector3 position,Vector3 normal,float radius,uint rgb,int pattern=0)
    {
        int first=s.Count;
        var uv2=new Vector2(radius,pattern);
        for(int j=0;j<4;j++){
            float x=j==0||j==3?0:1,y=j<2?0:1;
            s.Vert(position+V(.001f*x,.001f*y,0),normal,new Vector2(x,y),rgb,uv2);
        }
        s.Grid(first,first+1,first+2,first+3);
    }
}
