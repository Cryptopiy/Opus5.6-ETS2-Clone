using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class MotorWorks
{
    void WheelLip(List<float> stations,float axle)
    {
        float r=ArchR;
        int n=close?33:far?8:16;
        for(int j=-1;j<=n+1;j++){
            float a=PI*Math.Clamp(j,0,n)/n;
            float z=axle-Cos(a)*(r+(j<0||j>n?ArchGap:0));
            stations.Add(z);
        }
        foreach(int sign in new[]{-1,1}){
            var moulding=Utility?Gasket:Van?Shell:Paint;
            var edge=new Surface();
            List<Vector3> inner=new();
            int rows=far?2:5;
            for(int j=-1;j<=n+1;j++){
                float angle=PI*Math.Clamp(j,0,n)/n;
                float z=axle-Cos(angle)*(r+(j<0||j>n?ArchGap:0));
                float y=j<0||j>n?Rocker:R+r*Sin(angle);
                for(int l=0;l<rows;l++){
                    int k=far?4*l:l;
                    float t=k switch{0=>-.037f,1=>0,2=>.203f,3=>.783f,_=>1};
                    float d=k switch{0=>-.014f,1=>.009f,2=>.015f,3=>.013f,_=>.0035f};
                    var p=Side(sign,z-Cos(angle)*t*Lip,y+Sin(angle)*t*Lip,d);
                    int idx=edge.Vert(p,X*sign,new(z,y),Utility?0x38393bu:Van?0xd9d8d1u:0xefefefu);
                    if(k==0)inner.Add(p);
                    if(l>0&&j>=0)edge.SmartGrid(idx-rows-1,idx-rows,idx,idx-1);
                }
            }
            edge.SmoothNormals();
            moulding.Append(edge,Transform3D.Identity,Colors.White);
            for(int j=1;j<inner.Count;j++){
                var a=inner[j-1];var b=inner[j];
                var normal=V(0,R-(a.Y+b.Y)*.5f,axle-(a.Z+b.Z)*.5f);
                Gasket.Quad(a,b,b-X*sign*.313f,a-X*sign*.313f,0x151719,normal);
            }
            if(far)continue;
            var backing=inner.ConvertAll(p=>p-X*sign*.288f);
            Gasket.Polygon(backing.ToArray(),X*sign,0x171a1c);
            if(close)Gasket.Tube(inner.ToArray(),.006f,0x232527,5);
            if(close&&Van){
                var mud=V(sign*(W-.162f),.263f,axle+r+.053f);
                Gasket.Box(mud,V(.238f,.256f,.029f),Dark,RX(-.091f));
                Trim.Box(mud+V(0,-.076f,.019f),V(.204f,.027f,.009f),0x333739);
            }
        }
    }

    void Hood(int end,float[] bands,List<float> stations)
    {
        float z=Edge(end);
        float h=Elbow(z);
        float w=SkinWidth(h,z);
        int nx=close?21:far?4:9;
        float limit=end<0?Cowl+.307f:Tailgate-.326f;
        foreach(int side in new[]{-1,1}){
            // Blend from the front edge of the lid to its crown. The bend
            // converges to a point where the end profile meets the fender.
            var lid=new Surface();
            int n=close?8:far?2:4;
            int k=n+1;
            for(int i=0;i<bands.Length;i++){
                var a=Face(end,bands[i]*side,h);
                var b=V(a.X,Deck(z,a.X),z);
                for(int j=0;j<=n;j++){
                    float t=j/(float)n;
                    var point=a.Lerp(b,t);
                    point.Y=Lerp(h,b.Y,1-Pow(1-t,2.77f));
                    var tilt=V(side*bands[i]*.32f,1,end*.5f*(1-t)).Normalized();
                    int idx=lid.Vert(point,tilt,new(point.X,point.Z),White);
                    if(i*j>0){
                        if(i==bands.Length-1){
                            int i0=idx-k-1;
                            if((point-lid.Points[i0]).Cross(lid.Points[i0+1]-lid.Points[i0]).Y<0)
                                lid.Tri(i0,i0+1,idx);
                            else lid.Tri(i0,idx,i0+1);
                        }else lid.SmartGrid(idx-k-1,idx-1,idx,idx-k);
                    }
                }
            }
            lid.SmoothNormals();
            for(int i=0;i<lid.Count;i++){
                var normal=lid.Normals[i];
                if(normal.LengthSquared()<.1f)normal=Y;
                if(i<k){normal.X=0;normal=normal.Normalized();}
                lid.Normals[i]=normal;
            }
            Paint.Append(lid,Transform3D.Identity,Colors.White);
        }
        var top=new Surface();
        int width=nx*2+1;
        for(int i=0;i<stations.Count;i++){
            float at=stations[i];
            float wide=SkinWidth(Elbow(at),at);
            float last=i>0?stations[i-1]:at;
            for(int j=-nx;j<=nx;j++){
                float u=j/(float)nx,x=wide*u;
                var point=V(x,Deck(at,x),at);
                int a=top.Vert(point,Y,new(x,at),White);
                bool central=last>Cowl+.242f&&at<Tailgate-.31f;
                bool rear=at>(Tailgate+Cowl)*.5f;
                if(i==0||j==-nx||rear!=(end>0)||central&&Abs(j-.5f)<nx*.819f)continue;
                top.SmartGrid(a-width-1,a-1,a,a-width);
            }
        }
        top.SmoothNormals();
        for(int i=0;i<top.Count;i++)if(top.Normals[i].LengthSquared()<.1f)top.Normals[i]=Y;
        Paint.Append(top,Transform3D.Identity,Colors.White);
        if(far||end>0)return;
        foreach(int sign in new[]{-1,1}){
            var line=new List<Vector3>();
            var join=Face(-1,.625f*sign,h);
            var heel=V(join.X,Deck(z,join.X),z);
            for(int i=0;i<=6;i++){
                float t=i/6f;
                var p=join.Lerp(heel,t);
                p.Y=Lerp(h,heel.Y,1-Pow(1-t,2.77f));
                line.Add(p+Y*.002f-Z*.002f);
            }
            for(int j=1;j<=nHood;j++){
                float t=j/(float)nHood;
                float q=Lerp(z,Cowl,t);
                float x=Lerp(join.X,sign*W*(Van?.865f:.798f),S(-.02f,1.31f,t));
                line.Add(V(x,Deck(q,x)+.0023f,q));
            }
            Gasket.Tube(line.ToArray(),.0031f,0x303235,5);
        }
    }
    const int nHood=23;
}
