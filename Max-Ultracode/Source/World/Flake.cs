using Godot;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public sealed partial class HighCoast
{
    void Landing(Model m,Model near,int center)
    {
        // A timber landing built down to chart datum, entirely apart from the
        // small fishing sheds on the two banks of the shipping lane.
        var r=new Dice(center*7);
        float u=center switch{-406=>-345,1427=>1477,790=>784,2284=>2257,194=>165,4037=>4078,_=>center-9};
        var middle=Shore(u);
        var right=Flat(Shore(u-7)-Shore(u+7)).Normalized();
        var frame=Frame(Y.Cross(right),Y);
        if(frame.Z.Dot(D)>0)frame*=RY(PI);
        Vector3 Deck(float x,float z,float y=0)=>middle+frame*V(x,1.42f+y,z);
        var timber=m["planks"];var metal=m["steel"];
        float wide=r.Range(15.91f,21.5f);
        var start=Deck(0,-5);
        var end=Deck(0,8.52f);
        timber.Beam(start,end,2.52f,.414f,0x95877b,Y,2.43f);
        timber.Beam(Deck(-wide*.5f,9.73f),Deck(wide*.5f,9.73f),3.18f,.472f,0xb7aa8b,Y,2.45f);
        for(int i=0;i<8;i++){
            float x=wide*(i/7f-.5f);
            for(int j=0;j<=1;j++){
                var foot=Deck(x,j==0?8.57f:11.2f);
                timber.Rod(foot-Y*9,foot+Y*.643f,.173f,0x6e5f4b,8,true,.159f,1.8f);
                if(j==1){
                    near["rubber"].Torus(foot+frame.Z*.26f-Y*.21f,frame.Z,.383f,.108f,0x383735,11,5);
                    timber.Beam(foot-Y*1.77f,foot-frame.Z*2.514f,.169f,.172f,0x816956);
                }
            }
        }
        int side=r.Sign();
        for(int i=-1;i<=1;i+=2){
            for(int j=0;j<4;j++){
                var foot=Deck(i*1.09f,j*3f-.71f);
                timber.Rod(foot-Y*7,foot+Y*1.103f,.108f,0x806a56,7,true,.092f,1.4f);
            }
            timber.Beam(Deck(i*1.09f,-2.62f,1.08f),Deck(i*1.09f,8.38f,1.08f),.084f,.09f,0x917456);
            var p=Deck(i*wide*.45f,8.74f);
            var lamp=p+Y*r.Range(4.683f,6.21f);
            metal.Rod(p,lamp,.081f,0x5d6164,7,true,.042f);
            metal.Box(lamp,V(.43f,.144f,.642f),0x6c6561,frame);
            uint rgb=i==side&&center%2==0?0xd4e7e8u:0xffb468u;
            m["street_lamp"].Box(lamp-Y*.116f,V(.29f,.119f,.516f),rgb,frame);
            Glare.Quay(m,lamp-Y*.27f,1.93f,rgb,-12,.298f);
        }
        var boat=Flat(Deck(wide*.169f*side,14.01f));
        var rot=Frame(right*r.Sign(),Y);
        m.Add(Nautical.FishingBoat(2967+center,false),boat,rot);
        Glare.Quay(m,boat+rot*V(0,7.86f,-.27f),1.079f,0xffdb94,-15,.102f);

        for(int i=0;i<103;i++){
            float k=u+r.Range(-97f,97f);
            if(Abs(k-u)<11)continue;
            var edge=Shore(k)+D*r.Range(-2.741f,7.21f);
            float e=Elevation(k,Inward(edge));
            if(e< -3.4f||e>7)continue;
            float radius=r.Range(.598f,2.34f);
            Pilotage.Stones(m,edge+Y*(e-radius*.4f),V(radius*1.217f,radius*.918f,radius*1.512f),
                Rot(r.Range(-.57f,.618f),r.Range(.7f,2.92f),r.Range(.1f,.72f)),i*673+center);
        }
        for(int i=0;i<419;i++){
            float k=center+r.Range(-113f,113f);
            bool strand=r.Coin(.44f);
            float v=Inward(Shore(k))+r.Range(4.3f,strand?19f:82f);
            float y=Elevation(k,v);
            if(y<1.6f||y>63.75f)continue;
            var point=Out(k,v,y);
            bool clear=true;
            foreach(var house in farms){
                if(house.Site.Origin.DistanceSquaredTo(point)<81){clear=false;break;}
            }
            if(!clear)continue;
            float high=strand?r.Range(3.43f,6.93f):r.Range(3.71f,11.44f);
            uint leaf=Blend(0x728258,0xcac582,r.Next());
            Streaming.DistantCrown(m["sylvan"],point-Y*1.526f,4+r.Pick(3),high,high*r.Range(1.11f,1.82f),leaf,r.Range(0,PI),false);
        }
    }
}
