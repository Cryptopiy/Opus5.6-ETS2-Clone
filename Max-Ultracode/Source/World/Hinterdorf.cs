using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;

public sealed partial class Streaming
{
    // Distance from the bent rear lane to the threshold. A negative distance
    // faces the countryside, on the strip between the two streets.
    readonly record struct Closehold(int Station,float Pad,int Kind,int Garden=0,float Cant=0);
    static readonly Closehold[] Granges=[
        new(24878,13,31,2,.07f),new(24898,14,20,1),new(24914,13,32),
        new(24939,-9,21),new(24956,-12,30,2),new(24976,-9,23,1,.057f),
        new(24952,9,32,1),new(24984,12,22,2),new(25004,14,31),new(25024,13,3,1),
        new(25053,-10,1,1,-.116f),new(25082,11,30),new(25103,12,20,2,.085f),
        new(25148,-9,32,2),new(25164,-9,23,1),new(25181,-8,22),
        new(25157,15,31),new(25178,12,20,1),new(25207,9,21),new(25223,8,30,2),
        new(25225,-11,32),new(25239,-11,1,1),new(25258,-8,20,2),new(25277,-9,30),
        new(25251,7,23,1),new(25269,9,22),new(25295,13,31,2,-.188f),
        new(25324,-12,30),new(25345,-13,3,1,.138f),new(25363,-11,21,2),
        new(25361,13,30,2),new(25378,8,20,1),new(25412,12,23),
        new(25431,-10,22,1),new(25448,-9,32),new(25464,8,20),
        new(25494,11,31,2),new(25515,10,23,1),new(25536,10,32),
        new(25547,-10,20,2),new(25564,-12,32),new(25582,-11,22,1),
        new(25596,13,30,1),new(25621,8,23),new(25659,14,31),new(25678,14,20,2),new(25709,9,30,1),
        new(26595,14,31),new(26619,11,22),new(26638,8,20,1),new(26652,-11,30,2),
        new(26697,-10,21,1),new(26711,-9,32),new(26744,8,23,2),new(26761,10,30),
        new(26787,-8,3,2),new(26804,-8,20,1),new(26811,9,22),new(26829,11,31),
        new(26857,14,23,2),new(26884,-11,32,2),new(26900,-9,1,1),new(26917,8,30)
    ];
    Vector3 CourtilGround(Piece p,float s,float signed)
    {
        if(p.Contains(s)){
            var q=route.Sample(s);
            return Plot(p,s,Abs(signed)-q.Half,signed<0?-1:1).Position;
        }
        return Land.Sample(s,signed).Position;
    }
    Vector3 OnSlope(Piece p,Vector3 position,float guess)
    {
        float s=route.Project(position,guess);
        var q=route.Sample(s);
        float lateral=(position-q.O).Dot(q.R);
        var ground=CourtilGround(p,s,lateral);
        return new(position.X,ground.Y,position.Z);
    }

    void SideStreets(Piece p)
    {
        if(p.First<24800||p.First>=27000||p.First>=25800&&p.First<26400)return;
        foreach(var lot in Granges){
            if(!p.Contains(lot.Station))continue;
            Outbuilding(p,lot);
        }
        HedgeOrchards(p);
    }
    void Outbuilding(Piece p,Closehold lot)
    {
        var s=lot.Station;
        var id=lot.Kind;
        float pad=Abs(lot.Pad);
        int side=s>=26000?1:-1;
        int dir=lot.Pad<0?-1:1;
        float offset=side*(Linden.Lane(s,side)+lot.Pad);
        Vector3 At(float t)=>CourtilGround(p,t,side*Linden.Lane(t,side));
        var origin=CourtilGround(p,s,offset);
        var flow=Flat(At(s+6)-At(s-6)).Normalized();
        var crossAxis=flow.Cross(Y);
        var r=new Dice(s*64451+id*9649);
        var turn=lot.Cant+r.Range(-.108f,.117f);
        var axis=Frame(crossAxis*(side*dir),Y)*RY(turn);
        bool barn=id>=30;
        float w=barn?Town.BarnSize[id-30].X:Town.Plans[id].Breadth;
        float half=w*.5f;
        float d=barn?Town.BarnSize[id-30].Y:Town.Plans[id].Length;
        var front=origin;
        Vector3 Point(float x,float z)=>origin+axis.X*x+axis.Z*z;
        Vector3 Soil(float x,float z)=>OnSlope(p,Point(x,z),s);
        // Keep both a proud sill and a foundation where a parcel climbs away from the lane.
        var left=Soil(-half+.61f,0);var right=Soil(half-.61f,0);
        float footing=Max(front.Y,Max(left.Y,right.Y))-.047f;
        front.Y=footing;
        uint tint=Blend(0xe4cfb3,0xfffcf8,r.Next());
        var group=p.Group;
        void Set(string key,float x,float z,float yaw=0,float k=1,uint hue=White,float rise=-.03f){
            var rot=axis*RY(yaw)*Basis.FromScale(Vector3.One*k);
            group.Place(key,Soil(x,z)+Y*rise,rot,hue);
        }
        var groundShade=p.Near["contact_foot"];
        if(barn){
            group.Place("loftStable"+(id-30),front,axis,tint);
            group.Place("loftDetails"+(id-30),front,axis);
            if(id!=32&&r.Coin(.72f))Set("timber",id==31?2.611f:1.858f,.79f,.051f,id==31?1.05f:.857f,0xeee4cd);
            if(r.Coin(.59f))Set("roadster",-half+.618f,.718f,-.872f,1,White,.034f);
        }else{
            group.Place("cottage"+id,front,axis,tint);
            group.Place("woodwork"+id,front,axis);
            if(r.Coin(.49f))group.Place("chimneys",front+axis*Town.Chimney(Town.Plans[id],1));
            if(r.Coin(.46f))Set("bank",-half+1.48f,.962f,.084f);
            if(r.Coin(.47f))Set("timber",half+1.034f,-d*.577f,PI*.49f);
            for(int j=-1;j<=1;j+=2){
                float x=(half-.962f)*j;
                Set("pot",x,.511f,.35f,1.31f);
                Set(j>0?"daisy":"geranium",x,.511f,.01f,.978f,0xfef5ee,.312f);
                Set("rose",x,.511f,.737f,.821f,White,.396f);
            }
        }
        float length=d+.382f;
        float lift=Min(Soil(half,-d).Y,Soil(-half,-d).Y);
        if(footing-lift>.443f){
            float depth=footing-lift+.414f;
            p.Built["keuper"].Box(front-Y*(depth*.5f)-axis.Z*(d*.5f),
                V(w+.041f,depth,d+.057f),0xbaab91,axis,3.389f);
        }
        groundShade.Rect(Soil(0,-d*.47f)+Y*.29f,axis.X*(w*2.15f),axis.Z*(length*2.37f),White,Y);
        groundShade.Rect(front+axis.Z*.988f+Y*.099f,axis.X*(w*1.63f),axis.Z*5.973f,White,Y);
        for(int k=-1;k<=1;k+=2){
            float along=r.Range(-.57f,-.131f)*d;
            float awning=front.Y-Soil(k*half,along).Y;
            float floor=Max(.0f,awning);
            var tilt=axis*RY(k*PI*.5f);
            if(r.Coin(.62f)){
                float h=barn?r.Range(2.07f,3.98f):r.Range(2.02f,Town.Plans[id].Eave);
                group.Place("rambler"+r.Pick(2),Soil(k*(half+.111f),along),tilt*Basis.FromScale(V(2.093f,h+floor,.938f)));
            }
            if(r.Coin(.693f))Set("rose",k*(half+.276f),-.578f,.756f,r.Range(.982f,1.487f));
        }
        if(r.Coin(.872f)){
            int k=r.Sign();
            float h=barn?3.16f:Town.Plans[id].Eave*.865f;
            var at=front+axis*V((half-.461f)*k,-.073f,.108f);
            group.Place("rambler"+r.Pick(2),at,axis*Basis.FromScale(V(2.412f,h,1.16f)));
            if(r.Coin(.688f))group.Place("rambler"+(2+r.Pick(2)),at+Y*h,axis*Basis.FromScale(V(3.11f,h*.52f,1.2f)));
        }
        float doorX=barn?(id==31?-2.147f:id==32?-.87f:-1.913f):Town.Plans[id].Bays%2==0?half/Town.Plans[id].Bays:0;
        float wide=barn?2.08f:.98f;
        float shift=r.Range(-.64f,.69f);
        var entry=p.Built[barn?"gravel":"pavement"];
        int rows=(int)Ceiling(pad*1.57f);
        // The level pad ends in a strip that drapes itself over the actual road surface.
        for(int i=0;i<=rows;i++){
            float u=(float)i/rows;
            float z=Lerp(-.062f,pad-1.812f,u);
            float f=Lerp(half+.074f,wide,S(.797f,2.214f,z));
            for(int k=0;k<=6;k++){
                float x=doorX*S(.796f,2.216f,z)+(k/3f-1)*f+shift*S(.37f,.98f,u);
                var g=Soil(x,z);
                g.Y+=.048f-.066f*S(.804f,1,u);
                g.Y=Lerp(Max(footing+.047f,g.Y),g.Y,S(.0f,2.411f,z));
                var c=Blend(0x877761,0xc0ad87,S(.0f,4.27f,z));
                int ix=entry.Vert(g,Y,new(x*.684f,z*.684f),c);
                if(k*i>0)entry.SmartGrid(ix-8,ix-7,ix,ix-1);
                if(i==rows&&k>0){
                    var a=entry.Points[ix-1];
                    p.Built["slab"].Quad(a,g,g-Y*.258f,a-Y*.247f,0x8c7661,axis.Z,.64f,.269f);
                }
                if(i>0&&(k==0||k==6)){
                    Vector3 a=entry.Points[ix-7];
                    p.Built["slab"].Quad(g,a,a-Y*.411f,g-Y*.411f,0x95816c,axis.X*(k-3),1,.34f);
                }
            }
        }
        float edge=pad-3.371f;
        for(int k=-1;k<=1;k+=2){
            float inner=doorX+k*(wide+.537f)+shift,outer=k*(half+.98f);
            if(Abs(inner-outer)<1)continue;
            bool garden=lot.Garden!=0||r.Coin(.41f);
            if(garden){
                var a=Soil(inner,edge);
                var b=Soil(outer,edge);
                Border(p,a,b,axis.Z,r.Pick(3),ref r);
                int n=(int)(Abs(inner-outer)*1.944f);
                for(int j=0;j<n;j++){
                    var t=(j+.47f)/n;
                    float k0=r.Range(.54f,1.21f);
                    Set(j%3==0?"rose":(s%2==0?"daisy":"lavender"),Lerp(inner,outer,t),edge-.5f,.351f*j,k0);
                }
            }
            if(r.Coin(.737f)){
                float x=k*(half-.611f);
                float z=Max(1.871f,.61f*edge);
                Espalier(p,Soil(x,z),ref r,.889f);
            }
        }
        if(lot.Garden==1&&pad>8.34f)Set("drying"+r.Pick(3),.096f,.461f*edge+.213f,-.117f,.871f,0xeeeadd);
    }
}
