using System;
using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Kesselbach;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public sealed partial class Streaming
{
    static float Flume(float span,float cross,float run,float slope)
    {
        float noise=.37f*Fbm(run*.31f,cross*.49f)+.63f*Fbm(.076f*run,.17f*cross);
        float shift=.49f*Sin(.106f*run)+.37f*Cos(.18f*run+cross*.113f);
        float edge=S(.63f,1.05f,Abs(cross)/span);
        float drop=S(.2f,.74f,slope);
        return (noise-.5f)*(.66f+.18f*edge+drop*.39f)+shift*.125f-.25f*edge;
    }
    void Cascades()
    {
        var water=mats.Custom("flume","flume");
        water.SetShaderParameter(Word.Of("noise_tex"),mats.Tex("noise.png"));
        water.SetShaderParameter(Word.Of("foam_tex"),mats.Tex("swell.png"));
        water.SetShaderParameter(Word.Of("rapid_tex"),mats.Tex("rapids.png"));
        water.SetShaderParameter(Word.Of("bottom_tex"),mats.Tex("gravel.jpg"));
        var model=new Model();
        var flume=model["flume"];
        const int strips=46;
        for(int i=0;i<Pool.Length;i++){
            var a=Pool[i];
            for(int j=0;j<=strips;j++){
                float u=(j*2f/strips-1)*1.45f;
                float lateral=u*a.Radius;
                var point=a.P+a.R*lateral;
                float height=Flume(a.Radius,lateral,a.D,a.Grade);
                point.Y+=height-4*S(1.13f,1.43f,Abs(u));
                float wake=Max(0,height+.23f)+.72f*a.Grade;
                float ripple=Sat(.24f+Fbm(point,6)*.68f);
                float border=S(.48f,1.16f,Abs(u));
                var tint=new Color(Sat(wake),ripple,border,1);
                int k=flume.Vert(point,Y,new(lateral,a.D),tint,new(a.R.X,a.R.Z));
                if(i>0&&j>0)flume.SmartGrid(k-strips-2,k-strips-1,k,k-1);
            }
        }
        flume.SmoothNormals();
        var waterNode=model.Put(root,mats,"Kesselbach");
        waterNode.CastShadow=Shadow.Off;waterNode.VisibilityRangeEnd=3500;
    }
    void RiverRocks(Piece p)
    {
        // Keep the banks in the same streaming group as the bridge so the LOD of
        // the scanned stones can be shared with the rest of the route.
        if(p.First>=1200&&p.First<=2000)GravelBars(p);
        if(p.First!=1600)return;
        Dice r=new(834627);
        for(int i=18;i<Pool.Length-26;i++){
            var a=Pool[i];
            if(a.P.Y<33.2f)break;
            float w=Fbm(a.P,27);
            for(int j=0;j<4;j++){
                if(!r.Coin(.13f+.63f*w))continue;
                int side=r.Sign();
                float span=a.Radius;
                float lateral=side*span*r.Range(.7f,1.13f);
                bool broken=(w>.53f||i%147<19)&&i%51<32;
                if(j==3&&broken)lateral=r.Range(-.83f,.83f)*span;
                float size=r.Range(.43f,2.86f)*(.66f+.82f*w);
                if(j==2&&r.Coin(.15f))size*=1.8f;
                float subsidence=r.Range(.15f,.44f);
                Vector3 pos=a.P+lateral*a.R+Y*(Flume(span,lateral,a.D,a.Grade)-size*subsidence);
                var b=Rot(r.Range(-.43f,.27f),r.Range(-PI,PI),r.Range(-.31f,.61f));
                uint hue=Blend(0x8c918a,0xe6e5d6,r.Next());
                bool large=size>1.92f&&j<3;
                p.Group.Place(Rocks[r.Pick(Rocks.Length)]+(large?"bar":""),pos,b*Basis.FromScale(size*V(1.2f,.91f,1.04f)),hue);
            }
        }
    }
    void GravelBars(Piece p)
    {
        Dice r=new(p.First*17+32455);
        for(int i=0;i<7200;i++){
            float s=p.First+r.Range(.02f,199.99f);
            int sign=(i&1)*2-1;
            if(sign>0&&(s<1630||s>2130))continue;
            float d=sign>0?r.Range(1.1f,620):r.Range(1.1f,376);
            var a=Plot(p,s,d,sign);
            var hit=a.Position;
            if(hit.Y<Tarn-.12f||a.Crop<.024f)continue;
            float k=Noise(hit.X*.043f,hit.Z*.059f);
            if(r.Coin(.34f+.5f*k)){
                float radius=r.Range(.26f,2.1f)*(1.64f-.95f*a.Crop);
                var b=Rot(r.Range(-.57f,.44f),r.Range(-PI,PI),r.Range(-.42f,.42f));
                p.Group.Place(Rocks[r.Pick(Rocks.Length)]+(radius>2?"bar":""),hit-Y*radius*.18f,b*Basis.FromScale(V(radius,radius*.98f,radius*1.35f)),Blend(0x9ca08e,0xeff4e8,r.Next()));
            }
            if(a.Crop>.84f||k<.19f)continue;
            uint col=Blend(0x879a71,0xf5f2cb,r.Next());
            float size=r.Range(.84f,4.19f);
            p.Group.Place(Botany.Grass[r.Coin(.4f)?6:7],hit-Y*size*.14f,RY(r.Range(-PI,PI))*Basis.FromScale(V(1.15f,1,1.23f)*size),col);
            if(r.Coin(.16f)&&a.Crop<.63f)Specimen(p.Group,5,hit,size*2.7f,size*2.88f,r.Range(-PI,PI),col);
        }
    }
}
