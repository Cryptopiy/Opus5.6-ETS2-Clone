using Godot;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;
public sealed partial class Utilities
{
    readonly List<(MeshInstance3D rotor,float rate,float offset)> blades=[];
    readonly ShaderMaterial red;
    float phase;
    public void Tick(float dt,Atmosphere air)
    {
        phase=Wrap(phase+dt*(.345f+.471f*air.Wind),Tau*46);
        foreach(var (rotor,rate,angle) in blades)rotor.Basis=RZ(angle+phase*rate);
        red.SetShaderParameter(Word.Of("lit"),.04f+S(.75f,.91f,Sin(air.Clock*3.54f))*(.46f+.58f*air.Night));
    }
    public Utilities(Node3D world,Route road,Landscape land,Materials mats)
    {
        var root=new Node3D{Name="Überland"};world.AddChild(root);
        red=mats.Emit("turbine_light",6.419f,0);
        const uint grey=0xc4c6c5;
        var tower=new Model();var mast=tower["plain"];
        mast.Rod(-Y*7,Y*4.97f,3.682f,0x76867a,28,true,3.589f);
        mast.Rod(Y*4.97f,Y*104.231f,3.589f,grey,28,true,1.763f);
        tower["form"].Rod(-Y*.693f,Y*.97f,5.47f,0xbbbfbe,24,true,5.44f,2.1f);
        for(int i=1;i<=5;i++){
            float y=i*19.56f;
            float radius=Lerp(3.59f,1.762f,(y-4.97f)/99);
            mast.Rod(Y*y,Y*(y+.17f),radius+.043f,0xb7b8b8,24);
        }
        mast.Box(V(0,2.73f,3.54f),V(1.34f,3.479f,.22f),0x6a726c);
        mast.Box(V(0,1.1f,4.14f),V(2.94f,.259f,2.49f),0x89887c);
        mast.Round(V(0,105.49f,-2.36f),V(5.3f,4.748f,12.549f),1.324f,0xd1d0ca,3);
        mast.Box(V(0,107.752f,-3.798f),V(4.09f,.759f,5.286f),0xb3b6b9);
        mast.Box(V(0,106.107f,-8.664f),V(3.44f,1.747f,.258f),0x636e6f);
        for(int s=-1;s<=1;s+=2){
            mast.Box(V(s*2.636f,105.636f,-6.304f),V(.097f,1.271f,1.867f),0xb34239);
            mast.Rod(V(s*1.77f,107.722f,-5.216f),V(s*1.77f,109.857f,-5.216f),.087f,0x616664,7);
            tower["turbine_light"].Ellipsoid(V(s*1.77f,109.946f,-5.216f),V(.317f,.351f,.317f),0xff3411,11,7);
        }
        var kit=new Model();var sail=kit["plain"];
        sail.Lathe(default,Z,[(-1.424f,1.884f),(.126f,2.274f),(1.569f,1.986f),(2.746f,1.284f),(3.074f,.47f),(3.196f,.02f)],grey,24);
        for(int blade=0;blade<3;blade++){
            var b=RZ(Tau*blade/3);
            sail.Rod(b.Y*1.249f,b.Y*4.384f,1.107f,grey,15,true,.966f);
            var (h,w,d,rotation,lead)=(3.945f,1.026f,1.021f,1.27f,.0f);
            foreach(var (y,a,thick,twist,rake) in new (float,float,float,float,float)[]{
                (7,1.842f,.738f,.584f,-.621f),(11,2.584f,.62f,.437f,-1.16f),(19,2.35f,.48f,.265f,-1.226f),
                (30,1.826f,.32f,.133f,-1.224f),(43,1.311f,.22f,.093f,-1.137f),(49,1.074f,.18f,.073f,-1.167f),
                (54,.853f,.13f,.043f,-1.414f),(58,.646f,.101f,.017f,-1.82f),(61,.478f,.082f,.011f,-2.16f),
                (62.96f,.078f,.044f,.006f,-2.679f)}){
                uint col=y==54||y>58?0xbe3e34u:0xd3d5d3u;
                Vector3 Point(float angle,float at,float chord,float radius,float camber,float shift){
                    var section=RY(camber)*V(chord*Sin(angle),0,radius*Cos(angle));
                    return b*(section+V(shift,at,.00031f*at*at));
                }
                for(int j=0;j<12;j++){
                    float a0=Tau*j/12,a1=Tau*(j+1)/12;
                    Vector3 p=Point(a0,h,w,d,rotation,lead),q=Point(a1,h,w,d,rotation,lead);
                    Vector3 r=Point(a1,y,a,thick,twist,rake),s=Point(a0,y,a,thick,twist,rake);
                    sail.Quad(p,q,r,s,col,b*RY(twist)*V(Sin((a0+a1)*.5f),0,Cos((a0+a1)*.5f)));
                }
                (h,w,d,rotation,lead)=(y,a,thick,twist,rake);
            }
        }
        var baseMesh=tower.Bake(mats,"Nordwind");
        var rotorMesh=kit.Bake(mats,"Blatt");
        Dice random=new(80634);
        foreach(var (s,d) in new (int,int)[]{(16849,-277),(17193,-378),(17240,-738),(17612,-474),(17765,-911),(18044,-722),
                 (17119,282),(17374,451),(17620,289),(17740,819),(18046,635),
                 (18502,461),(18736,297),(18921,618),(19276,533),(19644,693),
                 (20875,-690),(21076,-412),(21344,-713),(21413,-209),(21640,-477),(21961,-289),
                 (22512,358),(22815,457),(23089,193),(23132,651),(23507,342)}){
            var ground=land.Sample(s,d);
            var towerNode=new MeshInstance3D{Mesh=baseMesh,Name="WKA"+s,Position=ground.Position-Y*2.31f,
                Basis=RY(random.Range(-.57f,.30f)-1.81f)*Basis.FromScale(Vector3.One*random.Range(.858f,1.12f)),Layers=16,VisibilityRangeEnd=5800};
            var fan=new MeshInstance3D{Mesh=rotorMesh,Position=V(0,105.659f,4.216f),Name="Rotor",Layers=16,VisibilityRangeEnd=5800};
            root.AddChild(towerNode);towerNode.AddChild(fan);
            blades.Add((fan,(39+random.Pick(14))/46f,random.Next()*Tau));
        }
        foreach(var (u,v,level) in new (int,int,int)[]{(7080,-4419,9),(7372,-4510,13),(7623,-4452,12),(7740,-4246,14)}){
            var towerNode=new MeshInstance3D{Mesh=baseMesh,Name="Mole"+u,Position=HighCoast.Out(u,v,level),
                Basis=RY(random.Range(.21f,.54f)),Layers=16,VisibilityRangeEnd=5800};
            var fan=new MeshInstance3D{Mesh=rotorMesh,Position=V(0,105.659f,4.216f),Name="Rotor",Layers=16,VisibilityRangeEnd=5800};
            root.AddChild(towerNode);towerNode.AddChild(fan);
            blades.Add((fan,(39+random.Pick(14))/46f,random.Next()*Tau));
        }
        Grid(root,road,land,mats);
    }
}
