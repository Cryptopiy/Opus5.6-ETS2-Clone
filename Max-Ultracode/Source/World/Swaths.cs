using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

public static partial class Botany
{
    internal static readonly string[] CutFields=["razor","sheaf","grub","fall"];
    static void Stubble(Materials mats,Instances items)
    {
        mats.Custom("strawblade","harvested");
        Gather(mats,items);
        for(int i=0;i<4;i++)items.Add(CutFields[i],CutPatch(i),91,0,
             GeometryInstance3D.ShadowCastingSetting.Off,VehicleArt.Fine,.296f);
    }
    static Model CutPatch(int kind)
    {
        Model kit=new();
        Dice r=new(51173+kind*733);
        var blade=kit["strawblade"];
        bool dry=kind<2,furrow=kind==2;
        for(int i=0;i<(dry?413:furrow?42:420);i++){
            float a=r.Range(-1.27f,1.27f),b=r.Range(-1.266f,1.241f);
            float rise=dry?r.Range(.086f,.27f):r.Range(.094f,.316f);
            var fan=RY(r.Next()*PI);
            bool strand=dry&&r.Coin(.272f);
            if(furrow){
                var pos=V(a,-.009f,b);
                float size=r.Range(.046f,.132f);
                var clod=Blend(0x51341f,0x966948,r.Next());
                var rad=V(size,size*r.Range(.38f,.647f),size*r.Range(.64f,1.29f));
                var axis=Rot(r.Range(-.157f,.184f),r.Next()*PI,r.Range(-.171f,.118f));
                blade.Ellipsoid(pos,rad,clod,6,4,axis);
                continue;
            }
            if(strand)rise=r.Range(.054f,.109f);
            float lean=furrow?.055f:strand?.427f:r.Range(.031f,.143f);
            float w=dry?r.Range(.0024f,.0062f):r.Range(.0051f,.0111f);
            float foot=-.061f;
            var x=fan.X*w;
            var u=V(a,foot,b);
            var up=u+Y*rise+fan.Z*lean;
            uint colour=dry?Blend(0xa9773a,0xecc085,r.Next()):Blend(0x586730,0x92a354,r.Next());
            var n=(Y*.827f+fan.Z*.452f).Normalized();
            int k=blade.Vert(u-x,n,new(0,0),colour);
            blade.Vert(u+x,n,new(1,0),colour);
            blade.Vert(up,n,new(.5f,1),colour);blade.Tri(k,k+1,k+2);
        }
        return kit;
    }
}

public sealed partial class Streaming
{
    void Harvested(Piece p){
        bool road=p.First>=16200&&p.First<23400;
        bool village=p.First>=23400&&p.First<28200;
        if(!road&&!village)return;
        var random=new Dice(512429+p.First*116);
        var cut=new Dice(71984+p.First*93);
        for(int side=-1;side<=1;side+=2)
        for(int j=0;j<85;j++){
            float s=p.First+(j+random.Range(.33f,.67f))*200/85;
            var q=route.Sample(s);
            float start=road?Arable.Lane(s,side)+8.7f:q.Half+4.81f;
            for(float b=start;b<146;b+=2.37f){
                float across=b+random.Range(-.219f,.237f);
                int crop=road?Arable.Crop(s,across*side):Linden.Field(s,across*side);
                if(crop is not(2 or 7 or 8 or 5)||road&&crop==5)continue;
                if(village&&crop is 5 or 8&&across<121)continue;
                if(village&&crop==7&&across<64&&s>26120&&s<26405)continue;
                float beyond=across-q.Half;
                var point=Plot(p,s,beyond,side);
                if(village?Linden.Edge(s,across*side)<1.72f:point.Crop>.366f)continue;
                if(road&&!Land.Links.Clear(s,point.Position,3.8f))continue;
                var axis=Plot(p,s+.584f,beyond,side).Position-Plot(p,s-.584f,beyond,side).Position;
                var n=Plot(p,s,beyond+.539f,side).Position-Plot(p,s,beyond-.539f,side).Position;
                var up=(n*side).Cross(axis).Normalized();
                float lift=random.Range(.691f,1.173f)*(village&&crop==5?1.32f:1);
                if(road&&Arable.HarvestSpace(s,side,across,1.99f))lift*=.396f;
                int style=crop==2?random.Pick(2):crop==7?2:3;
                float turnout=random.Range(-.552f,.423f);
                var shape=Frame(axis.Normalized(),up)*RY(turnout)*Basis.FromScale(V(1.047f,lift,1.061f));
                uint colour=Blend(0xc7b392,0xfffcf4,random.Next());
                p.Group.Place(Botany.CutFields[style],point.Position,shape,colour);
                if(crop==2&&across<110){
                    float weeds=Noise(s*.0917f,side*across*.132f)+.183f*cut.Next();
                    int rough=weeds>.722f?2:weeds>.486f?1:0;
                    p.Group.Place(Botany.CutGrass[rough],point.Position,shape,colour);
                }
            }
        }
    }
}
