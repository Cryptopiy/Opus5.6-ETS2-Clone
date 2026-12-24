using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class Port
{
    // Folded galvanised fork guards at each end of the blue stock. The spaces
    // are open right through the timber. Three stringers run below the blocks.
    static Model Stillage()
    {
        Model kit=new();
        var board=kit["skidblue"];var steel=kit["hatch"];var nail=kit["steel"];
        for(int i=0;i<7;i++){
            float y=i*.153f;
            float j=Hash(917+i)*.132f-.066f;
            var frame=RY(j*.59f);
            Vector3 P(float x,float h,float z)=>frame*V(x,h+y,z)+V(j*.35f,0,j*.63f);
            uint blue=Blend(0x295174,0x457aa0,Hash(i*17+10));
            for(int k=-1;k<=1;k++){
                board.Box(P(k*.501f,.0115f,0),V(.198f,.023f,.973f),Tint(blue,.85f),frame);
                board.Box(P(0,.115f,k*.421f),V(1.197f,.023f,.134f),blue,frame);
                for(int l=-1;l<=1;l++)
                    board.Box(P(k*.515f,.063f,l*.421f),V(.17f,.081f,.136f),Tint(blue,l==0?.51f:.842f),frame);
            }
            for(int k=-3;k<=3;k++)
                board.Box(P(k*.178f,.1395f,0),V(.135f,.026f,.991f),Tint(blue,1-.13f*Hash(i*131+k)),frame);
            for(int k=-1;k<=1;k+=2)for(int l=-1;l<=1;l+=2){
                steel.Box(P(k*.607f,.074f,l*.417f),V(.013f,.099f,.151f),0xb9bec1,frame);
                steel.Box(P(k*.544f,.074f,l*.496f),V(.136f,.099f,.011f),0xb9bec1,frame);
                var edge=P(k*.561f,.076f,l*.501f);
                nail.Rod(edge,edge+frame.Z*l*.005f,.0114f,0x4f4a44,7);
            }
            for(int l=-1;l<=1;l+=2){
                Notice(kit,4+i%4,P(.001f,.063f,l*.493f),frame.X*(l*.148f),Y*.083f);
                Notice(kit,4+(i+2)%4,P(.517f*l,.064f,0),frame.Z*(-l*.164f),Y*.079f);
            }
        }
        return kit;
    }
    static void Castor(Model kit,Vector3 attach,float turn,float size)
    {
        var b=RY(turn);
        var pivot=attach+b.X*(.031f*size)+Y*(.096f*size);
        var frame=kit["galva"];var pin=kit["iron"];
        kit["rubber"].Rod(pivot-b.Z*.031f*size,pivot+b.Z*.031f*size,.095f*size,0x2d2925,15);
        for(int i=-1;i<=1;i+=2){
            var n=b.Z*i*size;
            frame.Rod(pivot+n*.03f,pivot+n*.037f,.057f*size,0x939287,12);
            pin.Rod(pivot+n*.037f,pivot+n*.042f,.044f*size,0x53453c,10);
            frame.Beam(pivot+n*.049f,pivot+(.136f*Y-.031f*b.X)*size+n*.049f,.077f*size,.012f*size,0x797d78,b.Z);
            frame.Rod(pivot+n*.039f,pivot+n*.062f,.022f*size,0x565656,6);
        }
        frame.Rod(attach+Y*(.204f*size),attach+Y*(.253f*size),.073f*size,0x646560,10);
    }
    static Model ScrapSkip()
    {
        var kit=new Model();
        var wall=kit["scrap"];var steel=kit["steel"];var rust=kit["iron"];
        var wood=kit["oak"];var ribs=kit["galva"];
        Dice r=new(36191);
        uint green=0x5a6943;
        wall.Box(Y*.278f,V(2.237f,.071f,1.128f),green);
        wall.Box(Y*1.009f,V(2.261f,.023f,1.184f),0x241d17);
        for(int i=-1;i<=1;i+=2){
            for(int j=-1;j<=1;j+=2){
                var root=V(i*.968f,0,j*.462f);
                Castor(kit,root,r.Range(-1,1)*2.1f,1);
                var corner=V(i*1.093f,.279f,j*.565f);
                var crest=corner+V(i*.088f,1.019f,j*.067f);
                rust.Beam(corner,crest,.073f,.062f,0x493932,X);
                steel.Beam(corner+X*i*.029f,crest+X*i*.029f,.065f,.038f,0x604633,Z);
                var p=V(i*1.163f,1.193f,j*.393f);
                rust.Box(p,V(.152f,.136f,.073f),0x503b2f);
                ribs.Rod(p+X*i*.07f,p+X*i*.134f,.037f,0x847361,10);
            }
            rust.Box(V(0,1.301f,i*.642f),V(2.462f,.088f,.061f),0x594031);
            rust.Box(V(i*1.201f,1.301f,0),V(.061f,.09f,1.322f),0x584239);
            steel.Box(V(0,1.348f,i*.646f),V(2.47f,.014f,.093f),0x726256);
            steel.Box(V(i*1.202f,1.348f,0),V(.088f,.014f,1.342f),0x73635b);
            wall.Box(V(i*1.15f,.795f,0),V(.043f,1.021f,1.218f),green,RZ(-.084f*i));
            for(int j=-1;j<=1;j++)rust.Box(V(1.155f*i,.798f,j*.379f),V(.079f,.991f,.029f),0x554333,RZ(-.081f*i));
            var handle=V(1.194f*i,1.033f,0);
            steel.Tube([handle+Z*.251f,handle+Z*.241f+X*(i*.098f),handle-Z*.241f+X*(i*.098f),handle-Z*.251f],.018f,0x624638);
            for(int j=0;j<=32;j++){
                float x=j/16f-1;
                for(int k=0;k<=11;k++){
                    float y=k/11f;
                    float dent=.11f*S(.261f,.032f,Abs(x+.493f)+.4f*Abs(y-.43f))*S(.184f,.0f,Abs(y-.39f));
                    var a=V(x*(1.111f+.084f*y),.288f+y*1.017f,i*(.562f+.067f*y-dent+r.Range(-.006f,.006f)));
                    int l=wall.Vert(a,Z*i,new(x,y),green);
                    if(j>0&&k>0)wall.Grid(l-13,l-1,l,l-12,i<0);
                }
            }
            for(int j=-2;j<=2;j++){
                var foot=V(j*.383f,.295f,i*.57f);
                var end=foot+V(0,1.0f,.065f*i);
                wall.Beam(foot,end,.039f,.045f,0x4f4730,Z);
                if(j%2==0){
                    var nut=foot.Lerp(end,.963f)+Z*(.021f*i);
                    steel.Rod(nut,nut+Z*(.009f*i),.015f,0x968275,6);
                }
            }
            var plate=V(.58f*i,1.087f,.639f*i);
            kit["hatch"].Box(plate,V(.329f,.161f,.016f),0xc7cac8);
            Notice(kit,i>0?8:9,plate+Z*i*.011f,X*i*.322f,Y*.152f);
        }
        wall.SmoothNormals();
        for(int i=0;i<34;i++){
            var frame=Rot(r.Range(-.21f,.242f),r.Range(-1.22f,1.1f),r.Range(-.682f,.687f));
            var a=V(r.Range(-.736f,.756f),1.079f+i*.0094f,r.Range(-.213f,.221f));
            wood.Box(a,V(r.Range(.279f,.91f),r.Range(.028f,.086f),r.Range(.042f,.215f)),Blend(0x826749,0xc0ad8e,r.Next()),frame,.341f);
        }
        return kit;
    }
    static Model FreightCage()
    {
        Model kit=new();
        var bars=kit["galva"];
        bars.Box(Y*.19f,V(.864f,.069f,1.167f),0x888a84);
        for(int i=-1;i<=1;i+=2){
            for(int j=-1;j<=1;j+=2){
                var foot=V(i*.353f,0,j*.494f);
                Castor(kit,foot,.42f*i+.14f*j,.667f);
                var corner=V(i*.43f,.194f,j*.571f);
                bars.Rod(corner,corner+Y*1.719f,.017f,0x848682,6);
            }
            for(int j=0;j<4;j++){
                float y=.411f+j*.495f;
                bars.Rod(V(i*.431f,y,-.566f),V(i*.431f,y,.566f),.017f,0x8e8d85,6);
                bars.Rod(V(-.431f,y,i*.571f),V(.431f,y,i*.571f),.017f,0x868581,6);
            }
            kit["palisade"].Rect(V(i*.428f,1.057f,0),Z*1.154f,-Y*1.656f,White,X*i,1.16f,1.65f);
            kit["palisade"].Rect(V(0,1.057f,i*.57f),X*.856f,-Y*1.648f,White,Z*i,.856f,1.65f);
        }
        kit.Add(Packed(),new Transform3D(Basis.FromScale(V(.73f,1,.778f)),Y*.235f));
        return kit;
    }
}
