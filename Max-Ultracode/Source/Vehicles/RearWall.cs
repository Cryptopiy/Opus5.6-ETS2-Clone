using Godot;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class VehicleArt
{
    internal static void Rivet(Model m,Vector3 p,Vector3 n,float r,uint tint=0x8e8d85)
    {
        m["tow_iron"].Rod(p-n*(r*.14f),p+n*(r*.24f),1.27f*r,Tint(tint,.742f),9);
        m["alloy"].Rod(p+n*(r*.22f),p+n*(r*.78f),r,tint,6);
    }
    static void RearWall(Model m,TruckSpec t,Tractor type)
    {
        bool a=type==Tractor.Veldra,b=type==Tractor.Rovant;
        var body=m["coach"];var iron=m["tow_iron"];var rib=m["enclosure"];
        var seal=m["rubber"];var pipe=m["alloy"];var black=m["black"];
        float ceiling=t.Height-.338f;
        float z=1.073f;
        // Core stamping, with rolled edges facing the trailer.
        Vector3 p=V(0,0,z);
        var die=new Die(p,X,Y,Z);
        var rect=Die.Rectangle(-1.026f,1.215f,1.026f,ceiling);
        die.Roll(body,rect,White,[(0,-.071f,.098f),(.003f,-.024f,.103f),(.024f,0,.097f),
            (.038f,.005f,.09f),(.053f,.005f,.085f),(.063f,0,.084f)]);
        die.Fill(body,rect,.063f,0,.079f,White);
        int folds=a?4:b?3:5;
        float y0=2.042f;
        for(int j=0;j<folds;j++){
            float y=Lerp(y0,ceiling-.108f,j/(float)folds);
            float h=(ceiling-y0-.108f)/folds-.046f;
            float w=b&&j==0?.576f:.623f;
            var edge=Die.Rectangle(-w,y,w,y+h);
            die.Roll(body,edge,White,[(0,.0f,.066f),(.015f,.003f,.058f),(.029f,.019f,.047f),
                (.041f,.022f,.041f),(.053f,.021f,.034f),(.069f,.011f,.027f)]);
            die.Fill(body,edge,.069f,.011f,.027f,White);
        }
        for(int i=-1;i<=1;i+=2){
            var n=X*i;
            var a0=V(i*.668f,1.419f,z+.015f);
            seal.Rod(a0,a0+Y*(ceiling-1.534f),.018f,0x1d1b19,11);
            var lug=a0-Y*.244f;
            iron.Round(lug,V(.162f,.344f,.114f),.023f,0x373a3a,3);
            iron.Round(lug+Z*.069f,V(.105f,.239f,.043f),.02f,Iron,3);
            for(int j=-1;j<=1;j+=2)Rivet(m,lug+Z*.091f+Y*.078f*j,Z,.0144f);
            for(int j=0;j<9;j++)Rivet(m,a0+V(.058f*i,.232f*j,.013f),Z,.009f,0x696b69);
        }
        var press=Die.Rectangle(-.605f,1.456f,.605f,1.994f);
        die.Roll(body,press,White,[(0,0,.109f),(.019f,.003f,.103f),(.048f,.031f,.084f),
            (.069f,.033f,.082f),(.087f,.011f,.054f),(.089f,0,.052f)]);
        // Intake on the passenger side leads to a rubber elbow, flexible cuff and hose.
        var filter=V(.853f,ceiling-.161f,1.203f);
        float len=filter.Y-1.651f;
        rib.Round(filter-Y*len*.5f,V(.267f,len,.231f),.064f,0x2b2c2d,4);
        rib.Round(filter-Y*.467f,V(.296f,.884f,.266f),.078f,0x333333,4);
        var grill=filter+V(0,-.483f,.129f);
        black.Round(grill,V(.229f,.735f,.039f),.018f,0x111314,3);
        for(int j=-6;j<=6;j++)
            rib.Round(grill+V(0,.052f*j,.021f),V(.218f,.021f,.044f),.008f,0x353639,2,RX(.34f));
        Vector3 bend=V(.853f,1.722f,1.203f);
        var tube=new Vector3[11];
        for(int j=0;j<=8;j++){
            float a1=j*PI/16;
            tube[j]=bend+V(.206f*(Cos(a1)-1),-.206f*Sin(a1),0);
        }
        tube[9]=tube[8]-X*.092f;
        tube[10]=tube[9]+V(-.054f,-.212f,-.27f);
        rib.Tube(tube,.091f,0x272929,17);
        for(int j=0;j<=8;j+=2){
            var axis=V(-Sin(j*PI/16),-Cos(j*PI/16),0);
            seal.Torus(tube[j],axis,.094f,.008f,0x262727,18,6);
        }
        pipe.Rod(bend-Y*.043f,bend-Y*.022f,.101f,0x8b8880,20);
        for(int i=0;i<2;i++){
            var bar=filter-Y*(.288f+.393f*i);
            iron.Beam(bar-Z*.105f,bar+X*.202f-Z*.127f,.052f,.05f,0x494947);
        }
        // Foil wrap over an insulated vertical silencer, rolled retaining bands.
        var start=V(-.86f,1.316f,1.179f);
        float height=ceiling-1.538f;
        iron.Rod(start-Y*.221f,start+Y*(height+.105f),.067f,0x5b5751,17);
        const int steps=18,segments=56;
        for(int y=0;y<=segments;y++){
            float v=height*y/segments;
            for(int j=0;j<steps;j++){
                float angle=Tau*j/steps;
                var dir=V(Cos(angle),0,Sin(angle));
                float fold=Sin(angle*3+12*v)*Cos(8*angle+58*v)+.37f*Sin(11*angle+21*v);
                var site=start+dir*(.108f+.0053f*fold)+Y*v;
                var normal=(dir+Y*(.089f*fold)).Normalized();
                int q=iron.Vert(site,normal,new(angle,v),Tint(0x747472,.956f+.112f*fold));
                if(y>0&&j>0)iron.Grid(q-steps-1,q-1,q,q-steps);
            }
            if(y>0){
                int q=iron.Count-1;
                iron.Grid(q-steps,q,q-steps+1,q-2*steps+1);
            }
        }
        for(int j=0;j<=4;j++){
            float v=height*j/4;
            var bar=start+Y*v;
            uint steel=j==0||j==4?0x60615fu:0x9d9b91u;
            pipe.Rod(bar-Y*.021f,bar+Y*.021f,.116f,steel,20,j==0||j==4);
            iron.Round(bar+V(.114f,0,.049f),V(.196f,.054f,.065f),.016f,0x666762,2);
            Rivet(m,bar+V(.11f,0,.084f),Z,.011f);Rivet(m,bar+V(.182f,0,.084f),Z,.011f);
        }
        // Rear work lamp centered above the duct.
        var light=V(0,ceiling-.038f,z+.059f);
        iron.Round(light,V(.226f,.117f,.12f),.034f,0x202223,4);
        pipe.Round(light+Z*.051f,V(.196f,.084f,.037f),.016f,0xb0a899,3);
        for(int j=-3;j<=3;j++)m["inox"].Rod(light+V(j*.024f,-.037f,.069f),light+V(j*.024f,.036f,.069f),.006f,0xb4b2a7,8);
        Cocks(m,false,Body.Curtain);
    }
}
