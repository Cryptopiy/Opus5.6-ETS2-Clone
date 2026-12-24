using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
namespace Kammweg;

public sealed partial class Utilities
{
    static Model Pylon()
    {
        Model kit=new();
        var girder=kit["iron"];var footing=kit["form"];
        const uint coat=0x797f78,dull=0x636e6d;
        float Half(float h)=>Lerp(6.51f,.994f,S(-12.4f,29.3f,h));
        for(int i=0;i<4;i++){
            Basis face=RY(i*PI*.5f);
            Vector3 Corner(float h,int side=1)=>Y*h+face.X*(Half(h)*side)+face.Z*Half(h);
            var p=Corner(0);
            footing.Box(p-Y*1.387f,V(2.66f,5.32f,2.77f),0xc0beba,default,1.744f);
            for(int j=0;j<12;j++){
                float h=j*4f;
                Vector3 a=Corner(h),b=Corner(h+4),c=Corner(h+4,-1),d=Corner(h,-1);
                girder.Beam(a,b,.284f,.272f,coat,face.Z);
                girder.Beam(a,d,.159f,.159f,coat);
                girder.Beam(a,c,.132f,.127f,dull,face.Z);
                girder.Beam(b,d,.132f,.127f,dull,face.Z);
                if(j<5){
                    girder.Beam(a.Lerp(d,.5f),b.Lerp(c,.5f),.083f,.073f,dull,face.Z);
                    girder.Beam(a.Lerp(d,.5f),a.Lerp(b,.5f),.083f,.078f,dull,face.Z);
                    girder.Beam(a.Lerp(d,.5f),d.Lerp(c,.5f),.083f,.078f,dull,face.Z);
                }
            }
            girder.Beam(Corner(48),Y*53,.17f,.17f,coat,face.Z);
        }
        foreach(var (top,width) in new (int,float)[]{(30,14.4f),(38,17.24f),(46,12.81f)})for(int sign=-1;sign<=1;sign+=2){
            for(int side=-1;side<=1;side+=2){
                var root=Y*top+Z*side*1.08f;
                var outer=Y*top+X*width*sign;
                girder.Beam(root,outer,.231f,.214f,coat);
                girder.Beam(root+Y*4,outer,.187f,.184f,coat);
                for(int j=0;j<6;j++){
                    var a=root.Lerp(outer,j/6f);
                    var b=(root+Y*4).Lerp(outer,(j+.75f)/6);
                    girder.Beam(a,b,.104f,.105f,dull,Z);
                    girder.Beam(root.Lerp(outer,(j+1)/6f),b,.103f,.105f,dull,Z);
                }
            }
            var end=Y*top+X*width*sign;
            kit["plain"].Rod(end,end-Y*3.764f,.123f,0x64837b,7);
            for(int j=0;j<9;j++)
                kit["plain"].Rod(end-Y*(.473f+j*.347f),end-Y*(.606f+j*.347f),.228f,0x668379,7);
        }
        return kit;
    }
    static void Grid(Node3D world,Route road,Landscape land,Materials mats)
    {
        var truss=Pylon().Bake(mats,"Nordnetz");
        foreach(var (s,slant) in new (int,float)[]{(16774,-.37f),(18069,.19f),(20945,-.58f),(23371,.25f),(27266,-.488f)}){
            Vector3 prev=default;var hydro=new Model();
            var q=road.Sample(s);
            var b=Frame(Flat(q.R+q.F*slant).Normalized(),Y);
            for(int k=-3;k<=2;k++){
                float d=(k+.5f)*286;
                float at=s+d*slant;
                var pt=land.Sample(at,d).Position;
                if(k!= -3&&Abs(pt.Y-prev.Y)>73)pt.Y=Lerp(pt.Y,prev.Y,.22f);
                world.AddChild(new MeshInstance3D{Mesh=truss,Position=pt-Y*.43f,Basis=b,Name="Mast"+s+"_"+(k+3),Layers=16,VisibilityRangeEnd=2850});
                if(k!= -3){
                    foreach(var (h,w) in new (float,float)[]{(26,14.4f),(34,17.24f),(42,12.81f),(52.5f,0)}){
                        for(int side=-1;side<=1;side+=2){
                            if(side<0&&w==0)continue;
                            Vector3 offset=Y*h+b.X*w*side;
                            var last=prev+offset;
                            for(int j=1;j<=23;j++){
                                float t=j/23f;
                                var pos=prev.Lerp(pt,t)+offset-Y*(4*t*(1-t)*(h>50?8.21f:12.81f));
                                hydro["black"].Rod(last,pos,.056f,0x454947,4,false);
                                last=pos;
                            }
                        }
                    }
                }
                prev=pt;
            }
            hydro.Put(world,mats,"Leitung"+s,default,16).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }
    }
}
