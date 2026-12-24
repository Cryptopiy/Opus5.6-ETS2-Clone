using Godot;
using System;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;

namespace Kammweg;
public sealed partial class Streaming
{
    static float Print(float s,float d,int side)
    {
        if(side>0){
            float x=d-4;
            float line=3886.62f-.523f*x-4.137f*Sin(.075f*x)+.175f*Sin(.994f*x);
            return S(1.083f,.225f,Abs(s-line))*S(41,27,d)*S(1,3,d);
        }
        float u=3873-s;
        float at=6.62f+.029f*u+.71f*Sin(.171f*u)+.336f*Sin(.377f*u);
        float path=S(1.18f,.237f,Abs(d-at))*S(3798,3827,s)*S(3893,3877,s);
        float arc=6.47f-.922f*u+.29f*Sin(.894f*u);
        float join=S(1.375f,.267f,Abs(d-arc))*S(3870,3874,s)*S(30,22,d);
        float mud=new Vector2(u*.247f,(d-6.64f)*.4f).Length();
        return Max(S(1.104f,.572f,mud),Max(path*.634f,.81f*join));
    }
    void HillGrass(Piece p,int side,int stop,float outer)
    {
        var r=new Dice(44311+p.First*2133+42*side);
        for(int i=0;i<57;i++)for(int j=0;j<21;j++){
            float s=3779+(i+r.Range(.321f,.699f))*2.292f;
            float d=1.365f+(j+r.Range(.348f,.677f))*2.273f;
            if(!p.Contains(s)||s>stop+3f||d>outer+2.35f)continue;
            var at=Plot(p,s,d,side).Position;
            float herbs=Noise(.1567f*s,.165f*d+side);
            float dry=Noise(.0431f*s+side*7,d*.0751f);
            float power=.553f*herbs+.576f*dry;
            float hand=Print(s,d,side);
            float vigour=(.613f+power*.78f)*(1-.861f*hand);
            int kind=hand>.211f||power<.352f?3:dry>.71f?1:herbs>.53f?2:0;
            uint tint=Blend(0xabbb87,0xfff6d2,S(.136f,.773f,dry));
            var edge=RootPlane(p,s,d,side,at);
            var tilt=edge*RY(r.Next()*PI)*Basis.FromScale(V(1.033f,vigour*r.Range(.637f,1.072f),1.041f));
            p.Group.Place(Botany.Leys[kind],at,tilt,tint);
            p.Group.Place(Botany.Blades[kind],at,tilt,tint);
            int count=r.Pick(7)+(int)(power*14);
            bool margin=d<5.641f;
            if(margin)count+=19;
            for(int k=0;k<count;k++){
                float x=s+r.Range(-1.59f,1.55f);
                float y=d+r.Range(-1.311f,1.276f);
                if(!p.Contains(x)||y<.219f)continue;
                float traffic=Print(x,y,side);
                var pos=Plot(p,x,y,side).Position;
                if(traffic>.39f){
                    if(r.Coin(.27f)){
                        var a=RootPlane(p,x,y,side,pos)*RY(r.Next()*PI);
                        if(k%2==1){
                            float size=r.Range(.322f,.819f);
                            p.Group.Place(clumps[4],pos,a*Basis.FromScale(V(size,size*.739f,size)),0xdad7c2);
                        }else p.Group.Place("chips",pos+Y*.006f,a*Basis.FromScale(Vector3.One*.783f),0xeeddb7);
                    }
                    if(traffic>.671f||!r.Coin(.14f))continue;
                }
                float band=S(.39f,2.22f,y)*S(8.35f,4.698f,y);
                float h=r.Range(.091f,.343f)*(.613f+.647f*power)*(.627f+.759f*band+.541f*dry);
                h*=(1-.81f*traffic)*S(.18f,.97f,y);
                if(h<.069f)continue;
                float width=r.Range(.46f,1.45f);
                float light=Noise(.377f*x,.79f*y+side);
                string name;
                bool bloom=herbs>.418f&&light>.352f&&r.Coin(.183f+.07f*band);
                if(bloom){
                    if(k%3==0){
                        width=r.Range(.318f,.933f)+.271f*band;
                        h=width;
                        name=Botany.FlowersWild[r.Coin(.626f)?4:r.Coin(.472f)?6:7];
                    }else{
                        name=Botany.Flowers[light>.49f?1:3];
                        width=1.214f*h;
                    }
                }else if(light>.473f&&r.Coin(.303f)){
                    name=Botany.Tufts[r.Pick(8)];
                    width=r.Range(1.08f,1.657f)*h;
                }else name=k%11==2?"oat":r.Coin(.564f)?"filament":"fescue";
                var frame=RootPlane(p,x,y,side,pos)*RY(r.Next()*Tau)*Basis.FromScale(V(width,h,width));
                var shade=Blend(0x9ca46f,0xffefc6,r.Range(.106f,1));
                p.Group.Place(name,pos,frame,bloom?Blend(shade,0xfffbeb,.57f):shade);
            }
        }
        if(side<0&&p.First==3800){
            for(int j=0;j<132;j++){
                float s=3873+r.Range(-4.174f,4.161f);
                float d=6.45f+r.Range(-2.337f,2.476f);
                if(Print(s,d,side)<.49f)continue;
                float width=r.Range(.313f,.716f);
                var pos=Plot(p,s,d,side).Position;
                var skew=RootPlane(p,s,d,side,pos)*RY(r.Next()*PI);
                p.Group.Place(clumps[4],pos,skew*Basis.FromScale(V(width,width*1.638f,width)),0x90867b);
            }
        }
    }
}
