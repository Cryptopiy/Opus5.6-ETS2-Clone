using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
using B=Kammweg.People.B;
namespace Kammweg;

/// <summary>Проверка людей без окна: все сетки читаются, стопа в опоре стоит на месте, подошва не уходит под тротуар.
/// Запуск: --headless -- steps</summary>
public static class FolkCheck
{
    public static void Run(Node3D scene,Route road,Options o)
    {
        var mats=new Materials();
        if(o.Arg("steps")=="where"){
            foreach(var t in o.Arg("at").Split(',')){float s=float.Parse(t,System.Globalization.CultureInfo.InvariantCulture);var q=road.Sample(s);GD.Print($"Место {s:F1}: полоса {q.Lane:F2}, край {q.Half:F2}, ширина {q.Width:F2}, высота {q.O.Y:F1}");}
            return;
        }
        if(o.Arg("steps")=="dump"){Dump(scene,mats,o.Arg("to"));return;}
        var all=new List<(string Name,People.Figure Who)>();
        for(int i=0;i<People.Folk.Length;i++)all.Add(("folk"+i,People.Folk[i]));
        for(int i=0;i<6;i++){all.Add(("dock"+i,People.Docker(i)));all.Add(("seat"+i,People.Seated(i)));}
        for(int i=0;i<3;i++)all.Add(("farm"+i,People.Farmer(i)));
        for(int i=0;i<4;i++)all.Add(("crane"+i,People.Craneman(i)));
        var root=new Node3D();scene.AddChild(root);
        var watch=System.Diagnostics.Stopwatch.StartNew();long tris=0;
        var men=new List<(string Name,People.Body Man,People.Figure Who)>();
        foreach(var (name,who) in all)men.Add((name,People.Add(root,mats,who,190,name),who));
        foreach(var m in men[..Math.Min(12,men.Count)])for(int l=0;l<4;l++)foreach(var k in new[]{m.Man.Cloth,m.Man.Face})if(l<k.Lods.Length)for(int s=0;s<k.Lods[l].GetSurfaceCount();s++)if(l==0)tris+=k.Lods[l].SurfaceGetArrayIndexLen(s)/3;
        GD.Print($"Люди: {men.Count} сочетаний за {watch.ElapsedMilliseconds} мс, нулевой уровень в среднем {tris/12} треугольников");
        var worst=0f;var seen=new HashSet<string>();
        foreach(var (name,man,who) in men){
            if(man.Cloth.Seated){
                man.Pose(new Motion{Time=3},Transform3D.Identity);continue;
            }
            if(seen.Add("колено"+who.Outfit)){
                // Сгибание колена и размах таза за цикл
                var s=new Straight(26,1.40f*man.Cloth.K,1.32f*Sqrt(man.Cloth.K),0);float lo=9,hi=-9;var text=new System.Text.StringBuilder();
                for(int i=0;i<20;i++){
                    float c=6+i/20f;var b=man.Frames(new Motion{Track=s,Cycle=c,Time=c/s.Rate},s.At(c));Vector3 P(B q)=>b[(int)q]*man.Cloth.J[(int)q];
                    float bend=(P(B.ShinR)-P(B.ThighR)).AngleTo(P(B.FootR)-P(B.ShinR))*57.3f;float y=P(B.Hips).Y;lo=Min(lo,y);hi=Max(hi,y);if(i%2==0)text.Append($"{bend:F0} ");
                }
                if(who.Outfit is "wax" or "cardi" or "kid")GD.Print($"Колено {who.Outfit}: сгиб по десятым цикла {text}градусов, таз ходит на {(hi-lo)*1000:F0} мм");
            }
            foreach(var (mode,track) in new (string,Stretch)[]{("прямо",new Straight(26,1.40f*man.Cloth.K,1.32f*Sqrt(man.Cloth.K),0)),("склон",new Straight(26,1.36f*man.Cloth.K,1.25f*Sqrt(man.Cloth.K),.06f))}){
                var r=Measure(man,track,20f);worst=Max(worst,r.Slip);
                if(seen.Add(who.Outfit+mode))GD.Print($"Стопа {name,-7} {who.Outfit,-8} {mode}: сдвиг в опоре не больше {r.Slip*1000:F2} мм за шаг, средний {r.Mean*1000:F2} мм, скорость до {r.Speed*1000:F1} мм/с, зазор {r.Low*1000:F1}..{r.High*1000:F1} мм, недотяг ноги {r.Miss*1000:F1} мм, шагов {r.Steps}");
            }
        }
        GD.Print($"Contact стоп: худший сдвиг {worst*1000:F2} мм");
        watch.Restart();for(int i=0;i<600;i++)men[i%12].Man.Pose(new Motion{Track=new Straight(26,1.4f,1.3f,0),Cycle=i*.013f,Time=i*.016f},Transform3D.Identity);
        GD.Print($"Поза: {watch.Elapsed.TotalMilliseconds/600*1000:F1} мкс на человека");
        root.Free();
    }
    // Кости выбранных поз в файл: их смотрит Tools/claude/folk/posed.py без запуска игры с окном
    static void Dump(Node3D scene,Materials mats,string path)
    {
        var root=new Node3D();scene.AddChild(root);
        using var file=new System.IO.BinaryWriter(System.IO.File.Create(path));
        void Write(string label,People.Figure who,People.Body man,Func<float,Motion> act,Stretch track,float[] times)
        {
            foreach(float t in times){
                var m=act(t);var at=Transform3D.Identity;
                if(track!=null){m.Track=track;m.Cycle=track.Cycle(t);at=track.At(m.Cycle);}else if(!man.Cloth.Seated){m.Track=new Post();m.Still=true;}
                m.Time=t;for(int k=0;k<30;k++){var q=m;q.Time=t-1+k/30f;if(track!=null)q.Cycle=track.Cycle(q.Time);man.Frames(q,track!=null?track.At(q.Cycle):at);}
                var b=man.Frames(m,at);var h=man.Heads;
                file.Write(label);file.Write(who.Outfit);file.Write(who.Head);foreach(uint c in new[]{who.Coat,who.Pants,who.Accent,who.Skin})file.Write(c);
                foreach(var set in new[]{b,h}){file.Write(set.Length);foreach(var x in set){foreach(var v in new[]{x.Basis.X,x.Basis.Y,x.Basis.Z,x.Origin}){file.Write(v.X);file.Write(v.Y);file.Write(v.Z);}}}
            }
        }
        People.Body Man(People.Figure f)=>People.Add(root,mats,f,190,"dump");
        void Go(string label,People.Figure f,Func<float,Motion> act,bool walk,params float[] times){
            var man=Man(f);float k=man.Cloth.K;Stretch s=walk?new Straight(26,1.38f*k,1.30f*Sqrt(k),0):null;if(s!=null)for(int i=0;i<times.Length;i++)times[i]=(3+times[i])/s.Rate;Write(label,f,man,act,s,times);
        }
        var folk=People.Folk;float[] cyc=[0,.125f,.25f,.375f,.5f,.625f,.75f,.875f];
        Go("walkA",folk[0],t=>new Motion(),true,(float[])cyc.Clone());Go("walkB",folk[1],t=>new Motion(),true,0,.125f,.25f,.375f);Go("walkC",folk[5],t=>new Motion(),true,0,.125f,.25f,.375f);Go("walkD",folk[2],t=>new Motion(),true,0,.125f,.25f,.375f);
        Go("walkE",folk[4],t=>new Motion(),true,0,.125f,.25f,.375f);Go("walkF",folk[11],t=>new Motion(),true,0,.125f,.25f,.375f);
        Go("talk",folk[7],t=>new Motion{Talk=1},false,3,5,7,9);Go("talkF",folk[1],t=>new Motion{Talk=1},false,3,5,7,9);Go("pocket",folk[3],t=>new Motion{Right=Hold.Pocket,Left=Hold.Pocket},false,3,8);
        Go("tablet",People.Docker(1),t=>new Motion{Left=Hold.Point,LeftAt=V(-.150f,1.060f,-.215f),Look=V(-.05f,1.05f,-.42f)},false,3,8);Go("dock",People.Docker(0),t=>new Motion(),true,0,.25f);
        Go("guard",People.Officer(0),t=>new Motion{Right=Hold.Point,RightAt=V(.55f,1.24f+.13f*Sin(t*3.4f),-.36f),Curl=.5f},false,3,3.5f);Go("clerk",People.Officer(1),t=>new Motion{Left=Hold.Point,LeftAt=V(-.125f,1.085f,-.255f),Right=Hold.Point,RightAt=V(.105f,1.130f,-.270f),Look=V(-.04f,1.02f,-.44f),Curl=.55f},false,3,8);
        Go("bike",folk[1],t=>new Motion{Right=Hold.Point,RightAt=V(.258f,1.108f,-.335f),Curl=.9f,Lean=.03f},true,0,.25f);Go("lead",folk[9],t=>new Motion{Left=Hold.Point,LeftAt=V(-.235f,.86f,-.24f),Curl=.9f},true,.125f,.625f);
        Go("mama",folk[10],t=>new Motion{Left=Hold.Point,LeftAt=V(-.275f,.757f,-.07f),Palm=.080f,Curl=.95f},true,0,.25f);Go("kid",folk[11],t=>new Motion{Right=Hold.Point,RightAt=V(.225f,.737f,-.09f),Palm=.075f,Curl=.7f},true,0,.25f);
        Go("lift",People.Seated(1),t=>new Motion(),false,3);Go("crane",People.Craneman(0),t=>new Motion{Lean=.15f,Look=V(0,-7,-4.5f)},false,3);
        Vector3 Rim(float a)=>V(0,1.162f,-.538f)+RX(-.549f)*V(.205f*Sin(a),.205f*Cos(a),0)+V(0,-.012f,.088f);
        Go("tractor",People.Farmer(0),t=>new Motion{Right=Hold.Wheel,Left=Hold.Wheel,RightAt=Rim(1.25f),LeftAt=Rim(-1.25f),Lean=.05f},false,3);
        var pilot=People.Trucker(Tractor.Veldra);var body=Man(pilot);var eye=body.Cloth.Eye;var shaft=RX(-32*Deg);
        foreach(float a in new[]{0f,.5f}){Vector3 Grip(int i)=>eye+V(0,-.392f,-.603f)+shaft*RZ(a)*(V(.220f*i,.018f,0)+V(.012f*i,-.052f,.066f));Write("truck",pilot,body,t=>new Motion{Right=Hold.Wheel,Left=Hold.Wheel,RightAt=Grip(1),LeftAt=Grip(-1)},null,[3f]);}
        GD.Print("Позы записаны");
    }
    sealed class Post:ITrack{public Transform3D At(float c)=>Transform3D.Identity;}
    sealed class Straight(float length,float stride,float speed,float grade):Stretch(length,stride,speed,6,0)
    {
        public override Transform3D At(float c)
        {
            var m=Along(c);float z=m.Dir>0?-m.D:-26+m.D;
            return new((m.Dir>0?Basis.Identity:RY(PI))*RY(PI*m.T),V(0,-z*grade,z));
        }
    }
    readonly record struct Result(float Slip,float Mean,float Speed,float Low,float High,float Miss,int Steps);
    static Result Measure(People.Body man,Stretch path,float seconds)
    {
        float worst=0,sum=0,speed=0,low=9,high=-9,miss=0;int steps=0;
        var j=man.Cloth.J;float heelZ=j[(int)B.FootR].Z+.060f*man.Cloth.K,ballZ=j[(int)B.ToeR].Z;
        var held=new Vector3?[2];var before=new Vector3[2];var mode=new int[2];
        const float dt=1/60f;
        for(int i=0;i<seconds*60;i++){
            float t=i*dt,c=path.Cycle(t);var root=path.At(c);
            var bones=man.Frames(new Motion{Track=path,Cycle=c,Time=t},root);
            for(int s=0;s<2;s++){
                var foot=bones[(int)(s==0?B.FootR:B.FootL)];float x=j[(int)(s==0?B.FootR:B.FootL)].X;
                float phase=Wrap(c+(s==0?0:.5f),1);
                // Точка опоры: пятка в начале, подушечка потом
                int kind=phase<.105f?1:phase<.60f?2:0;
                if(kind!=mode[s]){held[s]=null;mode[s]=kind;if(kind==1)steps++;}
                if(kind==0)continue;
                var p=root*(foot*V(x,0,kind==1?heelZ:ballZ));
                float ground=man.Ground(path,c,s==0?1:-1);
                low=Min(low,p.Y-ground);high=Max(high,p.Y-ground);
                if(held[s] is Vector3 q){
                    float d=Flat(p-q).Length();worst=Max(worst,d);sum+=d;speed=Max(speed,Flat(p-before[s]).Length()/dt);
                }else held[s]=p;
                before[s]=p;
            }
            miss=Max(miss,man.Gait.Missed);
        }
        return new(worst,sum/Max(1,seconds*60),speed,low,high,miss,steps);
    }
}
