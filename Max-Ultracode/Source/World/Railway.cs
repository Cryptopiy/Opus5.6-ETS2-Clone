using Godot;
using System;
using static Kammweg.Palette;
using static Kammweg.M;
using static System.MathF;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>Two transverse railways, each with a working freight service. Local -Z follows
/// the track. Rail height and car spacing are in metres, relative to top of rail.</summary>
public sealed partial class Railway
{
    readonly Node3D world;
    readonly MeshInstance3D freight;
    readonly float location;
    readonly bool overSea;
    float position;
    float start,end,speed;
    public Railway(Node3D owner,Route route,Materials mats,bool fjord)
    {
        overSea=fjord;
        location=fjord?8260:17220;
        Section q=route.Sample(location);
        var dir=fjord?V(-.276f,0,-.9611f).Normalized():Flat(q.R*.976f+q.F*.19f).Normalized();
        var axis=Frame(dir,Y);
        world=new Node3D{Name=fjord?"Solvikbanen":"Sollbrücke",Visible=false,Basis=axis,
            Position=Flat(q.O)+Y*(fjord?51.6f:q.O.Y+10.42f)};
        owner.AddChild(world);
        start=fjord?-340:-Crossways.Link.West; end=fjord?1598:Crossways.Link.East; speed=fjord?21.2f:27.5f;
        Model main=new(),parts=new();
        if(!mats.Has("hanger"))mats.Custom("hanger","hanger");
        if(fjord){Suspension(main,parts);RockPortal(main);}
        else Inland(main,parts);
        main.Put(world,mats,"Eisenbrücke",default,16);
        parts.Put(world,mats,"Track fittings").VisibilityRangeEnd=fjord?1630:656;
        freight=Haul().Put(world,mats,"Transit");
        position=fjord?813:87;
    }
    static Vector3 P(float s,float x=0,float y=0)=>new(x,y,-s);
    public void Tick(float dt,float station)
    {
        bool show=Abs(Route.Diff(station,location))<(overSea?3080:1750);
        world.Visible=show;
        if(!show)return;
        position+=dt*speed;
        if(position>end+225)position=start-200;
        freight.Position=P(position);
    }
    static void Way(Model body,Model parts,float a,float b,float w,bool fjord)
    {
        var slab=body["form"];
        var girder=body["steel"];var detail=parts["galva"];
        float c=(a+b)*.5f,d=b-a;
        slab.Box(P(c,0,-.64f),V(w,.74f,d),0xb9b7ac,default,3.8f);
        girder.Box(P(c,0,-.25f),V(3.9f,.19f,d),0x554e46);
        for(int i=-1;i<=1;i+=2){
            float x=i*(w*.5f-.28f);
            girder.Box(P(c,.7175f*i,-.091f),V(.093f,.184f,d),0x87827c);
            girder.Box(P(c,x,-.32f),V(.47f,.46f,d),0x4c5c6e);
            for(int j=0;j<3;j++)
                detail.Box(P(c,x,.16f+.46f*j),V(.068f,.085f,d),0xb6b8b2);
            for(float s=a;s<b;s+=2.68f)detail.Box(P(s,x,.43f),V(.086f,1.43f,.095f),0x7d8485);
        }
        for(float s=a;s<b;s+=44){
            float k=Min(b,s+44);
            girder.Box(P(s,-3.05f,2.95f),V(.17f,6.51f,.19f),0x7c898e);
            girder.Box(P(s,-1.23f,5.84f),V(4.05f,.122f,.12f),0x838989);
            detail.Beam(P(s,-2.97f,4.14f),P(s,-.42f,5.84f),.087f,.09f,0x353b39);
            detail.Box(P(s,0,5.51f),V(.18f,.61f,.15f),0x373d40);
            detail.Beam(P(s,0,5.24f),P(k,0,5.24f),.038f,.04f,0x222522);
            detail.Beam(P(s,0,5.84f),P((s+k)*.5f,0,5.39f),.032f,.037f,0x3e4743);
            detail.Beam(P(k,0,5.84f),P((s+k)*.5f,0,5.39f),.032f,.037f,0x3e4743);
        }
        int count=fjord?160:28;
        for(int j=0;j<count;j++){
            float s=Lerp(a,b,j/(float)count),t=Lerp(a,b,(j+1)/(float)count);
            float h=fjord?5.77f:2.86f;
            for(int i=-1;i<=1;i+=2){
                float x=(w*.5f-.71f)*i;
                uint tone=j%6==0?0x445667u:0x51677bu;
                girder.Beam(P(s,x,-h),P(t,x,-h),fjord?.8f:.44f,.56f,tone);
                girder.Beam(P(s,x,-h),P(s,x,-.76f),.46f,.48f,tone,X);
                girder.Beam(P(s,x,-1),P((s+t)*.5f,x,-h),.38f,.46f,tone,X);
                girder.Beam(P(t,x,-1),P((s+t)*.5f,x,-h),.38f,.46f,tone,X);
            }
            girder.Box(P(s,0,-h),V(w-1.11f,.58f,.44f),0x384756);
            detail.Beam(P(s,w*.4f,-h),P(t,-w*.4f,-h),.23f,.23f,0x394550);
        }
    }
    void Suspension(Model m,Model parts)
    {
        var stone=m["form"];var slab=m["slab"];var steel=m["steel"];var cable=m["iron"];
        Way(m,parts,start,end,10.38f,true);
        // Amber line of access lighting, including a different pair of lamps
        // delimiting the deepwater channel under the main span.
        var wash=m["sundpier"];
        for(float s=56;s<1510;s+=44){
            var foot=P(s,-4.75f,.14f);
            var bulb=foot+Y*4.82f+X*.731f;
            steel.Rod(foot,foot+Y*4.75f,.096f,0x899093,7,true,.066f);
            steel.Rod(foot+Y*4.49f,bulb,.073f,0x8c9191,7);
            steel.Box(bulb,V(.82f,.17f,.43f),0x6f7473);
            m["street_lamp"].Box(bulb-Y*.117f,V(.64f,.092f,.37f),0xffcf81);
            Glare.Quay(m,bulb-Y*.158f,2.1f,0xffb773,-12,.308f);
            if(s==540){
                for(int j=-1;j<=1;j+=2){
                    var light=P(s+13.5f*j,-4.781f,-6.341f);
                    steel.Box(light,V(.572f,1.71f,1.43f),0x435262);
                    m["marker"].Box(light-X*.31f,V(.18f,.61f,.736f),0x39ffab);
                    Glare.Quay(m,light-X*.5f,1.45f,0x64ffbc,-15,.169f);
                }
            }
        }
        const float left=215,right=894;
        foreach(float s in new[]{left,right}){
            slab.Box(P(s,0,-54.4f),V(31,11.3f,20.8f),0xaaaca5,default,5.6f);
            wash.Box(P(s,0,-49.65f),V(30,4.09f,19),0x8e8d86,default,3.82f);
            stone.Box(P(s,0,-9.41f),V(24,7.63f,7.88f),0xc7c8bf,default,5.6f);
            stone.Box(P(s,0,40),V(20.8f,5.33f,5.42f),0xccc8be,default,4.2f);
            stone.Box(P(s,0,94.6f),V(18.5f,5.85f,6.08f),0xd6d0c4,default,4.8f);
            for(int i=-1;i<=1;i+=2){
                Vector3 foot=P(s,10.71f*i,-51),knee=P(s,9.7f*i,-1),head=P(s,7.87f*i,104);
                wash.Beam(foot,knee,6.88f,9.76f,0xd1cdc0,Z,4.8f);
                wash.Beam(knee,head,5.8f,7.94f,0xd5d3c9,Z,5.9f);
                steel.Box(head,V(5.77f,2.56f,7.88f),0x4f565a);
                m["red"].Box(head+Y*1.78f,V(.86f,.89f,1.15f),0xff421d);
                Glare.Quay(m,head+Y*2.319f,3.54f,0xff2e13,-13,.081f);
                var light=P(s,14.67f*i,-47.128f);
                var flood=P(s,13.16f*i,.85f);
                steel.Box(light,V(.71f,.86f,6.03f),0x474b53);
                steel.Box(flood-Y*.68f,V(1.59f,1.27f,4.32f),0x595d62);
                for(int j=-1;j<=1;j+=2){
                    var source=light+Z*(j*2.61f)+Y*.532f;
                    m["street_lamp"].Box(source,V(.61f,.216f,.831f),0xffbe66);
                    m["street_lamp"].Box(flood+Z*1.72f*j,V(1.12f,.18f,.872f),0xffdf8d);
                    Glare.Quay(m,source+Y*.167f,2.19f,0xffb25f,-12,.862f);
                    Glare.Quay(m,flood+Z*1.72f*j+Y*.19f,1.83f,0xffcb74,-12,.451f);
                }
                for(int l=1;l<17;l++){
                    var t=knee.Lerp(head,l/17f);
                    parts["iron"].Box(t,V(5.85f,.088f,8.05f),0x88857a);
                }
            }
        }
        for(int j=-4;j<=10;j++){
            float s=j<0?left+(j-.5f)*66:right+(j+1)*62;
            if(Abs(s)<31)continue;
            stone.Box(P(s,0,-31),V(7.85f,53,4.8f),0xbbbdbb,default,5.1f);
            stone.Box(P(s,0,-7.08f),V(12.07f,2.32f,5.87f),0xcecbbd,default,3.8f);
            stone.Box(P(s,0,-50),V(11.61f,5.84f,9.11f),0x8e928c,default,4.3f);
        }
        foreach(var (a,b,ha,hb,sag,n) in new (float,float,float,float,float,int)[]{
            (-86,left,3,105,14,31),(left,right,105,105,91.42f,72),(right,1210,105,3,14,31)}){
            for(int i=-1;i<=1;i+=2){
                Vector3 Hoop(float u)=>P(Lerp(a,b,u),i*7.82f,Lerp(ha,hb,u)-4*sag*u*(1-u));
                for(int j=0;j<n;j++){
                    var p=Hoop(j/(float)n);var q=Hoop((j+1)/(float)n);
                    cable.Rod(p,q,.46f,0x777e81,7,false);
                    cable.Rod(p+Y*1.89f,q+Y*1.89f,.116f,0x8e9395,5,false);
                    var foot=P(-p.Z,5.07f*i,-.3f);
                    if(j>0){
                        var top=p+Y*1.89f;
                        var s=m["hanger"];
                        var normal=(top-foot).Normalized();
                        int k=s.Vert(foot,normal,new(-1,0),0x6a6d6a);
                        s.Vert(foot,normal,new(1,0),0x6a6d6a);
                        s.Vert(top,normal,new(1,1),0x9e9d99);
                        s.Vert(top,normal,new(-1,1),0x9e9d99);
                        s.Grid(k,k+1,k+2,k+3);
                    }
                    steel.Box(p,V(.99f,1.06f,.84f),0x565b60);
                    steel.Beam(foot,foot-X*i*1.25f,.76f,.7f,0x445463);
                }
            }
            if(ha<8)slab.Box(P(a,0,-6),V(23,20,17),0xb8b3ab,default,3);
            if(hb<8){
                slab.Box(P(b,0,-6),V(23,20,17),0xb8b3ab,default,3);
                stone.Box(P(b,0,-35),V(18.61f,54.1f,12.4f),0x897f73,default,3.8f);
                stone.Box(P(b,0,-49.81f),V(24.36f,11.38f,16.3f),0x686b66,default,4.1f);
                for(int sign=-1;sign<=1;sign+=2){
                    for(int i=0;i<5;i++)
                        steel.Box(P(b,sign*10.88f,i*1.07f-11.4f),V(1.81f,.42f,18.3f),0x6a716f);
                }
            }
        }
    }
    void Inland(Model m,Model parts)
    {
        Way(m,parts,-56,56,8.31f,false);
        for(int sign=-1;sign<=1;sign+=2){
            var pier=m["form"];
            foreach(float d in new[]{19.1f,38f}){
                pier.Box(P(d*sign,0,-16),V(5.7f,26,2.9f),0xd8d1c2,default,3.64f);
                pier.Box(P(d*sign,0,-3.9f),V(8.57f,1.77f,3.31f),0xbcb8ad,default,3.17f);
            }
            pier.Box(P(56*sign,0,-18.54f),V(10.47f,35.87f,3.12f),0xcccbc6,default,3.48f);
            pier.Box(P(56*sign,0,-1.34f),V(11.04f,.73f,3.37f),0xa8a5a1,default,3.33f);
            Bank(m,parts,sign,sign>0?end:-start);
        }
    }
}
