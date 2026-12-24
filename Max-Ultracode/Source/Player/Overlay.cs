using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.Palette;
using HA=Godot.HorizontalAlignment;
namespace Kammweg;

public readonly record struct Hotspot(Rect2 Box,int Row,int Delta=0,int Pick=-1);
public enum Glyph{Drive,Document,Bay,Camera,Cog,Power,Pin,Van,Tank,Cloud,Time,Traffic,Movie,Mouse,Raindrop,Sun,
    Lens,Map,Corner,Arrow,Flag,Home,Sound,Resume,Aperture,Help,Cross,Exit,Window,Check,Back,Key,Loop,Weather}

public sealed partial class Overlay
{
    readonly CanvasLayer layer;
    public readonly Node2D Paper;
    public readonly Font Text,Medium,Bold,Blackface,Figures,Brand,Italic;
    public readonly List<Hotspot> Targets=new(64);
    public float W,H,Cx,Cy;
    public static readonly Color Ink=C(0x101821),Snow=C(0xf7f9fc),PaperWhite=C(0xffffff),Quiet=C(0xb4c5d2),
        Rule=C(0xb0cbdf,.27f),Gold=C(0xffb52b),Ochre=C(0xf09a09),Warm=C(0xffc257),Navy=C(0x091725),Teal=C(0x51d5b9);
    readonly Action paint;
    public Overlay(Node owner,Action renderer)
    {
        layer=new(){Name="Interface",Layer=7};
        Paper=new(){Name="Typography"};
        owner.AddChild(layer);layer.AddChild(Paper);
        Text=GD.Load<Font>("res://Fonts/GolosText.ttf");
        Figures=GD.Load<Font>("res://Fonts/BarlowCondensed-SemiBold.ttf");
        var weight=TextServerManager.GetPrimaryInterface().NameToTag("wght");
        Font Cut(int thickness,float angle=0,float stretch=1)=>new FontVariation{
            BaseFont=Text,VariationOpentype=new Godot.Collections.Dictionary{{weight,thickness}},
            VariationTransform=new Transform2D(new(stretch,angle),new(0,1),Vector2.Zero)};
        Medium=Cut(530);Bold=Cut(660);Blackface=Cut(795);Brand=Cut(863,.245f,.978f);Italic=Cut(748,.22f);
        paint=renderer;
        Paper.Draw+=Rebuild;
    }
    void Rebuild()
    {
        Targets.Clear();
        var size=Paper.GetViewportRect().Size;
        W=size.X;H=size.Y;Cx=W*.5f;Cy=H*.5f;
        paint();
    }
    public void Invalidate()=>Paper.QueueRedraw();
    public void Hit(float x,float y,float w,float h,int row,int change=0,int pick=-1)=>Targets.Add(new(new(x,y,w,h),row,change,pick));
    public Hotspot? At(Vector2 p)
    {
        for(int i=Targets.Count-1;i>=0;i--)if(Targets[i].Box.HasPoint(p))return Targets[i];
        return null;
    }
    public void Line(float x,float y,float b,float v,Color ink,float stroke=1)
        =>Paper.DrawLine(new(x,y),new(b,v),ink,stroke,true);
    public void Path(Color ink,float width,params Vector2[] path)=>Paper.DrawPolyline(path,ink,width,true);
    public void Ring(float x,float y,float r,Color color,float width=-1)
        =>Paper.DrawCircle(new(x,y),r,color,width<0,width,true);
    public void Poly(Color ink,params Vector2[] pts)=>Paper.DrawColoredPolygon(pts,ink);
    public void Box(float x,float y,float w,float h,Color ink,float width=-1)
        =>Paper.DrawRect(new(x,y,w,h),ink,width<0,width,width>0);
    public void Gradient(float x,float y,float w,float h,Color from,Color to,bool sideways=false)
    {
        Paper.DrawPolygon([new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h)],
            sideways?[from,to,to,from]:[from,from,to,to]);
    }
    public void Card(float x,float y,float w,float h,Color ink,float r=7,float border=-1)
    {
        // Rounded corners for instruments and frame outlines. Line lengths are in design-space pixels.
        r=Min(r,Min(w,h)*.5f);
        Span<Vector2> pts=stackalloc Vector2[25];
        for(int corner=0;corner<4;corner++){
            Vector2 origin=new(corner==1||corner==2?x+w-r:x+r,corner>=2?y+h-r:y+r);
            for(int i=0;i<6;i++)pts[corner*6+i]=origin+Vector2.FromAngle((corner-2+i*.2f)*PI/2)*r;
        }
        pts[24]=pts[0];
        if(border>0)Paper.DrawPolyline(pts,ink,border,true);
        else Paper.DrawColoredPolygon(pts[..24],ink,ReadOnlySpan<Vector2>.Empty,null);
    }
    public void Tag(float x,float y,float w,float h,bool active=true,float cut=17)
    {
        Color top=active?C(0xffbf36):C(0x223649,.81f),bottom=active?C(0xffa512):C(0x0d1b2a,.81f);
        Vector2[] p=[new(x,y),new(x+w-cut*.68f,y),new(x+w,y+h*.395f),new(x+w-cut,h+y),new(x,h+y)];
        Paper.DrawPolygon(p,[top,top,Gold.Lerp(bottom,active?.39f:1),bottom,bottom]);
    }
    public float Size(string text,int px,Font style=null)=> (style??Text).GetStringSize(text,HA.Left,-1,px).X;
    public void Label(string str,float x,float y,int px,Color ink,Font style=null,float center=0,float limit=0,bool shade=false)
    {
        if(string.IsNullOrEmpty(str))return;
        style??=Text;
        float width=limit>0||center>0?Size(str,px,style):0;
        if(limit>0&&width>limit){
            px=Math.Max(10,(int)(px*limit/width-.01f));
            width=Size(str,px,style);
        }
        Vector2 origin=new(Round(x-center*width),Round(y+px*.344f));
        if(shade)Paper.DrawString(style,origin+new Vector2(1,2),str,HA.Left,-1,px,C(0x010509,.78f));
        Paper.DrawString(style,origin,str,HA.Left,-1,px,ink);
    }
    public float Keycap(string label,float x,float y,float min=30,bool accent=false,int px=15)
    {
        float width=Max(min,Size(label,px,Medium)+16);
        Card(x,y-13,width,26,accent?Gold:C(0x111f2e,.62f),4);
        Card(x,y-13,width,26,accent?Warm:C(0xdae4ed,.73f),4,1.3f);
        Label(label,x+width*.5f,y,px,accent?Ink:Snow,Medium,.5f);
        return x+width;
    }
    public float Hint(string key,string action,float x,float y,bool accent=false)
    {
        float rhs=Keycap(key,x,y,30,accent);
        Label(action,rhs+10,y,17,PaperWhite,Medium);
        return rhs+10+Size(action,17,Medium);
    }
    public void Arrow(float x,float y,int dir,Color ink,float scale=1)
        =>Path(ink,2.1f*scale,new(x-dir*4*scale,y-7*scale),new(x+dir*3*scale,y),new(x-dir*4*scale,y+7*scale));
    public void Switch(float x,float y,bool on)
    {
        Card(x-26,y-12,52,24,on?Gold:C(0x596778),12);
        Ring(x+(on?14:-14),y,9.5f,Snow);
    }
}
