using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.Overlay;
namespace Kammweg;

public partial class Main
{
    static readonly string[] Notes=[
        "Качество теней, отражений и зеркал",
        "«Игра» — плавная езда с FSR 2, «Съёмка» — родное разрешение для записи",
        "F11 переключает режим окна",
        "Задаёт число попутных и встречных машин",
        "Правая полоса перекрыта у Весткрайца",
        "Влияет на инерцию головы и вибрацию от двигателя",
        "Угол по вертикали. Стандартное значение 62°",
        "Скорость поворота камеры",
        "Все звуки игры",
        "Дизель, переключения и турбина",
        "Осадки, стёкла, ветер и гром",
        "Скорость и передача в левом нижнем углу",
        "Памятка при старте и сообщения о действиях",
        "Две страницы быстрых клавиш",
        "Авторы ресурсов и лицензии"];
    partial void SettingPage()
    {
        float y=ui.Cy-450,left=35,width=554;
        Shade(0,width);
        Section("Настройки",width);
        for(int i=0;i<15;i++){
            int group=i<=4?0:i<=7?1:i<=10?2:3;
            float line=y+216+i*40+group*9;
            if(i>=13){
                bool selected=row==i;
                var col=selected?Warm:Snow;
                if(selected)ui.Box(left-12,line-20,width-50,39,C(0xffbb29,.13f));
                ui.Label(SettingLabels[i],left,line,18,col,selected?ui.Bold:ui.Medium);
                ui.Arrow(width-left-16,line,1,col,.88f);
                ui.Line(left,line+20,width-left,line+20,Rule);
                ui.Hit(left-4,line-21,width-60,40,i);
                continue;
            }
            string val=i switch {
                0=>QualityName[profile.Quality],
                1=>$"{ScaleNames[profile.Render]} · {Scales[profile.Render]*100:0} %",
                3=>Flow.Names[profile.Traffic],6=>profile.Field+"°",
                7=>profile.Mouse+" %",8=>profile.Sound+" %",9=>profile.Motor+" %",
                10=>profile.Rain+" %",12=>Hints[profile.Help],_=>""};
            bool? toggle=i switch{2=>profile.Fullscreen,4=>profile.Event,5=>profile.Motion,11=>profile.Dashboard,_=>null};
            Selector(i,SettingLabels[i],val,left,line,width-2*left,40,257,18,null,toggle);
        }
        ui.Gradient(width,ui.H-194,ui.W-width,142,C(0x07121d,0),C(0x06121e,.87f));
        ui.Label(Notes[row],width+43,ui.H-112,21,PaperWhite,ui.Medium,0,ui.W-width-85,true);
        BottomBar("Выбрать","Пункт");
        ui.Label("Изменения сохраняются автоматически",ui.W-36,ui.H-31,16,Quiet,ui.Medium,1);
    }
    static readonly (string name,string text)[][] Bindings=[
        [ ("W / S","Газ и тормоз"),("A / D","Руль влево и вправо"),("Стрелки","Управление при любой камере"),
          ("Пробел","Тормоз на время нажатия"),("P","Стояночный тормоз"),
          ("R","Передний или задний ход после остановки"),("E","Запуск и остановка дизеля"),("H","Пневматический гудок"),
          ("[  ]","Левый и правый поворотники"),("K","Аварийная сигнализация"),("L / B","Фары / маячки"),("V","Режим дворников") ],
        [ ("O","Включить или отключить автопилот"),("+  −","Изменить заданную скорость"),("T","Выбрать съезды или главную дорогу"),
          ("M","Карта и пункт назначения"),("J","Список рейсов"),("G","Гараж"),("N","Панель скорости в кабине"),
          ("Backspace","Вернуть на полосу или повторить съёмку"),
          ("Esc","Пауза / возврат"),("F3 / F4","Съёмка / фоторежим"),
          ("F11","Полный экран"),("F12","Папка фотографий") ],
        [ ("1 / 2 / 3","Кабина / за фурой / спереди"),("4 / 5","У колеса / на крыше"),("6 / T","Штатив у обочины / панорама за фурой"),
          ("7 / 8 / 9","Облёт / полёт / за прицепом"),("0","Камера у барьера в краш-тесте"),("Пробел в меню","Примерить ракурс в гараже или съёмке"),
          ("ЛКМ / ПКМ","Осмотреться / закрепить обзор мышью"),("Home / СКМ","Вернуть взгляд вперёд"),("Колесо / Z","Зум / удерживать для приближения"),
          ("Ctrl + колесо","Удалить или приблизить внешнюю камеру"),("X / C","Выглянуть из окна / оглянуться"),
          ("PgUp / PgDn","Поднять или опустить голову") ],
        [ ("F2 / F5","Скрыть интерфейс / сохранить чистый кадр"),("F6 / F7","Пауза времени / замедление"),
          ("Shift + F7","Выбрать скорость замедления"),("F8","Включить или убрать качание в кабине"),
          ("F9 / F10","Погода / время суток. Shift меняет порядок"),("WASD / Q E","Полёт / высота свободной камеры"),
          ("Shift / Ctrl","Ускорить полёт / точный ход"),("+  −","Скорость полёта или облёта"),(",  .","Крен свободной камеры"),
          ("G / U I","Фоторежим. Сетка / экспозиция"),("F / [ ]","Фоторежим. Размытие / ручной фокус"),
          ("Y","Фоторежим. Навести фокус на тягач") ]
    ];
    partial void HelpPage()
    {
        ui.Box(0,0,ui.W,ui.H,C(0x050f1c,.89f));
        float x=ui.Cx-712,top=ui.Cy-450;
        ui.Logo(x,top+42,.64f);
        ui.Label("Управление",x,top+149,47,Snow,ui.Blackface);
        ui.Label("Используйте клавиши по расположению латинских букв",x+1424,top+155,17,Quiet,ui.Medium,1);
        for(int col=0;col<2;col++){
            int group=helpSheet*2+col;
            string section=group switch{0=>"За рулём",1=>"Маршрут и меню",2=>"Ракурсы",_=>"Съёмка и фото"};
            float left=x+col*743;
            ui.Line(left,top+190,left+678,top+190,Rule);
            ui.Label(section,left,top+226,23,Gold,ui.Bold);
            for(int i=0;i<Bindings[group].Length;i++){
                var a=Bindings[group][i];
                float y=top+279+i*42;
                ui.Keycap(a.name,left,y,61);
                ui.Label(a.text,left+168,y,18,Snow,ui.Medium,0,506);
            }
        }
        ui.Line(x,top+778,x+1421,top+778,Rule);
        ui.Label(helpSheet==0?"01   /   02      Вождение":"02   /   02      Камеры",x,top+808,17,Quiet,ui.Medium);
        ui.Hit(x+834,top+780,583,50,-6);
        ui.Label(helpSheet==0?"Камеры и съёмка    →":"←    Вождение",x+1420,top+808,19,Gold,ui.Bold,1);
        BottomBar("Вернуться","","Страница","← →");
        ui.Hit(366,ui.H-59,210,56,-6);
    }
    partial void CreditsPage()
    {
        ui.Box(0,0,ui.W,ui.H,C(0x051224,.90f));
        float x=ui.Cx-550,y=ui.Cy-450;
        ui.Logo(x,y+87,1.08f,true);
        ui.Label("Дальние рейсы",x,y+266,47,Snow,ui.Blackface);
        ui.Label("Версия "+ProjectSettings.GetSetting("application/config/version").AsString(),x+1069,y+325,19,Quiet,ui.Medium,1);
        ui.Label("Составы и география вымышлены. Длина основного кольца 30 км.",x,y+325,21,Quiet,ui.Medium);
        ui.Line(x,y+389,x+1069,y+389,Rule);
        string[] labels=["Технологии","Данные о рельефе и снимки","Материалы и панорамы","Шрифты","Звуки","Сведения и лицензии"];
        string[] values=["Godot Engine 4.8  ·  .NET 10","© swisstopo   ·   © Kartverket  (NLOD 2.0)   ·   рельеф изменён для игры","Poly Haven  ·  CC0",
            "Golos Text, Barlow Condensed, EB Garamond   /   SIL OFL","Freesound  ·  CC0,  остальное синтезировано для игры","Папка Licenses рядом с Kammweg.exe"];
        for(int i=0;i<labels.Length;i++){
            float pos=y+442+55*i;
            ui.Label(labels[i],x,pos,19,Quiet,ui.Medium);
            ui.Label(values[i],x+408,pos,20,Snow,ui.Bold,0,661);
        }
        BottomBar("Назад","");
    }
}
