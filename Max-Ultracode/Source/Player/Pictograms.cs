using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
namespace Kammweg;

public sealed partial class Overlay
{
    public void Logo(float x,float y,float zoom,bool caption=false)
    {
        Vector2 P(float a,float b)=>new(x+a*zoom,y+b*zoom);
        var white=PaperWhite;
        Poly(white,P(-1,53),P(30,18),P(41,26),P(68,0),P(83,17),P(91,11),P(113,39),P(90,20),
             P(86,27),P(68,10),P(43,38),P(30,28));
        Poly(white,P(46,27),P(68,0),P(58,21),P(65,18),P(56,30),P(57,23));
        // A projected double curve in the negative space underneath the ridge.
        Vector2 Road(float t){
            return P(109-129*t+102*t*t-57*t*t*t,38+12*t+6*t*t+18*t*t*t);
        }
        Path(white,Max(1.1f,zoom*1.63f),Road(0),Road(.19f),Road(.317f),Road(.431f),Road(.559f));
        for(int i=1;i<=29;i++){
            float a=(i-1)/29f,b=i/29f;
            Vector2 o=Road(a),p=Road(b),u=new((.1f+a*a*11)*zoom,0),v=new((.1f+b*b*11)*zoom,0);
            Poly(white,o-u,p-v,p+v,o+u);
            Poly(white,o+u*1.94f,p+v*1.94f,p+v*2.39f,o+u*2.39f);
        }
        Line(x+140*zoom,y+6*zoom,x+125*zoom,y+70*zoom,C(0xe4f0ff,.64f),Max(.94f,1.56f*zoom));
        int title=(int)Round((caption?51:48)*zoom);
        Label("KAMMWEG",x+153*zoom,y+(caption?28:38)*zoom,title,white,Brand);
        if(caption){
            string subtitle="ДАЛЬНИЕ РЕЙСЫ";
            float step=(Size("KAMMWEG",title,Brand)-15*zoom)/(subtitle.Length-1);
            for(int j=0;j<subtitle.Length;j++)
                Label(subtitle[j].ToString(),x+164*zoom+step*j,y+67*zoom,(int)Round(13*zoom),white,Bold,.5f);
        }
    }
    public void Mark(Glyph symbol,float x,float y,float size,Color ink,float stroke=1.96f)
    {
        float s=size/32;
        float w=stroke*(.46f+.54f*s);
        Vector2 A(float u,float v)=>new(x+s*u,y+s*v);
        void Stroke(params float[] p)
        {
            Span<Vector2> line=stackalloc Vector2[p.Length/2];
            for(int i=0;i<line.Length;i++)line[i]=A(p[i*2],p[i*2+1]);
            Paper.DrawPolyline(line,ink,w,true);
        }
        void Disc(float u,float v,float r,bool fill=false)=>Paper.DrawCircle(A(u,v),r*s,ink,fill,fill?-1:w,true);
        void Rect(float u,float v,float a,float b,float r)=>Card(x+s*u,y+s*v,a*s,b*s,ink,r*s,w);
        void Arc(float u,float v,float r,float a,float b)=>Paper.DrawArc(A(u,v),s*r,PI*a,PI*b,28,ink,w,true);
        switch(symbol){
            case Glyph.Drive:
                Disc(0,0,13);Disc(0,1.5f,3.8f);Stroke(-12,-2,-5,-3,5,-3,12,-2);
                Stroke(-12,2,-6,4,-2,7,-1,13);Stroke(12,2,6,4,2,7,1,13);break;
            case Glyph.Document:
                Stroke(-5,-11,-10,-11,-10,13,10,13,10,-11,5,-11);
                Rect(-5,-14,10,6,2);Stroke(-6,-3,6,-3);Stroke(-6,2,6,2);Stroke(-6,7,2,7);break;
            case Glyph.Bay:
                Stroke(-13,12,-13,-4,0,-13,13,-4,13,12);
                Stroke(-9,12,-9,0,9,0,9,12);Stroke(-9,4,9,4);Stroke(-9,8,9,8);Stroke(-10,12,10,12);break;
            case Glyph.Camera:
                Stroke(-13,-7,-7,-7,-5,-11,5,-11,7,-7,14,-7,14,10,-13,10,-13,-7);Disc(0,1,5.9f);Disc(10,-4,.79f,true);break;
            case Glyph.Cog:
                var outer=new Vector2[33];
                for(int i=0;i<32;i++)outer[i]=new Vector2(x,y)+Vector2.FromAngle(PI*(i-.5f)/16)*s*(i%4<2?14:10.7f);
                outer[^1]=outer[0];Path(ink,w,outer);Disc(0,0,4.87f);break;
            case Glyph.Power:
                Stroke(0,-14,0,0);Arc(0,1,11.4f,-.322f,1.322f);break;
            case Glyph.Pin:
                Arc(0,-4,9.3f,.821f,2.179f);Stroke(-8,1,0,14,8,1);Disc(0,-4,3.38f);break;
            case Glyph.Van:
                Stroke(-14,7,-14,-9,-3,-9,-3,7,-6,7);Stroke(-12,7,-14,7);
                Stroke(-3,-6,7,-6,12,1,14,2,14,7,11,7);Stroke(-3,7,4,7);
                Stroke(1,-6,1,1,12,1);Disc(-9,7,3);Disc(8,7,3);break;
            case Glyph.Tank:
                Rect(-15,-8,30,12,2);Disc(6,7,2.4f);Disc(12,7,2.4f);Stroke(-10,4,-10,9);break;
            case Glyph.Cloud:case Glyph.Weather:
                Arc(-8,-1,5,.5f,1.5f);Arc(0,-4,8,-.947f,-.029f);Arc(8,0,4,-.5f,.5f);
                Stroke(-8,4,8,4);for(int i=-1;i<=1;i++)Stroke(i*6,7,i*6-2,12);break;
            case Glyph.Time:
                Disc(0,0,12.8f);Stroke(0,-9,0,0,7,5);break;
            case Glyph.Traffic:
                Stroke(-13,7,-13,0,-10,-3,-7,-9,7,-9,10,-3,13,0,13,7,-13,7);
                Stroke(-10,-3,10,-3);Stroke(-13,1,-7,2);Stroke(13,1,7,2);Stroke(-10,7,-10,11);Stroke(10,7,10,11);break;
            case Glyph.Movie:
                Rect(-14,-8,18,16,2);Stroke(4,-3,13,-8,13,8,4,3);break;
            case Glyph.Mouse:
                Rect(-8,-13,16,26,8);Stroke(0,-9,0,-4);break;
            case Glyph.Arrow:case Glyph.Back:
                float sign=symbol==Glyph.Arrow?1:-1;Stroke(-12*sign,0,12*sign,0);Stroke(3*sign,-9,12*sign,0,3*sign,9);break;
            case Glyph.Map:
                Stroke(-13,-8,-4,-12,5,-8,13,-12,13,8,5,12,-4,8,-13,12,-13,-8);
                Stroke(-4,-12,-4,8);Stroke(5,-8,5,12);break;
            case Glyph.Flag:
                Stroke(-9,13,-9,-13,10,-13,6,-5,10,1,-9,1);break;
            case Glyph.Resume:Poly(ink,A(-8,-12),A(11,0),A(-8,12));break;
            case Glyph.Loop:
                Arc(0,0,11,-.74f,.99f);Stroke(-9,-12,-9,-5,-1,-5);break;
            case Glyph.Help:
                Disc(0,0,13);Arc(0,-4,4,1,2.422f);Stroke(1,0,0,4);Disc(0,8,1.16f,true);break;
            case Glyph.Check: Stroke(-12,0,-4,9,12,-9);break;
            case Glyph.Cross: Stroke(-9,-9,9,9);Stroke(9,-9,-9,9);break;
            case Glyph.Sun:
                Disc(0,0,6);for(int i=0;i<8;i++){
                    var d=Vector2.FromAngle(PI*i*.25f);Stroke(d.X*9,d.Y*9,d.X*14,d.Y*14);}break;
            case Glyph.Aperture:
                Disc(0,0,13);for(int i=0;i<6;i++){
                    var f=Vector2.FromAngle(PI*i/3);var d=f.Rotated(.97f);Stroke(f.X*5.7f,f.Y*5.7f,d.X*12.7f,d.Y*12.7f);}break;
            default:Disc(0,0,10);Disc(0,0,4);break;
        }
    }
}
