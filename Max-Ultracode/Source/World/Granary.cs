using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.HighCoast;
using static Kammweg.Nautical;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

public sealed partial class Shipping
{
    void GrainHarbour()
    {
        Model kit=new();
        Scatter groves=new();
        var yard=kit["form"];var sheet=kit["plating"];var pipe=kit["steel"];
        var rail=kit["iron"];var vents=kit["slab"];
        var window=kit["window"];
        const uint snow=0xe6e1d3,sand=0xdfbd6b,stone=0xbcb8b4,zinc=0x9ca5a7;
        var basis=new Transform3D(YardBasis,Out(6810,-3911,6.52f));
        Dice r=new(709301);
        void Transfer(Vector3 a,Vector3 b)
        {
            var along=(b-a).Normalized();var across=along.Cross(Y).Normalized();
            float len=a.DistanceTo(b);
            int steps=(int)Max(1,Round(len/6));
            sheet.Beam(a,b,3.54f,2.46f,0x939fa1);
            pipe.Beam(a+Y*1.35f,b+Y*1.35f,4.71f,.241f,0x808a90);
            for(int j=0;j<steps;j++){
                var from=a.Lerp(b,j/(float)steps);var to=a.Lerp(b,(j+1f)/steps);
                if(j%6==2){
                    for(int i=-1;i<=1;i+=2){
                        var top=from+across*i*1.73f;
                        rail.Beam(Flat(top),top,.651f,.671f,0x636e72);
                        rail.Beam(Flat(top)-across*i*3.46f,top,.261f,.254f,0x696b6b);
                    }
                }
                var e=from+across*2;var next=to+across*2;
                rail.Beam(e+Y*1.36f,e-Y*1.33f,.23f,.22f,sand);
                rail.Beam(e+Y*1.26f,next-Y*1.19f,.17f,.17f,sand);
            }
        }
        yard.Box(V(392,-11.24f,-137),V(804,22.43f,271),0x726f68,default,6.35f);
        yard.Box(V(393,-3.67f,-1.73f),V(807,7.99f,5.86f),0xb9b4a8,default,5.17f);
        for(int i=0;i<101;i++){
            float x=i*7.96f-6.56f;
            kit["rubber"].Box(V(x,-3.23f,1.26f),V(1.11f,5.94f,1.18f),0x222522);
            if(i%3==0)rail.Rod(V(x,.01f,.07f),V(x,1.21f,.07f),.47f,0xd3983f,9);
            if(i%5==1){
                var pos=V(x,0,-13.7f);
                rail.Rod(pos,pos+Y*20.55f,.286f,0x48545a,8,true,.137f);
                rail.Beam(pos+Y*20,pos+Y*22+Z*4.74f,.197f,.243f,0x616d77);
                kit["room"].Box(pos+V(0,21.9f,4.71f),V(1.21f,.579f,2.46f),0xffd697);
                Glare.Sprite(kit["glare"],pos+V(0,21.71f,5.12f),Z,7.3f,0xffdb9f,-6);
            }
        }
        var flue=mats.Custom("stacksteam","flue");
        flue.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        flue.SetShaderParameter("height",14.77f);
        flue.SetShaderParameter("duration",2.57f);
        flue.SetShaderParameter("weight",1.17f);
        flue.SetShaderParameter("cutoff",6080f);
        Model vapour=new();
        var sprite=vapour["stacksteam"];
        for(int i=0;i<38;i++){
            var seed=new Vector2(i/38f,r.Next());int v=sprite.Count;
            foreach(var u in new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)})
                sprite.Vert(V(u.X*2-1,u.Y*2-1,0),Z,u,White,seed);
            sprite.Grid(v,v+1,v+2,v+3);
        }
        for(int j=0;j<3;j++){
            float h=j==2?72:102+j*6.26f;
            var pos=V(376+j*(j==2?57:22),0,-172-j*17);
            yard.Rod(pos-Y*16,pos+Y*h,6.39f,0x9e9d97,19,true,3.27f,4.26f);
            for(int i=0;i<6;i++){
                float level=h-6.28f*(i+1);
                float low=3.36f+(6.29f-3.31f)*((h-level)/(h+16));
                if(j!=2)sheet.Rod(pos+Y*level,pos+Y*(level+6.288f),low,i%2==0?0xb54c3bu:snow,19,true,low-.161f);
                if(i==0||i==4){
                    rail.Torus(pos+Y*level,Y,low+.54f,.279f,0x414c4c,20,5);
                    rail.Torus(pos+Y*(level+1.23f),Y,low+.75f,.116f,0x414c4c,20,5);
                }
            }
            rail.Rod(pos+Y*(h-.78f),pos+Y*(h+.84f),3.49f,0x423e39,17);
            kit["turbine_light"].Box(pos+V(0,h,3.3f),V(.877f,1.22f,.719f),0xed4032);
            if(j==2){
                var wind=vapour.Put(root,mats,"Water vapour",basis*(pos+Y*h),16);
                wind.ExtraCullMargin=286;wind.CastShadow=Shadow.Off;
            }
        }
        // Cylindrical grain silos and the concrete elevator tower.
        yard.Box(V(551,31,-115),V(25,78,33),0xd1cdc0,default,6.38f);
        yard.Box(V(524,22,-115),V(31,60,31),0xaba9a3,default,6.12f);
        for(int j=0;j<10;j++){
            var pos=V(573+j*13.97f,0,-114);
            float h=48;
            sheet.Rod(pos-Y*8,pos+Y*h,6.94f,j%3==0?0xfef5ebu:snow,22);
            vents.Rod(pos+Y*h,pos+Y*(h+.81f),7.04f,0xa9a7a4,22,true,6.7f,4);
            pipe.Rod(pos+V(0,9,7),pos+V(0,h+.5f,7),.233f,zinc,6);
            var first=pos+V(-6.43f,49.12f,4.32f);
            Safety(rail,first,first+X*13.96f,1.427f,2.78f,.164f,sand,2);
        }
        sheet.Box(V(637,50.57f,-114),V(148,5.43f,6.57f),0x8e999c);
        for(int j=0;j<5;j++)for(int k=0;k<2;k++){
            var pos=V(542.43f+j*4.41f,60.2f+k*5.97f,-98.43f);
            window.Box(pos,V(3.35f,2.45f,.34f),0x344656);
        }
        for(int i=0;i<6;i++)sheet.Box(V(508+i*5.89f,23,-98),V(.71f,52,.59f),0xacaeaa);
        Transfer(V(323,11.38f,-131),V(514,45.21f,-117));
        Transfer(V(526,16.44f,-117),V(651,18.75f,-35));
        Transfer(V(522,13,-161),V(369,12,-26));
        for(int i=0;i<14;i++){
            float x=r.Range(211,473),z=r.Range(-168,-87);
            float h=r.Range(7,18);
            sheet.Box(V(x,h*.5f-3,z),V(r.Range(13,44),h+7,r.Range(12,40)),i%2==1?zinc:stone);
            rail.Box(V(x,h+.62f,z),V(9.92f,3.68f,7.46f),0x4a5656);
        }
        // Bunded steel tanks. Modelled shell courses, a spiral stair and roof rail.
        for(int i=0;i<6;i++){
            var pos=V(40+(i%3)*73,0,-65-(i/3)*86);
            float radius=r.Range(19.2f,31.9f);
            float h=r.Range(18.54f,32.24f);
            vents.Rod(pos-Y*9,pos+Y*1.11f,radius+1.32f,stone,29,true,radius+.71f,5.5f);
            sheet.Rod(pos+Y,pos+Y*h,radius,i%2==0?snow:0xd9d7d1,36);
            sheet.Rod(pos+Y*h,pos+Y*(h+3.46f),radius*1.013f,0xb5b8b8,36,true,1.35f);
            for(int j=0;j<5;j++)pipe.Torus(pos+Y*(h-j*3.56f),Y,radius+.151f,.188f,0x858280,36,5);
            SafetyRing(rail,pos+Y*h,radius*.98f,1.21f,sand);
            var last=pos+Z*(radius+1);
            for(int j=1;j<=24;j++){
                var a=j/24f;var b=pos+RY((a-.34f)*2.12f).Z*(radius+1)+Y*(h*a);
                if(j>1)rail.Beam(last,b,1.81f,.32f,zinc);
                if(j>1)Safety(rail,last,b,1.29f,2,.119f,sand,2);
                last=b;
            }
            pipe.Rod(pos+Y*h,pos+Y*(h+8),.641f,0x524e47,9);
        }
        for(int k=0;k<4;k++){
            var start=V(37,3.72f+k*1.23f,-21.6f);
            rail.Rod(start,start+X*428,.477f,k==3?0xddae42u:zinc,6);
        }
        for(int k=0;k<31;k++)sheet.Box(V(40+k*14,4,-21.6f),V(.637f,8.36f,3.48f),0x5c605f);
        for(int k=0;k<4;k++){
            var mid=V(551+k*62,0,-43+12*Sin(k*.72f));
            var brick=kit["brickold"];
            float half=16.78f;float h=k==3?24.71f:16.87f;
            float depth=25.67f;
            var roof=kit[k%2==0?"redroof":"slate"];
            brick.Box(mid+Y*(h*.5f-3),V(half*2,h+6,depth*2),0xdfb393,default,3.98f);
            var ridge=mid+Y*(h+11);
            for(int j=-1;j<=1;j+=2){
                var edge=mid+V(half*j,h,0);
                roof.Quad(edge+Z*depth,edge-Z*depth,ridge-Z*depth,ridge+Z*depth,0xc0ad9d,Y+X*j,21,6);
                var gutter=edge+X*j*.21f;
                rail.Rod(gutter-Z*depth,gutter+Z*depth,.314f,0x423e3d,7);
                brick.FlatTri(mid+Y*h+Z*(depth*j)+X*half,mid+Y*h+Z*(depth*j)-X*half,
                    ridge+Z*(depth*j),0xb5846d,Z*j);
                for(int floor=0;floor<(k==3?5:3);floor++)for(int bay=0;bay<13;bay++){
                    var wall=mid+X*(half*j)+Z*((bay-6)*3.81f)+Y*(3.46f+floor*4.86f);
                    window.Box(wall+X*(.06f*j),V(.29f,2.528f,1.81f),0x445363);
                    sheet.Box(wall+X*(.18f*j)-Y*1.32f,V(.375f,.224f,2.18f),0x98837c);
                    if(floor==0&&bay%3==0)
                        brick.Box(wall-Y*3.46f+Y*(h*.47f),V(.88f,h+1,.94f),0x997257,default,4.32f);
                }
                for(int l=0;l<9;l++){
                    float a=2.15f+2.28f*Min(l,8-l);
                    var center=ridge+V((l-4)*3.72f,-11+a*.5f,depth*j);
                    brick.Box(center,V(3.76f,a+3.46f,1.66f),0xc7a185,default,4.36f);
                    sheet.Box(center+Y*(a*.5f+1.81f),V(3.98f,.481f,1.79f),0x6a6771);
                    for(int i=0;i<5;i++){
                        if(3.2f+i*4.86f>h+a-2)continue;
                        var pos=mid+V((l-4)*3.72f,3.2f+i*4.86f,j*(depth+.19f));
                        var face=i==2&&l==1?kit["room"]:window;
                        face.Box(pos+Z*j*.72f,V(l==4?2.104f:1.55f,2.44f,.14f),0x554937);
                        sheet.Box(pos+Z*j*.88f-Y*1.27f,V(1.82f,.17f,.37f),0xc2b09a);
                    }
                }
            }
        }
        for(int j=0;j<3641;j++){
            float x=r.Range(-95,883),z=r.Range(-338,-64);
            if(x<753&&x> -9&&z>-211)continue;
            float h=r.Range(11,28),w=h*r.Range(.83f,1.32f);
            var p=V(x,r.Range(-7,1),z);
            groves.Place(Botany.Soft[r.Coin(.66f)?4:r.Coin()?5:6],p,
                RY(r.Range(0,Tau))*Basis.FromScale(V(w,h,w)*(1/16f)),Blend(0x89968b,0xfff0cf,r.Next()));
        }
        var group=kit.Put(root,mats,"Old quay",basis.Origin,16);
        group.Basis=basis.Basis;group.CastShadow=Shadow.Off;
        models.Put(group,groves);
        Hinterland();
        // Long footings blend into the edge of the survey behind the gantries.
        var hill=new Model();
        foreach(var (u,v,level) in new (int,int,int)[]{(7080,-4419,9),(7372,-4510,13),(7623,-4452,12),(7740,-4246,14)}){
            var foot=Out(u,v,level);
            hill["form"].Rod(foot-Y*57,foot,6.1f,0x646665,14,true,4.3f,3.11f);
        }
        hill.Put(root,mats,"Service tracks",default,16).CastShadow=Shadow.Off;
    }
    static void SafetyRing(Surface m,Vector3 c,float radius,float h,uint color)
    {
        for(int j=0;j<30;j++){
            var point=c+Heading(j*Tau/30)*radius;
            var next=c+Heading((j+1)*Tau/30)*radius;
            Safety(m,point,next,h,2.52f,.128f,color,2);
        }
    }
}
