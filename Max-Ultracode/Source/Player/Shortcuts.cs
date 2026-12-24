using Godot;
using System;
using static System.MathF;
namespace Kammweg;

public partial class Main
{
    void ChooseAngle(Viewpoint view)
    {
        if(view==Viewpoint.Impact&&!car.InTest){camera.Centre();return;}
        if(view==Viewpoint.Axle&&camera.Kind==view)camera.Side=-camera.Side;
        camera.Select(view);
        string sub=view switch{
            Viewpoint.Roadside=>camera.AutoPan?"T   Остановить панораму":"6   Переставить   ·   T   Вести машину",
            Viewpoint.Circle=>"+ / −   Скорость облёта",
            Viewpoint.Free=>"WASD   Полёт    Q / E   Высота    + / −   Скорость",
            Viewpoint.Axle=>"4   Сменить сторону",
            Viewpoint.Seat=>"X   Выглянуть     Home   Вернуть взгляд",_=>""};
        Notify(Director.Names[(int)camera.Kind],sub,profile.Help==0?.79f:2.05f);
    }
    void CameraStep(int delta)
    {
        if(camera.Drone){
            camera.SetSpeed(delta);
            Notify($"Полёт   {camera.SpeedMs:0.##} м/с","Shift   Ускориться     Ctrl   Точный ход",1.3f);
        }else if(camera.Kind==Viewpoint.Circle){
            camera.Rate=Math.Clamp(camera.Rate+delta*.25f,-4,4);
            Notify($"Облёт   × {camera.Rate:0.##}");
        }else{
            profile.Limit=Math.Clamp(profile.Limit+delta*2,32,104);
            car.Cruise=profile.Limit;
            Notify("Автопилот   "+profile.Limit+" км/ч","На поворотах скорость снижается");
        }
    }
    void OnRoadKey(Key key,bool control,bool shift)
    {
        if(PhotoKey(key))return;
        if(key>=Key.Key1&&key<=Key.Key9){ChooseAngle((Viewpoint)(key-Key.Key1));return;}
        int n=shift?-1:1;
        switch(key){
            case Key.Key0:ChooseAngle(Viewpoint.Impact);break;
            case Key.Tab:ChooseAngle((Viewpoint)Cycle((int)camera.Kind+n,car.InTest?10:9));break;
            case Key.Escape:
                if(photo){LeavePhoto();break;}
                if(mouseLock){ToggleMouse();break;}
                Open(Page.Pause);break;
            case Key.F1:Open(Page.Help);break;
            case Key.F2:clean=!clean;messageTime=0;break;
            case Key.F3:LeavePhoto();Open(Page.Shoot);break;
            case Key.F4:TogglePhoto();break;
            case Key.F6:
                if(photo)LeavePhoto();
                frozen=!frozen;Notify(frozen?"Время остановлено":"Время запущено","F6   Пуск / пауза",1.45f);
                break;
            case Key.F7:
                if(shift||control){profile.TimeRate=Cycle(profile.TimeRate+(control?-1:1),4);slow=true;}
                else slow=!slow;
                Notify(slow?$"Замедление   × {Rate:0.###}":"Обычная скорость",slow?"Shift + F7   Выбрать скорость":"");break;
            case Key.F8:
                cab.Motion=!cab.Motion;
                if(demonstration)profile.Scene.Motion=cab.Motion;else profile.Motion=cab.Motion;
                Notify(cab.Motion?"Подвеска и инерция головы":"Стабилизация камеры");break;
            case Key.F9:
                var climate=(SkyMode)Cycle((int)air.Mode+n,8);
                air.Set(climate,air.Time,control);
                Notify(Atmosphere.Modes[(int)air.Mode],Atmosphere.Times[(int)air.Time]);break;
            case Key.F10:
                var hour=(Hour)Cycle((int)air.Time+n,7);
                air.Set(air.Mode==SkyMode.Sunrise?SkyMode.Variable:air.Mode,hour);
                Notify(Atmosphere.Times[(int)hour],Atmosphere.Modes[(int)air.Mode]);break;
            case Key.F12:OpenFolder();break;
            case Key.Home:case Key.Kp5:camera.Centre();break;
            case Key.Minus:case Key.KpSubtract:CameraStep(-1);break;
            case Key.Plus:case Key.Equal:case Key.KpAdd:CameraStep(1);break;
            case Key.T:
                if(camera.Kind==Viewpoint.Roadside){
                    camera.Track(!camera.AutoPan);
                    Notify(camera.AutoPan?"Панорама за машиной":"Штатив зафиксирован");
                }else{car.TakeRamps(!car.Ramps);Notify(car.Ramps?"По съездам":"По главной дороге");}
                break;
            case Key.N:
                profile.Dashboard=!profile.Dashboard;
                Notify(profile.Dashboard?"Панель скорости в кабине":"Только штатные приборы");
                break;
            case Key.M:if(car.InTest)NextTake(n,0);else{LeavePhoto();Open(Page.Map,way.Active?0:way.Display);}break;
            case Key.J:if(car.InTest)NextTake(0,n);else{LeavePhoto();Open(Page.Dispatch);}break;
            case Key.G:Open(Page.Garage);break;
            case Key.O:
                car.Pilot(!car.Autodrive);
                Notify(car.Autodrive?"Автопилот":"Ручное управление",
                    car.Autodrive?"+ / −   Скорость    T   Съезды    O   Выключить":"W A S D   Вождение");break;
            case Key.Backspace:
                LeavePhoto();
                if(demonstration&&!car.InTest){
                    shot=profile.Scene.Copy();
                    changeSite=true;
                    Preview();Action();
                }else RestartSection();
                break;
            case Key.B:
                if(!car.Build.Beacon&&car.Build.Trailer!=Body.Lowbed){Notify("Маячки можно установить в гараже");return;}
                rig.Beacons=!rig.Beacons;
                Notify(rig.Beacons?"Маячки включены":"Маячки выключены");break;
            case Key.L:cab.Lights=(cab.Lights+1)%4;Notify("Фары   ·   "+Beams[cab.Lights]);break;
            case Key.V:cab.Wiping=(cab.Wiping+1)%4;Notify("Дворники   ·   "+Wipers[cab.Wiping]);break;
            case Key.Bracketleft:car.Signal(-1);break;
            case Key.Bracketright:car.Signal(1);break;
            case Key.K:car.Signal(0);break;
            case Key.P:
                car.Pilot(false);car.Handbrake=!car.Handbrake;
                Notify(car.Handbrake?"Стояночный тормоз":"Тормоз отпущен");break;
            case Key.R:
                if(car.Speed>2){Notify("Остановитесь для переключения");break;}
                car.Direction();
                Notify(car.Reverse?"Задний ход":"Передний ход");
                break;
            case Key.E:
                if(camera.Drone||car.Impacted)break;
                car.Pilot(false);car.EngineRunning=!car.EngineRunning;
                Notify(car.EngineRunning?"Запуск двигателя":"Двигатель выключен");break;
            case Key.F:ToggleMouse();break;
        }
    }
}
