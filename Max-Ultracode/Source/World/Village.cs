using Godot;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using static Kammweg.Landscape;

namespace Kammweg;

public sealed partial class Streaming
{
    void VillageStreets(Piece p)
    {
        Harvest(p);
        SideStreets(p);
        if(p.First>=23400&&p.First<28200)ServiceLines(p);
        foreach(var strip in Route.Streets){
            if(!strip.In(p.First+100,104))continue;
            Pavement(p,strip);
            if(strip.Id==2){
                ServiceLines(p);
                if(p.Contains(3941))Stiftsgarten(p);
                Oberwald(p);
                continue;
            }
            for(int side=-1;side<=1;side+=2){
                Dice d=new(strip.A*9+side*781);
                float last=strip.A;
                int index=-1;
                // Regenerate the same parcel boundaries on both sides of a streaming seam.
                while(last<strip.B-12){
                    int id;
                    do id=d.Pick(10);while(id==index);
                    index=id;var style=Town.Plans[id];
                    float w=style.Breadth+d.Range(3.83f,10.951f);
                    float station=last+w*.5f;
                    last+=w;
                    if(!p.Contains(station)||station>=strip.B-6)continue;
                    if(strip.Id==0&&station>25337&&station<25422&&side<0)continue;
                    if(Field(station,side))continue;
                    var r=new Dice((int)station*711+side);
                    if(r.Coin(.056f)){
                        GravelPlot(p,station,side,(int)(station*931));
                        continue;
                    }
                    if(r.Coin(.072f)){
                        var a=Plot(p,station,r.Range(4.49f,9.26f),side);
                        Specimen(p.Group,r.Coin()?4:6,a.Position,15.94f,13.687f,r.Next()*PI,0xeaf0ca);
                        continue;
                    }
                    if(side<0&&(Abs(station-25198)<1||Abs(station-25479)<1)||
                       side>0&&(Abs(station-26667)<1||Abs(station-26936)<1)){
                        Hofgasse(p,side,station,w);
                        continue;
                    }
                    if(side<0&&Abs(station-25216)<1)Markt(p,station,w,18);
                    else if(side<0&&Abs(station-25272)<1)Markt(p,station,w,19);
                    else {
                        int variant=(int)station%9;
                        if(variant is 0 or 1 or 5 or 7){
                            int alt=variant switch{1=>21,5=>22,7=>23,_=>20};
                            if(Town.Plans[alt].Breadth+3.01f<w)id=alt;
                        }
                        Courtyard(p,side,station,w,Town.StreetPlan(id,side,station,w));
                    }
                }
            }
            if(strip.Id==0&&p.Contains(25369))Square(p);
        }
    }
    void Courtyard(Piece p,int side,float s,float width,int id)
    {
        Dice r=new((int)(s*517)+side*217);
        var plan=Town.Plans[id];float hw=plan.Breadth*.5f;
        var q=route.Sample(s);
        float distance=r.Range(4.22f,6.835f);
        if(plan.Lodge)distance=id switch{13=>5.883f,16=>5.1f,14=>4.02f,15=>6.93f,_=>distance+1.611f};
        if(!plan.Lodge&&r.Coin(.22f))distance=3.196f;
        Basis axes=Frame(Flat(q.R).Normalized()*side,Y);
        Vector3 home=q.P((q.Half+distance)*side,.089f);
        if(plan.Lodge)home.Y=Plot(p,s,distance,side).Position.Y-.028f;
        var pose=new Transform3D(axes,home);
        var roofs=p.Group;
        roofs.Place("cottage"+id,home,axes,Blend(0xffeed9,0xffffff,r.Next()));
        roofs.Place("woodwork"+id,home,axes);
        if(r.Coin(.37f))roofs.Place("chimneys",pose*(Town.Chimney(plan,1)+X*.181f));
        Model lot=new(),trim=new();
        float door=plan.Bays%2==0?hw/plan.Bays:0;
        Lanterns(p,s,id,pose,door);
        if(!plan.Lodge)Town.StreetNumber(lot,trim,s,side,door);
        float z=distance-2.139f;
        bool fenced=z>1.92f&&id is not (13 or 14 or 16 or 17),stone=r.Coin(.57f);
        if(plan.Lodge)Flagstones(p,s,side,door,fenced?1.751f:plan.Breadth+.24f,distance,pose,false);
        else lot["pavement"].Box(V(door,-.096f,z*.5f+.27f),V(fenced?1.751f:plan.Breadth+.24f,.311f,z+.87f),0xcdbca6,default,1.671f);
        void Place(string key,Vector3 pos,Basis b=default,uint color=White)=>roofs.Place(key,pose*pos,b==default?axes:axes*b,color);
        void Spray(int n,Vector3 pos,float scale){
            for(int j=0;j<n;j++){
                float h=scale*r.Range(.63f,1.06f);
                Place(Town.Flowers[r.Pick(4)],pos+X*(j-(n-1)*.5f)*scale*.49f,RY(r.Next()*PI)*Basis.FromScale(V(scale,h,scale)),Blend(0xd0cca6,0xfffcf6,r.Next()));
            }
        }
        if(plan.Lodge){
                var (x0,x1,depth,floors)=Town.Balusters(id,plan.Breadth);
                for(int floor=0;floor<floors;floor++){
                    int groups=(int)((x1-x0)/1.66f);
                    for(int i=0;i<groups;i++){
                        if(id!=13&&r.Coin(.254f))continue;
                        var y=4.319f+floor*2.886f;
                        var x=Lerp(x0+.717f,x1-.717f,(i+.5f)/groups);
                        for(int k=-2;k<=2;k++)
                            Place(k%3==0&&id!=13?"rose":"geranium",V(x+k*.283f,y-r.Range(.092f,.221f),depth+.291f),
                                RY(r.Next()*PI)*Basis.FromScale(V(.611f,r.Range(.457f,.671f),.635f)),0xfff8fa);
                    }
                }
                if(id is 14 or 16)for(int j=0;j<2;j++)
                    Place("timber",V(-hw-.81f,.04f,-plan.Length*.5f+(j-.5f)*3.11f),RY(-PI*.5f));
                if(id==10)Place("timber",V(-hw-1.11f,.039f,-plan.Length*.47f),RY(-PI*.5f));
                if(id==13||id==14||id==17)InnDoor(lot,trim,plan.Breadth,id);
            }
            for(int j=-1;j<=1;j+=2){
                float wx=hw*j;
            int k=j>0?plan.Bays-1:0;
            float cx=plan.Breadth*((k+.5f)/plan.Bays-.5f);
            if(r.Coin(.66f)){
                float y=r.Coin(.31f)&&plan.Levels==2&&!plan.Lodge?3.847f:.961f;
                Place("planter",V(cx,y,.261f));
                Spray(4,V(cx,y+.084f,.266f),.398f);
            }
            if(r.Coin(.627f)){
                Place("pot",V(door+1.383f*j,.041f,.812f));
                Spray(1,V(door+1.383f*j,.311f,.812f),r.Range(.55f,.81f));
            }
            if(r.Coin(.49f)){
                float ivyHeight=r.Range(2.184f,plan.Eave*.963f);
                Place(plan.Lodge?"ivy":j<0?"rambler1":"rambler0",V((hw-.5f)*j,-.027f,.186f),Basis.FromScale(V(r.Range(1.24f,1.92f),ivyHeight,.80f)));
                Place(plan.Lodge?"ivy":j>0?"rambler1":"rambler0",V((hw+.123f)*j,-.027f,-.447f),RY(PI*.5f*j)*Basis.FromScale(V(1.64f,ivyHeight*.73f,.84f)));
            }
            if(!fenced)continue;
            float inner=door+j*1.099f,outer=j*(width*.5f-.25f);
            float run=Abs(outer-inner),middle=(outer+inner)*.5f;
            float h=r.Range(.749f,1.213f);
            bool hedge=r.Coin(.451f);
            if(stone){
                string wall=plan.Lodge?"stones":(id%3!=0?"keuper":"rubble");
                lot[wall].Box(V(middle,h*.43f,z),V(run,h+.36f,.354f),0xe9d9c0,default,plan.Lodge?1.452f:3.119f);
                if(!plan.Lodge&&run>3.54f){
                    uint cape=id%3==0?0xcbd1aeu:0xdfdbbbu;
                    bool splay=Sin(s+middle)>.0f;
                    float at=inner+j*run*.781f;
                    if(splay)Place(j>0?"rambler2":"rambler3",V(at,h+.221f,z+.213f),Basis.FromScale(V(1.727f,h*.883f,.985f)),cape);
                    for(int n=0;n<3;n++)Place(Botany.Wayside[n],V(at+.516f*(n-1),.072f,z+.257f),
                        RY(n*1.751f)*Basis.FromScale(V(.386f,.235f,.315f)),0xedf1d8);
                }
                lot["slab"].Box(V(middle,h*.93f+.178f,z),V(run+.027f,.086f,.411f),0xb9ab97,default,.891f);
                Spray((int)run,V(middle,.067f,z-.72f),r.Range(.596f,1.226f));
            }else if(!hedge){
                var wood=lot["oak"];
                uint paint=r.Coin()?0xb1b5a2u:0x9b896du;
                for(int l=0;l<=1;l++)wood.Box(V(middle,.38f+l*.489f,z-.135f),V(run,.113f,.095f),paint,default,1.15f);
                int n=(int)(run/.174f);
                for(int l=0;l<n;l++){
                    float y=1.19f+Sin(l*.396f)*.117f;
                    var a=V(inner+j*(l+.5f)*run/n,y*.5f,z-.054f);
                    wood.Box(a,V(.136f,y,.074f),Tint(paint,r.Range(.86f,1.074f)),default,.88f);
                    trim["oak"].Rod(a+Y*y*.5f,a+Y*(y*.5f+.133f),.084f,paint,4,true,.005f);
                }
            }
            if(hedge){
                float lip=stone?.793f:.146f;
                float high=r.Range(1.07f,1.59f)+(stone?.563f:0);
                Taxus(p,pose*V(inner,.027f,z-lip),pose*V(outer,.027f,z-lip),high,1.11f,(int)(s*71+j));
            }
            foreach(float x in new[]{inner,outer}){
                uint col=stone?0xfbedd4u:0xe5d2bdu;
                lot[stone?(plan.Lodge?"stones":"keuper"):"kiln"].Box(V(x,.583f,z),V(.429f,1.807f,.449f),col,default,stone?(plan.Lodge?1.325f:2.71f):2.464f);
                lot["form"].Box(V(x,1.452f,z),V(.521f,.168f,.541f),0xb1a488,default,1.6f);
                lot["slab"].Rod(V(x,1.525f,z),V(x,1.681f,z),.354f,0xa5a093,4,true,.157f);
            }
            if(j==1){
                Place("post",V(inner,1.022f,z+.29f));
                if(!plan.Lodge&&stone&&id%2==1){
                    for(int l=1;l<3;l++)Place("post",V(inner+l*.477f,.861f,z+.23f),default,l==1?0xccb59du:0xafb2b0u);
                }
            }
            if(r.Coin(.468f))Spray(10,V(middle,0,z+.31f),.539f);
            if(j==-1&&r.Coin(.314f))Place("roadster",V(middle,.062f,z+.415f),RZ(.054f)*RX(-.163f));
        }
        if(fenced){
            bool metalGate=r.Coin(.374f);
            var gate=lot[metalGate?"iron":"oak"];
            uint color=metalGate?0x403f35u:0xb78b5cu;
            for(int j=-6;j<=6;j++){
                float y=1.19f+(1-j*j*.0277f)*.208f;
                Vector3 center=V(door+.132f*j,.105f+(y-.11f)*.5f,z);
                gate.Box(center,V(metalGate?.032f:.115f,y-.109f,.061f),color,default,.57f);
                if(metalGate)trim["iron"].Rod(V(center.X,y,z),V(center.X,y+.143f,z),.052f,color,5,true,.004f);
            }
            for(int j=0;j<2;j++)gate.Box(V(door,.269f+j*.717f,z+.047f),V(1.781f,metalGate?.052f:.119f,.058f),color,default,1.58f);
        }
        if(width-plan.Breadth>6.131f&&id is not (13 or 16)){
            int k=r.Sign();
            float ox=(hw+(width*.5f-hw)*.484f)*k;
            var tree=pose*V(ox,0,r.Range(-2.741f,z-.612f));
            float height=r.Range(7.5f,14.781f);
            Specimen(roofs,r.Coin()?5:4,tree,height,height*.657f,r.Next()*Tau,0xebe4c2);
        }
        for(int a=0;a<(fenced?25:0);a++){
            float x=r.Range(-.5f,.5f)*width;
            if(Abs(x-door)<1.07f)continue;
            float dz=r.Range(.367f,z);
            var span=r.Range(.33f,.863f);
            Place(Botany.Grass[r.Pick(5)],V(x,-.03f,dz),RY(r.Next()*PI)*Basis.FromScale(V(span,.49f*span,span)),0xd7d5b9);
        }
        if(!plan.Lodge){
            lot["contact_foot"].Rect(V(0,.098f,-2.36f),X*(hw*3.79f),Z*12.23f,White,Y);
            if(fenced)lot["contact_foot"].Rect(V(0,.086f,z),X*(width*1.51f),Z*2.83f,White,Y);
        }
        p.Built.Add(lot,pose);p.Close.Add(trim,pose);
        if(id==27)Backhof(p,s,side,pose,plan);
    }
}
