using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.Overlay;
namespace Kammweg;

public partial class Main
{
    void Selector(int i,string title,string text,float x,float y,float width,float height,float label,
        int px=19,Glyph? icon=null,bool? toggle=null,bool allow=true,bool boxed=false)
    {
        bool on=row==i&&allow;
        var edge=x+width;
        var tone=allow?(on?Warm:PaperWhite):C(0x7790a3);
        if(on){
            ui.Gradient(x-12,y-height*.5f,width+21,height,C(0xffbb29,.19f),C(0xfeba21,.04f),true);
            ui.Box(x-15,y-height*.5f+2,3,height-4,Gold);
        }
        float titleX=x;
        if(icon!=null){
            ui.Mark(icon.Value,x+13,y,26,tone,1.67f);
            titleX+=42;
        }
        ui.Label(title,titleX,y,px,tone,boxed||on?ui.Bold:ui.Medium,0,toggle.HasValue?width-80:x+label-titleX-4);
        ui.Line(x,y+height*.5f,edge,y+height*.5f,Rule);
        if(toggle is {} enabled){
            ui.Switch(edge-31,y,enabled);
            if(allow)ui.Hit(x-10,y-height*.5f,width+16,height,i,1);
        }else{
            float control=x+label;
            float half=(edge-control)*.5f;
            if(boxed){
                ui.Card(control,y-18,2*half,36,C(0x0b1621,.47f),13);
                ui.Card(control,y-18,2*half,36,on?C(0xdea731,.75f):Rule,13,1.2f);
            }
            ui.Label(text,control+half,y,px,tone,ui.Medium,.5f,half*2-(allow?51:12));
            if(!allow)return;
            ui.Arrow(control+15,y,-1,tone,.83f);
            ui.Arrow(edge-15,y,1,tone,.83f);
            ui.Hit(x-10,y-height*.5f,width+18,height,i,1);
            ui.Hit(control-3,y-height*.5f,42,height,i,-1);
        }
    }
    bool inspection;
    Cabin.SweepState heldGlass;
    void InspectInterior(bool force=false)
    {
        if(!stage.Active||!stage.Inside||stage.Framing!=5){EndInspection();return;}
        if(!inspection||force){
            if(!inspection)heldGlass=cab.HoldGlass();
            cab.RevertGlass(default);
            cab.Connect(stage.Stationary,true);
            cab.Instruments.Course=null;
            cab.EmptySeat(true);
            inspection=true;
        }
        float head=cab.HeadHeight;
        cab.HeadHeight=.124f;
        float turn=-.444f+Math.Clamp(stage.Angle,-1.58f,1.67f);
        cab.Tick(0,true,turn);
        cab.Position(lens,turn,-.225f-Math.Clamp(stage.Elevation,-.21f,.641f),0,Math.Clamp(42.2f*stage.Dolly,13,72));
        cab.HeadHeight=head;
        lens.CullMask|=VehicleArt.Lens;
    }
    void EndInspection()
    {
        if(!inspection)return;
        cab.Tick(0,false);
        cab.Connect(car,true);cab.Instruments.Course=way;
        cab.EmptySeat(false);cab.RevertGlass(heldGlass);
        inspection=false;
    }
    static readonly string[] GarageViews=["Весь состав","Прицеп","Колесо","Прицеп сзади","Крыша","Салон"];
    partial void GaragePage()
    {
        const float width=432;
        Shade(0,width);
        Section("Гараж",width);
        float y=ui.Cy-450,left=37,w=width-left*2;
        Selector(0,"Тягач",NameOf(draft),left,y+229,w,60,117,21,boxed:true);
        Selector(1,"Прицеп",BodyLabels[(int)draft.Trailer],left,y+288,w,58,117,21,boxed:true,allow:!LockedTrailer);
        var chosen=Array.IndexOf(Catalog.Tones,draft.Paint);
        ui.Label("Окраска",left,y+350,22,row==2?Warm:Snow,ui.Bold);
        ui.Label(Catalog.Colours[chosen],width-left,y+350,17,row==2?Warm:Quiet,ui.Medium,1);
        for(int i=0;i<10;i++){
            float side=60;
            float x=left+(i%5)*74.5f,top=y+379+67*(i/5);
            var col=C(Catalog.Tones[i]);var edge=chosen==i?row==2?Gold:Snow:C(0xe4eef9,.32f);
            ui.Card(x+1.6f,top+3,side,54,C(0x000000,.46f),9);
            ui.Card(x,top,side,54,col,9);
            ui.Gradient(x+5,top+4,side-10,46,C(0xffffff,.19f),C(0x09111b,.25f));
            ui.Line(x+6,top+24,x+side-6,top+8,C(0xffffff,.25f),1.25f);
            ui.Gradient(x+3,top+26,side-6,22,C(0x0c1012,.08f),C(0x0a0a11,.24f));
            ui.Card(x,top,side,54,edge,9,chosen==i?3.5f:1.15f);
            if(chosen==i){
                ui.Ring(x+47,top+40,9,edge);ui.Mark(Glyph.Check,x+47,top+40,13,Ink,2);
            }
            ui.Hit(x-3,top-5,side+6,64,2,0,i);
        }
        ui.Line(left,y+516,width-left,y+516,Rule);
        Selector(3,"Диски",Catalog.Rims[(int)draft.Hub],left,y+549,w,60,130,21,boxed:true);
        Selector(4,"Дополнительные фары","",left,y+601,w,43,100,19,toggle:draft.RoofLamps);
        Selector(5,"Защитная дуга","",left,y+644,w,43,100,19,toggle:draft.Bar);
        Selector(6,"Маячки на крыше","",left,y+687,w,43,100,19,toggle:draft.Beacon);
        Selector(7,"Салон",!draft.Personal?"Без вещей":draft.Gloves?"Вещи, перчатки":"Вещи водителя",left,y+730,w,43,100,19);
        Button(left,y+793,w,"Применить",8);
        if(row==8)ui.Line(left,y+832,width-left-24,y+832,Gold,3);
        ui.Gradient(width,ui.H-205,ui.W-width,154,C(0x07121d,0),C(0x06121e,.87f));
        var truck=Catalog.Vehicle(draft.Tractor);
        float end=ui.W-44;
        ui.Label(truck.Name+"   "+truck.Series,end,ui.H-143,31,PaperWhite,ui.Brand,1,550,true);
        string info=$"{truck.Hp} л. с.     /     {(truck.Tandem?"6 × 4":"4 × 2")}     /     {Catalog.Tons[(int)draft.Trailer]} т груза";
        ui.Label(info,end,ui.H-99,21,Snow,ui.Medium,1,535,true);
        ui.Mark(Glyph.Aperture,width+47,ui.H-104,29,Snow);
        ui.Label(GarageViews[stage.Framing],width+76,ui.H-104,20,Snow,ui.Bold);
        ui.Hit(width+27,ui.H-134,241,57,-4);
        if(LockedTrailer)ui.Label("Прицеп закреплён за рейсом",width+37,ui.H-146,17,Warm,ui.Bold);
        if(row==7&&draft.Personal)ui.Label(draft.Tractor==Tractor.Brannar?"Рация, кофе, документы и очки":"Кофе, телефон, накладные и очки",width+37,ui.H-176,18,PaperWhite,ui.Bold,0,500,true);
        BottomBar("Применить","Пункт","Ракурс");
        ui.Label("ЛКМ   Вращать      Колесо   Приблизить",end,ui.H-31,16,Quiet,ui.Medium,1);
    }
}
