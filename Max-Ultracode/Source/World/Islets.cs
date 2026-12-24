using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.HighCoast;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public sealed partial class Pilotage
{
    // Windward shores of the lighthouse reef, two shallows and the outer islands
    // of the harbour. Each island is a closed footprint independent of road station.
    readonly record struct Head(float A,float B,float MaxY,float Width,float Depth,float Angle,int Key)
    {
        public Basis Rotation=>RY(Angle);
        public Vector3 Origin=>Out(A,B);
        public Vector3 Cell(float x,float z)
        {
            var p=Origin+Rotation*V(x,0,z);
            float a=Fbm(p,Max(Width*.31f,31));
            float b=Fbm(p,26);
            float c=Fbm(p,7.1f);
            float v=x/Width+(a-.51f)*.172f;
            float w=z/Depth+(b-.46f)*.109f;
            float dist=Sqrt(v*v+w*w);
            float bluff=Min(1.0f,.26f+.71f*(Abs(w)+.45f*a));
            float shape=1-dist+(a-.52f)*.41f+(b-.5f)*.22f+(c-.5f)*.1f;
            float form=Lerp(shape,S(.045f,.84f,shape)-.15f,bluff);
            p.Y=MaxY*form+Min(3.2f,MaxY*.16f)*(c-.48f)-MaxY*.047f-
                Min(63,MaxY*1.04f)*S(.89f,1.22f,dist);
            if(Key==0){
                var site=HomeFrame.Transposed()*(p-Centre);
                float court=S(37,21,Max(0,Abs(site.X-9.2f)-3))*S(24,12,Abs(site.Z+1.6f));
                p.Y=Lerp(p.Y,Datum+(c-.47f)*.19f,court);
            }
            return p;
        }
    }
    static readonly Head[] Bars=[
        new(4934,-1125,22.7f,149,94,-.125f,0),new(4730,-1055,8,90,54,.43f,1),
        new(5070,-1017,13,121,68,.143f,2),new(5216,-863,31,168,96,.31f,3),
        new(5490,-619,108,512,391,.51f,4),new(6060,-451,149,577,273,.19f,5),
        new(6450,-1103,99,562,470,-.46f,6),new(6960,-1240,131,271,681,-.43f,7),
        new(7152,-2242,76,593,168,-.22f,8),new(7752,-2457,117,642,461,-.33f,9),
        new(7291,-3109,36,454,194,-.53f,10),new(1680,-831,18.3f,160,91,-.79f,11)];
    static void IsletTerrain(Model m,Head bar)
    {
        var g=m["earth"];
        int count=bar.Key==0?81:bar.Width>250?69:33;
        for(int i=-count;i<=count;i++)for(int j=-count;j<=count;j++){
            var p=bar.Cell(i*bar.Width*1.31f/count,j*bar.Depth*1.32f/count);
            float k=Fbm(p,38);
            int v=g.Vert(p,Y,new(p.X,p.Z),new Color(.105f+.69f*k,.28f,.83f,0),new(16,32100));
            if(i!=-count&&j!=-count)g.Grid(v-count*2-2,v-count*2-1,v,v-1);
        }
        g.SmoothNormals();
        const int steps=160;
        int previous=-1;
        var edge=m["coastbreak"];
        for(int i=0;i<=steps;i++){
            float a=Tau*i/steps;
            Vector3 Spot(float radius)=>bar.Cell(Cos(a)*bar.Width*radius,Sin(a)*bar.Depth*radius);
            float low=0,high=1.28f;
            for(int j=0;j<12;j++){
                float b=(low+high)*.5f;
                if(Spot(b).Y>0)low=b;else high=b;
            }
            var p=Flat(Spot(low));var outwards=(p-bar.Origin).Normalized();
            int v=edge.Vert(p-outwards*5.7f,Y,new(i,0),White);
            edge.Vert(p+outwards*14.23f,Y,new(i,1),White);
            if(previous>=0)edge.Grid(previous,previous+1,v+1,v);
            previous=v;
        }
    }
    static void Cove(Model m,Head bar)
    {
        foreach(float angle in new[]{.87f,1.677f,2.073f}){
            float aim=Yaw(-HomeFrame.Z)+angle-1.42f;
            var direction=Heading(aim+PI);
            var rot=Frame(-direction,Y);
            var loc=bar.Rotation.Transposed()*direction;
            float lo=24,hi=191;
            for(int i=0;i<13;i++){
                float d=(lo+hi)*.5f;
                if(bar.Cell(loc.X*d,loc.Z*d).Y>0)lo=d;else hi=d;
            }
            var start=bar.Origin+direction*(hi+4.3f);
            var xf=new Transform3D(rot,start+Y*1.4f);
            Nautical.Boathouse(m,m,xf,6.53f,9.74f,0xc84838,(int)(angle*238),false);
            if(angle>1.92f)continue;
            m.Add(Nautical.FishingBoat(165,false),start+direction*9.93f+rot.X*6.7f,rot*RY(PI*.48f));
        }
    }
    internal static void Stones(Model m,Vector3 centre,Vector3 d,Basis frame,int seed)
    {
        var g=m["earth"];
        for(int j=0;j<=5;j++){
            float v=-PI*.5f+PI*j/5;
            for(int i=0;i<=9;i++){
                float t=Tau*i/9;
                var n=Heading(t)*Cos(v)+Y*Sin(v);
                float Corner(float f)=>Sign(f)*Pow(Abs(f),.78f);
                var b=V(Corner(n.X),Corner(n.Y),Corner(n.Z));
                var p=centre+frame*(b*d*(.83f+.29f*Hash(seed+j*9+(i%9))));
                var norm=frame*n;
                int k=g.Vert(p,norm,new(p.X,p.Z),new Color(.63f,.41f,1f,0),new(18,35000));
                if(i*j>0)g.SmartGrid(k-11,k-10,k,k-1);
            }
        }
    }
    static void Crown(Model m,Vector3 position,float height,ref Dice r)
    {
        float rise=height;
        float span=rise*r.Range(.51f,.79f);
        float sink=2.31f;
        var p=position-Y*sink;
        var (l,z,c,h)=HighCoast.TreeUV[r.Pick(4)];
        float theta=r.Range(-PI,PI);
        uint rgb=Blend(0x394741,0x959b78,r.Next());
        var crown=m["coastal"];
        for(int j=0;j<2;j++){
            var right=Heading(theta+PI*j*.5f);
            var a=p-right*span*((c-l)/(z-l));
            var b=a+right*span;
            int k=crown.Vert(a,Y,new(l/1774,.99f),rgb,new(0,-1));
            crown.Vert(b,Y,new(z/1774,.99f),rgb,new(0,1));
            crown.Vert(b+Y*rise,Y,new(z/1774,(887-h)/887),rgb,new(1,1));
            crown.Vert(a+Y*rise,Y,new(l/1774,(887-h)/887),rgb,new(1,-1));
            crown.Grid(k,k+1,k+2,k+3);
        }
    }
    void Islets(Materials mats,Instances models)
    {
        foreach(var bar in Bars){
            Model m=new();
            IsletTerrain(m,bar);
            var r=new Dice(15473+bar.Key*643);
            var bushes=new Scatter();
            Vector3 CastShore(float f)=>bar.Cell(r.Range(-bar.Width,bar.Width)*f,r.Range(-bar.Depth,bar.Depth)*f);
            int num=bar.Key==0?780:bar.Width<220?370:360;
            for(int i=0;i<num;i++){
                var spot=CastShore(1.07f);
                if(spot.Y<-4.76f||spot.Y>10.9f)continue;
                float size=r.Range(1.7f,8.35f)*(bar.Width>225?1.48f:1f);
                if(bar.Key==0){
                    var point=Flat(spot-Centre);
                    float az=Rad(Yaw(point)-(Yaw(-HomeFrame.Z)+PI));
                    float clearance=Min(Abs(az+.55f),Min(Abs(az-.257f),Abs(az-.653f)))*point.Length();
                    if(clearance<size*1.72f+10)continue;
                    size*=.81f;
                }
                var scale=V(r.Range(1.05f,1.71f),r.Range(.49f,1.12f),r.Range(.68f,1.13f))*size;
                Stones(m,spot-Y*scale.Y*.499f,scale,Rot(r.Range(-.51f,.31f),bar.Angle+r.Range(-.39f,.39f),r.Range(-.35f,.48f)),i);
            }
            for(int i=0;i<(bar.Width>215?21455:bar.Key==0?662:411);i++){
                var spot=CastShore(1);
                if(spot.Y<3.51f)continue;
                float patch=.67f*Fbm(spot,133)+.33f*Fbm(spot,34.87f);
                if(patch<.32f||!r.Coin(S(.32f,.61f,patch)))continue;
                if(bar.Key==0){
                    var local=HomeFrame.Transposed()*(spot-Centre);
                    if(local.Z> -11&&Abs(local.X)<39)continue;
                }
                float h=r.Range(8.7f,21.2f)*(.58f+.87f*patch);
                if(bar.Width>215){Crown(m,spot,h,ref r);continue;}
                if(bar.Key==0)h*=.66f;
                float w=h*r.Range(1.06f,1.41f);
                bool spruce=r.Coin(.77f);
                int type=spruce?(bar.Key<3?2:r.Pick(4)):r.Coin(.5f)?4:6;
                var tilt=RY(r.Range(0,Tau))*Basis.FromScale(V(w,h,w)*(1/16f));
                bushes.Place(Botany.Soft[type],spot-Y*1.35f,tilt,Blend(0x788c84,0xebecbd,r.Next()));
            }
            if(bar.Key==0){
                Cove(m,bar);
                for(int j=0;j<16;j++){
                    float a=r.Range(-.153f,Tau);
                    float d=r.Range(42,72);
                    var p=bar.Cell(d*Cos(a)*1.31f,d*Sin(a));
                    if(p.Y<3.41f)continue;
                    float h=r.Range(.54f,1.21f);
                    bushes.Place(Botany.Salt[r.Pick(4)],p-Y*.29f,RY(.63f+r.Range(-.46f,.64f))*Basis.FromScale(Vector3.One*h),0xc7c8b7);
                }
            }
            m.Put(fleet,mats,"Rock"+bar.Key,default,16).CastShadow=Shadow.Off;
            models.Put(fleet,bushes);
        }
    }
}
