using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

public sealed partial class Streaming
{
    // One layout drives the door openings, light fixtures, shelf aisles and job paths.
    // Local X follows the quay, positive Z faces the road; the slab sits 4 cm up.
    enum Shift{Shut,Ramp,Van,Trailer,Work,Stock}
    static int Gate(int address,int set,int bays)
    {
        if(set==0)return 1;
        if(set==1&&address==13674)return 0;
        if(set==2&&address==13674)return 1;
        if(set==3&&address==13674)return 2;
        if(set==6&&address==13674)return 1;
        if((set*3+address*11)%7==2||set==4&&bays>3||set==2&&address is 12942 or 14832)
            return (address/3+set)%bays;
        return -1;
    }
    static Shift State(int a,int j,int k,int count,int bays,float back)
    {
        if(k==Gate(a,j,bays)){
            if(a==13674&&j==2||j==0&&a is 12942 or 13196 or 13431 or 13839 or 14484 or 14660 or 14832 or 14988)
                return Shift.Work;
            return Shift.Stock;
        }
        if((j==0||j==count-1)&&k==0||k==bays-1&&j%4==1)return Shift.Ramp;
        if(back>=18&&(j*4+k+a)%6==2)return Shift.Van;
        if(back>=21&&(j*3+k+a)%7==1)return Shift.Trailer;
        return Shift.Shut;
    }
    // Split each module along its wall. The opening at floor level is real, with
    // concrete reveals, lintel and a room deep enough for the truck's return run.
    static void Chamber(Model mass,float w,float h,float depth,uint white,uint blue,int bays,int gate)
    {
        var panel=mass["hallwall"];var metal=mass["steel"];
        float key=5.61f*(gate-(bays-1)*.5f);
        void Segment(float left,float right){
            if(right-left<.01f)return;
            float mid=(left+right)*.5f;float run=right-left;
            mass["form"].Box(V(mid,.521f,-depth*.5f),V(run,1.412f,depth),0xb3b4ad,default,3.54f);
            panel.Box(V(mid,h*.5f+.607f,-depth*.5f),V(run-.005f,h-1.21f,depth),white,default,4.35f);
            panel.Box(V(mid,3.9f,-depth*.5f),V(run-.004f,5.46f,depth+.029f),blue,default,4.27f);
            metal.Box(V(mid,1.23f,.066f),V(run,.121f,.176f),0x6a6d69);
        }
        if(gate<0){Segment(-w*.5f,w*.5f);return;}
        const float span=2.394f,head=5.24f,room=14.665f;
        Segment(-w*.5f,key-span);Segment(key+span,w*.5f);
        panel.Box(V(key,(head+h)*.5f,-depth*.5f),V(span*2,h-head,depth),white,default,4.35f);
        panel.Box(V(key,(6.63f+head)*.5f,-depth*.5f),V(span*2,6.63f-head,depth+.029f),blue,default,4.27f);
        mass["iron"].Box(V(key,head-.052f,-room*.5f),V(span*2,.087f,room-.049f),0x6a6b63);
        panel.Box(V(key,2.638f,-(depth+room)*.5f),V(span*2+.004f,5.32f,depth-room),0x383835,default,3.61f);
        mass["slab"].Box(V(key,-.147f,-room*.5f),V(4.796f,.362f,room+.178f),0xbdb9b2,default,2.72f);
        for(int j=-1;j<=1;j+=2){
            float x=key+j*2.345f;
            mass["steel"].Box(V(x,2.67f,.06f),V(.143f,5.37f,.251f),0x525b5b);
            mass["iron"].Box(V(x-.078f*j,2.44f,.083f),V(.087f,4.96f,.158f),0x232423);
            mass["form"].Box(V(x-.024f*j,.551f,-room*.5f),V(.111f,1.21f,room),0x696b65,default,2.46f);
            panel.Box(V(x-.017f*j,3.2f,-room*.5f),V(.135f,4.12f,room+.002f),0x635f55,default,3.17f);
        }
    }
    static void Airlock(Model m,Model detail,Vector3 jamb,bool loading,uint color,int id)
    {
        var frame=m["steel"];var panel=m["hallwall"];var beam=m["iron"];
        var arm=detail["galva"];var stop=m["signal"];
        Vector3 P(float x,float y,float z)=>jamb+V(x,y,z);
        var lid=P(0,5.386f,.193f);
        frame.Box(lid,V(5.413f,.272f,.848f),0x555d64);
        float y=loading?4.7f:3.85f+.137f*(id%4);
        var shutter=m["metal"];
        shutter.Box(P(0,.5f*(y+5.25f),.044f),V(4.662f,5.25f-y,.091f),0x929896,default,3.41f);
        for(float h=y;h<5.24f;h+=.162f){
            frame.Box(P(0,h,.103f),V(4.651f,.023f,.037f),0x484f4c);
            if(h==y)m["rubber"].Box(P(0,h-.039f,.083f),V(4.654f,.079f,.12f),0x222522);
        }
        if(id%3!=1){
            var over=lid+Y*.29f;
            frame.Beam(over-Z*.37f,over+Z*1.231f-Y*.081f,5.54f,.099f,Blend(color,0x535f5b,.29f),Y,1.36f);
            frame.Box(over+V(0,-.116f,1.187f),V(5.56f,.139f,.117f),0x505859);
        }
        for(int j=-1;j<=1;j+=2){
            m["oldblue"].Box(P(j*2.526f,2.727f,.088f),V(.368f,5.428f,.226f),0xd6e5ec);
            if(id%3!=1)arm.Beam(P(2.42f*j,4.793f,.244f),P(2.42f*j,5.488f,1.237f),.048f,.069f,0x616d75);
            var col=P(j*2.172f,.004f,.411f);
            arm.Box(col+Y*.026f,V(.342f,.055f,.324f),0x5a5a55);
            stop.Rod(col,col+Y*1.14f,.125f,primrose,17,true,.119f);
            stop.Ellipsoid(col+Y*1.136f,V(.119f,.081f,.119f),primrose,14,6);
            beam.Rod(col+Y*.788f,col+Y*.926f,.126f,0x262522,11);
            for(int i=-1;i<=1;i+=2)
                for(int l=-1;l<=1;l+=2){
                    var nut=col+V(.126f*i,.052f,.119f*l);
                    detail["steel"].Rod(nut,nut+Y*.032f,.024f,0x9e9584,6);
                }
            var control=P(j*2.565f,1.761f,.274f);
            arm.Box(control,V(.24f,.39f,.17f),0x96948c);
            arm.Box(control+Y*.204f,V(.286f,.02f,.256f),0x666d6b);
            detail[loading?"marker":"red"].Rod(control+Z*.082f,control+Z*.113f,.048f,loading?0xff8e13u:0xbb2319u,9);
            arm.Rod(control+Y*.11f,control+Y*3.59f,.026f,0x727c79,7);
            for(int k=0;k<8;k++){
                var a=P(j*2.382f,.44f+k*.279f,.211f);
                beam.Beam(a-X*j*.076f-Y*.072f,a+X*j*.076f+Y*.072f,.128f,.045f,0x2d2722,Z);
            }
            var door=P(j*2.321f,5.055f,.413f);
            m["stocklight"].Box(door,V(.448f,.102f,.281f),0xffedce);
            frame.Box(door+Y*.073f,V(.527f,.072f,.338f),0x374141);
        }
        for(int j=0;j<4;j++){
            var start=P(0,4.874f,-1.613f-j*3.62f);
            beam.Box(start+Y*.23f,V(4.84f,.235f,.16f),0x495252);
            frame.Box(start,V(2.084f,.137f,.38f),0x605e58);
            for(int i=-1;i<=1;i+=2)
                m["stocklight"].Rod(start+V(-.96f,-.08f,i*.109f),start+V(.96f,-.08f,i*.109f),.041f,0xffdb9c,6);
        }
        beam.Box(jamb+V(0,.019f,0),V(4.63f,.031f,.271f),0x636256);
        for(int j=0;j<39;j++)arm.Box(jamb+V((j-19)*.118f,.033f,.021f),V(.034f,.028f,.18f),0x787c77);
    }
    const uint primrose=0xf5b624;
}
