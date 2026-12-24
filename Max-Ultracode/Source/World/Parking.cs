using Godot;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;
public sealed partial class Streaming
{
    sealed partial class Piece
    {
        public readonly List<Parked> Stands=[];
    }
    void Resting(Piece p)
    {
        void Bay(Vehicle k,float s,float side,float yaw,int key,uint paint=0)
        {
            if(!p.Contains(s))return;
            var q=route.Sample(s);
            var b=q.Basis*RY(yaw);
            Vector3 at=Court(q,side,-.028f);
            var pose=new Transform3D(b,at-b.Z*((Fleet.Size(k).Front+Fleet.Tail(k))*.5f));
            p.Stands.Add(new(k,key,pose,paint));
        }
        Bay(Vehicle.Longhaul,21791.93f,16.765f,.008f,943,0x44637b);
        Bay(Vehicle.Panel,21794.4f,25.852f,.061f,871);
        Bay(Vehicle.Compact,21790.23f,10.891f,-.062f,449);
        for(int i=0;i<7;i++){
            if(i==2||i==6)continue;
            Bay((Vehicle)(i%4),21810.481f+i*2.95f,18.632f,PI*.5f*(i%2==0?1:-1)+.044f*Sin(i*2.93f),68133+i);
        }
        for(int i=-8;i<10;i++){
            if(Hash(i+41)>.61f)continue;
            Bay((Vehicle)(i%4<0?i%4+4:i%4),21797.75f+i*3.5f,43.061f,PI*.5f*Cos(PI*i)-.032f,111+i);
        }
        for(int i=0;i<19;i++){
            if(i is 2 or 3 or 9 or 14 or 17)continue;
            float s=21921+6*i;
            if(!p.Contains(s))continue;
            var q=route.Sample(s);var b=route.Sample(s+8);
            Vector3 left=Court(q,12.134f,-.022f),right=Court(b,32.76f,-.022f);
            Vehicle k=i%6==4?Vehicle.Reefer:i%6==1||i%6==5?Vehicle.Freight:Vehicle.Longhaul;
            var xf=(i%5==1?right-left:left-right).Normalized();
            var center=left.Lerp(right,.474f+.074f*Hash(i+231));
            var basis=Frame(xf,q.U)*RY(Hash(i+72)*.04f-.02f);
            var at=center-basis.Z*((Fleet.Size(k).Front+Fleet.Tail(k))*.5f);
            p.Stands.Add(new(k,9095+i,new(basis,at)));
        }
        Bay(Vehicle.Panel,21879.1f,20.064f,PI*.51f,98,0x5d333b);
        Bay(Vehicle.Estate,21874.1f,19.762f,PI*.50f,782,0x354845);
    }
    void GravelPlot(Piece p,float s,int side,int seed)
    {
        var q=route.Sample(s);
        var b=Frame(Flat(-q.R*side).Normalized(),Y);
        var center=q.P((q.Half+5.88f)*side,.083f);
        p.Built["gravel"].Box(center-Y*.29f,V(6.89f,.641f,7.165f),0xb7af9c,b,1.774f);
        for(int i=-1;i<=1;i+=2){
            var post=center+b*V(2.87f*i,.094f,-3.009f);
            p.Built["oak"].Box(post,V(.127f,1.262f,.14f),0x89745d,b,1.319f);
        }
        p.Built["oak"].Box(center+b*V(0,.521f,-3.09f),V(6.083f,.147f,.09f),0x9e845c,b,1.46f);
        var kind=(Vehicle)(seed%4);
        p.Stands.Add(new(kind,seed,new(b*RY(seed%2==0?-.114f:3.214f),center+Y*.037f-b.X*.612f)));
        p.Group.Place("roadster",center+b*V(1.7f,.06f,1.378f),b*RY(-1.88f));
    }
}
