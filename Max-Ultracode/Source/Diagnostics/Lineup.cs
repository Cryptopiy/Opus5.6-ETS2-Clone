using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

/// <summary>Смотр персонажей для проверки: все сочетания стоят рядами на дороге, последний ряд ходит. Опция lineup=метка.</summary>
public sealed partial class Residents
{
    sealed class Poser:Actor
    {
        public ITrack Path;public Func<float,Transform3D,Motion> Act;public float Rate;
        public override void Tick(float clock,Route route,float station)
        {
            float c=clock*Rate;var at=Path.At(c);var m=Act(clock,at);m.Track=Man.Cloth.Seated?null:Path;m.Cycle=c;m.Time=clock+At;m.Still=Rate==0;
            Man.Root.Visible=true;Man.Pose(m,at);
        }
    }
    sealed class Fixed:Actor{public Action<float> Act;public override void Tick(float clock,Route route,float station){Man.Root.Visible=true;Act(clock);}}
    sealed class Lane(Transform3D place,float length,float stride,float speed,float size):Stretch(length,stride,speed,1.5f,0)
    {
        public override Transform3D At(float c){var m=Along(c);float z=m.Dir>0?-m.D:-length+m.D;return place*new Transform3D((m.Dir>0?Basis.Identity:RY(PI))*RY(PI*m.T)*Basis.FromScale(Vector3.One*size),Z*z);}
    }
    public void Lineup(float s)
    {
        var q=route.Sample(s);var f=Flat(q.F).Normalized();var home=new Transform3D(Frame(f,Y),q.P(0,.02f));
        var all=new System.Collections.Generic.List<People.Figure>(People.Folk);
        for(int i=0;i<6;i++)all.Add(People.Docker(i));for(int i=0;i<2;i++)all.Add(People.Officer(i));
        for(int i=0;i<3;i++)all.Add(People.Farmer(i));all.Add(People.Seated(1));all.Add(People.Trucker(Tractor.Veldra));
        for(int i=0;i<all.Count;i++){
            var who=all[i];int row=i/9,col=i%9;var place=home*new Transform3D(RY(PI),V(-4.4f+col*1.1f,0,-row*4.5f));
            var man=People.Add(root,mats,who,190,"Smotr"+i);Transform3D stand=place;stand.Basis*=Basis.FromScale(Vector3.One*who.Size);
            if(man.Cloth.Seated)stand.Origin-=Y*.45f;
            int k=i;cast.Add(new Poser{Man=man,At=i*3.1f,Path=new Post(stand),Act=(t,at)=>new Motion{Look=at*V(.0f,1.5f,-3),Talk=k%5==4?1:0}});
        }
        // Тракторист за рулём на обочине строя, посадка та же, что в поле
        var body=new Model();var extra=new Model();Fieldwork.Puller(body,extra);var rig=new Node3D{Name="Traktor"};root.AddChild(rig);
        rig.Transform=home*new Transform3D(RY(PI*.86f),V(-3.2f,.0f,-31));body.Put(rig,mats,"G18");extra.Put(rig,mats,"G18x");
        var bauer=People.Add(rig,mats,People.Farmer(0),219,"Bauer");var chair=new Transform3D(Basis.Identity,V(0,.945f,-.030f));
        Vector3 Rim(float a)=>V(0,1.162f,-.538f)+RX(-.549f)*V(.205f*Sin(a),.205f*Cos(a),0)+V(0,-.012f,.088f);
        cast.Add(new Fixed{Man=bauer,At=s,Act=t=>bauer.Pose(new Motion{Time=t,Lean=.05f,Right=Hold.Wheel,Left=Hold.Wheel,RightAt=Rim(1.25f),LeftAt=Rim(-1.25f)},chair,rig.GlobalTransform*chair)});
        // Ходьба: каждый комплект туда и обратно
        for(int i=0;i<9;i++){
            var who=all[new[]{0,1,2,3,4,5,10,11,12}[i]];var man=People.Add(root,mats,who,190,"Hod"+i);float k=man.Cloth.K*who.Size,stride=1.38f*k,speed=1.30f*Sqrt(k);
            var path=new Lane(home*new Transform3D(RY(PI),V(-4.4f+i*1.1f,0,-20.5f-(i%2)*1.2f)),11,stride,speed,who.Size);
            cast.Add(new Poser{Man=man,At=i*1.7f,Path=path,Rate=path.Rate,Act=(t,at)=>new Motion()});
        }
    }
}
