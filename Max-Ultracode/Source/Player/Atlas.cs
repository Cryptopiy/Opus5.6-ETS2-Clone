using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.Overlay;
namespace Kammweg;

public partial class Main
{
    static readonly string[] Regions=["Альпы","Фьорд","Грузовой порт","Автобан","Деревня"];
    static readonly string[] TownNames=["STEINJOCH","SOLVIK","NORDHAFEN","WESTKREUZ","LINDENAU"];
    partial void MapPage()
    {
        bool dispatch=page==Page.Dispatch;
        float panel=429;
        var job=dispatch?Waybill.Offers[offer]:way.Active?way.Load:default;
        bool plan=dispatch||way.Active;
        bool marked=plan||row<5;
        int city=plan?job.To:marked?row:-1;
        float start=dispatch?job.Start:car.S;
        float distance=dispatch?job.Distance:way.Active?way.Remaining:city<0?0:Route.Ahead(Route.Stops[city],car.S);
        if(marked&&distance<1)distance=Route.Len;
        float scale=Min(1.32f,(ui.H+35)/935);
        float w=Min(1664*scale,ui.W-panel+147),h=Min(ui.H*1.133f,w*.83f);
        Rect2 map=new((ui.W+panel-w)*.5f-27,(ui.H-h)*.5f-28,w,h);
        Vector2 At(float s)=>AtPoint(road.Sample(s).O);
        Vector2 AtPoint(Vector3 p)=>map.Position+Compass.Normalized(p)*map.Size;
        ui.Box(0,0,ui.W,ui.H,C(0x071829));
        ui.Paper.DrawTextureRect(cab.Instruments.MapUnit.Sheet,map,false);
        ui.Gradient(panel,0,177,ui.H,C(0x061325,.6f),C(0x061325,0),true);
        ui.Gradient(0,0,ui.W,79,C(0x051224,.79f),C(0x051224,0));
        ui.Gradient(0,ui.H-123,ui.W,123,C(0x061325,0),C(0x071323,.9f));
        void Segment(float s,float length,bool highlight)
        {
            if(length<.1f)return;
            int n=(int)Ceiling(length/71)+1;
            var line=new Vector2[n];
            for(int i=0;i<n;i++)line[i]=At(s+length*(i/(n-1f)));
            ui.Path(C(0x0d1522,.76f),highlight?11:7,line);
            if(highlight)ui.Path(C(0xffcd48,.32f),16,line);
            ui.Path(highlight?Gold:C(0xe4e9e9),highlight?5.8f:3.6f,line);
            for(float travel=Min(860,length*.5f);travel<length-110;travel+=1917){
                var p=At(s+travel);
                if(p.DistanceTo(line[n-1])<18)continue;
                var dir=(At(s+travel+12)-p).Normalized();
                var side=dir.Orthogonal();
                ui.Path(C(0x031623,.76f),5.4f,p+side*6-dir*5,p+dir*3,p-side*6-dir*5);
                ui.Path(Snow,2.38f,p+side*6-dir*5,p+dir*3,p-side*6-dir*5);
            }
        }
        Segment(0,Route.Len,false);
        if(marked)Segment(start,distance,true);
        void Marker(Vector2 p,string name,bool on,bool labelAbove)
        {
            var tone=on?Gold:Snow;
            ui.Ring(p.X,p.Y,13,C(0x071828,.83f));
            ui.Ring(p.X,p.Y,9.3f,tone,3.55f);
            ui.Ring(p.X,p.Y,3.1f,PaperWhite);
            float max=ui.Size(name,18,ui.Bold)+26;
            float x=p.X-max*.5f,y=p.Y+(labelAbove?-50:16);
            ui.Card(x,y,max,33,C(0x0b1626,.94f),6);
            ui.Card(x,y,max,33,on?Gold:Liner,6,1.36f);
            ui.Label(name,p.X,y+16,18,tone,ui.Bold,.5f);
        }
        for(int i=0;i<Route.Names.Length;i++){
            Vector2 point=At(Route.Stops[i]);
            Marker(point,Route.Names[i],i==city||(dispatch&&job.From==i&&job.Terminal<0),i!=2&&i!=3&&i!=4);
            if(!dispatch&&!way.Active)ui.Hit(point.X-75,point.Y-52,150,106,i);
        }
        if(dispatch&&job.Terminal>=0)Marker(At(job.Start),job.Origin,true,true);
        if(!dispatch&&traffic.Flow.Event){
            var p=At(Route.Incident);
            ui.Ring(p.X,p.Y,14,C(0xf16637));
            ui.Label("!",p.X,p.Y,20,Snow,ui.Bold,.5f);
        }
        if(!dispatch){
            var p=At(start);
            var d=(At(start+16)-p).Normalized();
            var a=d.Orthogonal();
            for(int i=0;i<3;i++){
                float k=1.6f-i*.24f;
                ui.Poly(i==0?Navy:i==1?PaperWhite:C(0x0383c9),p+d*(15*k),
                    p+(-d*10+a*9.5f)*k,p-d*6*k,p+(-d*10-a*9.5f)*k);
            }
        }
        float top=ui.Cy-450;
        Shade(0,panel);
        Section(dispatch?"Рейсы":"Карта",panel);
        if(dispatch){
            for(int i=0;i<Waybill.Offers.Length;i++){
                var a=Waybill.Offers[i];
                float y=top+207+i*71;
                bool selected=offer==i;
                var tone=selected?Ink:Snow;
                if(selected)ui.Tag(27,y,panel-49,65);
                else ui.Line(34,y+65,panel-35,y+65,Rule);
                ui.Mark(a.Distance==Route.Len?Glyph.Loop:Glyph.Pin,54,y+31,27,tone);
                ui.Label(a.Distance==Route.Len?"Большое кольцо":a.Origin+"   →   "+a.City,82,y+21,19,tone,ui.Bold,0,305);
                ui.Label($"{a.Km:0.0} км     /     {a.Tons} т     ·     около {a.Duration} мин",82,y+46,15,selected?Ink:Quiet,ui.Medium,0,299);
                ui.Hit(27,y,panel-45,68,i);
            }
            ui.Label(job.Diversion?"Маршрут по двум съездам":"Тягач    /    "+NameOf(profile.Unit),40,top+734,17,Quiet,ui.Medium);
            Button(35,top+793,panel-72,"Принять рейс",-2);
            FreightCard(job,ui.W-383,Max(18,top+19));
        }else if(way.Active){
            ui.Label("НАКЛАДНАЯ",38,top+243,15,Warm,ui.Bold);
            ui.Label(job.Origin+"   →   "+job.City,36,top+293,25,Snow,ui.Blackface,0,360);
            ui.Label(job.Cargo,36,top+348,20,Snow,ui.Bold);
            ui.Label(job.Tons+" т     ·     "+BodyLabels[(int)job.Freight],36,top+385,18,Quiet,ui.Medium);
            ui.Line(36,top+420,391,top+420,Rule);
            ui.Label("Осталось",36,top+460,19,Quiet);
            ui.Label(Instruments.Distance(way.Remaining),389,top+460,22,Warm,ui.Bold,1);
            ui.Label("Время в пути",36,top+509,19,Quiet);
            ui.Label(TimeString(way.Elapsed),389,top+509,22,Snow,ui.Bold,1);
            ui.Label("Машина",36,top+558,19,Quiet);
            ui.Label(NameOf(garage),389,top+558,21,Snow,ui.Medium,1,223);
            Button(34,top+681,360,"Вернуться на дорогу",0,row==0);
            Button(34,top+765,360,"Отменить рейс",1,row==1);
        }else{
            ui.Label("ПУНКТ НАЗНАЧЕНИЯ",37,top+228,16,Quiet,ui.Bold);
            for(int i=0;i<6;i++){
                float y=top+269+i*72;
                bool selected=row==i;
                var tone=selected?Ink:Snow;
                if(selected)ui.Tag(29,y,panel-55,63);
                float forward=i==5?0:Route.Ahead(Route.Stops[i],station);
                ui.Mark(i==5?Glyph.Cross:Glyph.Pin,57,y+31,25,tone);
                ui.Label(i==5?"Без метки":Route.Names[i],82,y+31,21,tone,ui.Bold);
                if(i!=5)ui.Label(Instruments.Distance(forward<1?Route.Len:forward),358,y+31,17,tone,ui.Medium,1);
                ui.Hit(29,y,panel-55,64,i);
            }
            ui.Label("По ходу движения",42,top+730,17,Quiet);
            Button(35,top+790,360,city<0?"Убрать метку":"Проложить путь",-2);
        }
        BottomBar(dispatch?"Принять рейс":"Выбрать","","Выбор","↑ ↓");
        ui.Label("© swisstopo   ·   © Kartverket",ui.W-40,ui.H-31,15,Quiet,ui.Medium,1);
    }
    static string TimeString(double seconds)=>TimeSpan.FromSeconds(seconds).ToString(@"hh\:mm\:ss");
    void FreightCard(Consignment job,float x,float y)
    {
        ui.Card(x,y,361,117,C(0x071625,.92f),11);
        ui.Card(x,y,361,117,Liner,11,1.26f);
        ui.Label("НАКЛАДНАЯ",x+22,y+20,14,Quiet,ui.Bold);
        ui.Label(job.Cargo,x+21,y+50,24,Snow,ui.Bold,0,320);
        ui.Line(x+21,y+73,x+340,y+73,Rule);
        ui.Mark(Glyph.Tank,x+35,y+93,28,Warm);
        ui.Label(BodyLabels[(int)job.Freight],x+65,y+93,18,Snow,ui.Medium);
        ui.Label(job.Tons+" т",x+333,y+93,19,Gold,ui.Bold,1);
    }
}
