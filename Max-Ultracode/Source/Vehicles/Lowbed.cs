using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    static void Platform(Model under,Model load,float tail,float z)
    {
        Stepdeck(under,tail,z);
        for(int i=-1;i<=1;i+=2)FoldingRamp(under,tail,i);
        Joists(load);
        TimberCase(load,FirstCase,DropLevel,.902f,1.219f,1.646f,1.12f,51);
        TimberCase(load,SecondCase,BogieLevel,.927f,1.244f,1.47f,1.095f,23);
    }

    static void Joists(Model load)
    {
        var metal=load["exposed"];var wood=load["sawn"];
        var c=V(0,NeckLevel,JoistBay);
        float length=1.793f;
        foreach(int i in new[]{-1,1}){
            var p=c+Z*(.57f*i);
            Slat(wood,p+Y*.036f,X,Y,1.984f,.137f,.072f,i*313,0xcac5be);
            Slat(wood,p+Y*.329f,X,Y,1.818f,.107f,.035f,(i+2)*74,0xc5c3ba);
        }
        for(int j=0;j<2;j++){
            int count=j==0?6:5;
            float y=j==0?.072f:.3465f;
            for(int k=0;k<count;k++){
                float xx=(k-(count-1)*.5f)*.299f;
                var origin=c+V(xx,y+.12f,(Hash(j*11+k)-.51f)*.074f);
                var b=RY((Hash(k+1244)-.5f)*.015f);
                uint grey=Blend(0x5b5754,0x92877b,Hash(j*10+k+2921));
                // Parallel-flange I-beams. The rolled edge and the web each
                // have a separate thickness and exposed steel cutting face.
                metal.Round(origin,V(.015f,.221f,length-.004f),.002f,Tint(grey,.766f),1,b);
                foreach(int i in new[]{-1,1}){
                    var flange=origin+Y*(.1095f*i);
                    metal.Round(flange,V(.284f,.021f,length),.003f,grey,1,b);
                    for(int t=-1;t<=1;t+=2){
                        var toe=flange+b.X*(.014f*t)-Y*(.012f*i);
                        metal.Box(toe,V(.018f,.019f,length-.005f),Tint(grey,.843f),b*RZ(.785f),.52f);
                        var cut=flange+b.Z*(.5f*length*t+.00035f);
                        metal.Rect(cut,b.X*.278f,Y*.017f,0x978c7e,b.Z*t);
                    }
                }
            }
        }
        TieSet(load,c,.595f,.934f,.538f,.66f,true);
    }

    static void TimberCase(Model m,float station,float bed,float halfWidth,float halfLength,float rise,float lash,int number)
    {
        Vector3 c=V(0,bed,station);
        var planks=m["sawn"];var iron=m["exposed"];
        const float foot=.138f,baseboard=.069f,skin=.031f;
        // The pallet is open on both sides, with three bearers and three feet each.
        for(int i=-1;i<=1;i++){
            float x=i*(halfWidth-.037f);
            for(int k=-1;k<=1;k++){
                var p=c+V(x,foot*.5f,k*(halfLength-.036f));
                Slat(planks,p,Z,Y,.183f,.162f,foot,number+i+27*k,0xc5bcae);
            }
            Slat(planks,c+V(x,foot+.023f,0),Z,Y,2*halfLength+.111f,.166f,.046f,number+i*14,0xb7b0a7);
        }
        for(int k=-8;k<=8;k++){
            float d=2*halfLength/17;
            Slat(planks,c+V(0,foot+.052f,d*k),X,Y,halfWidth*2,.992f*d,.037f,number+5*k,0xd3cfc6);
        }
        for(int side=0;side<4;side++){
            bool lateral=side%2==0;
            int sign=side<2?1:-1;
            var n=(lateral?X:Z)*sign;
            var u=Y.Cross(n);
            float width=lateral?halfLength:halfWidth;
            float depth=lateral?halfWidth:halfLength;
            int panels=lateral?15:11;
            float stride=(2*width-skin)/panels;
            float bottom=foot+baseboard;
            float wall=rise-bottom;
            var front=c+n*(depth-skin*.5f);
            uint rail=Blend(0xbda991,0xe2d6c6,Hash(number*side));
            var face=c+n*depth;
            for(int j=0;j<panels;j++){
                uint stain=Blend(0xb2a89c,0xebe4da,Hash(number*11+j+side*25));
                var x0=(j-.5f*(panels-1))*stride;
                var plank=front+Y*(bottom+wall*.5f)+u*x0;
                var key=31*side+j+number*53;
                Slat(planks,plank,Y,n,wall,stride-.0017f,skin,key,stain,false,.0025f);
                for(int k=-1;k<=1;k+=2){
                    var nail=face+Y*(bottom+.247f+.028f*Hash(j+383*k))+u*(x0+.041f*k);
                    LagBolt(m,nail,n,.0046f);
                }
            }
            foreach(int k in new[]{-1,1}){
                float height0=k<0?bottom+.059f:rise-.069f;
                var plank=face+Y*height0+n*.021f;
                Slat(planks,plank,u,n,width*2+.082f,.135f,.044f,number+side*15+k,rail);
                for(int j=0;j<panels;j++){
                    var pin=plank+n*.022f+u*((j-(panels-1)*.5f)*stride);
                    for(int v=-1;v<=1;v+=2)LagBolt(m,pin+Y*(.038f*v),n,.0073f);
                }
            }
            float mid=(rise+bottom)*.5f;
            for(int a=-1;a<=1;a++){
                float along=a*(width-.04f);
                var post=face+Y*mid+u*along+n*.021f;
                Slat(planks,post,Y,n,wall-.259f,.159f,.043f,number+side*6+a,rail);
                for(int k=-1;k<=1;k+=2)
                    LagBolt(m,post+n*.0216f+Y*(k*(wall*.5f-.214f)),n,.007f);
                if(a==0)continue;
                // Folded galvanized corner band over the lower plank.
                var shoe=face+n*.046f+u*(along-.021f*a)+Y*(bottom+.088f);
                var rot=new Basis(u,Y,n);
                iron.Round(shoe,V(.216f,.141f,.009f),.003f,0x746e64,1,rot);
                iron.Round(shoe+Y*.093f+u*(a*.026f),V(.106f,.129f,.009f),.003f,0x736d63,1,rot);
                for(int j=-1;j<=1;j+=2){
                    Rivet(m,shoe+n*.005f+Y*(.033f*j)-u*(a*.071f),n,.009f,0x797265);
                    Rivet(m,shoe+n*.005f+Y*(.094f+.043f*j)+u*(a*.024f),n,.009f,0x847b71);
                }
            }
            float labY=foot+.417f;
            if(lateral){
                Waytag(m,4,face+n*.002f+Y*labY-u*.456f,u*.511f,Y*.22f,0xa9a496);
                Waytag(m,6,face+n*.003f+Y*labY+u*.349f,u*.334f,Y*.182f,0xaaa799);
            }else{
                Waytag(m,3,face+n*.0012f+Y*labY-u*.266f,u*.192f,Y*.193f,0x968b7e);
                Waytag(m,5,face+n*.002f+Y*labY+u*.381f,u*.477f,Y*.209f,0x9b9586);
            }
        }
        m["enclosure"].Box(c+Y*(rise*.5f+.107f),V(halfWidth*2-.068f,rise-.217f,halfLength*2-.068f),0x241f19);
        var riseCover=rise+.057f;
        float strap=number==51?.649f:.738f;
        Shroud(m,c,halfWidth+.061f,halfLength+.062f,riseCover,strap,number);
        TieSet(m,c,riseCover+.011f,halfWidth+.086f,strap,lash);
    }
}
