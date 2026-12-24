using Godot;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public sealed partial class HighCoast
{
    // Alongshore, number of plots at the lower terrace, upper terrace and church.
    static readonly (int center,int low,int high,bool church)[] Landings=[
        (-799,5,3,false),(-406,5,6,false),(194,3,2,false),(450,6,5,true),
        (790,5,3,false),(1427,4,0,false),(1832,5,5,false),(2284,4,0,false),
        (2491,4,2,false),(3876,4,1,false),(4037,6,5,true)];
    readonly record struct Stead(Transform3D Site,int Town,int Seed,bool Chapel,int Row);
    readonly List<Stead> farms=[];
    byte[] clearings;

    void SurveyLanding()
    {
        clearings=new byte[w*h];
        foreach(var (center,low,high,church) in Landings){
            var r=new Dice(412*center);
            for(int j=0;j<2;j++){
                int count=j==0?low:high;
                if(count==0)continue;
                float spacing=r.Range(22f,28.5f);
                for(int l=0;l<count;l++){
                    bool steeple=church&&j==1&&l==1;
                    float target=center+spacing*(l-(count-1)*.5f)+r.Range(-3.73f,3.8f);
                    float best=1e6f,slope=0;
                    var point=Vector3.Zero;
                    float shift=r.Range(-4.3f,4.8f);
                    // Fit a rock plinth to the lowest-gradient site near the
                    // desired contour. Sample the footprint as well as its centre.
                    for(int i=-2;i<=2;i++){
                        float u=target+i*2.83f;
                        float water=Inward(Shore(u));
                        for(int m=-3;m<=3;m++){
                            float v=water+(j==0?22.5f:56.2f)+m*3.09f+shift;
                            if(v-water<12)continue;
                            float y=Elevation(u,v);
                            if(y<3.6f||y>63)continue;
                            float dx=Elevation(u+5,v)-Elevation(u-5,v);
                            float dz=Elevation(u,v+5)-Elevation(u,v-5);
                            float range=Sqrt(dx*dx+dz*dz);
                            if(range>(steeple?9.5f:7.96f))continue;
                            var p=Out(u,v,y);
                            bool free=true;
                            foreach(var other in farms)
                                if(other.Site.Origin.DistanceSquaredTo(p)<20*20){free=false;break;}
                            if(!free)continue;
                            float cost=range+.27f*Abs(m)+.47f*Abs(i)+.08f*Abs(y-(j==0?9:24));
                            if(cost<=best){
                                point=p;best=cost;
                                slope=ClampStep(Atan2(-dx,Max(3,dz)),.46f);
                            }
                        }
                    }
                    if(best>200)continue;
                    float angle=slope+r.Range(-.15f,.14f);
                    int seed=r.Pick(19001);
                    var frame=Frame(D,Y)*RY(angle);
                    bool turned=!steeple&&r.Coin(.34f);
                    if(turned)frame*=RY(r.Sign()*PI*.5f);
                    float y0=point.Y+.71f+r.Range(.02f,.47f);
                    int x=(int)((Along(point)-u0)/unit);
                    int z=(int)((Inward(point)-v0)/unit);
                    for(int iy=z-6;iy<=z+4;iy++){
                        for(int ix=x-4;ix<=x+4;ix++){
                            int index=iy*w+ix;
                            var dp=Flat(Point(index)-point);
                            float fwd=dp.Dot(D),side=dp.Dot(U);
                            float grassy=1-S(8.7f,21.26f,Max(Abs(side),Abs(fwd+3.1f)));
                            float shade=1-S(2.4f,11.3f,Max(Abs(side),Abs(fwd)));
                            clearings[index]=(byte)Max(clearings[index],(int)(255*Sat(grassy-.74f*shade)));
                            if(Abs(side)<12.28f&&fwd<9.91f)stand[index]=0;
                            float distance=Max(Abs(dp.Dot(frame.X))*.92f,Abs(dp.Dot(frame.Z)));
                            float amount=S(11.9f,4.1f,distance);
                            if(amount<.01f||height[index]<1.04f)continue;
                            height[index]=Lerp(height[index],Min(y0-.46f,height[index]+.51f),amount);
                        }
                    }
                    point.Y=y0;
                    farms.Add(new(new(frame,point),center,seed,steeple,j));
                }
            }
        }
        static float ClampStep(float a,float m)=>Min(m,Max(-m,a));
    }

    void FishingCommunities(Node3D owner,Materials mats)
    {
        GD.Print($"Brekke {farms.Count} anchored homes");
        // Neighbouring towns share their houses. Eighteen materials for each of eleven were a fifth of all
        // draw calls along the sound.
        Model kit=new();
        for(int n=0;n<Landings.Length;n++){
            var landing=Landings[n];
            Model yard=new();
            var town=landing.center;
            for(int j=0;j<=1;j++){
                Vector3 last=default;
                foreach(var lot in farms){
                    if(lot.Town!=town||lot.Row!=j)continue;
                    Steading(kit,yard,lot);
                    var frame=lot.Site.Basis;
                    var outside=frame.Z.Dot(D)<-.521f?frame.Z:frame.X.Dot(D)<0?frame.X:-frame.X;
                    var door=lot.Site.Origin+outside*7.52f;
                    var p=door-D*3.57f;
                    p.Y=Elevation(Along(p),Inward(p))+.43f;
                    if(last!=default&&Flat(last-p).Length()<46)RetainingWall(kit,last,p);
                    last=p;
                    if((lot.Seed%7)<2){
                        var top=p+Y*4.29f;
                        kit["iron"].Rod(p-Y*1.52f,top,.123f,0x806950,7,true,.082f);
                        kit["iron"].Box(top,V(.413f,.307f,.372f),0x6a6b63);
                        kit["street_lamp"].Box(top-Y*.21f,V(.31f,.176f,.264f),0xffcf88);
                        Glare.Quay(kit,top-Y*.34f,1.86f,0xffb565,-12,.055f);
                    }
                }
            }
            Landing(kit,yard,town);
            var near=yard.Put(owner,mats,"Court"+town,default,16);
            near.CastShadow=Shadow.Off;
            near.VisibilityRangeEnd=956;
            if(n!=4&&n!=8&&n!=Landings.Length-1)continue;
            kit.Levels=true;
            var main=kit.Put(owner,mats,"Leie"+town,default,16);
            main.CastShadow=Shadow.Off;
            main.VisibilityRangeEnd=4980;
            kit=new();
        }
    }

    void RetainingWall(Model m,Vector3 a,Vector3 b)
    {
        int count=(int)Ceiling(Flat(a-b).Length()/3.65f);
        var start=a;
        var stone=m["quarry"];
        for(int i=1;i<=count;i++){
            float s=i/(float)count;
            var end=a.Lerp(b,s);
            float e=Elevation(Along(end),Inward(end));
            end.Y=Max(e+.32f,end.Y-.55f);
            if(end.Y<.15f||start.Y<.15f){start=end;continue;}
            var side=(end-start).Cross(Y).Normalized();
            if(side.Dot(D)<0)side=-side;
            stone.Beam(start-Y*1.635f,end-Y*1.635f,.81f,3.24f,0xb7b59d,Y,2.1f);
            m["gravel"].Beam(start+side*1.115f-Y*.156f,end+side*1.115f-Y*.156f,2.35f,.2f,0xe5dfcf,Y,2.42f);
            m["iron"].Rod(start-Y*.16f,start+Y*.94f,.054f,0x686b63,5);
            m["steel"].Beam(start+Y*.86f,end+Y*.86f,.076f,.07f,0x9ca3a1);
            start=end;
        }
    }
}
