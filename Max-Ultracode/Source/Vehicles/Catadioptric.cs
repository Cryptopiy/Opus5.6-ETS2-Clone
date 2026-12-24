using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class VehicleArt
{
    // Patterns 0-5 are the outer prismatic border, stop light, direction signal,
    // reverse, side marker and passive triangle respectively.
    static void LensPlate(Model m,Vector3 c,Vector3 u,Vector3 v,Vector3 n,int kind,int side,float width,float height,float r,uint tint)
    {
        var glass=m["prism"];
        var seal=m["enclosure"];
        var shiny=m["inox"];
        var die=new Die(c,u,v,n);
        var bounds=kind==5?new Vector2[]{new(-.5f*width,-height*.5f),new(.5f*width,-height*.5f),new(0,.5f*height)}
            :Die.Rectangle(-width*.5f,-height*.5f,width*.5f,height*.5f);
        uint edge=Tint(tint,.727f);
        float bevel=kind==0?.0061f:kind==5?.004f:.0025f;
        die.Roll(seal,bounds,kind==0||kind==5?0x202021u:0x47191au,[(-bevel*1.52f,-.009f,r+bevel),
            (-bevel*1.34f,-.003f,r+bevel),(-bevel,-.001f,r+bevel)],5);
        die.Roll(shiny,bounds,edge,[(-bevel,-.001f,r+bevel),(-bevel*.51f,.001f,r+bevel*.45f),(0,0,r)],5);
        var outline=die.Loop(bounds,0,0,r,7);
        int start=glass.Vert(c+n*.0023f,n,new(.5f,.5f),tint,new(kind,side));
        for(int i=0;i<outline.Length;i++){
            Vector3 p=outline[i];
            Vector3 d=p-c;
            var norm=(n+d.Normalized()*.069f).Normalized();
            glass.Vert(p,norm,new(.5f+d.Dot(u)/width,.5f+d.Dot(v)/height),tint,new(kind,side));
        }
        bool flip=u.Cross(v).Dot(n)<0;
        for(int j=0;j<outline.Length;j++){
            int next=start+1+(j+1)%outline.Length,now=start+j+1;
            glass.Tri(start,flip?next:now,flip?now:next);
        }
    }
    static void LensScrew(Model m,Vector3 p,Vector3 n,Vector3 u,Vector3 v,float r)
    {
        m["enclosure"].Rod(p-n*.004f,p+n*.001f,r*1.35f,0x231f1e,14);
        var trim=m["alloy"];
        trim.Lathe(p,n,[(.0f,r),(.002f,r),(.0038f,r*.69f),(.0038f,.0001f)],0xa7a49f,13);
        foreach(var d in new[]{u,v})m["black"].Beam(p+n*.004f-d*r*.567f,p+n*.004f+d*r*.567f,r*.226f,r*.065f,0x363434,n);
    }
    public static void TailLamp(Model m,Vector3 c,int side,float width=.54f)
    {
        var body=m["enclosure"];var pad=m["rubber"];
        float h=width>.59f?.186f:.168f;
        body.Round(c-Z*.007f,V(width,h,.096f),.027f,0x252326,4);
        pad.Round(c+Z*.022f,V(width-.007f,h-.008f,.045f),.018f,0x191819,4);
        Vector3 u=X*side;
        LensPlate(m,c+Z*.049f,u,Y,Z,0,side,width-.034f,h-.029f,.017f,0x991316);
        var center=c+Z*.057f;
        LensPlate(m,center+u*(width*.203f),u,Y,Z,1,side,width*.43f,h*.571f,.011f,0xb50f13);
        LensPlate(m,center-u*(width*.135f),u,Y,Z,2,side,width*.224f,h*.571f,.011f,0xe06f0d);
        LensPlate(m,center-u*(width*.342f),u,Y,Z,3,side,width*.16f,h*.571f,.011f,0xbfb8ad);
        for(int i=-1;i<=1;i+=2){
            for(int j=-1;j<=1;j+=2){
                var corner=c+V(i*(width*.5f-.034f),j*(h*.5f-.032f),.052f);
                LensScrew(m,corner,Z,X,Y,.0088f);
            }
        }
    }
    public static void WarningTriangle(Model m,Vector3 c)
    {
        uint red=0x9e1116;
        LensPlate(m,c,X,Y,Z,5,0,.261f,.227f,.019f,red);
        for(int i=-1;i<=1;i+=2)LensScrew(m,c+V(.095f*i,-.091f,.004f),Z,X,Y,.008f);
        LensScrew(m,c+V(0,.073f,.004f),Z,X,Y,.008f);
    }
    public static void Marker(Model m,Vector3 c,int i,bool vertical=false)
    {
        var u=vertical?Y:Z;
        var v=vertical?Z:Y;
        var n=i*X;
        m["enclosure"].Round(c,V(.024f,vertical?.125f:.071f,vertical?.071f:.151f),.009f,0x232326,3);
        LensPlate(m,c+n*.014f,u,v,n,4,i,vertical?.11f:.135f,.054f,.0095f,0xe7811b);
        LensScrew(m,c+n*.018f,n,u,v,.005f);
        Glare.Sprite(m["glare"],c+n*.024f,n,.314f,0xff8f1b,-17);
    }
}
