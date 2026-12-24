using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Landscape;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public static partial class Botany
{
    internal static readonly string[] Hedges={"fieldbrush0","fieldbrush1","fieldbrush2","fieldbrush3"};
    static void RegisterHedges(Instances items)
    {
        for(int i=0;i<4;i++){
            var model=new Model();
            var mesh=model["regrowth"];
            // Two of the eight shrubs of the nursery stand in every far thicket.
            for(int j=0;j<4;j++){
                int cell=i*2+j%2;
                float a=cell%4*.25f,b=cell/4*.5f;
                var fan=RY(j*PI*.506f+i*.761f);
                var root=fan.Z*.112f-Y*.10f;
                var top=Y*(1.86f+.036f*j)+fan.Z*.31f;
                Card(mesh,root,top,fan.X*2.84f,(Y+fan.Z*.65f).Normalized(),0xfcfcf4,
                     a+.002f,b+.004f,a+.248f,b+.496f,.51f,1.031f,1.219f);
            }
            items.Add(Hedges[i],model,1090,0,Shadow.Off,1,.48f);
        }
    }
}

public sealed partial class Streaming
{
    static void Lombardy(Scatter group,Dice r,Vector3 position,float h,float width)
    {
        int kind=r.Pick(4);
        var shape=Rot(r.Range(-.023f,.024f),r.Next()*Tau,r.Range(-.027f,.035f))*Basis.FromScale(V(width,h,width)/20);
        uint colour=Blend(0x9ca278,0xf1edc1,r.Range(.32f,.92f));
        group.Place(Botany.Pyramids[kind],position,shape,colour);
        group.Place(Botany.Lombard[kind],position,shape,colour);
    }
    static void Blackthorn(Scatter group,Dice r,Vector3 point,float size,float reach,int kind,bool close)
    {
        var shape=Rot(r.Range(-.174f,.126f),r.Next()*Tau,r.Range(-.165f,.164f))*Basis.FromScale(V(reach,size,reach));
        var pos=point-Y*.248f*size;
        var tone=Blend(0x92986c,0xefecbf,r.Range(.227f,.98f));
        group.Place(Botany.Hedges[kind],pos,shape,tone);
        if(close)group.Place(Botany.Brier(kind,pos),pos,shape,tone);
    }
    void Verges(Piece p)
    {
        if(p.First<16200||p.First>=23400)return;
        var r=new Dice(p.First*697+38409);
        for(int side=-1;side<=1;side+=2){
            FieldFence(p,side,new Dice(r.Pick(16483333)));
            Headlands(p,side,new Dice(r.Pick(28410454)));
            Fallow(p,side,new Dice(p.First*235+1376641+79*side));
        }
    }
    void Fallow(Piece p,int side,Dice r)
    {
        for(int i=0;i<3652;i++){
            float s=p.First+r.Range(.02f,199.996f);
            float lane=Arable.Lane(s,side);
            float half=route.Sample(s).Half;
            float offset=(i%7) switch {0=>r.Range(-2.39f,2.52f),1=>r.Range(6.71f,9.23f),2=>r.Range(-lane+13.61f+half,-6.088f),_=>r.Range(-6.326f,8.925f)};
            if(i%7==2&&lane-half<20)continue;
            float d=lane+offset-half;
            if(d<2.1f||d>136||BuildZone(s,d,side))continue;
            var point=Plot(p,s,d,side);
            if(point.Crop>.45f||point.Position.Y<2||!Land.Links.Clear(s,point.Position,1.36f))continue;
            float t=offset+.114f*Sin(s*.432f)+.195f*Sin(s*.18f);
            float rut=Abs(Abs(t)-.999f-.047f*Sin(s*.73113f));
            var pos=point.Position;
            if(rut<.52f&&r.Coin(.67f)){
                float sz=r.Range(.241f,.81f);
                p.Group.Place("chips",pos+Y*.018f,RY(r.Next()*PI)*Basis.FromScale(Vector3.One*sz));
                continue;
            }
            float grass=Noise(s*.024f+side*64,d*.116f);
            float density=S(.194f,.656f,grass+.143f*Noise(s*.061f,d*.176f));
            if(!r.Coin(.26f+.71f*density))continue;
            float weed=S(1.29f,3.257f,Abs(t))*S(.372f,.996f,rut);
            float size=r.Range(.393f,.94f)*(.36f+.71f*density)*(.163f+.874f*weed);
            if(offset>6.36f&&Arable.Crop(s,(lane+offset)*side)==2)size*=.5f;
            int kind=Noise(s*.038f,side*25+d*.266f) switch {<.172f=>3,<.433f=>1,<.627f=>2,_=>0};
            float mix=Noise(s*.06743f+side*358,d*.246f);
            string key=mix<.198f||mix>.716f?Botany.Tufts[r.Pick(4)+4]:Botany.Tufts[kind];
            float width=r.Range(.75f,1.39f)*size;
            if(weed<.231f||r.Coin(.285f)){
                key=r.Coin(.116f)?"fescue":"filament";
                size=Max(.167f,size)*.816f;
                width=Max(.54f,width*1.52f);
            }
            var b=Rot(r.Range(-.157f,.159f),r.Next()*PI,r.Range(-.172f,.168f))*Basis.FromScale(V(width,size,width));
            var hue=Blend(0x958455,0xf5ebbf,r.Range(.36f,.977f));
            p.Group.Place(key,pos,b,hue);
            // The rootstock is a real fan of bent blades around the stockier shoots.
            float band=S(2.42f,5.646f,Abs(t));
            if(d>88||rut<.482f||r.Coin(.15f))continue;
            int count=r.Pick(4)+2;
            float peak=Lerp(.125f,.469f,band)*(.724f+density*.51f);
            for(int j=0;j<count;j++){
                float jitter=r.Range(-.704f,.81f);
                if(Abs(Abs(t+jitter)-1f)<.5f)continue;
                float loc=s+r.Range(-.946f,.982f);
                if(!p.Contains(loc))continue;
                float widen=r.Range(1.05f,1.56f);
                float rise=peak*r.Range(.346f,1.296f);
                var tuft=RY(r.Next()*PI)*Basis.FromScale(V(widen,rise,widen));
                var basePos=Plot(p,loc,d+jitter,side).Position;
                var stalk=mix<.29f||mix>.78f?"fescue":r.Coin(.163f)?"oat":"filament";
                p.Group.Place(stalk,basePos-Y*.011f,tuft,Blend(0x9ea468,0xf6ebbf,r.Range(.267f,.981f)));
            }
        }
    }
    void FieldFence(Piece p,int side,Dice r)
    {
        var timber=p.Near["pine"];
        var zinc=p.Near["galva"];
        var wire=p.Near["fieldwire"];
        var iron=p.Close["iron"];
        Vector3 start=default;float height=0;
        bool linked=false;
        for(int i=0;i<=200;i+=4){
            float s=p.First+i;
            float offset=Arable.Lane(s,side);
            float d=offset-6.04f-route.Sample(s).Half;
            float top=1.647f+.073f*Noise(s*.017f,5+side);
            var g=Plot(p,s,d,side);
            var foot=g.Position;
            bool narrow=Noise(s*.0027f+side*7,d*.00751f)<.442f;
            if(d<5||!Land.Links.Clear(s,foot,1.6f)&&g.Crop>.45f){
                linked=false;continue;
            }
            var head=foot+Y*top;
            var q=route.Sample(s);
            var tint=Blend(0xb9a78b,0x806649,r.Next());
            if(i<200){
                float lift=r.Range(.075f,.146f);
                if(narrow){
                    var upright=RY(Yaw(q.F));
                    zinc.Box(foot+Y*.68f,V(.076f,2.24f,.069f),0x6a7165,upright);
                    iron.Box(head+Y*.137f,V(.102f,.06f,.095f),0x434a48,upright);
                }else{
                    timber.Rod(foot-Y*.48f,head+Y*lift,.088f,tint,7,true,.075f,.58f);
                    for(int t=0;t<3;t++){
                        var at=head-Y*(t*.68f);
                        iron.Beam(at-q.F*.031f,at+q.F*.031f,.175f,.029f,0x595549);
                    }
                }
                if((p.First+i)%52==0){
                    var back=Plot(p,s+2.55f,d,side).Position;
                    timber.Rod(head-Y*.175f,back-Y*.27f,narrow?.052f:.079f,narrow?0x767c71:tint,7,false,narrow?.052f:.073f,.63f);
                }
            }
            if(linked){
                var root=foot+Y*.087f;
                float length=foot.DistanceTo(start);
                var a=start+Y*.086f;
                var normal=q.R*side;
                wire.Quad(a,root,head,start+Y*height,0xffffff,normal,length,1.94f);
                zinc.Beam(start+Y*height,head,.021f,.017f,0x686660);
                iron.Beam(a+Y*.631f,root+Y*.631f,.009f,.011f,0x635a4b);
            }
            start=foot;height=top;linked=true;
        }
        for(int k=0;k<389;k++){
            float s=p.First+r.Range(.02f,199.996f);
            float d=Arable.Lane(s,side)-route.Sample(s).Half-r.Range(7.446f,10.777f);
            if(d<3.96f)continue;
            var point=Plot(p,s,d,side);
            float group=Noise(s*.0134f,774.61f+side)+Noise(s*.043f,d*.1f)*.535f;
            float hedge=S(.517f,1.033f,group);
            if(!r.Coin(hedge*.787f)||point.Crop>.68f)continue;
            float size=r.Range(.66f,1.43f)*(.41f+.73f*hedge);
            int kind=Noise(s*.01478f,side*27.784f) switch {<.172f=>2,<.46f=>0,<.757f=>1,_=>3};
            Blackthorn(p.Group,r,point.Position,size,size*r.Range(.83f,1.54f),kind,true);
        }
    }
    void Headlands(Piece p,int side,Dice r)
    {
        var all=p.Group;
        for(float offset=13.08f;offset<960;){
            float step=offset<136?3.76f:offset<335?5.37f:offset<642?7.62f:10.28f;
            for(float b=0;b<Block-.012f;b+=step){
                float s=p.First+b+r.Range(.016f,.98f)*Min(step,Block-b-.003f);
                var q=route.Sample(s);
                float d=offset+r.Range(.02f,.989f)*step;
                float across=d+q.Half;
                var point=Plot(p,s,d,side);
                var pos=point.Position;
                float signed=across*side;
                int crop=Arable.Crop(s,signed);
                bool brush=crop==11||crop==10&&Noise(s*.009f+11,d*.01f)>.59f;
                bool close=false,tall=false;
                foreach(var way in Land.Links.All){
                    if(Abs(s-way.S)>d*.68f+136)continue;
                    float dist=way.Plane(pos,out float x)-way.Width(x);
                    float length=Abs(x)-way.Span;
                    if(dist>78||length< -18||way.Rail&&way.Covered(x)>116)continue;
                    if(dist<(way.Rail?3.42f:2.73f)){brush=false;break;}
                    if(dist>39&&length<795)continue;
                    float mask=Noise(x*.0187f+side,way.S*.088f);
                    float tangle=S(28,5,dist)*(.61f+.446f*mask);
                    if(way.Rail&&way.Covered(x)>-40)tangle+=.52f;
                    brush=brush||r.Coin(tangle);
                    tall=dist>7.72f&&dist<19&&length>13&&r.Coin(.197f+.219f*mask);
                    tall|=length>756&&dist>11&&r.Coin(S(78,11,dist)*.82f);
                    if(way.Rail&&length<85||length<65&&dist<17)tall=false;
                    close=dist<23;
                }
                if(!brush&&!tall||pos.Y<1.6f||d<5)continue;
                if(Arable.HarvestSpace(s,side,across,6.91f))continue;
                if(d<174&&BuildZone(s,d,side))continue;
                if(tall||!close&&r.Coin(brush?.137f:.09f)&&crop>=10&&across>Arable.Lane(s,side)+4){
                    float h=r.Range(7.823f,16.76f)*(1+.25f*S(177,570,d));
                    if(r.Coin(.226f))Lombardy(all,r,pos,h*1.27f,h*1.226f);
                    else Specimen(all,4+r.Pick(3),pos,h,h*r.Range(.91f,1.22f),r.Next()*PI,Blend(0x9aa675,0xe7ebc7,r.Next()),d>168);
                }else if(d<697){
                    float k=Noise(s*.0223f,d*.019f);
                    float h=r.Range(.73f,1.7f)*(.73f+.94f*k);
                    float w=h*r.Range(1.11f,1.45f);
                    int kind=k<.236f?0:k<.532f?1:k<.813f?3:2;
                    Blackthorn(all,r,pos,h,w,kind,d<293);
                }
            }
            offset+=step;
        }
    }
}
