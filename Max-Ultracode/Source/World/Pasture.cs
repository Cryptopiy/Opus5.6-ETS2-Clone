using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
namespace Kammweg;

public sealed partial class Streaming
{
    // A small group also grazes on the far hillside across Kesselbach.
    void Pasture(Piece p)
    {
        if(p.First>=800&&p.First<2600){
            HayGrazing(p);
            return;
        }
        if(p.First!=3600&&p.First!=3800)return;
        for(int side=-1;side<=1;side+=2){
            Dice r=new(5731*side+366);
            int start=3784,stop=side<0?3904:3889;
            float outer=side>0?39:45;
            Vector3 Feet(float s,float a){
                if(p.Contains(s))return Plot(p,s,a,side).Position;
                return Land.Sample(s,(a+route.Sample(s).Half)*side).Position;
            }
            float Verge(float s)=>3.29f+.306f*Sin(s*.105f)+.363f*Sin(.05f*s)+S(3882,3900,s)*1.21f;
            void Run(float s0,float d0,float s1,float d1,int n,bool last=false,bool gate=false){
                for(int j=0;j<=n;j++){
                    float a=(float)j/n,b=(j+1f)/n;
                    float s=Lerp(s0,s1,a);
                    if(!p.Contains(s)||j==n&&!last)continue;
                    float d=Lerp(d0,d1,a);
                    var point=Feet(s,d);
                    var upr=RY(Yaw(route.Sample(s).F)+r.Range(-.11f,.144f))*RZ(r.Range(-.061f,.09f));
                    float age=r.Next();
                    Stake(p.Built["spalt"],point-Y*.219f,point+upr.Y*(1.111f+.17f*age),upr.X,.0791f+.033f*age,(int)(s*1967f+d*83));
                    if(j==n)continue;
                    float t=Lerp(s0,s1,b),e=Lerp(d0,d1,b);
                    var end=Feet(t,e);
                    uint stain=Blend(0x686b68,0xa0b2b6,r.Next());
                    var rail=p.Built["spalt"];var pin=p.Close["iron"];
                    Vector3 arrow=Flat(end-point).Normalized().Cross(Y);
                    for(int i=0;i<2;i++){
                        float y=.426f+i*.485f;
                        var startBar=point+Y*y+arrow*.057f;var endBar=end+Y*(y+.017f)+arrow*.057f;
                        Pole(rail,startBar,endBar,.066f+(i==0?.006f:.014f),(int)(s*4356+658*i+d));
                        var bolt=startBar+(endBar-startBar)*.027f;
                        pin.Rod(bolt-.081f*arrow,bolt+.076f*arrow,.013f,0x6a5945,7);
                        pin.Rod(bolt+.047f*arrow,bolt+.054f*arrow,.028f,0x907760,9);
                    }
                    if(gate||j%9==2&&d>8.5f&&Abs(s0-s1)<1)
                        Pole(rail,point+Y*.42f,end+Y*.94f,.047f,(int)s+467345);
                    if(d<6.2f||r.Coin(.24f)){
                        int k=r.Pick(4);
                        for(int l=0;l<r.Pick(8)+8;l++){
                            float pos=s+r.Range(-1.3f,1.26f);if(!p.Contains(pos))continue;
                            float x=d+r.Range(-.66f,.84f);
                            float h=r.Range(.26f,.728f);
                            int species=r.Coin(.54f)?0:k;
                            var basePlant=Feet(pos,x);
                            var tuft=RY(r.Next()*PI)*Basis.FromScale(V(h*1.6f,h,h*1.68f));
                            p.Group.Place(Botany.Flowers[species],basePlant,tuft,Blend(0x96a276,0xffedc2,r.Next()));
                        }
                    }
                }
            }
            for(int s=start;s<stop;s+=3){
                int b=Math.Min(s+3,stop);
                Run(s,Verge(s),b,Verge(b),1,gate:s==3886);
            }
            Run(start,Verge(start),start,outer,14);
            Run(stop,Verge(stop),stop,outer,14,true);
            Run(start,outer,stop,outer,42);
            for(int j=0;j<66;j++){
                float s=r.Range(start-2,stop+1);
                if(!p.Contains(s))continue;
                float d=r.Range(outer+1.6f,outer+11.8f);
                var y=r.Range(4.44f,14.4f);
                if(j%2==0)Specimen(p.Group,4+r.Pick(3),Feet(s,d),y,y*1.06f,r.Next()*PI,0xbad097);
                else p.Group.Place(Botany.Grass[7],Feet(s,d),RY(r.Next()*Tau)*Basis.FromScale(V(y*.36f,y*.25f,y*.38f)),0xced990);
            }
            for(int i=0;i<5640;i++){
                float s=r.Range(start,stop);if(!p.Contains(s))continue;
                float d=r.Range(2.42f,outer);
                float soft=Noise(s*.143f,d*.165f);
                if(soft<.33f)continue;
                var h=r.Range(.094f,.277f)*(.413f+soft);
                if(!Sown(s,d))p.Group.Place(i%5==1?"tuft":"tuftG",Feet(s,d),RY(r.Next()*PI)*Basis.FromScale(V(h*1.77f,h,h*1.77f)),
                    Blend(0xcbd197,0xefecbc,r.Next()));
                if(i%71==0&&h>.16f)p.Group.Place(Botany.Flowers[1+i%3],Feet(s,d),RY(r.Next()*PI)*Basis.FromScale(V(h*1.53f,h*1.97f,h*1.53f)),0xc3cea0);
            }
            HillGrass(p,side,stop,outer);
            if(p.Contains(3873)&&side<0){
                var pos=Feet(3873,6.45f);
                var q=route.Sample(3873);
                var b=Frame(Flat(-q.R).Normalized(),Y);
                var trough=Watering();
                p.Built.Add(trough,pos,b);
                Specimen(p.Group,5,Feet(3877,8.94f),12.8f,13.97f,.61f,0xc0c299);
            }
            ReadOnlySpan<(float s,float d,float yaw,float size)> cattle=side<0?[
                (3791.66f,14.24f,.12f,.973f),(3802.52f,10.48f,1.47f,.91f),(3816.68f,11.06f,-.21f,.98f),
                (3824.6f,18.16f,-.48f,.91f),(3829.25f,8.54f,1.15f,.859f),(3836.5f,6.37f,.14f,1.052f),
                (3841.36f,11.49f,-.74f,.922f),(3835.55f,26.8f,1.12f,1),(3857.39f,33.5f,1.28f,1.074f),
                (3866.1f,14.19f,3.54f,.974f),(3872.2f,19.36f,1.21f,1.041f),(3884.5f,7.36f,1.47f,.984f),
                (3892.57f,9.12f,.26f,.955f),(3889.8f,12.76f,-1.47f,.92f),(3898.38f,27.44f,-.77f,1.01f)
            ]:[
                (3796.21f,13.14f,-1.13f,1.052f),(3811.93f,18.9f,-.362f,.92f),(3823.56f,17.42f,.44f,.98f),
                (3827.3f,11.18f,-1.19f,1.11f),(3840.7f,25.79f,.97f,.95f),(3847.31f,8.31f,.654f,.98f),
                (3854.45f,18.58f,-.29f,.819f),(3859.57f,12.54f,-.27f,.836f),(3878.07f,30.74f,3.45f,.99f)
            ];
            foreach(var (s,d,yaw,size) in cattle)if(p.Contains(s))Bovine(p,s,d,side,yaw,size,true);
        }
    }

    void HayGrazing(Piece p)
    {
        Dice r=new(44337+p.First*971);
        for(int j=0;j<155;j++){
            float s=p.First+r.Range(4.7f,195.2f),d=r.Range(405,751);
            var col=Alp.Layer(s,d);
            if(col.X<.91f||col.Y>.42f||col.Z>.01f)continue;
            bool lawn=false;
            foreach(var lot in Alp.Homesteads){
                if(Abs(s-lot.Chain)<28&&Abs(d-lot.D)<17)lawn=true;
            }
            if(lawn||Abs(d-Alp.Lane(s,0))<8.5f||Abs(d-Alp.Lane(s,1))<8.5f)continue;
            Bovine(p,s,d-route.Sample(s).Half,-1,r.Range(-PI,PI),r.Range(.88f,1.15f),false);
        }
    }

    void Bovine(Piece p,float s,float beyond,int side,float yaw,float size,bool close)
    {
        Vector3 Pos(float a,float b)=>Plot(p,s+a,beyond+b,side).Position;
        Vector3 along=(Pos(.51f,0)-Pos(-.51f,0)).Normalized();
        Vector3 across=(Pos(0,.64f)-Pos(0,-.64f)).Normalized()*side;
        var normal=across.Cross(along).Normalized();
        if(normal.Y<.888f)return;
        var basis=new Basis(along,normal,along.Cross(normal).Normalized())*RY(yaw)*Basis.FromScale(Vector3.One*size);
        var pos=Pos(0,0)-Y*.018f;
        p.Group.Place(close?"fleck":"herd",pos,basis);
        p.Near["contact_foot"].Rect(pos+normal*.052f,basis.X*4.86f,basis.Z*1.94f,White,normal);
        p.Near["contact_foot"].Rect(pos+normal*.046f,basis.X*2.87f,basis.Z*1.45f,0x8e816e,normal);
    }

}
