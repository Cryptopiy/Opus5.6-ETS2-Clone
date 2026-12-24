using Godot;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;

namespace Kammweg;

public sealed partial class Landscape
{
    // One photographic envelope per live streaming sector. The data are the
    // positions of the actual trunk instances. They are never recast from a seed.
    readonly record struct Shelter(float At,float Side,float Foot,float Top,float Reach);
    readonly List<Shelter>[] cameraMargin=new List<Shelter>[Blocks];
    internal void Sightline(int block,Scatter scatter)
    {
        // Runs on the terrain workers. The camera only ever sees a finished list.
        var list=new List<Shelter>();
        for(int i=0;i<Botany.Sharp.Length+Botany.Salt.Length;i++){
            int t=i-Botany.Sharp.Length;
            bool small=t>=0;
            // The painted stand-ins list every tree of a kind, whatever its form.
            string id=small?Botany.Salt[t]:Botany.Soft[i];
            if(!scatter.Groups.TryGetValue(id,out var rows))continue;
            for(int j=0;j<rows.Count;j+=16){
                var pos=V(rows[j+3],rows[j+7],rows[j+11]);
                float s=route.Project(pos,block*Block+Block*.5f);
                var q=route.Sample(s);
                float x=(pos-q.O).Dot(q.R);
                if(Abs(x)>q.Half+58)continue;
                float size=V(rows[j],rows[j+4],rows[j+8]).Length();
                float height=V(rows[j+1],rows[j+5],rows[j+9]).Length();
                float extent=(small?6.73f:i<4?18.3f:17)*height;
                float width=(small?3.7f:i<4?4.28f:i==4?7.7f:i==5?4.6f:6.5f)*size;
                list.Add(new(s,x,pos.Y,pos.Y+extent,width));
            }
        }
        cameraMargin[block]=list;
    }
    public float Reach(in Section q,float x,float y,float guard)
    {
        int near=(int)(q.S/Block);
        float side=Sign(x);
        float width=Abs(x),free=width;
        if(width<q.Line||side==0)return x;
        for(int i=-1;i<=1;i++){
            var crowns=cameraMargin[(near+i+Blocks)%Blocks];
            if(crowns==null)continue;
            for(int j=0;j<crowns.Count;j++){
                var a=crowns[j];
                if(side*a.Side<0||side*a.Side-a.Reach>width+4.1f)continue;
                float span=Abs(Route.Diff(q.S,a.At));
                if(span>97)continue;
                float along=1-S(21+a.Reach,77+a.Reach,span);
                float above=S(a.Top+11.5f,a.Top-.41f,Max(y,q.O.Y+2f));
                float under=S(a.Foot-13,a.Foot+.26f,Max(y,q.O.Y+4f));
                float target=Max(q.Line-.11f,Abs(a.Side)-a.Reach-1.8f);
                float correction=Max(0,width-target)*(along*above*under);
                free=Min(free,width-guard*correction);
            }
        }
        return side*free;
    }
}

public sealed partial class Director
{
    // When the camera arm is forced inside a stand of trees, compensate for
    // distance with a higher elevation and a slightly wider lens. The free
    // camera and the driver's head do not follow the automatic arm.
    Vector3 Travelling(Vector3 position,Vector3 centre,ref float fov,float floor)
    {
        float s=route.Project(position,car.S);
        var q=route.Sample(s);
        float x=(position-q.O).Dot(q.R);
        if(Abs(x)<q.Line||car.Branch||car.InTest)return KeepClear(position,floor);
        float guard=S(-1,-33,Route.Depth(Route.Tunnels,s))*S(-6,-46,Route.Depth(Route.Streets,s));
        float nearer=relief.Reach(q,x,position.Y,guard);
        var point=position+q.R*(nearer-x);
        float take=Abs(nearer-x);
        if(take>.002f){
            float requested=position.DistanceTo(centre);
            float small=Flat(point-centre).Length();
            float limit=Kind==Viewpoint.Circle?Min(15.75f,requested*.954f):Min(13.13f,requested*.824f);
            float correction=S(0,Kind==Viewpoint.Circle?6.92f:8.5f,take);
            // Avoid the infinite slope of a circular lift at its tangent.
            // A pair of cubic segments carries the camera over the roof.
            float lift=limit*(1-S(.12f,1.357f,small/limit));
            float dy=Max(0,point.Y-centre.Y);
            point.Y+=Max(0,lift-dy)*correction;
            float actual=Max(2.4f,point.DistanceTo(centre));
            float alpha=Atan(Tan(.5f*fov*Deg)*Min(1.86f,requested/actual))*2/Deg;
            fov=Lerp(fov,Min(79,alpha),.74f);
        }
        return KeepClear(point,floor);
    }
}
