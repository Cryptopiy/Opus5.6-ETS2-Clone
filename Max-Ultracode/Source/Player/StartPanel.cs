using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.Overlay;
namespace Kammweg;

public partial class Main
{
    partial void GaragePage();
    partial void ShootPage();
    partial void MapPage();
    partial void DriveOverlay();
    partial void SettingPage();
    partial void HelpPage();
    partial void CreditsPage();
    partial void FinishPage();
    partial void ConfirmPage();
    void DisplayPage()
    {
        if(quit>0||photoDelay>0)return;
        switch(page){
            case Page.Loading:LoadingPage();break;
            case Page.Pause:case Page.Home:FrontPage();break;
            case Page.Garage:GaragePage();break;
            case Page.Shoot:ShootPage();break;
            case Page.Dispatch:case Page.Map:MapPage();break;
            case Page.Drive:DriveOverlay();break;
            case Page.Settings:SettingPage();break;
            case Page.Help:HelpPage();break;
            case Page.Credits:CreditsPage();break;
            case Page.Arrival:FinishPage();break;
            case Page.Exit:case Page.Abandon:ConfirmPage();break;
        }
    }
    static readonly string[] Tasks=["Запуск","Свет и материалы","Рельеф и города","Подготовка трассы",
        "Погода и вода","Мастерская","Трафик","Выезд"];
    void LoadingPage()
    {
        ui.Gradient(0,0,ui.W,ui.H,C(0x102337),C(0x060e18));
        float x=ui.Cx-238,y=ui.Cy-101;
        ui.Logo(x,y,1.05f,true);
        float ty=y+167;
        ui.Box(x,ty,475,3,Rule);
        ui.Box(x,ty,475*(loading+1)/8,3,Gold);
        ui.Label(Tasks[loading],x,ty+36,17,Quiet,ui.Medium);
        ui.Label($"{loading+1:D2}   /   08",x+475,ty+36,17,Quiet,ui.Medium,1);
        ui.Label("Рельеф и аэрофотосъёмка   © swisstopo     ·     Рельеф фьорда   © Kartverket  (NLOD 2.0)",ui.Cx,ui.H-40,14,Quiet,ui.Text,.5f);
    }
    void FrontPage()
    {
        bool home=page==Page.Home;
        float y=ui.Cy-450,left=54;
        ui.Gradient(0,0,764,ui.H,C(0x041324,.965f),C(0x061325,0),true);
        ui.Gradient(0,0,612,ui.H,C(0x071626,.86f),C(0x041727,0),true);
        if(!home)ui.Box(0,0,ui.W,ui.H,C(0x091323,.36f));
        ui.Gradient(0,ui.H-182,ui.W,182,C(0x021228,0),C(0x030f20,.96f));
        ui.Gradient(0,0,ui.W,183,C(0x05172c,.31f),C(0x05172c,0));
        ui.Logo(left+2,y+56,home?1.115f:.84f,home);
        ui.Gradient(left,y+(home?177:143),507,1.6f,C(0xc3d2e0,.58f),C(0xe4f0ff,0),true);
        if(!home)ui.Label("Пауза",left+3,y+193,43,Snow,ui.Blackface);
        float spacing=home?69:64,cy=y+(home?289-(Rows-6)*28:266);
        for(int i=0;i<Rows;i++){
            float pos=cy+i*spacing;
            var item=MenuItems[i+FirstItem];bool active=i==row;
            var tint=active?Ink:PaperWhite;
            if(active)ui.Tag(left,pos-spacing*.5f,377,spacing,cut:22);
            ui.Mark(item.Icon,left+41,pos,active?43:39,tint,active?2.45f:1.75f);
            ui.Label(item.Label,left+88,pos,active?33:28,tint,active?ui.Blackface:ui.Medium,0,active?225:273,!active);
            if(active)ui.Mark(Glyph.Arrow,left+327,pos,37,tint,2.7f);
            ui.Hit(left,pos-spacing*.5f,373,spacing,i);
        }
        float bottom=ui.H-109,right=ui.W-left;
        var truck=Catalog.Vehicle((driving?car.Build:profile.Unit).Tractor);
        string sub=home?"Ш Т А Й Н Й О Х     /     А Л Ь П Ы":Route.Names[(int)Route.Area(station)].ToUpperInvariant();
        ui.Label(truck.Name+"   "+truck.Series,right,bottom-27,28,PaperWhite,ui.Brand,1,578,true);
        ui.Label(sub,right,bottom+9,13,PaperWhite,ui.Medium,1,556,true);
        if(profile.Delivered>0)ui.Label($"Доставлено грузов    {profile.Delivered}     /     {profile.TotalMetres/1000:0.0} км",left+7,bottom,18,Quiet,ui.Medium);
        float foot=ui.H-62;
        ui.Line(39,foot,ui.W-39,foot,C(0xf0faff,.35f));
        ui.Mark(Glyph.Pin,left+12,foot+31,23,PaperWhite);
        var last=profile.Last;
        string text=home?"Штайнйох      /      30 км":car.InTest?"Испытательная прямая":way.Active?way.Load.Cargo:
            demonstration?"Съёмка     /     "+profile.Scene.Spot.Name:"Свободная поездка";
        if(home&&row==0&&last!=null){
            text=last.Job>=0?$"{Waybill.Offers[last.Job].Origin}   →   {Waybill.Offers[last.Job].City}     /     {Instruments.Distance(last.Remaining)}":
                Route.Names[(int)Route.Area(last.Station)]+"     /     Свободная поездка";
        }
        ui.Label(text,left+36,foot+31,17,PaperWhite,ui.Medium,0,670);
        float z=ui.H-30;
        float b=ui.Hint("F1","Управление",right-487,z);
        ui.Hit(right-497,z-24,172,46,-3);
        b=ui.Hint("Enter","Выбрать",b+40,z);
        ui.Hint("Esc",home?"Выход":"Назад",b+40,z);
        ui.Hit(b+32,z-24,142,46,-1);
    }
    void Shade(float x=0,float w=495)
    {
        float h=ui.H;
        ui.Gradient(x,0,w,h,C(0x12263a,.978f),C(0x071422,.969f));
        ui.Gradient(x,0,w,h,C(0x030c1b,.46f),C(0x081d2e,.02f),true);
        ui.Gradient(x+w,0,59,h,C(0x020b14,.25f),C(0x010b14,0),true);
        ui.Line(w-.5f,0,w-.5f,h,C(0xa6c7d7,.31f));
    }
    void Section(string title,float columns=495)
    {
        ui.Logo(35,ui.Cy-417,.653f);
        ui.Line(35,ui.Cy-343,columns-35,ui.Cy-343,Rule);
        ui.Label(title,36,ui.Cy-288,43,Snow,ui.Blackface);
    }
    void BottomBar(string action="",string select="Выбор",string extra="",string extraKey="Пробел")
    {
        float v=ui.H-31;
        ui.Box(0,ui.H-61,ui.W,61,C(0x05101f,.948f));
        ui.Line(0,ui.H-61,ui.W,ui.H-61,Rule);
        float x=39;
        if(!string.IsNullOrEmpty(action)){
            x=ui.Hint("Enter",action,x,v);
            ui.Hit(28,v-25,x-12,50,-2);
            x+=33;
        }
        float y=x;
        x=ui.Hint("Esc","Назад",x,v)+36;
        ui.Hit(y-8,v-25,x-y-17,50,-1);
        if(!string.IsNullOrEmpty(select)){
            x=ui.Hint("↑ ↓",select,x,v)+31;
            x=ui.Hint("← →","Изменить",x,v)+36;
        }
        if(!string.IsNullOrEmpty(extra)){
            y=ui.Hint(extraKey,extra,x,v);
            if(page==Page.Garage||page==Page.Shoot)ui.Hit(x-8,v-25,y-x+18,50,page==Page.Garage?-4:-5);
        }
    }
    void Button(float x,float y,float width,string text,int target,bool focus=true)
    {
        ui.Tag(x,y-31,width,62,focus,22);
        ui.Label(text,x+23,y,26,focus?Ink:Snow,ui.Italic,0,width-109);
        ui.Mark(Glyph.Arrow,x+width-51,y,34,focus?Ink:Snow,2.5f);
        ui.Hit(x,y-32,width,64,target);
    }
}
