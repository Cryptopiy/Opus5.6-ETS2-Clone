using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.Overlay;
namespace Kammweg;

public partial class Main
{
    static readonly Color Readout=C(0x0b121e,.858f),Liner=C(0xbcd0dd,.4f);
    partial void DriveOverlay()
    {
        if(Arming||armed>0){LanePage(Arming?1:armed/.45f);if(Arming)return;}
        if(clean)return;
        if(photo){
            PhotoPlate();
        }else{
            if(!InCab||profile.Dashboard)SpeedPlate();
            if(car.InTest)CrashPlate();
            else if(!InCab)Navigation();
            if(slow||frozen){
                var text=frozen?"Пауза  ·  F6":$"× {Rate:0.###}     F7";
                ui.Card(35,31,168,45,Readout);
                ui.Label(text,119,53,18,Warm,ui.Bold,.5f);
            }
            if(camera.Drone){
                ui.Card(ui.W-273,31,238,45,Readout);
                ui.Mark(Glyph.Movie,ui.W-244,53,25,Snow);
                ui.Label($"Полёт   {camera.SpeedMs:0.##} м/с",ui.W-219,53,18,Snow,ui.Medium);
            }
            bool show=profile.Help==2||profile.Help>0&&sinceStart<8.2f&&!demonstration;
            if(show&&!camera.Drone&&messageTime<=0&&!(slow||frozen)&&!car.InTest){
                float x=ui.Cx-339;
                ui.Card(x,31,678,49,Readout,8);
                x=ui.Hint("WASD","Вождение",x+19,56)+26;
                x=ui.Hint("1 – 9","Камеры",x,56)+26;
                x=ui.Hint("O","Автопилот",x,56)+26;
                ui.Hint("F1","Клавиши",x,56);
            }
            if(way.Active){
                float x=37,y=ui.H-119;
                if(InCab&&!profile.Dashboard)y+=75;
                ui.Card(x,y-18,265,36,Readout,6);
                ui.Mark(Glyph.Flag,x+20,y,20,Warm);
                ui.Label(Route.Names[way.Display],x+39,y,16,Snow,ui.Bold,0,130);
                ui.Label(Instruments.Distance(way.Remaining),x+248,y,16,Gold,ui.Bold,1);
                ui.Box(x+4,y+17,Math.Clamp(257*(1-way.Remaining/Max(1,way.StartLength)),0,257),2,Gold);
            }
        }
        if(messageTime>0&&profile.Help>0){
            float w=Max(270,Max(ui.Size(message,20,ui.Bold),ui.Size(secondLine,16,ui.Medium))+63);
            w=Min(w,ui.W-590);
            float x=ui.Cx-w*.5f,top=Max(27,ui.Cy-407);
            bool line=secondLine.Length>0;
            ui.Card(x,top,w,line?77:49,Readout,8);
            ui.Box(ui.Cx-31,top,62,2,Gold);
            ui.Label(message,ui.Cx,top+24,20,PaperWhite,ui.Bold,.5f,w-26);
            if(line)ui.Label(secondLine,ui.Cx,top+52,16,Quiet,ui.Medium,.5f,w-24);
        }
    }
    void SpeedPlate()
    {
        const float x=35;
        float y=ui.H-61;
        ui.Card(x,y-31,264,64,Readout,11);
        ui.Card(x,y-31,264,64,Liner,11,1.3f);
        ui.Box(x+6,y+31,242,2.4f,C(0x46525c));
        ui.Box(x+6,y+31,ClampRpm(),2.4f,car.Rpm>1940?C(0xff6a44):Gold);
        ui.Label($"{car.Speed:0}",x+64,y-1,45,Snow,ui.Figures,1);
        ui.Label("км/ч",x+71,y+6,16,Quiet,ui.Medium);
        ui.Line(x+123,y-20,x+123,y+18,Liner);
        string gear=car.Handbrake?"P":car.Reverse?"R":!car.EngineRunning?"N":"A"+car.Gear;
        ui.Label(gear,x+163,y,26,car.Handbrake?Warm:Snow,ui.Medium,.5f);
        ui.Line(x+201,y-20,x+201,y+18,Liner);
        var tone=car.Autodrive?Gold:C(0x90a1b0);
        ui.Mark(Glyph.Drive,x+232,y,32,tone,1.85f);
        if(car.Autodrive){
            ui.Ring(x+245,y+11,8,Gold);ui.Mark(Glyph.Check,x+245,y+11,11,Ink,2.15f);
        }
        bool left=car.Hazard||car.Left,right=car.Hazard||car.Right;
        if(left||right||!car.EngineRunning||car.Handbrake){
            ui.Card(x+275,y-24,112,49,Readout,7);
            var active=car.FlashOn?C(0x55fa9d):C(0x2d7647);
            if(left)ui.Mark(Glyph.Back,x+296,y,23,active,2.87f);
            if(right)ui.Mark(Glyph.Arrow,x+364,y,23,active,2.87f);
            if(car.Handbrake||!car.EngineRunning){
                var lamp=C(0xff684e);
                if(car.Handbrake){ui.Ring(x+329,y,13,lamp,2);ui.Label("P",x+329,y,16,lamp,ui.Bold,.5f);}
                else ui.Mark(Glyph.Power,x+329,y,26,lamp,2.23f);
            }
        }
    }
    float ClampRpm()=>Math.Clamp((car.Rpm-410)/(2200-410f)*242,0,242);
    void Navigation()
    {
        float x=ui.W-356,y=ui.H-227;
        ui.Card(x,y,322,198,Readout,9);
        ui.Card(x,y,322,198,Liner,9,1.23f);
        var here=new Rect2(x+5,y+46,312,146);
        cab.Instruments.MapUnit.Paint(ui.Paper,road,car,way,here,air.Night>.56f,true);
        string title=way.Banner;
        var caution=way.Hint==Instruction.Caution;
        float mid=y+23;
        if(way.Hint is Instruction.Caution or Instruction.GentleLeft or Instruction.Merge)
            ui.Mark(Glyph.Back,x+24,mid,24,caution?Gold:Snow);
        else if(way.Hint is Instruction.Depart or Instruction.GentleRight)
            ui.Mark(Glyph.Arrow,x+24,mid,24,Snow);
        else ui.Mark(way.Hint==Instruction.Deliver?Glyph.Flag:Glyph.Pin,x+24,mid,23,Gold);
        ui.Label(title,x+45,mid,17,caution?Warm:Snow,ui.Bold,0,175);
        ui.Label(Instruments.Distance(way.ActionIn),x+304,mid,17,Snow,ui.Medium,1,80);
        float sx=x+279,sy=y+155;
        ui.Ring(sx,sy,26,Readout);ui.Ring(sx,sy,24,C(0xc52020));ui.Ring(sx,sy,19,PaperWhite);
        ui.Label(way.Limit.ToString(),sx,sy-1,21,Ink,ui.Blackface,.5f);
    }
    void CrashPlate()
    {
        bool hit=car.Impacted;
        float x=ui.W-347,y=ui.H-117;
        ui.Card(x,y,312,90,Readout,10);
        ui.Card(x,y,312,90,Liner,10,1.2f);
        ui.Label(hit?"Скорость удара":"До блока",x+18,y+25,18,Snow,ui.Medium);
        ui.Label(hit?$"{car.ImpactSpeed*3.6f:0.0} км/ч":Instruments.Distance(way.ActionIn),x+291,y+25,21,Warm,ui.Bold,1);
        ui.Hint("Backspace","Повторить разгон",x+17,y+61);
    }
    void PhotoPlate()
    {
        if(grids){
            for(int i=1;i<=2;i++){
                ui.Line(ui.W*i/3,0,ui.W*i/3,ui.H,C(0xffffff,.438f));
                ui.Line(0,ui.H*i/3,ui.W,ui.H*i/3,C(0xffffff,.438f));
            }
        }
        float x=ui.Cx-649,y=ui.H-68;
        ui.Card(x,y-26,1298,82,Readout,11);
        ui.Mark(Glyph.Aperture,x+34,y,27,Gold);
        ui.Label("Фоторежим",x+63,y,19,Snow,ui.Bold);
        ui.Label($"Экспозиция   {ev:+0.0;-0.0;0} EV",x+241,y,17,Quiet,ui.Medium);
        ui.Label(iris==0?"Глубина резкости   ∞":$"Фокус   {focus:0.00} м    ·    Размытие {iris}",x+481,y,17,Quiet,ui.Medium);
        ui.Label($"Угол   {lens.Fov:0}°",x+828,y,17,Quiet,ui.Medium);
        ui.Label("G   Сетка        F4   Вернуться",x+1269,y,17,Snow,ui.Medium,1);
        float u=x+23; y+=33;
        u=ui.Hint("U I","Экспозиция",u,y)+28;
        u=ui.Hint("F","Глубина",u,y)+28;
        u=ui.Hint("[ ]","Фокус",u,y)+28;
        u=ui.Hint("Y","На тягач",u,y)+28;
        u=ui.Hint("8","Полёт",u,y)+28;
        u=ui.Hint("F2","Скрыть панель",u,y)+28;
        ui.Hint("F5","Сохранить PNG",u,y,true);
    }
}
