using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    // Retain every frond and its exact sway along the spine. At the second
    // distance the two edges of the blade are enough to describe its curl.
    static void Glade(string key,Instances items,Proximity detail,Model plant,bool fern)
    {
        int length=fern?24:10;
        string mat=fern?"polypody":"blades";
        Surface s=plant[mat];
        items.Add(key,plant,fern?131:106,0,GeometryInstance3D.ShadowCastingSetting.On,VehicleArt.Fine);
        for(int level=1;level<3;level++){
            int[] knots=fern?(level==1?[0,2,4,6,7]:[0,4,7]):(level==1?[0,2,4]:[0,3,4]);
            var reduced=new Model();
            var outgrowth=reduced[mat];
            for(int i=0;i<s.Count;i+=length){
                if(!fern&&level==2&&(i/length)%3==0)continue;
                int start=outgrowth.Count;
                foreach(int knot in knots){
                    int a=i+knot*(fern?3:2),b=a+(fern?2:1);
                    for(int j=a;j<=b;j+=b-a){
                        var t=s.Points[j];
                        if(!fern&&level==2)t+=(t-s.Points[j==a?b:a])*.194f;
                        outgrowth.Vert(t,s.Normals[j],s.Tex[j],s.Tints[j],s.Data[j]);
                    }
                    int k=outgrowth.Count-1;
                    if(k>start+1){
                        if(fern)outgrowth.SmartGrid(k-3,k-2,k,k-1);
                        else outgrowth.Grid(k-3,k-2,k,k-1);
                    }
                }
            }
            items.Add(key+level,reduced);
        }
        detail.Sprigs(key,items,fern);
    }
    static void RockPlants(Materials mats,Instances items,Proximity detail)
    {
        var leaf=mats.Custom("polypody","leaves");
        leaf.SetShaderParameter("crown",mats.Tex("fronds.png"));
        leaf.SetShaderParameter("balance",V(.693f,.89f,1.43f));
        leaf.SetShaderParameter("reach",new Vector4(0,0,66,119));
        leaf.SetShaderParameter("flexible",.553f);
        leaf.SetShaderParameter("cut",.231f);
        leaf.SetShaderParameter("below",.68f);
        for(int variant=0;variant<2;variant++){
            Dice r=new(79046+variant*711);
            var shrub=new Model();
            var stem=shrub["polypody"];
            int n=variant==0?13:9;
            for(int i=0;i<n;i++){
                float angle=i*2.39f+r.Range(-.57f,.44f);
                Vector3 f=Heading(angle);
                Vector3 b=Y.Cross(f);
                var root=f*r.Range(.011f,.039f)-Y*.043f;
                int index=r.Pick(4);
                float rise=i<2?r.Range(.21f,.54f):r.Range(.36f,.59f);
                float reach=i<2?r.Range(.08f,.245f):r.Range(.28f,.618f);
                float fall=i<2?r.Range(.03f,.137f):r.Range(.31f,.793f);
                float width=r.Range(.053f,.104f)*(variant==1?.84f:1);
                float light=r.Range(.72f,1.05f);
                float whirl=r.Range(-.66f,.49f);
                float baseV=index*.25f+.0017f;
                var colour=Blend(0xc0c281,0xedf2aa,r.Next());
                for(int j=0;j<=7;j++){
                    float a=j/7f;
                    var centre=root+Y*(rise*a*(1.71f-.68f*a)-fall*a*a*a*.63f)+f*reach*(.54f*a+.46f*a*a);
                    var tangent=(Y*(rise*(1.71f-1.36f*a)-fall*1.89f*a*a)+f*reach*(.54f+.92f*a)).Normalized();
                    var across=b.Rotated(tangent,whirl*a);
                    var top=tangent.Cross(across).Normalized();
                    if(top.Y<0)top=-top;
                    for(int t=-1;t<=1;t++){
                        float bend=width*Abs(t)*(.22f+.18f*Sin(a*5.2f));
                        var pos=centre+across*(t*width)+top*bend;
                        var normal=(Y*.886f+top*.72f+f*.42f-across*(t*.4f)).Normalized();
                        var uv=new Vector2(baseV+(t+1)*.1233f,.97f-.944f*a);
                        int k=stem.Vert(pos,normal,uv,Tint(colour,(.4f+.62f*S(.0f,.59f,a))*light),new(.61f+.33f*a,a*.715f));
                        if(t>-1&&j>0)stem.SmartGrid(k-4,k-3,k,k-1);
                    }
                }
            }
            string name="polypody"+variant;
            Glade(name,items,detail,shrub,true);
            var blades=new Model();
            var s=blades["blades"];
            for(int i=0;i<(variant==0?64:86);i++){
                float angle=r.Range(-PI,PI);
                var f=Heading(angle);var b=f.Cross(Y);
                float length=r.Range(.19f,.43f);
                var root=f*r.Range(.012f,.106f)-Y*.073f;
                float width=r.Range(.0024f,.0062f);
                float drape=r.Range(.71f,1.59f);
                float yaw=r.Range(-.76f,.8f);
                float sideways=r.Range(-.123f,.127f);
                float h=r.Range(.77f,1.16f);
                uint rgb=variant==0?Blend(0x9b8b51,0xe5ca83,r.Next()):Blend(0x767533,0xccad61,r.Next());
                for(int j=0;j<=4;j++){
                    float t=j*.25f;
                    var centre=root+Y*length*(h*t*1.77f-t*t*drape*.57f-t*t*t*drape*.68f)+f*length*(.23f*t+.66f*t*t)+b*t*sideways;
                    var axis=b.Rotated(f,t*yaw);
                    var normal=(Y+f*(.65f-.22f*t)).Normalized();
                    int k=0;
                    for(int l=-1;l<=1;l+=2){
                        var pt=centre+axis*(width*l*(1.0f-.97f*t*t));
                        k=s.Vert(pt,normal,new((l+1)*.5f,t),Tint(rgb,.45f+.55f*S(-.08f,.572f,t)));
                    }
                    if(j>0)s.Grid(k-3,k-2,k,k-1);
                }
            }
            name="curled"+variant;
            Glade(name,items,detail,blades,false);
        }
    }
}
