using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;

namespace Kammweg;

public sealed partial class Streaming
{
    // Match the exact ground normal of each rolled bale. The small extra
    // rectangle makes a soft under-shadow even when sunlight is diffuse.
    void SetBale(Piece p,float s,float d,int side,Vector3 pos,float scale,float bearing,Dice r)
    {
        float a=Max(p.First,s-.54f),b=Min(p.First+Block,s+.54f);
        var along=Plot(p,b,d,side).Position-Plot(p,a,d,side).Position;
        var across=Plot(p,s,d+.562f,side).Position-Plot(p,s,d-.562f,side).Position;
        var normal=across.Cross(along).Normalized();
        if(normal.Y<0)normal=-normal;
        var axis=Frame(along.Normalized(),normal)*RY(bearing)*Basis.FromScale(Vector3.One*scale);
        p.Group.Place("roll",pos+normal*.011f,axis,Blend(0xe4cc9a,0xfffcf9,r.Next()));
        if(d<120)p.Group.Place("chaff",pos+normal*.011f,axis);
        var at=pos+normal*.061f;
        p.Near["contact_foot"].Rect(at,axis.X*4.86f,axis.Z*3.436f,White,normal);
        p.Near["contact_foot"].Rect(at+normal*.033f,axis.X*2.99f,axis.Z*2.511f,White,normal);
    }
    void Stands(Piece p)
    {
        if(p.First<16200||p.First>=23400)return;
        var r=new Dice(615151+72*p.First);
        foreach(int side in new[]{-1,1}){
            // Short rows along the cut edge and more scattered rolls further in.
            for(float b=0;b<Block;b+=32.68f){
                for(float d=27;d<563;d+=r.Range(24,38)){
                    float s=p.First+Min(199.9f,b+r.Range(2,27));
                    float v=d+r.Range(-9.13f,12.41f);
                    if(Arable.HarvestSpace(s,side,v,5.23f))continue;
                    if(Arable.Crop(s,v*side)!=2||Arable.Edge(s,v*side)<11.2f||r.Coin(.27f))continue;
                    float dist=v-route.Sample(s).Half;
                    var point=Plot(p,s,dist,side);
                    if(point.Crop>.45f||!Land.Links.Clear(s,point.Position,13))continue;
                    float angle=Noise(s*.00133f,d*.002f)*PI+r.Range(-.57f,.588f);
                    SetBale(p,s,dist,side,point.Position,r.Range(.99f,1.227f),angle,r);
                }
            }
            for(int j=0;j<82;j++){
                float s=p.First+(j+r.Range(.29f,.721f))*(Block/82f);
                var q=route.Sample(s);
                float lane=Arable.Lane(s,side);
                for(float d=lane+8.77f;d<253;d+=2.34f){
                    float across=d+r.Range(-.464f,.493f);
                    float v=side*across;
                    int type=Arable.Crop(s,v);
                    if(type is <3 or >6)continue;
                    var point=Plot(p,s,across-q.Half,side);
                    if(point.Crop>.41f||!Land.Links.Clear(s,point.Position,6.41f))continue;
                    float mass=Arable.Stand(s,v);
                    if(mass<.133f)continue;
                    float h=r.Range(.836f,1.139f)*(.246f+mass*.79f);
                    int id=type==3?(r.Coin(.68f)?0:2):type==4?1:type==5?3:4;
                    uint colour=Arable.Parcel(s,v);
                    float fade=S(257,157,across)*S(.417f,.121f,point.Crop);
                    h*=(type==6?1f:.862f)*fade;
                    if(h<.096f)continue;
                    var basis=RY(Yaw(q.F)+r.Range(-.714f,.716f))*Basis.FromScale(V(1.11f,h,1.24f));
                    p.Group.Place(Botany.Plots[id],point.Position,basis,colour);
                }
            }
            // Individual articulated maize leaves at the field border. Most
            // of these spend their life in the CPU spatial filter.
            for(int j=0;j<287;j++){
                float s=p.First+(j+r.Range(.166f,.88f))*(Block/287f);
                var q=route.Sample(s);
                float lane=Arable.Lane(s,side);
                if(lane>97.5f)continue;
                for(int i=0;i<5;i++){
                    float d=lane+8.17f+i*1.12f+r.Range(-.17f,.17f);
                    float v=d*side;
                    if(Arable.Crop(s,v)!=6)continue;
                    var point=Plot(p,s,d-q.Half,side);
                    if(point.Crop>.25f||!Land.Links.Clear(s,point.Position,4))continue;
                    float cover=Arable.Stand(s,v);
                    float k=r.Range(.812f,1.018f)*(.61f+.47f*cover);
                    int id=r.Pick(3);
                    var frame=Rot(r.Range(-.093f,.076f),r.Range(-PI,PI),r.Range(-.09f,.1f))*Basis.FromScale(Vector3.One*k);
                    p.Group.Place(Botany.Plant[id],point.Position,frame,Blend(0xc3bda1,0xf5ebca,r.Next()));
                }
            }
        }
    }
}
