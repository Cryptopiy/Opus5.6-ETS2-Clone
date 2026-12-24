using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

/// <summary>Both units project the surveyed relief and road from the current vehicle.
/// The layer behind the navigation line remains visible even on an unused exit.</summary>
public sealed class Compass
{
    const int Steps=132, Bands=24;
    readonly Vector2[] main=new Vector2[Steps],alternate=new Vector2[Steps],guide=new Vector2[Steps];
    readonly bool[] ramp=new bool[Steps],affected=new bool[Steps];
    readonly float[] scale=new float[Steps],fade=new float[Steps];
    readonly Vector2[] screen=new Vector2[4],uv=new Vector2[4];
    readonly Color[] opacity=new Color[4];
    readonly Texture2D atlas=GD.Load<Texture2D>("res://Textures/atlas.jpg");
    public Texture2D Sheet=>atlas;
    readonly Quill quill=new();
    internal MapRelief Relief;
    public float Dusk;
    public const float WorldWidth=15360;
    public static Vector2 Plan(Vector3 p)=>new(p.X,p.Z-.62f*Max(0,p.Y));
    public static Vector2 Normalized(Vector3 p)=>Vector2.One*.5f+Plan(p)/WorldWidth;
    public void Paint(CanvasItem ink,Route path,Dynamics driver,Waybill way,Rect2 box,bool night,bool portable)
    {
        bool terrain=!portable&&Relief!=null;
        float unit=terrain?1:box.Size.Y/300;
        var here=path.Sample(driver.S);
        var spot=driver.Pose.Origin;
        bool inBay=spot.DistanceSquaredTo(here.O)>150*150;
        if(inBay)spot=here.P(here.Lane);
        Vector3 straight=Flat(here.F).Normalized(),across=straight.Cross(Y);
        var origin=new Vector2(box.GetCenter().X,box.Position.Y+(terrain?MapRelief.Mid:.79f*box.Size.Y));
        if(terrain)Relief.Place(spot,straight,Dusk);
        float angle=inBay?0:Rad(Yaw(-driver.Pose.Basis.Z)-Yaw(straight));
        float h=terrain?MapRelief.H:2.17f,v=terrain?MapRelief.V:1.36f,p=terrain?MapRelief.P:.0046f;
        Vector2 Project(Vector3 point)
        {
            var rel=Flat(point-spot);
            float z=rel.Dot(straight);
            float lift=terrain?point.Y-spot.Y:0;
            return origin+new Vector2(h*rel.Dot(across),-v*z-1.04f*lift/(1+Abs(lift)*.00115f))*(unit/(1+p*Max(-72,z)));
        }
        Vector2 Texture(Vector2 point)
        {
            var rel=(point-origin)/unit;
            float z=-rel.Y/Max(.175f,v+rel.Y*p);
            var position=spot+straight*z+across*(rel.X*(1+p*z)/h);
            return Normalized(position);
        }
        Color tone=night?C(0x99aabe):C(0xe4e5e0);
        float blend=night?.33f:.15f;
        if(!terrain)for(int i=0;i<Bands;i++){
            // Finer strips near the horizon prevent texture swimming.
            float t=1-Pow(1-i/(float)Bands,1.97f);
            float tt=1-Pow(1-(i+1)/(float)Bands,1.97f);
            float y=box.End.Y-box.Size.Y*t;
            float end=box.End.Y-box.Size.Y*tt;
            screen[0]=new(box.Position.X,y);screen[1]=new(box.End.X,y);
            screen[2]=new(box.End.X,end);screen[3]=new(box.Position.X,end);
            for(int j=0;j<4;j++){
                uv[j]=Texture(screen[j]);
                float a=j<2?t:tt;
                opacity[j]=tone.Darkened(blend+.13f*(1-a));
            }
            ink.DrawPolygon(screen,opacity,uv,atlas);
        }
        if(!terrain&&(portable||night))ink.DrawRect(box,C(0x081924,.23f));
        bool branch=false,stopped=false,hazard=false;
        bool turned=false;
        for(int i=0;i<Steps;i++){
            float dz=(terrain?-72:-46)+5.23f*i+.068f*i*i;
            var at=path.Sample(here.S+dz);
            var link=Spur.At(at);
            main[i]=Project(at.P(at.Lane));
            ramp[i]=link.Active;
            branch|=link.Active;
            alternate[i]=link.Active?Project(Spur.Position(at,link.Aim(at.Lane))):main[i];
            scale[i]=Math.Clamp(1/(1+p*dz),.066f,1.24f);
            float run=(at.O-spot).Dot(straight);
            if(run<5&&dz>250)turned=true;
            fade[i]=turned?0:1-S(terrain?790:535,terrain?1740:1020,dz);
            if(dz>270)fade[i]*=S(16,202,run);
            if(way!=null){
                float lane=way.Planned(at);
                guide[i]=Project(link.Active?Spur.Position(at,lane):at.P(lane));
                affected[i]=way.Closure&&at.S>Route.Incident-123&&at.S<Route.Incident+55;
                hazard|=affected[i];
                if(way.HasTarget&&dz>way.Remaining||driver.InTest&&dz>Route.Impact-driver.S){
                    if(stopped)guide[i]=guide[i-1];
                    stopped=true;
                }
            }else{
                affected[i]=false;guide[i]=main[i];
            }
        }
        Color ground=C(0x192024,.98f),outline=C(0xccc6a9),dark=C(0x2a2a27);
        if(night||portable){outline=C(0x839296);dark=C(0x354752);}
        Color active=portable||night?C(0xffbb29):way?.Active==true?C(0xff5d34):C(0xf1ba2a);
        if(terrain){
            ground=C(0x2d2726,.67f);outline=C(night?0xe17920u:0xffae22u);dark=C(night?0x593625u:0x524836u);
            active=C(night?0xffbe38u:way?.Active==true?0xff6532u:0x11d1f6u);
        }
        var cut=box.Grow(-2.87f*unit);
        void Stroke(Vector2[] curve,float width,Color color,bool[] mask=null)
        {
            for(int i=1;i<Steps;i++){
                if(fade[i]<=0||mask!=null&&!mask[i]&&!mask[i-1])continue;
                var a=curve[i-1];var b=curve[i];
                if(a.DistanceSquaredTo(b)<.001f)continue;
                float r=Max(.6f,width*unit*scale[i]);
                float bias=r*.51f;
                if(Max(a.X,b.X)<cut.Position.X+bias||Min(a.X,b.X)>cut.End.X-bias||
                   Max(a.Y,b.Y)<cut.Position.Y||Min(a.Y,b.Y)>cut.End.Y)continue;
                Vector2 min=cut.Position+Vector2.Right*bias,max=cut.End-Vector2.Right*bias;
                a=a.Clamp(min,max);b=b.Clamp(min,max);
                if(a.DistanceSquaredTo(b)<.0001f)continue;
                var paint=new Color(color,color.A*fade[i]);
                quill.Line(a,b,paint,r);
                if(i%2==0&&i<61&&a.Y>cut.Position.Y+bias&&a.Y<cut.End.Y-bias)quill.Disc(a,r*.493f,paint);
            }
        }
        Stroke(main,terrain?52:46,ground);
        if(branch)Stroke(alternate,39,ground,ramp);
        Stroke(main,terrain?44:39,outline);
        if(branch)Stroke(alternate,34,outline,ramp);
        Stroke(main,terrain?34:28,dark);
        if(branch)Stroke(alternate,24,dark,ramp);
        if(hazard)Stroke(main,16,C(0xe34b24),affected);
        Stroke(guide,terrain?20:24,terrain&&!night?C(0xe4f8e9):C(0x4c330d));
        Stroke(guide,terrain?15:18,active);
        quill.Flush(ink);
        if(way?.HasTarget==true&&way.Remaining<757){
            var q=path.Sample(way.EndStation);
            var stop=Project(q.P(q.Lane));
            if(box.Grow(-62*unit).HasPoint(stop)){
                ink.DrawCircle(stop,19*unit,Colors.White);
                ink.DrawCircle(stop,12*unit,C(0xe24727));
                ink.DrawLine(stop,stop-Vector2.Down*(61*unit),Colors.White,5*unit,true);
                ink.DrawRect(new(stop-Vector2.Down*(61*unit),new(42*unit,26*unit)),C(0xee342a));
            }
        }
        for(int j=0;j<3;j++){
            float size=unit*(portable?1.05f:terrain?.944f:1)*(1-.131f*j);
            Vector2 A(float x,float y)=>origin+new Vector2(x,y).Rotated(-angle)*size;
            Color color=j==0?C(0x061627):j==1?Colors.White:portable?C(0xe8ecf1):C(0x086dad);
            ink.DrawColoredPolygon([A(0,-50),A(34,24),A(0,11),A(-34,24)],color);
        }
    }
}
