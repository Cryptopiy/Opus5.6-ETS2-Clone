using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;
using static Kammweg.VehicleArt;

namespace Kammweg;
public sealed partial class Rig
{
    static void Tubes(Model m,float end)
    {
        const float from=-.626f, x=1.086f;
        const uint alum=0xa3a398, zinc=0x8c8a83;
        var chrome=m["brushed"];var trim=m["alloy"];var iron=m["tow_iron"];
        var deck=m["deck"];var dark=m["enclosure"];
        for(int i=-1;i<=1;i+=2){
            float until=end-.234f;
            for(int j=0;j<2;j++){
                float h=1.436f+.234f*j;
                var c=V(i*x,h,0);
                float r=j==0?.095f:.102f;
                chrome.Lathe(c,Z,[(from-.038f,.001f),(from-.035f,r*.67f),(from-.03f,r*.903f),
                    (from-.019f,r*.985f),(from,r),(until-.075f,r),(until-.067f,r*.978f),
                    (until-.043f,r*.95f),(until-.028f,r*1.008f),(until-.017f,r*.997f),(until,.006f)],alum,34);
                trim.Torus(c+Z*from,Z,r,.006f,0x8e8d85,32,6);
                chrome.Torus(c+Z*(until-.087f),Z,r,.0065f,0x8c887f,29,6);
                Cap(m,c+Z*(until+.026f),Z,r+.007f,4);
                for(int k=0;k<4;k++){
                    var hoop=c+Z*Lerp(from+.391f,until-.45f,k/3f);
                    dark.Rod(hoop-Z*.033f,hoop+Z*.033f,r+.004f,0x252928,31,false);
                    trim.Rod(hoop-Z*.025f,hoop+Z*.025f,r+.008f,zinc,32,false);
                    foreach(int l in new[]{-1,1})
                        chrome.Torus(hoop+Z*(.025f*l),Z,r+.006f,.0038f,alum,28,5);
                    var outwards=i*X;
                    var shoe=hoop+outwards*(r+.017f);
                    iron.Round(shoe,V(.037f,.098f,.067f),.006f,0x7f7d73,2);
                    var lug=shoe+outwards*.01f;
                    trim.Round(lug,V(.057f,.014f,.056f),.004f,alum,2);
                    for(int t=-1;t<=1;t+=2)
                        Rivet(m,lug+X*i*.006f+Z*t*.017f+Y*.007f,Y,.01f,0x92908a);
                    Rivet(m,lug+outwards*.009f+Y*.032f,outwards,.008f,0x9a998e);
                    var foot=hoop-outwards*.113f;
                    deck.Round(foot,V(.034f,.233f,.078f),.01f,0x732422,2);
                    if(j==0){
                        trim.Round(hoop+Y*.116f,V(.234f,.02f,.051f),.005f,0x9c9b92,2);
                        deck.Round(hoop-Y*.126f,V(.282f,.039f,.112f),.007f,0x832c2b,2);
                        deck.Box(hoop-Y*.151f,V(.229f,.029f,.164f),0x74312d);
                        deck.Beam(foot+Y*.041f,foot-outwards*.174f-Y*.157f,.042f,.1f,0x792625,Z);
                        for(int t=-1;t<=1;t+=2)
                            Rivet(m,hoop+V(i*.106f,-.104f,.034f*t),Y,.012f,0x919189);
                    }
                }
            }
        }
    }

    static void Datum(Model m,Vector3 c,Vector3 u,Vector3 up,int plate,float w,float h,uint frame=0x4b4842)
    {
        var metal=m["brushed"];var n=u.Cross(up).Normalized();
        var basis=new Basis(u,up,n);
        metal.Round(c,V(w+.012f,h+.012f,.02f),.009f,frame,2,basis);
        Label(m,plate,c+n*.012f,u*w,up*h);
        for(int i=-1;i<=1;i+=2)
            for(int k=-1;k<=1;k+=2)
                Rivet(m,c+u*(i*(w*.5f-.023f))+up*(k*(h*.5f-.02f))+n*.0122f,n,.006f);
    }

    static void Placards(Model m,float end)
    {
        var skin=m["boards"];var zinc=m["brushed"];var seal=m["enclosure"];
        var steel=m["tow_iron"];var rib=m["deck"];
        // Contour the markings directly on the dished face.
        Vector3 Point(float angle,float r,float extra)=>TankFace(Horizontal*Cos(angle)*r,
            DrumHeight+Vertical*Sin(angle)*r,end,extra);
        const int strips=68,sections=4;
        for(int j=0;j<strips;j++){
            for(int q=0;q<sections;q++){
                float t0=Tau*(j+q/(float)sections)/strips;
                float t1=t0+Tau/(strips*sections);
                var a=Point(t0,.902f,.006f);var b=Point(t0,.949f,.006f);
                var c=Point(t1,.949f,.006f);var d=Point(t1,.902f,.006f);
                skin.Quad(a,b,c,d,j%2==0?0xab191au:0xc9cbc5u,Z);
                var e=Point(t0,.952f,.005f);var f=Point(t1,.952f,.005f);
                zinc.Quad(b,e,f,c,0x9b9b93,Z);
            }
        }
        // Each character on the speed discs follows the curve of the steel.
        const int split=16;
        var marking=m["waymarks"];
        for(int x=0;x<=split;x++)for(int y=0;y<=split;y++){
            float u=x/(float)split,v=y/(float)split;
            var p=TankFace(.381f+(u-.5f)*.516f,2.733f+(.5f-v)*.258f,end,.005f);
            int k=marking.Vert(p,Z,new Vector2(.5f+u*.5f,v*.25f),0xffffff);
            if(x*y>0)marking.SmartGrid(k-split-2,k-split-1,k,k-1);
        }
        for(int i=-1;i<=1;i+=2){
            // U-shaped saddle of the forward diamond placard.
            var side=i*X;var right=-Z*i;
            var center=V(i*1.19f,2.442f,.654f);
            var rail=V(i*1.146f,2.452f,.654f);
            for(int k=-1;k<=1;k+=2)
                steel.Round(rail+Z*(.328f*k),V(.087f,.053f,.037f),.008f,0x5d5c59,2);
            zinc.Round(center,V(.007f,.372f,.795f),.003f,0x8b877d,1);
            Mark(m,18,center-right*.211f+side*.009f,right*.674f,Y*.343f);
            Datum(m,center+right*.164f+side*.016f,right,Y,6,.41f,.275f,0x2d3031);
            var stand=V(.876f*i,1.303f,end+.319f);
            rib.Round(stand,V(.545f,.162f,.181f),.015f,0x762727,2);
            zinc.Round(stand+Z*.096f,V(.521f,.155f,.023f),.009f,0x92938e,2);
            skin.Round(stand+Z*.111f,V(.489f,.131f,.011f),.005f,0xad251a,2);
            skin.Rect(stand+Z*.118f,X*.37f,Y*.069f,0xd18c17,Z);
            for(int k=-1;k<=1;k+=2)
                Rivet(m,stand+V(.224f*k,0,.117f),Z,.009f,0x928a7a);
        }
        var mark=V(.568f,2.061f,end+.021f);
        for(int i=-1;i<=1;i+=2){
            var pin=mark+X*(.147f*i);
            steel.Round(pin-Z*.101f,V(.043f,.146f,.192f),.008f,0x85807a,2);
            zinc.Round(pin-Z*.026f,V(.062f,.219f,.021f),.006f,0x969586,2);
        }
        Datum(m,mark,X,Y,6,.416f,.281f,0x1b1d1b);
        var diamond=V(.148f,2.096f,end+.012f);
        steel.Rod(diamond-Z*.086f,diamond,.121f,0x404141,20);
        seal.Round(diamond,V(.258f,.258f,.02f),.009f,0x292a29,2,RZ(PI*.25f));
        Mark(m,18,diamond+Z*.011f,X*.731f,Y*.363f);
        var detail=V(.863f,1.637f,end+.141f);
        rib.Round(detail-Z*.114f-Y*.041f,V(.377f,.307f,.181f),.016f,0x812d27,2);
        zinc.Round(detail-Z*.048f,V(.366f,.3f,.077f),.013f,0x938f86,2);
        var standOff=detail-Y*.213f-Z*.127f;
        for(int i=-1;i<=1;i+=2){
            var leg=standOff+X*(.119f*i);
            rib.Round(leg,V(.06f,.283f,.072f),.009f,0x732422,2);
            rib.Round(leg-Y*.138f,V(.105f,.026f,.161f),.006f,0x702422,2);
            Rivet(m,leg+V(0,-.126f,.061f),Y,.012f,0x918b7a);
        }
        Datum(m,detail,X,Y,5,.321f,.261f,0x655f57);
    }
}
