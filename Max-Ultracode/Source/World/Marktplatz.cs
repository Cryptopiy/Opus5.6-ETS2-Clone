using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
namespace Kammweg;
public sealed partial class Streaming
{
    void Markt(Piece p,float station,float width,int id)
    {
        bool baker=id==18;
        var q=route.Sample(station);
        var plan=Town.Plans[id];
        float offset=baker?5.462f:6.774f;
        var basis=Frame(-Flat(q.R).Normalized(),Y);
        var home=q.P(-q.Half-offset,.089f);
        var pose=new Transform3D(basis,home);
        Lanterns(p,station,id,pose,0);
        var local=new Model();
        var parcel=p.Group;
        var r=new Dice((int)(station*75));
        void Set(string key,Vector3 c,Basis b=default,uint color=White)=>parcel.Place(key,pose*c,b==default?basis:basis*b,color);
        void Ivy(int type,float x,float y,float height,float w,float z=.076f){
            Set("rambler"+type,V(x,y,z),Basis.FromScale(V(w,height,.936f)),0xfff8ec);
        }
        void Flowers(Vector3 pt,float scale,string flower,float h=1){
            Set(flower,pt,RY(r.Next()*PI)*Basis.FromScale(V(scale,scale*h,scale)));
        }
        void Earthenware(float x,float z,float y,float size,string flower,int pieces=4){
            Set("pot",V(x,y,z),Basis.FromScale(Vector3.One*size));
            local["contact_foot"].Rect(V(x,y+.008f,z),X*.923f*size,Z*.912f*size,White,Y);
            for(int j=0;j<pieces;j++){
                var rel=Heading(j*2.39f)*size*(j==0?0:.118f);
                Flowers(V(x,y+size*.313f,z)+rel,size*r.Range(.38f,.535f),flower,j==0?1.417f:1.04f);
            }
        }
        void Sill(float x,float y,int k,string name){
            Set("planter",V(x,y,.213f));
            for(int i=0;i<k;i++)Flowers(V(x+(i-(k-1)*.5f)*.999f/k,y+.056f,.246f),r.Range(.37f,.551f),name);
        }
        Set("cottage"+id,default);Set("woodwork"+id,default);
        Set("chimneys",Town.Chimney(plan,1)+X*.181f);
        Flagstones(p,station,-1,0,plan.Breadth+1.567f,offset,pose,false);
        var hw=plan.Breadth*.5f;
        var deck=.093f;
        var stone=p.Built["rubble"];
        var ledge=p.Built["slab"];
        for(int k=-1;k<=1;k+=2){
            float outer=k*(width*.5f-.144f);
            float inner=k*(hw+.844f);
            float z=offset-2.37f;
            float span=Abs(outer-inner);
            var centre=pose*V((outer+inner)*.5f,.316f,z);
            stone.Box(centre,V(span,.953f,.416f),0xebe1cf,basis,2.77f);
            ledge.Box(centre+Y*.494f,V(span+.064f,.074f,.465f),0xc4b9aa,basis,1.53f);
            int n=(int)(span*2.83f);
            for(int j=0;j<n;j++){
                float x=Lerp(inner,outer,(j+.516f)/n);
                Flowers(V(x,.379f,z-.421f),r.Range(.83f,1.172f),k==-1?"rose":"lavender");
                Flowers(V(x,.054f,z+.244f),r.Range(.193f,.356f),"daisy");
            }
            if(k==-1||!baker){
                var pos=pose*V(outer-k*1.391f,-.062f,baker?.395f:-1.6f);
                Specimen(parcel,k<0?5:4,pos,k<0?13.991f:11.423f,k<0?9.03f:8.231f,r.Next()*PI,0xe6e1ca);
            }
            Set("hedges",V((outer+inner)*.5f,-.026f,z-.989f),Basis.FromScale(V(span,.973f,1.11f)),0xc3c1a6);
            Ivy(k<0?1:0,k*(hw-.352f),.067f,baker?2.45f:4.71f,1.498f,.074f);
            Set("rambler0",V(k*(hw+.083f),.131f,-.743f),RY(k*PI*.5f)*Basis.FromScale(V(2.414f,4.27f,1.21f)));
        }
        float step=plan.Breadth/plan.Bays;
        for(int i=0;i<plan.Bays;i++){
            float x=step*(i-(plan.Bays-1)*.5f);
            if(!baker||i==0||i==3)Sill(x,3.825f,5,i%2==0?"geranium":"rose");
        }
        local["contact_foot"].Rect(V(0,deck+.022f,.47f),X*plan.Breadth*1.72f,Z*5.718f,White,Y);
        local["contact_foot"].Rect(V(0,deck+.023f,1.04f),X*4.4f,Z*1.683f,White,Y);
        if(baker){
            for(int k=-1;k<=1;k+=2){
                Set("baguettes",V(k*1.417f,deck,.714f),RY(r.Range(-.161f,.44f)));
                local["contact_foot"].Rect(V(k*1.417f,deck+.016f,.714f),X*1.12f,Z*1.117f,White,Y);
                Earthenware(k*4.538f,.781f,deck,k<0?1.596f:1.182f,k<0?"rose":"geranium");
                Earthenware(k*3.953f,.52f,deck,.834f,k>0?"daisy":"lavender");
                Earthenware(k*3.466f,.047f,.874f,.592f,"geranium",2);
                Ivy(k<0?2:3,k*5.018f,5.977f,r.Range(.81f,2.115f),2.139f);
            }
            Earthenware(-2.024f,.883f,deck,.914f,"lavender");
            Earthenware(4.095f,1.347f,deck,1.013f,"rose");
            Sill(2.435f,.836f,5,"geranium");
            Set("roadster",V(5.551f,deck,.916f),RY(.38f)*RX(-.097f));
            Town.Chalkboard(local,new(RY(-.414f),V(2.019f,deck,1.819f)),0);
        }else{
            for(int k=-1;k<=1;k+=2){
                Earthenware(k*1.373f,.369f,deck,1.16f,"boxwood",2);
                Earthenware(k*1.751f,.732f,deck,.87f,"geranium");
                Sill(5.908f*k,.964f,4,k==1?"rose":"geranium");
                Ivy(k<0?0:1,k*4.373f,0,3.493f,1.193f);
                Ivy(k<0?2:3,k*4.231f,3.326f,1.582f,2.171f,.123f);
                for(int l=0;l<2;l++){
                    var table=V(k*(3.366f+l*2.768f),deck,1.669f+l*.235f);
                    Set("bistro",table,RY(r.Range(-.062f,.073f)));
                    local["contact_foot"].Rect(table+Y*.018f,X*2.132f,Z*1.928f,White,Y);
                    Earthenware(table.X-.158f,table.Z-.023f,table.Y+.77f,.31f,"lavender",2);
                    for(int j=-1;j<=1;j+=2){
                        var chair=table+V(j*.742f,-.014f,r.Range(-.17f,.27f));
                        var angle=-j*(PI*.5f+r.Range(-.451f,.145f));
                        Set("bentwood",chair,RY(angle));
                        local["contact_foot"].Rect(chair+Y*.027f,X*1.52f,Z*1.312f,White,Y);
                    }
                }
            }
            Town.Chalkboard(local,new(RY(-.957f),V(-1.596f,deck,2.83f)),1);
        }
        p.Close.Add(local,pose);
    }
}
