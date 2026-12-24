using Godot;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
namespace Kammweg;

public static partial class Port
{
    static Model Rack()
    {
        Model kit=new();
        var iron=kit["iron"];var deck=kit["planks"];var metal=kit["steel"];
        for(int i=-1;i<=1;i+=2){
            for(int j=0;j<=4;j++){
                float z=-1.87f-j*3.13f;
                for(int l=0;l<=1;l++){
                    var a=V(i*(1.243f+l*.91f),0,z);
                    metal.Box(a+Y*2.35f,V(.103f,4.78f,.104f),0x445661);
                    if(l==1)continue;
                    for(int t=0;t<=3;t++){
                        var start=a+Y*(.381f+t*1.03f);
                        iron.Beam(start,start+X*(.93f*i)+Y*.8f,.046f,.059f,0x697176,Z);
                    }
                }
            }
            for(int h=0;h<3;h++){
                float y=h*1.573f+.131f;
                for(int k=0;k<2;k++)
                    metal.Box(V(i*(1.24f+k*.92f),y-.046f,-8.163f),V(.11f,.144f,12.71f),0xb66b28);
                deck.Box(V(i*1.71f,y,-8.16f),V(1.055f,.077f,12.57f),0xa79d89,default,1.076f);
                for(int j=0;j<8;j++){
                    var mid=V(i*1.71f,y+.08f,-2.678f-1.566f*j);
                    if((i*2+h*6+j*7+11)%9<=1)continue;
                    bool barrel=(h==0&&(j%4==0||j%3==0))||h==1&&j%6==0;
                    if(barrel){
                        for(int k=-1;k<=1;k+=2){
                            var c=mid+Z*k*.312f;
                            iron.Rod(c,c+Y*.96f,.296f,h==1?0x433832u:0x303b42u,12);
                            for(int l=0;l<3;l++)
                                metal.Rod(c+Y*(.06f+.416f*l),c+Y*(.086f+.417f*l),.302f,0x625f57,12);
                        }
                    }else{
                        var tint=Blend(0x95877c,0xd3c7ac,Hash(h*123+j*44+98+i));
                        var extent=V(.937f,.952f+.074f*((j+h)%4),1.2f);
                        deck.Box(mid,V(1.02f,.127f,1.193f),0x746047,default,.51f);
                        kit["carton"].Box(mid+Y*(.066f+extent.Y*.5f),extent,tint);
                    }
                }
            }
        }
        for(int i=-1;i<=1;i++)for(int k=0;k<3;k++){
            var mid=V(i*1.41f,k*1.429f+.748f,-13.68f);
            kit["planks"].Box(mid-Y*.65f,V(1.33f,.112f,1.076f),0x7d695b,default,.57f);
            kit["carton"].Box(mid,V(1.31f,1.19f,1.054f),0x766350);
        }
        return kit;
    }
}

public sealed partial class Streaming
{
    readonly record struct FlatLoad(string Key,Vector3 Position,Basis Basis,uint Paint);
    readonly List<FlatLoad>[] merchandise=new List<FlatLoad>[16];
    readonly List<(float s,Transform3D start,float reach)> forkliftRoutes=new();
    void Delivery(float s,float back,Shift shift,int door,int module,int address)
    {
        if(shift==Shift.Trailer||shift==Shift.Van)return;
        var q=route.Sample(address);
        var r=new Dice((int)(s*71)+module*351);
        var frame=Frame(-q.R,Y);
        var site=q.P(-back,.047f,s-address);
        var data=merchandise[(int)(s/Block)-63];
        void Put(string type,float left,float away,float angle=0,float scale=1,bool shade=true,float up=0,uint tint=White){
            var b=frame*RY(angle)*Basis.FromScale(Vector3.One*scale);
            var position=site+frame*V(left,up,away);
            data.Add(new(type,position,b,tint));
            if(!shade)return;
            float w=type=="wetcone"?.39f:type=="handtruck"?.59f:1;
            float h=type=="skid"?.144f:type=="wetcone"?.68f:type=="handtruck"?.51f:1.415f;
            float depth=type=="wetcone"?.38f:1.2f;
            under.Pad(away-back,s+left,w*scale,depth*scale,h*scale,.94f,angle);
        }
        void Goods(float x,float z,int i){
            string kind=i switch{0=>"fibc",1=>"cartons",2=>"cases",3=>"dunnage",_=>"skid"};
            var tint=Blend(0xbdb9ad,0xfefdfa,r.Range(.32f,.99f));
            var yaw=r.Range(-.089f,.091f);
            Put(kind,x,z,yaw,1,true,0,tint);
            if(i==3){
                int more=r.Pick(7);
                for(int j=0;j<more;j++){
                    var u=r.Range(-.042f,.042f);
                    Put("skid",x+u,z+.02f,yaw+.031f,1,false,.1435f*(8+j),tint);
                }
            }else if(i==1&&z<.1f&&r.Coin())
                Put(kind,x,z,yaw,1,false,1.372f,tint);
        }
        if(shift==Shift.Work||shift==Shift.Stock){
            if(shift==Shift.Work){
                forkliftRoutes.Add((s,new(frame,site),Min(7.23f,back-9.83f)));
                Goods(1.63f,1.44f,3);
                Goods(-1.68f,1.249f,r.Pick(2));
                Put("wetcone",-1.56f,2.486f);
                if(back>19)Put("wetcone",1.77f,3.54f);
            }else{
                Goods(.12f,-3.69f,1);
                Goods(.73f,-1.47f,r.Pick(2));Goods(-.68f,-.981f,1);
                Goods(1.35f,.715f,r.Pick(3));Goods(-1.36f,.892f,3);
                if(r.Coin(.43f)){
                    Goods(.074f,.745f,1);
                    Goods(1.42f,2.041f,0);
                }
                Put("handtruck",-.365f,2.392f,r.Range(.12f,1.44f));
                if(back>=18)Goods(-1.48f,3.15f,3);
            }
        }else if(shift==Shift.Ramp){
            if(r.Coin(.61f)){
                Goods(1.72f,1.551f,r.Pick(3));
                if(r.Coin())Goods(1.72f,2.82f,1);
            }else Put("bin",1.825f,.948f,r.Range(-.21f,.62f));
            if((module+address)%3!=0){
                var angle=r.Range(.02f,.21f);
                data.Add(new("skid",site+frame*V(-1.772f,.598f,.384f),frame*RY(angle)*RX(1.267f),0xd6c6b7));
                under.Pad(.59f-back,s-1.77f,1.12f,.29f,1.07f,.71f);
            }
        }else if(r.Coin(.313f)){
            int side=r.Coin()?1:-1;
            if(r.Coin(.38f))Put("bin",side*1.267f,2.173f,r.Range(-.28f,.61f));
            else{
                Goods(1.25f*side,2.178f,r.Pick(4));
                if(r.Coin(.62f))Goods(.065f*side,2.214f,r.Pick(4));
                if(r.Coin(.37f)&&back>=18)Put("handtruck",-1.131f*side,3.13f,side*.73f);
            }
        }
    }
    void Packed(Piece p){
        if(p.First<12600||p.First>=15800)return;
        foreach(var item in merchandise[p.First/Block-63])
            p.Group.Place(item.Key,item.Position,item.Basis,item.Paint);
    }
}
