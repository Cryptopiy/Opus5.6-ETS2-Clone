using Godot;
using System;
namespace Kammweg;

public partial class Main
{
    static readonly string[] QualityName=["Низкая","Средняя","Высокая","Очень высокая"];
    static readonly string[] BodyLabels=["Шторный тент","Цистерна","Контейнеровоз","Низкорамник"];
    static readonly string[] Wipers=["Датчик дождя","Выключены","Обычный ход","Быстрый ход"];
    static readonly string[] Beams=["Автоматически","Выключены","Ближний","Дальний"];
    static readonly string[] Hints=["Выкл.","Кратко","Постоянно"];
    static readonly string[] SettingLabels=["Графика","Режим картинки","Полный экран","Трафик","ДТП на А 82",
        "Качание в кабине","Угол обзора в кабине","Чувствительность мыши","Общая громкость","Двигатель","Погода и капли",
        "Панель в кабине","Подсказки","Управление","Об игре"];
    static readonly string[] FilmLabels=["Место","Погода","Время","Тягач","Прицеп","Трафик","Камера","Автопилот","Старт",
        "Ехать по съездам","Качание в кабине","Без интерфейса","Замедление"];
    static string NameOf(Garage unit)
    {
        var spec=Catalog.Vehicle(unit.Tractor);
        return (int)unit.Tractor switch {0=>"Veldra ",1=>"Rovant ",_=>"Brannar "}+spec.Series;
    }
    void TrimOption(int delta,int pick)
    {
        int angle=-1;
        switch(row){
            case 0:draft.Select((Tractor)Cycle((int)draft.Tractor+delta,3));angle=0;break;
            case 1:
                if(LockedTrailer)return;
                draft.Trailer=(Body)Cycle((int)draft.Trailer+delta,4);angle=1;break;
            case 2:
                int id=pick>=0?pick:Cycle(Array.IndexOf(Catalog.Tones,draft.Paint)+delta,Catalog.Tones.Length);
                draft.Paint=Catalog.Tones[id];
                rig.Repaint(draft.Paint);
                if(stage.Framing!=0&&stage.Framing!=4){stage.Framing=0;stage.Home();}
                return;
            case 3:draft.Hub=(Hub)Cycle((int)draft.Hub+delta,3);angle=2;break;
            case 4:draft.RoofLamps=!draft.RoofLamps;angle=4;break;
            case 5:draft.Bar=!draft.Bar;angle=0;break;
            case 6:draft.Beacon=!draft.Beacon;angle=4;break;
            case 7:
                int cab=Cycle((!draft.Personal?2:draft.Gloves?1:0)+delta,3);
                draft.Personal=cab<2;draft.Gloves=cab==1;
                stage.Refresh(draft);
                stage.Framing=5;
                stage.Home();InspectInterior(true);
                return;
            default:return;
        }
        rig.Build(draft);
        stage.Refresh(draft);
        if(angle>=0&&angle!=stage.Framing){stage.Framing=angle;stage.Home();}
    }
    // On the proving lane the rows for traffic and slip roads choose the arrangement and the speed.
    static readonly string[] TestLabels=["","","","","","Удар","","","Разгон","Скорость"];
    bool EnabledOption(int id)=>true;
    void FilmOption(int delta)
    {
        if(!EnabledOption(row))return;
        switch(row){
            case 0:shot.Select(Cycle(shot.Site+delta,SceneSetup.Sites.Length));changeSite=true;break;
            case 1:
                shot.Weather=(SkyMode)Cycle((int)shot.Weather+delta,8);
                if(shot.Weather==SkyMode.Sunrise)shot.Time=Hour.Early;
                break;
            case 2:
                shot.Time=(Hour)Cycle((int)shot.Time+delta,7);
                if(shot.Weather==SkyMode.Sunrise)shot.Weather=SkyMode.Variable;
                break;
            case 3:shot.Unit.Select((Tractor)Cycle((int)shot.Unit.Tractor+delta,3));break;
            case 4:shot.Unit.Trailer=(Body)Cycle((int)shot.Unit.Trailer+delta,4);break;
            case 5:
                if(shot.Spot.Wall)shot.Hit=(Strike)Cycle((int)shot.Hit+delta,4);
                else shot.Traffic=Cycle(shot.Traffic+delta,5);
                changeSite|=shot.Spot.Wall;
                break;
            case 6:
                shot.View=(Viewpoint)Cycle((int)shot.View+delta,shot.Spot.Wall?10:9);
                break;
            case 7:shot.Auto=!shot.Auto;break;
            case 8:
                if(shot.Spot.Wall)shot.Launch=Cycle(shot.Launch+delta,2);
                else{shot.StartSpeed=Cycle(shot.StartSpeed+delta,4);changeSite=true;}
                break;
            case 9:
                if(shot.Spot.Wall)shot.Force=Cycle(shot.Force+delta,Trial.Speeds.Length);
                else shot.Ramps=!shot.Ramps;
                break;
            case 10:shot.Motion=!shot.Motion;break;
            case 11:shot.Clear=!shot.Clear;return;
            case 12:profile.TimeRate=Cycle(profile.TimeRate+delta,Speeds.Length);return;
            default:return;
        }
        previewTime=changeSite?.32f:row==6?.002f:.13f;
    }
    void Setting(int delta)
    {
        int Level(int k)=>Math.Clamp(k+delta*5,0,100);
        switch(row){
            case 0:profile.Quality=Cycle(profile.Quality+delta,4);break;
            case 1:profile.Render=Cycle(profile.Render+delta,Scales.Length);break;
            case 2:Full(!profile.Fullscreen);break;
            case 3:profile.Traffic=Cycle(profile.Traffic+delta,5);ResetFlow();break;
            case 4:profile.Event=!profile.Event;ResetFlow();break;
            case 5:
                profile.Motion=!profile.Motion;
                if(demonstration)profile.Scene.Motion=profile.Motion;
                break;
            case 6:profile.Field=Math.Clamp(profile.Field+delta,48,79);break;
            case 7:profile.Mouse=Math.Clamp(profile.Mouse+delta*5,25,200);break;
            case 8:profile.Sound=Level(profile.Sound);break;
            case 9:profile.Motor=Level(profile.Motor);break;
            case 10:profile.Rain=Level(profile.Rain);break;
            case 11:profile.Dashboard=!profile.Dashboard;break;
            case 12:profile.Help=Cycle(profile.Help+delta,3);break;
            default:return;
        }
        Configure();
    }
    void ResetFlow()
    {
        if(driving&&!car.InTest){
            traffic.Reset(station,profile.Traffic,profile.Event);
            way.Closure=profile.Event;way.Update();
        }
    }
}
