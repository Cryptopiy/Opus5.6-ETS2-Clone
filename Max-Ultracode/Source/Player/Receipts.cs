using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.Overlay;
namespace Kammweg;

public partial class Main
{
    void Dialog(float x,float y,float w,float h)
    {
        ui.Box(0,0,ui.W,ui.H,C(0x020914,.654f));
        ui.Card(x,y,w,h,C(0x0b1b2b,.985f),16);
        ui.Card(x,y,w,h,Liner,16,1.35f);
        ui.Line(x+38,y+2,x+137,y+2,Gold,3.8f);
    }
    partial void ConfirmPage()
    {
        bool end=page==Page.Exit;
        float x=ui.Cx-361,y=ui.Cy-162;
        Dialog(x,y,722,324);
        ui.Mark(end?Glyph.Power:Glyph.Document,x+62,y+65,43,Warm,2.4f);
        ui.Label(end?"Закрыть игру?":"Прервать рейс?",x+114,y+64,37,Snow,ui.Blackface);
        string sub=end?"Настройки и последний маршрут сохранятся.":
             requestedJob==-2?"Маршрут снимется. Можно продолжить поездку.":
             "Новый выезд заменит текущий заказ.";
        ui.Label(sub,x+47,y+145,21,Quiet,ui.Medium,0,633);
        Button(x+46,y+236,302,end?"Выйти":"Прервать",0,row==0);
        Button(x+374,y+236,302,"Назад",1,row==1);
    }
    partial void FinishPage()
    {
        var job=Waybill.Offers[lastJob];
        float x=ui.Cx-357,y=ui.Cy-335;
        Dialog(x,y,714,670);
        ui.Mark(Glyph.Check,x+68,y+71,41,Gold,3.32f);
        ui.Ring(x+68,y+71,31,Gold,2.37f);
        ui.Label("Груз доставлен",x+125,y+68,42,Snow,ui.Blackface);
        ui.Label(job.Origin+"   →   "+job.City,x+48,y+149,25,Warm,ui.Bold,0,614);
        ui.Line(x+48,y+193,x+664,y+193,Rule);
        void Value(string label,string text,int line){
            float j=y+232+line*46;
            ui.Label(label,x+48,j,19,Quiet,ui.Medium);
            ui.Label(text,x+664,j,20,Snow,ui.Bold,1,421);
        }
        Value("Груз",job.Cargo+"    ·    "+job.Tons+" т",0);
        Value("Путь",Instruments.Distance(way.Travel),1);
        Value("Время",TimeString(way.Elapsed),2);
        Value("Всего доставок",profile.Delivered.ToString(),3);
        ui.Line(x+48,y+410,x+664,y+410,Rule);
        Button(x+48,y+467,611,"Продолжить поездку",0,row==0);
        Button(x+48,y+540,611,"Выбрать рейс",1,row==1);
        Button(x+48,y+613,611,"Главное меню",2,row==2);
    }
}
