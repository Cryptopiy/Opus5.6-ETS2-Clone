using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.M;

namespace Kammweg;
public static partial class VehicleArt
{
    static void Door(Model m,TruckSpec t,float foot,float top,float half,Tractor type,int i)
    {
        bool a=type==Tractor.Veldra,b=type==Tractor.Rovant,c=type==Tractor.Brannar;
        var body=m["coach"];var gaps=m["black"];var trim=m["enclosure"];var satin=m["alloy"];
        float lean=c?.109f:a?.231f:.166f;
        float h=top-foot,f=-t.Tip;
        var n=X*i;
        var rake=Y-n*(.036f/h);
        var win=new Die(n*(half-.019f)+Y*foot,Z,rake,(n+Y*.036f/h).Normalized());
        float aft=a?.147f:.138f;
        Vector2[] glass=[new(f+.212f,.018f),new(aft,.015f),
            new(aft+.014f,h-.028f),new(f+.204f+lean,h-.037f)];
        // Three folded radii: painted frame, neoprene weather seal and flocked channel.
        win.Roll(body,glass,White,[(-.095f,-.062f,.175f),(-.079f,.034f,.156f),(-.061f,.041f,.131f),
            (-.033f,.042f,.107f),(-.019f,.031f,.091f)],7);
        win.Roll(m["rubber"],glass,0x151819,[(-.025f,-.047f,.089f),(-.024f,.026f,.089f),
            (-.016f,.038f,.084f),(-.007f,.039f,.077f),(.001f,.033f,.07f),(.003f,.006f,.068f)],7);
        win.Roll(trim,glass,0x232627,[(0,.02f,.069f),(.002f,.025f,.066f),(.008f,.026f,.06f),
            (.013f,.01f,.058f),(.015f,-.041f,.056f)],7);
        win.Fill(m["windscreen"],glass,.01f,0,.056f,0x455b67,7);
        if(!a){
            var pillar=win.At(f+.551f,.006f,.014f);
            var head=win.At(f+.41f+lean,h-.019f,.011f);
            gaps.Beam(pillar,head,.042f,.043f,0x101212,n);
            trim.Beam(pillar+n*.025f,head+n*.025f,.029f,.017f,0x373738,n);
        }
        var side=new Die(n*half,Z,Y,n);
        float front=f+.249f;
        Vector2[] door=[new(front,1.269f),new(.289f,1.251f),new(.286f,foot-.062f),
            new(front-.028f,foot-.029f)];
        side.Roll(body,door,White,[(-.011f,-.07f,.065f),(.004f,.007f,.052f),(.017f,.012f,.039f)]);
        side.Fill(body,door,.017f,.012f,.039f,White);
        side.Roll(gaps,door,0x151719,[(-.008f,.001f,.066f),(-.006f,.0075f,.064f),(.0006f,.008f,.058f),(.005f,-.005f,.053f)]);
        var sill=win.At(front+.016f,-.009f,.042f);
        var rear=win.At(.127f,-.009f,.042f);
        m["rubber"].Beam(sill,rear,.022f,.018f,0x1d201f,n);
        satin.Beam(sill-Y*.015f,rear-Y*.015f,.005f,.005f,0x8e928f,n);
        // Long, very shallow swages blend into the flat of the door skin.
        void Swage(float y0,float y1,float width,float depth,uint edge)
        {
            Vector2[] dent=[new(front+.038f,y0),new(.247f,y1),new(.262f,y1+width),new(front+.039f,y0+width+.01f)];
            side.Roll(body,dent,White,[(-.003f,.0113f,.011f),(.004f,depth,.009f),(.01f,.012f,.003f)],3);
            side.Fill(body,dent,.009f,.0125f,.003f,White,3);
            if(edge!=0)satin.Beam(side.At(front+.05f,y0+.003f,depth),side.At(.243f,y1+.003f,depth),.003f,.005f,edge,n);
        }
        Swage(1.342f,a?1.408f:1.352f,.029f,.025f,a?0x999b93u:0);
        if(!c)Swage(foot-.139f,foot-.117f,.031f,.018f,0);
        float loc=a?1.552f:b?1.566f:1.507f;
        // The narrow sleeve has a recessed lower pocket and a working-length grab bar.
        Vector2[] pull=[new(-.104f,loc-.074f),new(.193f,loc-.077f),new(.195f,loc+.083f),new(-.077f,loc+.057f)];
        side.Roll(gaps,pull,0x131516,[(-.006f,.001f,.032f),(-.002f,.018f,.03f),(.002f,.02f,.026f),(.009f,.012f,.021f)]);
        side.Roll(trim,pull,0x393b3b,[(.003f,.015f,.025f),(.008f,.028f,.023f),
            (.015f,.031f,.018f),(.023f,.031f,.012f),(.027f,.017f,.01f)]);
        side.Fill(trim,pull,.024f,.017f,.011f,0x161717);
        var lever=side.At(.017f,loc-.005f,.043f);
        trim.Round(lever,V(.046f,.042f,.176f),.009f,0x3e3d3c,3,RX(-.051f));
        trim.Round(lever-Z*.083f-n*.006f,V(.044f,.039f,.029f),.009f,0x2d2c2a,3,RX(-.051f));
        if(b)body.Round(lever+n*.016f,V(.026f,.04f,.179f),.01f,White,2,RX(-.051f));
        Vector2[] cap=[new(.104f,loc-.052f),new(.175f,loc-.064f),new(.179f,loc+.068f),new(.117f,loc+.05f)];
        side.Stop(trim,cap,0,.036f,.013f,.021f,0x333333);
        var lockAt=side.At(.144f,loc,.0365f);
        gaps.Disk(lockAt,n,.02f,0x141517,18);
        satin.Rod(lockAt,lockAt+n*.003f,.015f,0xbfbeb6,18);
        m["chrome"].Torus(lockAt+n*.0036f,n,.015f,.0015f,0xbab9ad,20,6);
        gaps.Round(lockAt+n*.0033f,V(.001f,.017f,.0028f),.0004f,0x111110,1);
        Emblem(m,3+(int)type,side.At(a?-.839f:b?-.65f:-.76f,loc+.136f,.0127f),-Z*i,.051f);
        var y0=foot+.052f;
        gaps.Tube([side.At(.287f,1.287f,.004f),side.At(.288f,foot-.1f,.004f),
            side.At(.287f,y0,.0f),side.At(.284f,top,-.022f)],.005f,0x1e1f1f,6);

        var panel=Die.Rectangle(.368f,1.321f,.923f,foot-.159f);
        side.Roll(trim,panel,0x222424,[(-.007f,-.041f,.058f),(-.003f,.007f,.048f),(.006f,.009f,.042f)]);
        side.Roll(body,panel,White,[(.003f,.002f,.044f),(.007f,.011f,.039f),(.015f,.013f,.031f)]);
        side.Fill(body,panel,.015f,.013f,.031f,White);
        var button=side.At(.836f,1.401f,.015f);
        gaps.Disk(button,n,.013f,0x151515,12);
        satin.Disk(button+n*.0006f,n,.009f,0x9b9e97,10);
        if(!c){
            var die=new Die(n*(half-.012f),Z,Y,n);
            var border=Die.Rectangle(.543f,top-.562f,.886f,top-.207f);
            die.Roll(body,border,White,[(-.027f,-.077f,.044f),(-.019f,.011f,.037f),(-.009f,.022f,.028f),(.002f,.009f,.017f)]);
            die.Roll(trim,border,0x282929,[(-.005f,.016f,.019f),(.001f,.024f,.014f),(.013f,.023f,.009f),(.016f,.004f,.007f)]);
            die.Fill(gaps,border, .006f,.015f,.009f,0x121414);
            for(int j=0;j<7;j++){
                float level=top-.242f-.047f*j;
                var k=die.At(.714f,level,.022f);
                trim.Round(k,V(.031f,.014f,.316f),.006f,0x303030,2,RZ(i*-.462f));
            }
        }
        m["sides"].Round(side.At(.791f,1.177f,.003f),V(.019f,.04f,.131f),.008f,0xf39028,2);
    }
}
