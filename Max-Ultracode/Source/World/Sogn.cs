using Godot;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public sealed partial class HighCoast
{
    static void Steading(Model mass,Model yard,Stead lot)
    {
        Model kit=new(),part=new();
        Dice r=new(lot.Seed);
        bool tall=r.Coin(.27f),west=r.Coin();
        bool chapel=lot.Chapel;
        float a=chapel?4.65f:r.Range(3.49f,4.92f);
        float b=chapel?7.46f:r.Range(4.61f,6.18f);
        float h=chapel?6.14f:tall?5.76f:r.Range(3.44f,4.11f);
        float apex=h+r.Range(.66f,.912f)*a;
        uint[] paints=[0xd1cdc2,0xb63b32,0xcda253,0x972d27,0xdcd6cf,0x996c49,0xdeb785,0x9f4334,0xc78b4b];
        uint paint=chapel?0xf9f8f2u:paints[r.Pick(paints.Length)];
        uint frame=chapel?0x88857fu:paint==0xdcd6cf?0xa4a2a3u:0xe9e9deu;
        uint roof=Blend(0x65686c,0xc5c3bb,r.Range(.0f,.71f));
        var siding=kit["boathouse"];var slate=kit["sea_roof"];var flagstones=kit["quarry"];var trim=kit["plain"];
        var ledge=part["planks"];var metal=part["steel"];
        flagstones.Box(Y*(-4.268f),V(a*2-.061f,8.66f,b*2-.048f),0xb7b4ab,default,2.4f);
        siding.Box(Y*(h*.5f),V(a*2,h,b*2),paint,default,4.53f);
        int count=chapel?4:3;
        uint amber=r.Coin(.27f)?0xffce81u:0xffae59u;
        bool winter=r.Coin(.28f);
        void Window(Vector3 center,Basis rot,bool lit,float width=1.09f,float height=1.56f){
            trim.Box(center+rot.Z*.045f,V(width+.23f,height+.21f,.134f),frame,rot);
            var position=center+rot.Z*.128f;
            kit[lit?"inlet_window":"window"].Box(position,V(width,height,.084f),lit?amber:0x404853u,rot);
            if(lit)Glare.Sprite(kit["glare"],position+rot.Z*.121f,rot.Z,1.336f,amber,-14);
            var seam=position+rot.Z*.059f;
            part["plain"].Box(seam,V(.058f,height,.068f),frame,rot);
            part["plain"].Box(seam+Y*.133f,V(width,.043f,.061f),frame,rot);
            ledge.Box(position-Y*(height*.5f+.095f),V(width+.44f,.083f,.26f),frame,rot,1.4f);
        }
        for(int i=-1;i<=1;i+=2){
            float x=i*a,z=i*b;
            siding.Polygon([V(-a,h,z),V(0,apex,z),V(a,h,z)],Z*i,paint,4.53f);
            var edge=V((a+.455f)*i,h-.237f,0);
            var ridge=Y*(apex+.066f);
            slate.Beam(ridge,edge,b*2+1.068f,.157f,roof,Y,3.126f);
            for(int j=-1;j<=1;j+=2){
                var corner=V(a*j,h*.5f,z);
                trim.Box(corner,V(.136f,h,.112f),frame);
                var attach=Z*(b+.539f)*j;
                trim.Beam(ridge+attach,edge+attach,.129f,.214f,frame);
                metal.Rod(corner+V(.17f*j,-h*.5f,.021f*j),corner+V(.17f*j,h*.5f,.021f*j),.051f,0x848582,7);
            }
            metal.Rod(edge-Z*b,edge+Z*b,.086f,0x939392,6);
            bool face=lot.Site.Basis.Z.Dot(D)*i<.36f;
            Basis front=RY(i>0?0:PI),side=RY(i*PI*.5f);
            for(int l=0;l<(tall?2:1);l++){
                float level=1.68f+l*2.675f;
                if(chapel)level=2.92f;
                if(face&&!(chapel&&i>0)){
                    for(int j=-1;j<=1;j+=2)
                        Window(V(j*a*.527f,level,z),front,r.Coin(i>0?.66f:.48f),1.145f,chapel?2.54f:1.55f);
                }
                for(int j=0;j<count;j++){
                    float along=(j-(count-1)*.5f)*b*(chapel?.492f:.647f);
                    if(!chapel&&j==1&&l==0&&(west?i==1:i==-1)){
                        siding.Box(V(x*1.024f,1.12f,along),V(.204f,2.24f,1.21f),0x55402c,default,1.45f);
                        ledge.Box(V(x*1.076f,2.38f,along),V(1.09f,.166f,1.73f),0x7d7a72);
                        for(int k=0;k<8;k++){
                            var step=V(x*1.234f,-.21f*k-.138f,along+.47f-k*.341f);
                            part["form"].Box(step,V(1.59f,.328f,.382f),0x9f9990,default,.82f);
                        }
                    }else Window(V(x,level,along),side,r.Coin(winter?.29f:.683f),chapel?.974f:1.277f,chapel?3.18f:1.518f);
                }
            }
            if(!chapel){
                Window(V(0,h+.644f,z),front,r.Coin(.31f),.938f,.986f);
                Window(V(-a*.57f,-1.34f,z),front,false,1.03f,.78f);
            }
        }
        if(chapel)BellGable(kit,b);
        else{
            var at=V(-a*.31f,apex-.36f,-b*.434f);
            flagstones.Box(at,V(.856f,2.89f,.749f),0xafae9b,default,1.38f);
            kit["iron"].Box(at+Y*1.47f,V(.979f,.196f,.89f),0x5d5a56);
            metal.Rod(at+Y*1.54f,at+Y*1.81f,.238f,0x726562,8);
        }
        var doorFrame=west?X:-X;
        var axis=chapel?Z:doorFrame;
        var lamp=chapel?Z*(b+3.36f)+Y*3.23f:axis*(a+.743f)+Y*2.347f;
        bool working=chapel||r.Coin(.74f);
        if(working){
            kit["iron"].Box(lamp,V(.338f,.132f,.323f),0x6d6255);
            kit["street_lamp"].Box(lamp-Y*.116f,V(.31f,.143f,.276f),0xffbd68);
            Glare.Sprite(kit["glare"],lamp-Y*.191f+axis*.106f,axis,1.487f,0xffbb5f,-14);
        }
        for(int i=0;i<siding.Count;i++){
            Vector3 local=siding.Points[i]-lamp;
            siding.Data[i]=working&&siding.Normals[i].Dot(axis)>.97f&&Abs(axis.Dot(local))<.937f
                ?new Vector2(Abs(axis.Z)>.5f?local.X:local.Z,local.Y):new Vector2(17,0);
        }
        mass.Add(kit,lot.Site);yard.Add(part,lot.Site);
    }

    static void BellGable(Model kit,float end)
    {
        var wainscot=kit["boathouse"];var cross=kit["iron"];
        var baseP=Z*(end+.85f);
        var head=baseP+Y*11.31f;
        wainscot.Box(baseP+Y*4.426f,V(4.32f,13.89f,4.171f),0xf3f2eb,default,3.62f);
        cross.Box(baseP+Z*2.131f+Y*1.319f,V(1.51f,2.638f,.153f),0x5d3c2c);
        kit["sea_roof"].Box(head,V(5.23f,.476f,5.23f),0x555859,default,2.217f);
        for(int i=0;i<4;i++){
            var axis=RY(i*PI*.5f);
            var b=axis.Z;
            var corner=(b+axis.X)*2.617f;
            var p=baseP+b*2.18f+Y*9.23f;
            cross.Box(p,V(.89f,2.29f,.19f),0x433f37,axis);
            for(int j=-3;j<=3;j++)cross.Box(p+b*.129f+Y*j*.254f,V(.81f,.093f,.33f),0x8c8272,axis*RX(.21f));
            Vector3 a=head+corner,c=head+b*2.617f-axis.X*2.617f;
            kit["sea_roof"].FlatTri(a,c,head+Y*8.81f,0x575958,b);
        }
        cross.Rod(head+Y*8,head+Y*10.67f,.073f,0xe3cd7d,6);
        cross.Rod(head+Y*9.94f-X*.62f,head+Y*9.94f+X*.62f,.072f,0xe3cd7d,6);

    }
}
