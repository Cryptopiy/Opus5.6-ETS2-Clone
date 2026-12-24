using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public static partial class Town
{
    static void RolledStraw(Materials mats,Instances items)
    {
        foreach(string key in new[]{"raw_straw","straw_cut","straw_wire"}){
            var fibre=mats.Custom(key,"twine");
            fibre.SetShaderParameter("strand",mats.Tex(key=="straw_cut"?"spirale.png":"stubble.png"));
            fibre.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
            fibre.SetShaderParameter("end_on",key=="straw_cut");
            fibre.SetShaderParameter("loose",key=="straw_wire");
        }
        Model roll=new();Model chaff=new();
        var straw=roll["raw_straw"];var fine=chaff["straw_wire"];
        var end=roll["straw_cut"];
        Dice r=new(3984);
        var center=Y*.746f;
        const int n=39;
        float Radius(float angle,float at)
        {
            float warp=Sin(7*angle+.54f*at)*.0094f+.0061f*Sin(19*angle-at*4.2f)+.014f*Sin(3*angle-at*.504f);
            float valley=Abs(Abs(at)-.422f);
            return .792f+warp-.02f*S(.258f,.594f,Abs(at))-.043f*S(.613f,.701f,Abs(at))-.018f*S(.062f,.0f,valley);
        }
        Vector3 Clip(Vector3 pos){
            if(pos.Y<.042f)pos.Y=Lerp(pos.Y,-.016f,S(.042f,-.062f,pos.Y));
            return pos;
        }
        Vector3 Radial(float a)=>V(Cos(a),Sin(a),0);
        Vector3 Skin(float a,float z){
            float irregular=Sin(13*a+.66f*z)*.011f+Sin(19*a+.87f*z)*.0085f;
            return Clip(center+Z*(z+irregular*S(.66f,.7f,Abs(z)))+Radial(a)*Radius(a,z));
        }
        float[] bands=[-.699f,-.671f,-.569f,-.456f,-.421f,-.378f,-.161f,.063f,.349f,.42f,.468f,.604f,.681f,.707f];
        for(int j=0;j<bands.Length;j++){
            float z=bands[j];
            for(int i=0;i<=n;i++){
                float a=i*Tau/n;
                var tang=Skin(a+.028f,z)-Skin(a-.028f,z);
                var axis=Skin(a,z+.013f)-Skin(a,z-.013f);
                var normal=tang.Cross(axis).Normalized();
                if(normal.LengthSquared()<.1f)normal=Radial(a);
                float hue=.893f+.047f*Sin(19.2f*z+5*a)+.062f*Sin(8*a+.689f*z);
                var p=Skin(a,z);
                int k=straw.Vert(p,normal,new(z,(float)i/n),Tint(0xfff9ec,hue));
                if(j>0&&i>0)straw.SmartGrid(k-n-2,k-n-1,k,k-1);
            }
        }
        for(int dir=-1;dir<=1;dir+=2){
            float z=dir>0?.707f:-.699f;
            var pole=center+Z*(z-dir*.017f);
            int focus=end.Vert(pole,Z*dir,new(.5f,.5f),0xe2d5bb);
            const int rings=8;
            for(int j=1;j<=rings;j++)for(int i=0;i<=n;i++){
                float a=i*Tau/n;
                float t=j/(float)rings;
                var unit=Radial(a);
                var outer=Skin(a,z);
                float delta=(.023f*Sin(j*2.868f-.26f*Sin(a*3+dir*6))+.008f*Sin(a*12+j*.843f))*(1-S(.78f,1,t));
                var p=pole.Lerp(outer,t)+Z*(dir*delta);
                var v=Vector3.Zero;
                if(j==rings)v+=unit*.402f;
                else v+=unit*Sin(j*2.868f+.882f)*.194f;
                var normal=(Z*dir+v).Normalized();
                var st=new Vector2(Cos(a)*.476f,-Sin(a)*.476f);
                float tone=.818f+.159f*t+.044f*Sin(11*a)*Sin(j*2.311f);
                int k=end.Vert(p,normal,new Vector2(.5f,.5f)+st*t,Tint(0xfff5e6,tone));
                if(i==0)continue;
                if(j==1){
                    end.Tri(focus,dir>0?k-1:k,dir>0?k:k-1);
                }else end.SmartGrid(k-n-2,k-n-1,k,k-1);
            }
            Vector3[] rope=new Vector3[69];
            for(int i=0;i<rope.Length;i++){
                float a=Tau*i/(rope.Length-1);
                float z0=.424f*dir+.005f*Sin(a*3.1f)+.003f*Sin(a*7);
                rope[i]=Clip(center+Z*z0+Radial(a)*(Radius(a,z0)+.009f));
            }
            chaff["plain"].Tube(rope,.0046f,0xa27b49,5);
        }
        for(int i=0;i<2621;i++){
            float a=r.Range(0,Tau),b=r.Range(-.704f,.707f);
            var ray=Radial(a);
            var across=Radial(a+PI*.5f);
            bool face=i%3==0;
            bool scruff=i%5==1;
            var o=Skin(a,b);
            var normal=ray;
            var width=Z;
            if(face){
                float amount=Sqrt(r.Next());
                a+=.07f*Sin(7*b);
                float z=r.Coin()?-.709f:.718f;
                o=center+Z*(z+Sign(z)*r.Range(-.006f,.009f))+ray*(.742f*amount);
                normal=Z*Sign(z);
                width=ray;
            }
            o+=normal*r.Range(-.012f,.026f);
            var along=across*r.Sign();
            width=(width+normal*r.Range(-1.3f,1.3f)).Normalized();
            float size=r.Range(.049f,.196f)*(face?.727f:1);
            var bend=along*size+width*r.Range(-.096f,.104f);
            var end0=o+bend+normal*r.Range(-.03f,scruff?.084f:.022f);
            var mid=o.Lerp(end0,.524f)+normal*r.Range(-.003f,.019f);
            var strip=width*r.Range(.00094f,.0033f);
            uint tone=Blend(0x916338,0xffdeb1,r.Range(.104f,.91f));
            int k=fine.Vert(o-strip,normal,Vector2.Zero,tone);
            fine.Vert(o+strip,normal,Vector2.Right,tone);
            fine.Vert(mid+strip,normal,Vector2.One,tone);
            fine.Vert(mid-strip,normal,Vector2.Down,tone);
            fine.Vert(end0,normal,new(.5f,1),tone);
            fine.SmartGrid(k,k+1,k+2,k+3);
            fine.Tri(k+3,k+2,k+4);
        }
        items.Add("roll",roll,1336);items.Add("chaff",chaff,114,0,Shadow.Off,VehicleArt.Fine);
    }
    static void Crops(Materials mats,Instances items)
    {
        RolledStraw(mats,items);
        Dice r=new(9411);
        var flue=mats.Custom("flue","flue");flue.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        var model=new Model();var smoke=model["flue"];
        for(int i=0;i<17;i++){
            var seed=new Vector2(i/17f,r.Next());int v=smoke.Count;
            foreach(var u in new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)})
                smoke.Vert(V(u.X*2-1,u.Y*2-1,0),Z,u,White,seed);
            smoke.Grid(v,v+1,v+2,v+3);
        }
        items.Add("chimneys",model,435,0,Shadow.Off,1,16);
    }
}

public sealed partial class Streaming
{
    void Harvest(Piece p)
    {
        if(p.First<23400||p.First>=28200)return;
        Dice r=new(p.First*283);
        for(int side=-1;side<=1;side+=2){
            for(float b=8;b<241;b+=r.Range(14,32)){
                bool line=r.Coin(.56f);
                for(float s=p.First+r.Range(2,27);s<p.First+200;s+=r.Range(27,59)){
                    float dist=b+r.Range(0,line?7:22);
                    float along=(dist+route.Sample(s).Half)*side;
                    if(Linden.Field(s,along)!=2||Linden.Edge(s,along)<3.15f)continue;
                    var g=Plot(p,s,dist,side);
                    if(g.Crop<.7f)continue;
                    float scale=r.Range(.938f,1.236f);
                    SetBale(p,s,dist,side,g.Position,scale,r.Range(0,PI),r);
                }
            }
            for(int i=0;i<784;i++){
                float s=p.First+199.99f*r.Next();
                if(Linden.Field(s,(route.Sample(s).Half+9.32f)*side)!=2)continue;
                float d=r.Range(4.986f,8.184f);
                bool vertical=d<7.5f&&Noise(.066f*s,.48f*d)>.483f;
                var g=Plot(p,s,d,side);
                float w=r.Range(.17f,.53f);
                float h=r.Range(.346f,.694f)*(vertical?1:.344f);
                float turn=r.Next()*PI;
                var shade=Blend(0xcba26d,0xfff1cf,r.Next());
                float field=Noise(.064f*s,.273f*d+side*7);
                int type=field>.617f?1:field<.364f?3:0;
                if(i%9==2)type=6;
                string seed=i%13==1?Botany.Flowers[1]:i%17==5?Botany.Flowers[3]:Botany.Tufts[type];
                float span=.205f+.873f*w;
                float height=(vertical?.153f:.064f)+h*(.611f+.519f*field);
                p.Group.Place(seed,g.Position-Y*.016f,RY(turn)*Basis.FromScale(V(span,height,span)),shade);
            }
        }
    }
}
