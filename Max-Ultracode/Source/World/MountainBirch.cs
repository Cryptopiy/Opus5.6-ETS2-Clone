using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    static readonly string[] Rowan={"bentbirch","birchSprout","moorBirch","shingleBirch"};
    static void MountainBirches(Materials mats,Instances items,Proximity detail)
    {
        ShaderMaterial shrub=mats.Custom("russet","leaves");
        shrub.SetShaderParameter("crown",mats.Tex("birch.png"));
        shrub.SetShaderParameter("balance",V(1.67f,1.53f,1.23f));
        shrub.SetShaderParameter("reach",new Vector4(0,0,283,359));
        shrub.SetShaderParameter("flexible",.88f);
        shrub.SetShaderParameter("below",.68f);
        shrub.SetShaderParameter("cut",.208f);
        for(int variant=0;variant<Rowan.Length;variant++){
            string key=Rowan[variant];
            for(int lod=0;lod<3;lod++){
                var m=new Model();var bloom=m["russet"];
                var bark=m["silver"];var rub=m["pine"];
                var r=new Dice(8006161+variant*13667);
                int stalks=variant==0?2:variant==1?4:variant==2?1:3;
                void Leaf(Vector3 origin,Vector3 direction,Vector3 across,int group,float size,float lean,float tone)
                {
                    var twig=direction.Normalized();
                    var front=twig.Cross(across).Normalized();
                    var b=front.Cross(twig);
                    float bend=lean*(group==0?.23f:.41f);
                    int spans=lod==0?3:lod==1?2:1;
                    uint hue=group switch{0=>0xe3eccc,1=>0xfffaf1,2=>0xf1dcdc,_=>0xeff4e8};
                    for(int j=0;j<=spans;j++){
                        float v=j/(float)spans;
                        var turn=b.Rotated(twig,.47f*v*lean);
                        var centre=origin+size*(twig*v+front*bend*v*(1-v)+Y*(.37f*v*(1-v)));
                        for(int t=-1;t<=1;t+=2){
                            var n=(Y*.746f+twig*.65f+turn*.42f*t+front*.37f).Normalized();
                            var uv=new Vector2(((group&1)+.5f+t*.493f)*.5f,((group>>1)+.993f-.991f*v)*.5f);
                            var tint=Tint(hue,tone*(.76f+.24f*v));
                            int k=bloom.Vert(centre+turn*t*size*.492f,n,uv,tint,new(.63f+.34f*v,.11f+v*.63f));
                            if(j>0&&t==1)bloom.SmartGrid(k-3,k-2,k,k-1);
                        }
                    }
                }
                for(int i=0;i<stalks;i++){
                    var reach=Heading(i*2.39f+r.Next()*.75f);
                    var root=reach*(i>0?.15f:.0f);
                    var tangent=reach.Cross(Y);
                    float height=r.Range(2.743f,4.59f)*(i==0?1:.75f);
                    float angle=r.Range(.8f,1.6f);
                    float width=r.Range(.057f,.105f)*(i>0?.65f:1f);
                    float bend=variant==3?1.67f:variant==1?1.252f:.87f;
                    Vector3 Bole(float u)=>root+Y*(height*u)+
                        reach*(angle*u*(1.643f-.84f*u)+.067f*Sin(11*u))+
                        tangent*(.18f*Sin(5*u)+.051f*Sin(17*u))+X*(bend*u*u);
                    int count=lod==0?11:lod==1?7:4;
                    int sides=lod==0?8:lod==1?6:4;
                    Vector3 pos=Bole(-.16f);
                    for(int j=0;j<=count;j++){
                        float t=j/(float)count;
                        Vector3 target=Bole(t);
                        float wd=width*Pow(1.061f-t,1.142f);
                        bark.Rod(pos,target,wd+width/count,0xc0ad98,sides,false,wd,.862f);
                        pos=target;
                    }
                    int offshoots=i==0?12:9;
                    for(int j=0;j<offshoots;j++){
                        float s=.23f+.726f*(j+r.Range(-.089f,.641f))/offshoots;
                        var a=Bole(s);
                        var ray=Heading(2.399f*j+1.213f*i+r.Range(-.46f,.46f));
                        float length=(1.174f-s*.812f)*r.Range(.898f,1.77f);
                        var side=ray.Cross(Y);
                        var knee=a+(ray*.43f+Y*r.Range(.19f,.53f)+side*r.Range(-.18f,.18f))*length;
                        var tip=knee+ray*.46f*length+Y*r.Range(.06f,.58f)+side*r.Range(-.31f,.31f);
                        float sw=width*(.276f-.184f*s);
                        if(lod<2){
                            rub.Rod(a,knee,sw,0x775541,5,false,sw*.6f,.374f);
                            rub.Rod(knee,tip,sw*.74f,0x735245,4,false,.004f,.411f);
                        }else rub.Rod(a,tip,sw,0x866551,3,false,.005f,.39f);
                        float chance=r.Next();
                        int type=chance<.68f?variant%4:r.Pick(4);
                        int fans=j%5==1?2:j%7==0?0:4;
                        for(int k=0;k<fans;k++){
                            Vector3 v=ray*r.Range(.13f,.61f)+side*(k%2==0?1:-1)*r.Range(.13f,.69f)+Y*r.Range(.29f,.92f);
                            var split=knee.Lerp(tip,k*.311f);
                            var basePt=split+v*r.Range(.092f,.437f);
                            int kind=r.Coin(.73f)?type:r.Pick(4);
                            var across=side.Rotated(v.Normalized(),r.Range(-1.741f,1.612f));
                            float scale=r.Range(.443f,.816f);
                            float drift=r.Range(-.72f,.81f);
                            float light=r.Range(.89f,1.22f)*(.76f+.29f*s);
                            if(lod==0)rub.Rod(split,basePt,.007f,0x826453,3,false,.002f,.27f);
                            if(lod==2&&k==2)continue;
                            Leaf(basePt-v*.045f,v,across,kind,scale*(lod==2?1.196f:1),drift,light);
                        }
                    }
                }
                items.Add(lod>0?key+lod:key,m,368,0,GeometryInstance3D.ShadowCastingSetting.On,1,.48f);
            }
            detail.Wood(key,items,359,27,73);
        }
    }
}
