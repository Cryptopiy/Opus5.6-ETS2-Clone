using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>Exposed cliff pines with reaction growth, split leaders and
/// a fluted stem. Local +X is downwind. Measured from the root collar.</summary>
public static partial class Botany
{
    internal static readonly string[] Salt=["soundPine","slopePine","whitePine","fellPine"];
    static void RegisterExposed(Instances items)
    {
        for(int i=0;i<4;i++){
            // The light inside comes from the full crown, so all three versions have the same shade.
            Crownlight inside=null;
            for(int lod=0;lod<3;lod++){
                var tree=Scots(i,lod);
                inside??=new Crownlight([tree["pinus"]],.44f);
                inside.Bake(tree["pinus"]);inside.Dim(tree["pine"],.62f);
                items.Add(Salt[i]+(lod==0?"":lod.ToString()),tree,1660,0,Shadow.On,1,.7f);
            }
        }
    }
    // The coarse versions take the same dice, so stem, boughs and tufts stay where they were.
    static Model Scots(int kind,int lod)
    {
        var model=new Model();
        Surface bark=model["pine"],green=model["pinus"];
        Dice r=new(17671+725*kind);
        float tilt=kind switch{0=>3.55f,1=>5.26f,2=>1.47f,_=>1.18f};
        float height=kind switch{0=>5.51f,1=>3.46f,2=>6.13f,_=>4.64f};
        Vector3[] bole=[
            V(-.16f,-.89f,.0f), V(0,.15f,.03f), V(.044f*tilt,height*.19f,-.12f),
            V(.38f*tilt,height*.40f,-.18f), V(.61f*tilt,height*.55f,.13f),
            V(.82f*tilt,height*.79f,0),V(tilt,height*.85f,-.17f),V(tilt+.55f,height,.02f)];
        if(kind==1){bole[3].Y*=.62f;bole[4].Y*=.76f;bole[5].Y*=.74f;}
        if(kind==2){bole[4].X=-.08f;bole[5].X=.51f;bole[7].X=1.36f;}
        uint root=0xbcb7a6,lower=0xf5c194,pith=0xf4c79e;
        Vector3 Sample(Vector3[] spine,float f)
        {
            int m=spine.Length-1;
            f=Math.Clamp(f,0,m);
            int i=Math.Min(m-1,(int)f);
            Vector3 p=spine[Math.Max(0,i-1)],a=spine[i],b=spine[i+1],q=spine[Math.Min(m,i+2)];
            float t=f-i;
            return a+.5f*t*(b-p+t*(2*p-5*a+4*b-q+t*(-p+3*a-3*b+q)));
        }
        void Twisted(Vector3[] arc,float start,float end,int rings,int n,uint from,uint into)
        {
            float v=0;
            Vector3 last=arc[0],x=Z;
            float seed=r.Range(0,Tau);
            if(lod>0){rings=Math.Max(3,rings/(lod==1?2:4));n=lod==1?Math.Max(4,n/2):3;}
            for(int j=0;j<=rings;j++){
                float s=j/(float)rings,t=s*(arc.Length-1);
                var center=Sample(arc,t);
                v+=center.DistanceTo(last);
                last=center;
                var forward=(Sample(arc,t+.06f)-Sample(arc,t-.06f)).Normalized();
                x=(x-forward*x.Dot(forward)).Normalized();
                var side=forward.Cross(x);
                float radius=Lerp(start,end,Pow(s,.81f))*(.99f+.063f*Sin(t*12)+.28f*S(.33f,.05f,s));
                for(int l=0;l<=n;l++){
                    float a=Tau*l/n+.34f*s+.18f*Sin(t*1.12f);
                    var normal=x*Cos(a)+side*Sin(a);
                    float flute=.071f*Sin(a*5+seed+t*.63f)+.109f*Sin(a*3+t*1.3f)+.031f*Sin(t*3+a*10);
                    float shade=.86f+.12f*Sin(a*2+seed+t*.47f);
                    uint color=Tint(Blend(from,into,S(.12f,.77f,s)),shade);
                    int k=bark.Vert(center+normal*radius*(1+flute),normal,new(l/(float)n+seed,v*.63f),color);
                    if(l*j>0)bark.SmartGrid(k-n-2,k-n-1,k,k-1);
                }
            }
        }
        Twisted(bole,.427f,.051f,37,14,root,0xffbb75);
        for(int i=0;i<8;i++){
            Vector3 d=Heading(Tau*i/8+r.Range(-.15f,.15f));
            var end=d*r.Range(.87f,1.52f)-Y*r.Range(.45f,1.67f);
            Twisted([Y*.46f,d*.39f,d*.84f-Y*.15f,end],.182f,.049f,7,6,root,0xb7b5a4);
        }
        int shoots=0;
        void Shoot(Vector3 a,Vector3 aim,float scale)
        {
            var b=aim.Normalized();
            var c=b.Cross(Y);
            if(c.LengthSquared()<.02f)c=b.Cross(Z);
            c=c.Normalized();
            var side=c.Rotated(b,r.Range(-1,1));
            uint tint=Blend(0x9ca99e,0xfffce9,r.Next());
            int cell=r.Coin(.66f)?(r.Coin()?0:2):r.Coin()?1:3;
            float lum=.63f+.24f*r.Next()+.19f*S(1.46f,height,a.Y);
            int second=r.Coin()?2:1;
            shoots++;
            if(lod==2){
                // Two thirds of the tufts, a little wider, keep the same share of sky in the crown.
                if(shoots%3==0)return;
                Spray(green,a,b*(scale*1.1f),(shoots%2==0?side:side.Rotated(b,PI*.49f))*(scale*.76f),b,cell,tint,lum*.975f,.48f);
                return;
            }
            Spray(green,a,b*scale,side*(scale*.61f),b,cell,tint,lum,.48f);
            Spray(green,a,b*(scale*.86f),side.Rotated(b,PI*.49f)*(scale*.58f),b,second,tint,lum*.95f,.48f);
        }
        void Leader(float step,float angle,float length,float rise,float start,bool live)
        {
            var anchor=Sample(bole,step);
            Vector3 d=Heading(angle);
            Vector3 cross=d.Cross(Y);
            Vector3 Spur(float t)=>anchor+d*(length*t)+Y*(rise*t+.12f*Sin(7*t))+
                  cross*(r.Range(-.158f,.158f))*length*t;
            Vector3[] climb=[anchor,Spur(.26f),Spur(.47f),Spur(.73f),Spur(.94f)];
            Twisted(climb,start,.016f,11,6,lower,live?pith:0xb8b3a5u);
            for(int j=0;j<7;j++){
                float t=.68f+3.32f*(j/7f);
                var a=Sample(climb,t);
                var aim=(d*r.Range(.34f,1.27f)+cross*(r.Range(.23f,1.1f)*(j%2==0?1:-1))+Y*r.Range(-.13f,.61f)).Normalized();
                float size=r.Range(.19f,.43f)*length;
                var knee=a+(aim-Y*.23f)*(size*.64f);
                var tip=knee+aim*(size*.39f)+Y*r.Range(.015f,.33f);
                float w=Lerp(.044f,.017f,t/4);
                if(lod<2){
                    bark.Rod(a,knee,w,lower,lod==0?5:3,false,w*.6f,.68f);
                    bark.Rod(knee,tip,w*.82f,pith,lod==0?5:3,false,.006f,.68f);
                }
                if(live&&j>0){
                    float spread=r.Range(.43f,.85f);
                    Shoot(knee.Lerp(tip,.65f),aim+Y*.53f,spread);
                    Shoot(knee.Lerp(tip,.22f),aim+cross*r.Sign()*.84f+Y*.37f,spread*.83f);
                    Shoot(tip,aim+Y*.34f,spread*.66f);
                }else if(r.Coin(.53f)){
                    if(lod==0)bark.Rod(knee,knee+Heading(angle+1.1f)*.225f+Y*.17f,.019f,0xbab5a8,4,true,.005f,.49f);
                }
            }
            if(live)Shoot(climb[4],d+Y*.78f,.98f);
        }
        float phase=r.Next()*Tau;
        for(int i=0;i<17;i++){
            float s=i/16f,t=2.22f+4.66f*s;
            bool live=t>4.1f||i==5&&kind==0;
            float angle=phase+i*2.381f+r.Range(-.24f,.24f);
            float length=r.Range(2.07f,4.27f)*Lerp(.95f,.57f,S(.65f,1,s));
            float reach=(.75f+DotWind(angle)*.43f)*length*(live?1.18f:r.Range(.32f,.74f));
            float lift=live?r.Range(.32f,.92f)*(.87f+.21f*s):r.Range(-.54f,.65f);
            Leader(t,angle,reach,lift,r.Range(.079f,.15f)*(1.13f-.67f*s),live);
        }
        static float DotWind(float angle)=>Heading(angle).X;
        if(kind!=1)Leader(3.9f,1.28f,2.77f,2.1f,.19f,true);
        return model;
    }
}
