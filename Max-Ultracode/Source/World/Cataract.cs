using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public sealed partial class HighCoast
{
    // Cliff profiles in survey coordinates. The centre lines follow descending
    // cost paths (Tools/streambed.py), then get fitted to the final triangle grid.
    sealed record Torrent(int Seed,float Diameter,float[] U,float[] V,float[] Surface);
    readonly List<Torrent> waters=new();
    void Ravines()
    {
        Tributary(379,6.7f,[(1290,835),(1280,735),(1237,614),(1205,557),(1188,501),
            (1155,437),(1145,385),(1104,317),(1095,264),(1071,226),(1072,135),(1067,68),
            (1060,35),(1040,-15),(1025,-65),(1015,-115),(985,-165),(961,-190)]);
        Tributary(526,5.6f,[(435,820),(420,770),(375,720),(346,650),(350,620),
            (340,570),(305,520),(300,470),(290,420),(265,370),(220,320),(170,270),(140,220),
            (100,170),(100,120),(90,70),(75,20),(75,-30),(45,-80),(24,-116)]);
        Tributary(1926,9.5f,[(3450,-15),(3435,-65),(3430,-115),(3430,-165),(3420,-215),
            (3420,-265),(3409,-331),(3425,-412),(3417,-483),(3420,-515),(3425,-565),
            (3427,-632),(3435,-652),(3437,-706)]);
        Tributary(5291,8.2f,[(4010,-224),(4030,-275),(4080,-325),(4130,-375),
            (4175,-425),(4175,-475),(4175,-525),(4195,-575),(4205,-625),(4205,-675),(4225,-743)]);
    }
    void Tributary(int seed,float width,(float u,float v)[] path)
    {
        // Every point lies on one 5 m terrain row. Concentrate the flow over rock steps.
        float v0p=Round(path[0].v/unit)*unit;
        int n=(int)Round((v0p-path[^1].v)/unit)+1;
        float[] u=new float[n],v=new float[n],z=new float[n];
        int j=1;
        for(int i=0;i<n;i++){
            float y=v[i]=v0p-i*unit;
            while(j<path.Length-1&&y<path[j].v)j++;
            float x=Lerp(path[j-1].u,path[j].u,(y-path[j-1].v)/(path[j].v-path[j-1].v));
            float bend=24*(Noise(y*.013f,seed*.56f)-.5f)+8*(Noise(y*.067f,seed)-.5f);
            float best=float.MaxValue;
            for(int c=-6;c<=6;c++){
                float alt=x+bend+c*1.6f;
                float high=Elevation(alt,y);
                float diff=i==0?0:alt-u[i-1];
                float energy=high+.37f*c*c+diff*diff*.069f;
                if(energy<best){best=energy;u[i]=alt;z[i]=high;}
            }
        }
        // Cut a stream bed with a monotonically falling thalweg.
        for(int k=0;k<2;k++){
            for(int i=1;i<n-1;i++){
                u[i]=Lerp(u[i],.5f*(u[i+1]+u[i-1]),.41f);
                z[i]=Lerp(z[i],.5f*(z[i+1]+z[i-1]),.44f);
            }
        }
        float[] water=new float[n];
        for(int i=0;i<n;i++){
            float h0=z[i];
            int a=Math.Max(0,i-5),b=Math.Min(i+5,n-1);
            float face=S(.29f,.92f,(z[a]-z[b])/((b-a)*unit));
            // Concentrate the drop into a narrow fall every 110–160 m of the slope.
            float extent=seed<1000?127:111;
            float age=Wrap(i*unit+seed*.481f,extent)/extent;
            float rise=age-S(.405f,.537f,age);
            float lip=h0+rise*face*Min(51,extent*.53f);
            lip=Lerp(h0,lip,S(24,159,h0)*S(n,n-13,i)*S(0,7,i));
            if(i>0)lip=Min(lip,water[i-1]-.08f);
            water[i]=lip;
            int x=(int)Round((u[i]-u0)/unit),y=(int)Round((v[i]-v0)/unit);
            for(int c=-25;c<=25;c++){
                int k=x+c+y*w;
                float d=Abs(u0+(x+c)*unit-u[i]);
                float halo=width*1.17f+13;
                float cut=S(halo,width*.73f,d);
                float slope=S(111,halo,d);
                float ledge=height[k]+(lip-h0)*slope;
                float target=lip-2.19f+Sat(d/(width*.79f))*1.36f;
                height[k]=Lerp(ledge,target,cut);
                if(cut>.3f)stand[k]=0;
            }
        }
        waters.Add(new(seed,width,u,v,water));
    }
    void Cascade(Node3D owner,Materials mats)
    {
        var flow=mats.Custom("waterfall","cataract");
        flow.SetShaderParameter(Word.Of("noise_tex"),mats.Tex("noise.png"));
        var spray=mats.Custom("spindrift","spindrift");
        spray.SetShaderParameter(Word.Of("noise_tex"),mats.Tex("noise.png"));
        spray.RenderPriority=2;
        foreach(var run in waters){
            Model m=new();
            Surface water=m["waterfall"],haze=m["spindrift"];
            int n=run.U.Length;
            float phase=run.Seed*.641f;
            float metres=0,seconds=0;
            var dice=new Dice(run.Seed);
            var prior=Vector3.Zero;
            for(int i=0;i<n;i++){
                int a=Math.Max(i-1,0),b=Math.Min(i+1,n-1);
                float du=run.U[b]-run.U[a],dy=run.Surface[b]-run.Surface[a];
                float gradient=-dy/(unit*(b-a));
                float slide=S(.28f,2.4f,gradient);
                float duNorm=1/Sqrt(du*du+(b-a)*unit*((b-a)*unit));
                var axis=((b-a)*unit*U+du*D)*duNorm;
                var fall=(du*U+dy*Y-(b-a)*unit*D).Normalized();
                var face=axis.Cross(fall).Normalized();
                if(face.Y<0)face=-face;
                var p=Out(run.U[i],run.V[i],run.Surface[i]+.23f);
                if(i>0){
                    float distance=prior.DistanceTo(p);
                    metres+=distance;
                    seconds+=distance/(4.8f+slide*8.46f);
                }
                prior=p;
                float width=run.Diameter*(.53f+.56f*Noise(i*.127f,run.Seed)+.36f*slide);
                for(int j=-4;j<=4;j++){
                    float q=j*.25f;
                    var point=p+axis*q*(width*1.24f);
                    float live=Noise(i*.194f,j*.426f+phase);
                    point+=face*(.762f*live-.57f*q*q+.178f);
                    float froth=S(0,9,i)*S(n,n-9,i);
                    int k=water.Vert(point,face,new(q,seconds),new Color(.31f+.64f*slide,live,.3f+.63f*Noise(i*.23f,phase),froth),new(metres,phase));
                    if(i>0&&j>-4)water.SmartGrid(k-10,k-9,k,k-1);
                }
                float descent=(run.Surface[Math.Max(0,i-4)]-run.Surface[i]);
                if(i<5||i>n-2||descent<19&&!(i==n-3))continue;
                if(gradient>1.2f&&i%3!=0)continue;
                var centre=p+face*4.3f;
                for(int j=0;j<2;j++){
                    float a0=dice.Range(-.57f,.37f)+j*1.31f;
                    var unitX=U*Cos(a0)+D*Sin(a0);
                    var up=Y;
                    var basePoint=centre+unitX*dice.Range(-2,3)-D*dice.Range(0,5);
                    float w0=width*dice.Range(1.62f,2.44f);
                    int k=haze.Count;
                    var data=new Vector2(dice.Next(),dice.Range(.35f,.86f));
                    foreach(var uv in new[]{new Vector2(-1,-1),new Vector2(1,-1),new Vector2(1,1),new Vector2(-1,1)})
                        haze.Vert(basePoint+(unitX*uv.X+up*(uv.Y*.78f+.16f))*w0,-D,uv,White,data);
                    haze.Grid(k,k+1,k+2,k+3);
                }
            }
            m.Put(owner,mats,"Watercourse"+run.Seed,default,16).CastShadow=Shadow.Off;
        }
    }
}
