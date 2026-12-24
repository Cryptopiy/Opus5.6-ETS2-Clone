using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // A cushion follows the three-dimensional ledge rather than a top-down
    // projection. Roll the hanging side down over the lip and into the stone.
    static void Cushion(Surface bed,Vector3 start,Vector3 normal,float size,ref Dice r)
    {
        float a=r.Next()*Tau;
        var axis=normal.Lerp(Y,.084f).Normalized();
        var u=((Abs(axis.Y)<.92f?Y:Z).Cross(axis)).Normalized().Rotated(axis,a);
        var v=axis.Cross(u);
        float lo=r.Range(.373f,.768f);
        float cap=size*r.Range(.194f,.431f);
        float weave=r.Range(.431f,1.311f);
        var offset=new Vector2(r.Next(),r.Next());
        uint hue=Blend(0xab9976,0xe8ecbc,r.Next());
        int count=size<.17f?6:9;
        var peak=start+axis*cap;
        int n0=bed.Vert(peak,axis,offset,hue,new(1,cap+size*.81f));
        for(int i=0;i<3;i++){
            float level=i==0?.535f:i==1?1:.913f;
            float y=i==0?.84f:i==1?.193f:-1.12f;
            for(int j=0;j<count;j++){
                float h=j*Tau/count;
                float rough=1+.206f*Sin(3*h+a)+.21f*Sin(4*h+weave)+.147f*Sin(h*2.0f);
                var way=u*Sin(h)+v*Cos(h)*lo;
                var dir=way.Normalized();
                var st=Vector3.One*(size*level*rough);
                float rise=i<2?y*cap*r.Range(.63f,1.14f):-Max(cap,.187f*size);
                var p=start+way*st+axis*rise-Y*(.231f*level*level*size*Max(0,-dir.Y));
                var n=(axis*(i==0?.94f:i==1?.38f:-.31f)+dir*(i==0?.473f:1)).Normalized();
                float shade=i==0?.98f:i==1?.73f:.344f;
                var uv=offset+level*size*new Vector2(1.37f*Sin(h),1.37f*Cos(h)*lo)*rough;
                int k=bed.Vert(p,n,uv,Tint(hue,shade*r.Range(.85f,1.13f)),new(shade,cap+size*.81f));
                if(j>0){
                    if(i==0)bed.Tri(n0,k,k-1);
                    else bed.SmartGrid(k-1-count,k-count,k,k-1);
                }
                if(j==count-1){
                    int first=k-count+1;
                    if(i==0)bed.Tri(n0,first,k);
                    else bed.SmartGrid(k-count,first-count,first,k);
                }
            }
        }
    }

    void Barrows(Piece p,Surface face,float[] relief)
    {
        Dice r=new(p.First*329+5886);
        for(int i=3;i<2*Block-3;i++){
            float s=p.First+.5f*i;
            if(SoundMask(s)<.18f)continue;
            for(int j=8;j<38;j++){
                int k=i*Ledge+j;
                float d=face.Tex[k].Y;
                if(d>14.1f||relief[k]<.042f)continue;
                var at=face.Points[k];var n=face.Normals[k];
                if(n.Y<.169f||at.Y<.139f)continue;
                float drip=Noise(s*.369f+d*.17f,.49f*at.Y+.09f*s);
                float zone=S(.39f,.761f,drip+.112f*face.Tints[k].R+.137f*n.Y);
                if(!r.Coin((.027f+.132f*zone)*S(16,6.17f,d)))continue;
                float size=r.Range(.107f,.483f)*(.689f+.67f*zone);
                var pinch=p.Close["cushion"];
                Cushion(pinch,at,n,size,ref r);
                int number=r.Pick(4)+1;
                for(int l=0;l<number;l++){
                    var t=OnGrain(face,i+size*r.Range(-1.73f,1.79f),j+size*r.Range(-1.46f,1.33f));
                    if(t.DistanceSquaredTo(at)>size*size*2.23f)continue;
                    Cushion(pinch,t,n,size*r.Range(.271f,.712f),ref r);
                }
                if(r.Coin(.315f)){
                    float tall=r.Range(.843f,1.537f);
                    if(r.Coin(.549f))
                        RiseOnRock(p.Group,at,n,tall,Max(.466f,drip),ref r);
                    else{
                        string key=r.Coin(.37f)?"rush":r.Coin()?"polypody0":"polypody1";
                        var root=new Basis(new Quaternion(Y,n.Lerp(Y,.484f).Normalized()));
                        p.Group.Place(key,at-Y*.028f,root*RY(r.Next()*Tau)*Basis.FromScale(Vector3.One*tall),Blend(0xbba869,0xffffbf,r.Next()));
                    }
                }
            }
        }
    }
}
