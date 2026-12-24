using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
namespace Kammweg;

/// <summary>Broad-leaved plants of the verge: burdock, dock and nettles. Every leaf of a
/// rosette is a bent sheet of its own, so the plant keeps its shape from a high camera,
/// where crossed pictures used to read as paper stars. One unit is the width of a plant.</summary>
public static partial class Botany
{
    internal static readonly string[] Lappa={"lappa0","lappa1"},Rumex={"rumex0","rumex1"},Urtica={"urtica0","urtica1","urtica2"};
    static void RegisterKraut(Materials mats,Instances items)
    {
        var m=mats.Custom("kraut","laub");
        m.SetShaderParameter("crown",mats.Tex("fl2_kraut.res"));
        m.SetShaderParameter("relief",mats.Tex("fl2_kraut_d.res"));
        m.SetShaderParameter("balance",V(.68f,.66f,.46f));
        m.SetShaderParameter("gloss",.13f);m.SetShaderParameter("glow",.75f);
        m.SetShaderParameter("tiers",true);
        m.SetShaderParameter("frail",1f);
        m.SetShaderParameter("horizon",new Vector2(66,96));
        for(int i=0;i<2;i++){
            items.Add(Lappa[i],Leafy(41+i,false),108,0,Shadow.Off,VehicleArt.Fine,.24f);
            items.Add(Rumex[i],Leafy(57+i,true),108,0,Shadow.Off,VehicleArt.Fine,.24f);
        }
        for(int i=0;i<3;i++)items.Add(Urtica[i],Nettles(73+i),108,0,Shadow.Off,VehicleArt.Fine,.3f);
    }
    static Rect2 KrautTile(int tile,float a=0,float b=1)
        =>new((tile%4+.004f+.992f*a)*.25f,(tile/4+.004f)*.5f,(b-a)*.992f*.25f,.992f*.5f);
    // A strip of leaf from its stalk outwards. rise and droop are angles above the ground.
    static void Blade(Surface g,Vector3 root,float turn,float length,float width,float rise,float droop,float roll,
        Rect2 uv,uint tone,float sky,float flex)
    {
        var out_=Heading(turn);var side=Y.Cross(out_).Normalized();
        side=side.Rotated(out_,roll);
        var at=root;const int rows=4;
        for(int j=0;j<=rows;j++){
            float t=j/(float)rows,angle=Lerp(rise,droop,t);
            var along=out_*Cos(angle)+Y*Sin(angle);
            if(j>0)at+=along*(length/rows);
            var face=along.Cross(side);if(face.Y<0)face=-face;
            // The halves of a leaf rise a little from the middle rib.
            for(int k=0;k<3;k++){
                float x=k-1;
                var n=(face*.85f+Y*.35f-side*(x*.22f)).Normalized();
                int v=g.Vert(at+side*(x*width*.5f)+face*(Abs(x)*width*.10f),n,
                    new(uv.Position.X+uv.Size.X*(k*.5f),uv.End.Y-uv.Size.Y*t),Tint(tone,.82f+.18f*t),new(sky*(.62f+.38f*t),flex*t*t));
                g.Extra.AddRange([128,150,128,(byte)(110+100*t)]);
                if(j>0&&k>0)g.Grid(v-4,v-3,v,v-1);
            }
        }
    }
    static Model Leafy(int key,bool dock)
    {
        Model m=new();var g=m["kraut"];
        var r=new Dice(key*7919);
        int n=dock?11:8;
        for(int i=0;i<n;i++){
            float inner=i/(float)n,turn=i*2.4f+r.Range(-.35f,.35f);
            float length=(dock?r.Range(.38f,.56f):r.Range(.36f,.54f))*(1-.42f*inner);
            float rise=Lerp(.42f,1.28f,inner)+r.Range(-.14f,.18f),droop=rise-r.Range(.7f,1.35f);
            uint tone=Blend(0xb9bd98,0xfbffe2,r.Next());
            if(dock&&r.Coin(.16f))tone=0xd9b273;
            var uv=dock?KrautTile(3,i%2*.5f,i%2*.5f+.5f):KrautTile(r.Pick(3),.06f,.94f);
            Blade(g,Heading(turn)*r.Range(.004f,.03f)-Y*.02f,turn,length,length*(dock?.40f:.88f),rise,droop,r.Range(-.35f,.35f),uv,tone,.70f+.28f*inner,.5f);
        }
        if(dock)for(int i=0;i<2;i++){
            // Rusty seed heads above the leaves.
            var side=Heading(i*PI*.5f+r.Range(-.2f,.2f));
            var uv=KrautTile(7);
            float h=r.Range(.84f,1.02f);
            for(int j=0;j<2;j++)for(int k=0;k<2;k++){
                g.Vert(side*((k-.5f)*.62f)+Y*(j*h-.03f),(Y*.8f+side.Cross(Y)*.4f).Normalized(),
                    new(uv.Position.X+uv.Size.X*k,uv.End.Y-uv.Size.Y*j),0xffffff,new(.92f,.9f*j));
                g.Extra.AddRange([128,128,128,225]);
            }
            int v=g.Count-4;g.Grid(v,v+1,v+3,v+2);
        }
        return m;
    }
    static Model Nettles(int key)
    {
        Model m=new();var g=m["kraut"];
        var r=new Dice(key*7919);
        for(int i=0;i<7;i++){
            float turn=i*PI/7+r.Range(-.2f,.2f),h=r.Range(.70f,1.12f);
            var side=Heading(turn);var face=side.Cross(Y);
            var foot=Heading(r.Range(0,Tau))*(.30f*Sqrt(r.Next()));
            var uv=KrautTile(4+r.Pick(3));bool flip=r.Coin();
            var lean=face*r.Range(-.16f,.16f)+foot*.35f;
            uint tone=Blend(0xaeb89a,0xf6fbe0,r.Next());
            for(int j=0;j<=2;j++)for(int k=0;k<2;k++){
                float t=j*.5f;
                g.Vert(foot+side*((k-.5f)*h*.92f)+Y*(t*h-.04f)+lean*(t*t),(Y*.72f+face*.5f+foot).Normalized(),
                    new(uv.Position.X+uv.Size.X*(flip?1-k:k),uv.End.Y-uv.Size.Y*t),Tint(tone,.74f+.26f*t),new(.40f+.55f*t,t*t*.8f));
                g.Extra.AddRange([128,(byte)(150+20*t),128,(byte)(60+130*t)]);
                int v=g.Count-1;
                if(j>0&&k==1)g.Grid(v-3,v-2,v,v-1);
            }
        }
        return m;
    }
}
