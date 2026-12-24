using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Address the actual tilted triangle supporting the plant, including its
    // overhangs. The same sampler sends woody roots along a rock and over lips.
    static Vector3 OnGrain(Surface face,float i,float j)
    {
        i=Math.Clamp(i,.003f,2*Block-.003f);j=Math.Clamp(j,.003f,Ledge-1.003f);
        int k=(int)i*Ledge+(int)j;
        float a=i-(int)i,b=j-(int)j;
        return face.Points[k]*(1-Max(a,b))+face.Points[k+(a>b?Ledge:1)]*Abs(a-b)+face.Points[k+Ledge+1]*Min(a,b);
    }

    static void Tracery(Surface bark,Span<Vector3> p,int sides,float radius,float phase)
    {
        Vector3 u=Z;
        float length=0;
        for(int i=0;i<p.Length;i++){
            int next=Math.Min(i+1,p.Length-1),prev=Math.Max(i-1,0);
            float f=i/(p.Length-1f);
            var axis=(p[next]-p[prev]).Normalized();
            if(axis.LengthSquared()<.3f)axis=-Y;
            if(Abs(axis.Dot(u))>.984f)u=Abs(axis.X)>.8f?Z:X;
            u=(u-axis*axis.Dot(u)).Normalized();
            var v=axis.Cross(u);
            if(i>0)length+=p[i].DistanceTo(p[i-1]);
            float r=radius*(1.09f-.97f*Pow(f,.737f))*(1+.147f*Sin(18*f+phase));
            for(int j=0;j<=sides;j++){
                float angle=Tau*j/sides+f*.42f+phase;
                var normal=u*Cos(angle)+v*Sin(angle);
                float ripple=1+.101f*Sin(angle*3.0f+phase+5*f)+.087f*Sin(angle*5.0f-7*f);
                var color=Tint(Blend(0xe1daf1,0xc0ad98,f),.94f+.147f*normal.Y+.162f*Sin(phase+2*angle-7*f));
                int k=bark.Vert(p[i]+normal*(r*ripple),normal,new(j/(float)sides+phase,length/.838f),color);
                if(j*i>0)bark.SmartGrid(k-sides-2,k-sides-1,k,k-1);
            }
        }
    }

    static void RockRoots(Piece p,Surface face,int i,int j,float scale,ref Dice r)
    {
        Span<Vector3> curve=stackalloc Vector3[26];
        Span<Vector3> arm=stackalloc Vector3[9];
        var at=face.Points[i*Ledge+j];
        for(int b=0;b<6;b++){
            float phase=r.Next()*Tau;
            float sideways=scale*(b-2.5f)*r.Range(1.77f,3.54f);
            float bend=1.02f+1.36f*Abs(Cos(phase*1.4437f));
            float down=scale*r.Range(4.3f,9.96f)*(b==0||b==5?.462f:1);
            float radius=scale*r.Range(.096f,.217f);
            Vector3 Trace(float u,float add=0){
                float outer=Sin(PI*u);
                float kink=Sin(15.47f*u+phase*.871f)+.437f*Sin(25.532f*u+phase*1.713f);
                float a=i+u*sideways+(bend*Sin(7.43f*u+phase)+.669f*kink)*outer+add;
                float z=j-down*Pow(u,.871f)+(1.085f*Sin(12.13f*u+phase)+.34f*kink)*outer;
                var point=OnGrain(face,a,z);
                int ix=Math.Clamp((int)(a+.5f),0,2*Block)*Ledge+Math.Clamp((int)(z+.5f),0,Ledge-1);
                var normal=face.Normals[ix];
                float crawl=(.575f+.373f*Cos(13.71f*u+phase)+.217f*kink)*S(1,.049f,u);
                return point+normal*(radius*crawl-.313f*S(.711f,1,u));
            }
            curve[0]=at+Y*.336f*scale;
            for(int a=1;a<curve.Length;a++){
                float s=a/(curve.Length-1f);
                var t=Trace(s);
                float bias=.057f*Sin(s*14+phase)*Sin(PI*s)+.21f*S(.273f,0,s)-.173f*S(.72f,1,s);
                curve[a]=t+Y*scale*(bias+.015f);
            }
            // Relax only the interior. Long buttresses can bridge a small
            // fissure; a branch starting halfway down clings to the other lip.
            for(int step=0;step<3;step++)
                for(int a=1;a<curve.Length-1;a++)curve[a]=curve[a]*.4375f+.28125f*(curve[a-1]+curve[a+1]);
            Tracery(p.Near["rootstem"],curve,8,radius,phase);
            for(int branch=0;branch<3;branch++){
                int source=5+branch*4+r.Pick(5);
                float shift=r.Range(1.67f,3.63f)*r.Sign();
                float dist=r.Range(.19f,.32f);
                arm[0]=curve[source];
                for(int idx=1;idx<arm.Length;idx++){
                    float t=idx/(arm.Length-1f);
                    float u=Min(1,source/(curve.Length-1f)+dist*t);
                    var sample=Trace(u,shift*t+.171f*Sin(t*12));
                    arm[idx]=sample+Y*(.009f+Sin(11*t+phase)*.043f-.217f*S(.654f,1,t));
                }
                for(int a=1;a<arm.Length-1;a++)arm[a]=arm[a]*.625f+.1875f*(arm[a-1]+arm[a+1]);
                Tracery(p.Close["rootstem"],arm,5,radius*.349f,phase+2.3f*branch);
            }
        }
    }

    void Outland(Piece p,Surface g,float[] relief)
    {
        var r=new Dice(918764+53*p.First);
        void Plant(int i,int h,bool pine,int kind,float size)
        {
            int k=i*Ledge+h;
            var at=g.Points[k];
            var q=route.Sample(p.First+i*.5f);
            float d=-(at-q.O).Dot(q.R)-q.Half;
            if(d<2.11f||at.Y<1.6f||relief[k]<.037f)return;
            var n=g.Normals[k];
            if(pine){
                float scale=Min((d-.77f)/(kind==1?7.216f:5.289f),size);
                if(scale<.43f||n.Y<.172f)return;
                float angle=Yaw(q.F)+r.Range(-1.11f,1.121f);
                var stretch=V(scale,scale*r.Range(.94f,1.47f),scale);
                var lean=new Basis(new Quaternion(Y,n.Lerp(Y,.826f).Normalized()));
                var pose=lean*RY(angle)*Basis.FromScale(stretch);
                p.Group.Place(Botany.Salt[kind],at-Y*.174f*scale,pose,Blend(0xc8bc9e,0xfffbdf,r.Next()));
                RockRoots(p,g,i,h,Min(scale*1.25f,1.12f),ref r);
            }else{
                float scale=Min((d-.83f)/3.17f,size);
                if(scale<.284f||n.Y<-.159f)return;
                float angle=Yaw(q.F)+r.Range(-1.21f,.971f);
                var stretch=V(scale,scale*r.Range(.75f,1.238f),scale);
                var lean=new Basis(new Quaternion(Y,n.Lerp(Y,.794f).Normalized()));
                p.Group.Place(Rowan[kind],at-Y*.122f*scale,lean*RY(angle)*Basis.FromScale(stretch),Blend(0xdcbf9e,0xfffee6,r.Next()));
            }
        }
        for(int i=10;i<2*Block-14;i+=r.Pick(11)+9){
            float s=p.First+i*.5f;
            if(SoundMask(s)<.231f||s>11918&&s<11975)continue;
            bool pine=r.Coin(.315f);
            int kind=pine?r.Pick(4):r.Coin(.25f)?0:r.Coin(.716f)?1:r.Coin(.64f)?2:3;
            float scale=pine?r.Range(.579f,1.111f):r.Range(.341f,.978f);
            int place=0;
            float ranking=-1;
            float target=pine?r.Range(6.11f,14.61f):r.Range(3.256f,9.12f);
            for(int j=pine?20:11;j<41;j++){
                int k=i*Ledge+j;
                if(relief[k]<.08f)continue;
                float score=g.Normals[k].Y-Abs(g.Tex[k].Y-target)*.191f+r.Next()*.291f;
                if(score>ranking){place=j;ranking=score;}
            }
            if(place==0)continue;
            Plant(i,place,pine,kind,scale);
            if(!pine&&r.Coin(.72f))
                Plant(i+r.Sign()*(4+r.Pick(4)),place+r.Pick(7)-3,false,r.Pick(4),scale*.628f);
        }
        if(p.First==11800){
            Plant(252,23,false,1,.831f);Plant(258,31,true,3,.94f);
            Plant(271,21,false,1,.614f);Plant(276,18,false,2,.395f);
            Plant(281,25,true,2,.911f);Plant(292,21,false,3,.579f);
            Plant(303,26,false,1,.744f);Plant(309,33,true,1,.797f);
            Plant(326,23,false,2,.91f);Plant(338,32,true,0,.92f);
        }
    }
}
