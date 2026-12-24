using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

/// <summary>Temporary private instrumented section of the A82. Its concrete face is
/// exactly at station 20300. All event objects share that contact coordinate system.</summary>
public sealed partial class ImpactSite
{
    readonly Materials mats;
    readonly Route route;
    readonly Node3D root;
    readonly ShaderMaterial face,parapet;
    readonly Node3D block,barrier,shoulder;
    int placed=-1;
    readonly OmniLight3D[] rigs=new OmniLight3D[2];
    public Transform3D Pose=>root.Transform;
    public ImpactSite(Node3D owner,Route path,Materials library)
    {
        route=path;mats=library;
        var q=route.Sample(Route.Impact);
        root=new Node3D{Name="Pruefstand",Transform=new(q.Basis,q.P(q.Lane,-.021f)),Visible=false};
        owner.AddChild(root);
        shoulder=new Node3D{Name="Verge",Transform=root.Transform,Visible=false};owner.AddChild(shoulder);
        face=mats.Custom("calibration","target",true);
        face.SetShaderParameter(Word.Of("label"),mats.Tex("block.png"));
        face.SetShaderParameter(Word.Of("col_tex"),mats.Tex("form.jpg"));
        face.SetShaderParameter(Word.Of("bump"),mats.Tex("form_nr.png"));
        face.SetShaderParameter(Word.Of("grit"),mats.Tex("noise.png"));
        parapet=mats.Custom("parapet","target",true);
        foreach(var (key,tex) in new[]{("label","block.png"),("col_tex","form.jpg"),("bump","form_nr.png"),("grit","noise.png")})
            parapet.SetShaderParameter(key,mats.Tex(tex));
        parapet.SetShaderParameter(Word.Of("marked"),0f);
        parapet.SetShaderParameter(Word.Of("metres"),new Vector2(2*Trial.WallLong,2*Trial.WallHigh));
        mats.Emit("flood",4.81f);
        block=new Node3D{Name="Casting"};barrier=new Node3D{Name="Parapet"};
        owner.AddChild(block);owner.AddChild(barrier);
        Wall();
        Parapet();
        Equipment();
        Particles();
    }
    void Wall()
    {
        var model=new Model();
        var concrete=model["form"];
        const uint cement=0xeeeae3, weld=0x888a88;
        concrete.Round(V(0,1.581f,-.882f),V(4.84f,3.257f,1.757f),.041f,cement,3,default,3.2f);
        model["calibration"].Rect(V(0,1.598f,.001f),X*4.793f,-Y*3.176f,White,Z);
        var steel=model["galva"];var hardware=model["alloy"];
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<3;j++){
                float x=s*(2.142f-.63f*j),z=j==0?.021f:-1.763f;
                int dir=j==0?1:-1;
                Vector3 p=V(x,0,z);
                steel.Box(p+V(0,.038f,.297f*dir),V(.532f,.076f,.667f),weld);
                steel.Box(p+Y*.274f,V(.464f,.493f,.037f),weld);
                for(int k=-1;k<=1;k+=2){
                    Vector3 a=p+V(.126f*k,.068f,.019f*dir);
                    steel.Plate([a,a+Y*.43f,a+Z*.487f*dir],X*.026f,weld);
                    foreach(float y in new[]{.209f,.421f}){
                        var t=p+V(.174f*k,y,.018f*dir);
                        hardware.Rod(t,t+Z*(.017f*dir),.044f,0x93969a,18);
                        steel.Rod(t,t+Z*(.041f*dir),.032f,0xa9a7a3,6);
                    }
                    foreach(float offset in new[]{.217f,.544f}){
                        var t=p+V(.198f*k,.071f,offset*dir);
                        hardware.Rod(t,t+Y*.015f,.046f,0x93969a,18);
                        steel.Rod(t,t+Y*.058f,.034f,0x838283,6);
                        steel.Rod(t,t+Y*.093f,.018f,0x6a6865,13);
                    }
                }
            }
            // Cast buttresses to the rear and the tie holes left by formwork.
            var start=V(1.81f*s,0,-1.685f);
            concrete.Plate([start,start+Y*2.52f,start+Y*1.1f-Z*1.43f,start-Z*1.54f],X*(.329f*s),0xebe6db,2);
            for(float z=-.21f;z> -1.63f;z-=.679f)for(int i=0;i<5;i++){
                var site=V(2.424f*s,.364f+i*.623f,z);
                concrete.Disk(site,X*s,.031f,0x615e58,18);
                steel.Torus(site,X*s,.032f,.0026f,0x99978c,15,4);
            }
            for(int i=0;i<5;i++)for(int j=0;j<2;j++){
                var p=V(s*(.139f+1.019f*j),.34f+i*.652f,.005f);
                model["slab"].Disk(p,Z,.0198f,0x57524e,14);
                steel.Torus(p,Z,.023f,.0024f,0x9b9791,16,5);
            }
        }
        model.Put(block,mats,"Mass");
    }
    // Precast lengths of a bridge parapet on the same foundation, bolted end to end.
    void Parapet()
    {
        var model=new Model();var concrete=model["form"];var steel=model["galva"];
        const float half=Trial.WallLong,thick=Trial.WallThick,top=2*Trial.WallHigh-.047f;
        const int n=9;float length=2*half/n;
        for(int i=0;i<n;i++){
            float x=-half+(i+.5f)*length;
            concrete.Round(V(x,top*.5f-.02f,-thick),V(length-.012f,top+.04f,2*thick-.004f),.028f,0xe6e2d8,3,default,2.4f);
            concrete.Round(V(x,.09f,-2*thick-.17f),V(length-.03f,.24f,.42f),.02f,0xd6d2c7,2,default,2.4f);
            for(int s=-1;s<=1;s+=2){
                steel.Box(V(x+s*(length*.5f-.2f),.225f,-2*thick-.2f),V(.16f,.02f,.2f),0x9b9d9c);
                steel.Rod(V(x+s*(length*.5f-.2f),.23f,-2*thick-.2f),V(x+s*(length*.5f-.2f),.29f,-2*thick-.2f),.018f,0x77787a,6);
                model["slab"].Disk(V(x+s*length*.27f,top+.0015f,-thick),Y,.034f,0x4d4a45,14);
            }
            if(i>0)model["slab"].Box(V(-half+i*length,top*.5f,-thick),V(.014f,top-.03f,2*thick-.05f),0x4a4742);
        }
        model["parapet"].Rect(V(0,top*.5f,.0025f),X*(2*half),-Y*top,White,Z);
        model.Put(barrier,mats,"Lengths");
    }
    void Paint(Dynamics car)
    {
        var c=C(car.Build.Paint);
        face.SetShaderParameter(Word.Of("coat"),c);parapet.SetShaderParameter(Word.Of("coat"),c);
    }
    void Place(Dynamics car)
    {
        if(placed==(int)car.Hit)return;
        placed=(int)car.Hit;
        var q=route.Sample(Route.Impact);
        var pose=Trial.Site(route,car.Hit);
        root.Transform=new(q.Basis,pose.Origin);
        block.Transform=barrier.Transform=pose*Trial.Face(car.Hit);
    }
    Transform3D At(float distance,float x,float elevation=0){
        var q=route.Sample(Route.Impact-distance);
        return root.Transform.AffineInverse()*new Transform3D(q.Basis,q.P(q.Lane+x,elevation-.017f));
    }
    void Equipment()
    {
        Model kit=new();
        for(int side=-1;side<=1;side+=2){
            for(int i=1;i<50;i++){
                float d=i<12?i*4.5f+6:60+(i-12)*20.25f;
                float x=side*(i<9?2.387f:2.483f);
                var tx=At(d,x);
                Closure.Pylon(kit,new(tx.Basis*RY(Hash(i*side)*.46f),tx.Origin));
            }
            var paint=kit["plain"];
            for(int i=0;i<70;i++){
                bool main=i%5==0;
                float length=main?1.629f:.32f;
                var tx=At(i*.499f+.548f,side*(main?1.961f:2.397f),.008f);
                paint.Box(tx.Origin,V(length,.007f,main?.044f:.022f),main?0xcf6740u:0xf4dcc0u,tx.Basis);
            }
            for(int i=0;i<45;i++){
                var tx=At(2.388f+i*4.785f,side*1.608f,.009f);
                paint.Box(tx.Origin,V(.057f,.004f,2.4f),0xca673b,tx.Basis);
            }
        }
        kit.Put(root,mats,"Lane");
        Model near=new(),far=new();
        for(int i=0;i<2;i++){
            kit=i==0?near:far;
            int side=i==0?-1:1;
            var pole=At(i==0?30:-9,i==0?-7.41f:3.232f);
            for(int k=-1;k<=1;k+=2)for(int j=-1;j<=1;j+=2){
                var p=pole*V(.216f*k,0,.216f*j);
                kit["steel"].Box(p+Y*.052f,V(.284f,.105f,.28f),0x696963);
                kit["galva"].Rod(p,p+Y*7.75f,.037f,0xb7b9b8,9);
                for(int a=0;a<15;a++)kit["galva"].Rod(p+Y*(.5f*a),
                    p+Y*(.5f*a+.5f)+pole.Basis*(k==j?V(-k*.432f,0,0):V(0,0,-j*.432f)),.018f,0xa2a39b,6);
            }
            var angle=Frame((V(0,1.9f,2)-pole.Origin-Y*7.9f).Normalized(),Y);
            for(int j=-2;j<3;j++){
                var t=pole.Origin+Y*7.79f+angle.X*j*.392f;
                kit["black"].Box(t,V(.365f,.241f,.227f),0x323234,angle);
                kit["flood"].Box(t-angle.Z*.115f,V(.339f,.207f,.017f),0xfff5e9,angle);
            }
            var bulb=rigs[i]=new OmniLight3D{Name="Flood"+i,Position=pole.Origin+Y*6.842f,
                LightColor=C(0xfff4e3),OmniRange=24,LightEnergy=8,LightSpecular=.76f,LightVolumetricFogEnergy=.1f};
            (i==0?root:shoulder).AddChild(bulb);
        }
        foreach(var (d,x) in new (float,float)[]{(-2.87f,-5.7f),(18,-5.2f),(25,-6.8f),(13,3.34f)}){
            var t=At(d,x);
            var baseP=t.Origin;
            kit=x<0?near:far;
            var g=kit["galva"];var b=kit["black"];
            float height=d==3?1.22f:1.55f;
            for(int j=0;j<3;j++){
                var n=Heading(j*Tau/3+.276f);
                var leg=baseP+n*.58f;var mid=leg.Lerp(baseP+Y*height,.43f);
                b.Rod(leg,leg+Y*.055f,.049f,0x1f2021);
                g.Rod(leg,mid,.016f,0x898886,9);
                foreach(int side in new int[]{-1,1}){
                    var h=n.Cross(Y)*.033f*side;
                    b.Rod(mid+h,baseP+Y*height+h,.016f,0x232527,7);
                }
                b.Beam(mid,baseP+Y*(height*.57f),.019f,.028f,0x292c2f);
            }
            Vector3 eye=baseP+Y*(height+.15f);
            var dir=Frame((V(0,1.71f,1.07f)-eye).Normalized(),Y);
            b.Box(eye,V(.214f,.236f,.341f),0x1b1b1e,dir);
            b.Rod(eye,eye-dir.Z*.402f,.082f,0x1c1c1f,18);
            g.Rod(eye-dir.Z*.246f,eye-dir.Z*.28f,.083f,0xa8a8a8,18);
            kit["window"].Disk(eye-dir.Z*.404f,-dir.Z,.073f,0x102529,22);
            kit["red"].Box(eye-dir*V(0,-.071f,-.172f),V(.019f,.013f,.012f),0xfd2b1d,dir);
            var cas=baseP+t.Basis.Z*.93f;
            b.Round(cas+Y*.237f,V(.649f,.458f,.409f),.039f,0x232529,2,t.Basis);
            for(int k=-1;k<=1;k+=2){
                var pos=cas+V(.231f*k,.40f,.212f);
                g.Box(pos,V(.064f,.098f,.036f),0xadb2b4);
            }
        }
        near.Put(root,mats,"Left");far.Put(shoulder,mats,"Shoulder");
    }
    public void Tick(float dt,Dynamics car,Atmosphere air,Wreckage body=null)
    {
        root.Visible=shoulder.Visible=car.InTest;
        bool both=body?.Rehearsing==true;
        block.Visible=car.InTest&&(both||car.Hit!=Strike.Glance);barrier.Visible=car.InTest&&(both||car.Hit==Strike.Glance);
        if(!root.Visible){Scatter(0,car,air,null);return;}
        Place(car);
        foreach(var lamp in rigs)lamp.LightEnergy=2.41f+air.Night*19.7f;
        Scatter(dt,car,air,body);
    }
}
