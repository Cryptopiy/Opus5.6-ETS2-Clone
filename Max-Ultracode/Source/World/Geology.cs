using System;
using Godot;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;
using static System.MathF;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public sealed partial class Streaming
{
    static readonly string[] Rocks={"gneiss0","gneiss1","gneiss2","gneiss3","gneiss4","gneiss5"};
    static void Outcrops(Materials materials,Instances shapes)
    {
        foreach(string key in new[]{"rock_face_01","rock_moss_set_01"}){
            string folder="res://Outcrops/"+key+"/";
            ShaderMaterial crag=materials.Custom(key,"crag");
            crag.SetShaderParameter("col_tex",materials.Tex(folder+"textures/"+key+"_diff_1k.jpg"));
            crag.SetShaderParameter("nr_tex",materials.Tex(folder+"textures/"+key+"_nor_gl_1k.jpg"));
            crag.SetShaderParameter("speckle",materials.Tex("lichen.jpg"));
            var model=GD.Load<PackedScene>(folder+key+".gltf");
            var branch=model.Instantiate();
            int j=0;
            void Register(Node first)
            {
                if(first is MeshInstance3D mi && mi.Mesh!=null){
                    var mesh=mi.Mesh;
                    for(int i=0;i<mesh.GetSurfaceCount();i++)mesh.SurfaceSetMaterial(i,crag);
                    if(key=="rock_face_01")shapes.Add("cliff",mesh,930);
                    else if(j<Rocks.Length)shapes.Add(Rocks[j++],mesh,310);
                }
                foreach(Node child in first.GetChildren())Register(child);
            }
            Register(branch);branch.Free();
        }
        materials.Custom("blades","tussock");
        var tussock=new Model();var blade=tussock["blades"];
        Dice r=new(70922);
        for(int i=0;i<38;i++){
            Vector3 n=Heading(r.Range(0,Tau));var right=n.Cross(Y);
            float len=r.Range(.097f,.51f);
              float w=r.Range(.001817f,.0047f);
            var pos=V(r.Range(-.16f,.16f),-.038f,r.Range(-.16f,.16f));
              var mid=pos+(Y*.46f+n*.097f)*len;
            var top=pos+(Y*r.Range(.58f,1.08f)+n*r.Range(.24f,.77f))*len;
            var normal=(Y*.66f+n*.45f).Normalized();
              uint rgb=Blend(0x747236,0xc5b26b,r.Next());
            int a=blade.Vert(pos-w*right,normal,new(0,0),Tint(rgb,.49f));
            blade.Vert(pos+w*right,normal,new(1,0),Tint(rgb,.49f));
            blade.Vert(mid+w*.63f*right,normal,new(1,.54f),rgb);
            blade.Vert(mid-w*.63f*right,normal,new(0,.54f),rgb);
              var joint=mid.Lerp(top,.531f)+Y*(len*.086f);
              blade.Vert(joint+w*.457f*right,normal,new(.873f,.804f),rgb);
              blade.Vert(joint-w*.457f*right,normal,new(.127f,.804f),rgb);
              blade.Vert(top,normal,new(.5f,1),Blend(rgb,0xe2c478,.24f));
              blade.Grid(a,a+1,a+2,a+3);blade.Grid(a+3,a+2,a+4,a+5);blade.Tri(a+5,a+4,a+6);
        }
        shapes.Add("rush",tussock,224,0,Shadow.Off,VehicleArt.Fine);
        var chips=new Model();
        for(int i=0;i<18;i++){
            float r0=r.Range(.004f,.032f);
            float h=r0*r.Range(.38f,.76f);
            var p=V(r.Range(-.38f,.37f),-.001f,r.Range(-.22f,.22f));
            var u=Heading(r.Range(-PI,PI))*r0;
            var v=u.Cross(Y)*r.Range(.59f,.99f);
            uint tone=Blend(0x302b26,0x89796a,r.Next());
            int n=chips["plain"].Count;
            float drift=r.Range(.03f,.28f);
            for(int j=0;j<5;j++){
                float angle=j*Tau*.2f+r.Range(-.23f,.23f);
                var axis=(u*Cos(angle)+v*Sin(angle))*r.Range(.78f,1.15f);
                var up=(axis.Normalized()+Y*.35f).Normalized();
                var top=p+axis*r.Range(.46f,.84f)+Y*h*r.Range(.83f,1.14f)+u*drift;
                var mesh=chips["plain"];
                mesh.Vert(p+axis,up,new(0,0),Tint(tone,.53f));
                mesh.Vert(top,up.Lerp(Y,.67f).Normalized(),new(1,1),tone);
            }
            for(int j=0;j<5;j++){
                int a=n+j*2,b=n+(j+1)%5*2;
                chips["plain"].SmartGrid(a,b,b+1,a+1);
            }
            for(int j=1;j<4;j++)chips["plain"].Tri(n+1,n+3+j*2,n+1+j*2);
        }
        shapes.Add("chips",chips,196,0,Shadow.Off,VehicleArt.Fine);
    }
    void Scree(Piece p)
    {
        Dice r=new(p.First*993+354);
        var g=p.Group;
        for(int dir=-1;dir<=1;dir+=2){
            for(float s=p.First;s<p.First+Block;s+=r.Range(4.5f,8.6f)){
                if(s>6380&&s<7120||s>12290&&s<28100)continue;
                if(Route.Depth(Route.Bridges,s)>0||BuildZone(s,9,dir))continue;
                float high=Route.Depth(Route.Tunnels,s);
                var a=route.Sample(s);
                bool fjord=a.Area==Region.Fjord;
                bool pile=Noise(s*.009f,452+dir)>.48f;
                bool edge=dir>0&&s>1000&&s<1490;
                if(high>4||fjord&&dir>0||Burs(s,dir)>.37f||high>-20)continue;
                if(pile||edge||high>-63||fjord){
                    var near=Plot(p,s,6,dir);
                    var back=Plot(p,s,17,dir);
                    if(back.Position.Y>near.Position.Y+2.42f||high>-36){
                        for(int j=0;j<(fjord?2:1);j++){
                            float d=r.Range(5.5f,13.4f)+j*18;
                            float size=r.Range(1.37f,3.54f)*(1+j*.68f);
                            if(high>-18){size=r.Range(2.5f,4.7f);d+=3;}
                            d=Max(size*1.72f+.94f,d);
                            var pos=Plot(p,s,d,dir).Position;
                            var frame=RY(Yaw(a.F)-PI*.5f*dir+r.Range(-.44f,.42f))*Rot(r.Range(-.22f,.21f),0,r.Range(-.19f,.19f));
                            g.Place("cliff",pos-Y*1.43f*size,frame*Basis.FromScale(V(size,size*r.Range(.90f,1.51f),size)),Blend(0xbab9ad,0xf5f2eb,r.Next()));
                        }
                    }
                }
            }
            for(int j=0;j<85;j++){
                float s=p.First+r.Range(.01f,199.996f);
                if(Route.Depth(Route.Bridges,s)>0||Route.Depth(Route.Tunnels,s)>-6||BuildZone(s,12,dir)||Field(s,dir))continue;
                // Farmers have cleared the plain. The few stones that are left lie low in the grass.
                bool plain=s>12700&&s<28200;
                if(plain&&!r.Coin(.05f))continue;
                float d=r.Range(2.49f,18.3f);
                if(s>7000&&s<12500&&dir>0)d=r.Range(1.27f,5.9f);
                if(s>23586&&s<27970&&Linden.Field(s,dir*(d+route.Sample(s).Half)) is >0 and <11)continue;
                float size=r.Range(.26f,1.88f)*r.Range(.44f,1.08f);
                size=Min(size,(d-.41f)*.51f)*(plain?.5f:1);
                var b=Plot(p,s,d,dir);
                g.Place(Rocks[r.Pick(Rocks.Length)],b.Position-Y*.14f*size,Rot(r.Range(-.39f,.39f),r.Range(-PI,PI),r.Range(-.24f,.24f))*Basis.FromScale(Vector3.One*size),
                    Blend(0xb0aea2,0xf6f0dc,r.Next()));
            }
            if(p.First>=7000&&p.First<12500&&dir>0){
                for(int j=0;j<214;j++){
                    float s=p.First+r.Range(.01f,199.996f);
                    if(Route.Depth(Route.Bridges,s)>0||Route.Depth(Route.Tunnels,s)>-6)continue;
                    float width=route.Sample(s).O.Y+2;
                    float d=r.Range(5.1f,width*1.24f);
                    var skerry=Plot(p,s,d,dir);
                    if(skerry.Position.Y < -2.3f)continue;
                    float k=Min(d*.39f,r.Range(.72f,2.76f));
                    var basis=Rot(r.Range(-.41f,.59f),r.Range(-PI,PI),r.Range(-.39f,.53f))*Basis.FromScale(Vector3.One*k);
                    var rock=Rocks[r.Pick(Rocks.Length)];
                    var tint=Blend(0x9b9e8e,0xc0c9bc,r.Next());
                    if(BreakWidth(s)<.67f||j%6==0)
                        g.Place(rock,skerry.Position-Y*(k*.208f),basis,tint);
                }
            }
            for(int j=0;j<1400;j++){
                float s=p.First+r.Range(.0f,199.997f);
                if(Route.Depth(Route.Bridges,s)>-2||Route.Depth(Route.Tunnels,s)>-6||BuildZone(s,5,dir))continue;
                bool gravel=j<180;
                float d=gravel?r.Range(.28f,1.12f):r.Range(.64f,3.71f);
                float patch=Noise(.09f*s,d*.95f+dir);
                if(!gravel&&r.Next()>patch*1.22f)continue;
                var b=Plot(p,s,d,dir);
                float size=gravel?r.Range(.41f,1.26f):r.Range(.64f,1.27f);
                var scale=V(size,size*(gravel?1:Sat(d-.42f)*(.58f+patch)),size);
                var plane=RootPlane(p,s,d,dir,b.Position);
                g.Place(gravel?"chips":"rush",b.Position+Y*(gravel?.0008f:0),plane*RY(r.Range(0,Tau))*Basis.FromScale(scale),
                    gravel?0xb7b9b9u:Blend(0x728049,0xfaf2d8,Sat(r.Next()*.75f+b.Dry*.42f)));
            }
        }
    }
}
