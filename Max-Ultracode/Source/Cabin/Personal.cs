using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Cabin
{
    void Accessories(Model m)
    {
        float y=luxury?-.244f:classic?-.272f:-.256f;
        Vector3 p=V(.802f,y,-1.025f);
        var mat=m["keycap"];var ledge=m["nappa"];var metal=m["cabmetal"];
        ledge.Round(p-Y*.095f-Z*.025f+X*.016f,V(.993f,.18f,.261f),.041f,vinyl,8);
        var b=RX(-PI*.5f);
        Border(ledge,p,1.015f,.304f,.052f,vinyl,[(0,-.055f),(.002f,-.017f),(.006f,-.004f),(.011f,.0033f),
            (.015f,.005f),(.024f,.0055f),(.029f,.003f),(.036f,-.0056f),(.041f,-.0079f)],b);
        var edge=V(-.436f,-.00015f,.145f);
        if(luxury){
            Border(metal,p,1.011f,.299f,.048f,accent,[(0,-.03f),(.0006f,-.024f),(.0024f,-.022f),(.004f,-.021f)],b);
            for(int j=0;j<2;j++)Thread(m,p+edge-Y*j*.005f,p+edge-Y*j*.005f+X*.869f,seam,.005f);
        }
        m[luxury?"antique":"wrapped"].Round(p-Y*.0067f,V(.964f,.0123f,.274f),.006f,luxury?0x996547u:0x1e2022u,4);
        if(luxury){
            Vacuum(m,p+V(-.356f,.0002f,-.011f),false);
            Billfold(m,p+V(-.175f,.0002f,.013f));
            Folded(m,p+V(.066f,.0006f,-.0008f));
            Aviator(m,p+V(.337f,.0009f,.049f));
        }else if(classic){
            Transceiver(m,p+V(-.243f,.0007f,-.025f));
            Vacuum(m,p+V(.192f,0,.012f),true);
            Receipts(m,p+V(.344f,.0008f,-.008f));
        }else{
            Cradle(m,p+V(-.337f,.0001f,-.031f));
            Cappuccino(m,p+V(-.108f,.0002f,.01f));
            WaybillClip(m,p+V(.131f,.0004f,0));
            Aviator(m,p+V(.38f,.0009f,.039f));
        }
    }

    void Holder(Model m,Vector3 p,float r)
    {
        var c=m["keycap"];
        c.Lathe(p,Y,[(-.007f,r+.021f),(.0005f,r+.02f),(.0026f,r+.016f),(.0045f,r+.012f),(.013f,r+.0075f),(.015f,r+.0055f),
            (.015f,r+.002f),(.012f,r+.0007f),(-.003f,r+.0003f)],0x151619,54);
        c.Disk(p,Y,r+.001f,0x0b0c0d,40);
        m["cabmetal"].Torus(p+Y*.006f,Y,r+.0113f,.00142f,luxury?accent:0x606266u,44,7);
    }

    void Vacuum(Model m,Vector3 p,bool steel)
    {
        var skin=m[steel?"machined":"cabmetal"];var metal=m["cabmetal"];
        var seal=m["keycap"];
        float h=steel?.14f:.159f;
        const float r=.0365f;
        Holder(m,p,r+.001f);
        skin.Lathe(p,Y,[(0,.033f),(.004f,r),(.063f,r),(h-.022f,r-.0005f),(h-.014f,r-.001f),
            (h-.004f,.032f),(h-.002f,.031f),(h,.031f)],steel?0xaaa19au:0x651e19u,64);
        seal.Rod(p+Y*(h-.003f),p+Y*(h+.006f),.031f,0x161310,48);
        metal.Lathe(p,Y,[(h+.001f,.032f),(h+.002f,.033f),(h+.005f,.033f),(h+.024f,.0325f),(h+.028f,.031f),
            (h+.029f,.029f),(h+.0294f,.02f),(h+.029f,.0f)],steel?0xc1bcb2u:0xc3b7a3u,61);
        for(int i=0;i<48;i++){
            float a=Tau*i/48;
            var at=p+RY(a)*V(.0323f,h+.015f,0);
            metal.Rod(at-Y*.0083f,at+Y*.0076f,.00083f,steel?0xa9a29cu:accent,4);
        }
        metal.Torus(p+Y*(h-.0066f),Y,.0337f,.00099f,0xcac1b2,49,7);
        metal.Torus(p+Y*(h+.0293f),Y,.025f,.0008f,0x9f9588,49,6);
        if(!steel)for(int j=0;j<3;j++)
            metal.Torus(p+Y*(.022f+.0022f*j),Y,.0365f,.00049f,0xcca57b,51,6);
    }

    void Cappuccino(Model m,Vector3 p)
    {
        var lid=m["keycap"];var paper=m["suit"];
        Holder(m,p,.034f);
        paper.Lathe(p,Y,[(.001f,.029f),(.004f,.0308f),(.023f,.033f),(.117f,.045f),(.121f,.0455f),(.122f,.045f)],0xe7d9bb,58);
        paper.Torus(p+Y*.0063f,Y,.0312f,.00102f,0xc3b89e,48,7);
        paper.Torus(p+Y*.119f,Y,.0458f,.0012f,0xe8dec7,48,7);
        const int steps=216;
        var card=m["documents"];
        // The printed paper follows the corrugation of the insulating band.
        for(int j=0;j<=steps;j++){
            float u=(float)j/steps;
            float a=(u-.357f)*Tau;
            var outDir=V(Sin(a),0,Cos(a));
            var n=(outDir-Y*.127f+V(Cos(a),0,-Sin(a))*(j%3==0?.33f:j%3==1?-.33f:0)).Normalized();
            float bias=j%3==1?.00112f:0;
            var b=p+outDir*(.0351f+bias)+Y*.026f;
            var t=p+outDir*(.0439f+bias)+Y*.0955f;
            int k=card.Vert(b,n,new(.009f+.481f*u,.984f),j%3==1?0xfef1deu:0xeacdac);
            card.Vert(t,n,new(.009f+.481f*u,.713f),j%3==1?0xfef1deu:0xeacdac);
            if(j>0)card.SmartGrid(k-2,k,k+1,k-1);
        }
        paper.Torus(p+Y*.026f,Y,.0354f,.00092f,0x97633b,54,6);
        paper.Torus(p+Y*.0955f,Y,.0439f,.00092f,0xae764b,54,6);
        lid.Lathe(p,Y,[(.1158f,.0467f),(.1165f,.0479f),(.118f,.0486f),(.122f,.0484f),
            (.124f,.0476f),(.125f,.0448f),(.127f,.043f),(.133f,.041f),(.134f,.04f),(.134f,.035f),
            (.132f,.033f),(.129f,.031f),(.128f,.029f),(.128f,0)],0x1d1b1b,72);
        lid.Torus(p+Y*.12f,Y,.0486f,.0011f,0x292828,59,6);
        lid.Torus(p+Y*.1283f,Y,.024f,.0015f,0x171719,57,6);
        var tab=p+V(-.022f,.1338f,.029f);
        lid.Round(tab,V(.022f,.0039f,.0095f),.0019f,0x181616,3,RY(-.631f));
        lid.Round(tab+Y*.0019f,V(.014f,.001f,.0039f),.00046f,0x050505,2,RY(-.631f));
        lid.Disk(p+V(.009f,.129f,-.014f),Y,.00195f,0x090909,16);
    }
}
