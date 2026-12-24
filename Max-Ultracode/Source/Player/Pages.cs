using Godot;
using System;
using static Kammweg.M;
namespace Kammweg;

public partial class Main
{
    enum Choice{Resume,Fresh,Continue,Jobs,Garage,Shoot,Settings,Map,Help,Exit,Home,Retry}
    readonly record struct Item(Choice Action,string Label,Glyph Icon);
    static readonly Item[]
    StartMenu=[
        new(Choice.Resume,"Продолжить",Glyph.Resume),
        new(Choice.Fresh,"В путь",Glyph.Drive),
        new(Choice.Jobs,"Рейсы",Glyph.Document),
        new(Choice.Garage,"Гараж",Glyph.Bay),
        new(Choice.Shoot,"Съёмка",Glyph.Camera),
        new(Choice.Settings,"Настройки",Glyph.Cog),
        new(Choice.Exit,"Выход",Glyph.Power)],
    PauseMenu=[
        new(Choice.Continue,"Продолжить",Glyph.Resume),
        new(Choice.Map,"Карта",Glyph.Map),
        new(Choice.Jobs,"Рейсы",Glyph.Document),
        new(Choice.Garage,"Гараж",Glyph.Bay),
        new(Choice.Shoot,"Съёмка",Glyph.Camera),
        new(Choice.Settings,"Настройки",Glyph.Cog),
        new(Choice.Help,"Управление",Glyph.Help),
        new(Choice.Home,"В главное меню",Glyph.Back)],
    TestMenu=[
        new(Choice.Continue,"Продолжить",Glyph.Resume),
        new(Choice.Retry,"Новый разгон",Glyph.Loop),
        new(Choice.Garage,"Гараж",Glyph.Bay),
        new(Choice.Shoot,"Съёмка",Glyph.Camera),
        new(Choice.Settings,"Настройки",Glyph.Cog),
        new(Choice.Help,"Управление",Glyph.Help),
        new(Choice.Home,"В главное меню",Glyph.Back)];
    Item[] MenuItems=>page==Page.Home?StartMenu:car.InTest?TestMenu:PauseMenu;
    int FirstItem=>page==Page.Home&&profile.Last==null?1:0;
    int Rows=>page switch{
        Page.Home or Page.Pause=>MenuItems.Length-FirstItem,
        Page.Shoot=>FilmGo+1,Page.Garage=>9,Page.Settings=>15,
        Page.Map=>way.Active?2:Route.Stops.Length+1,
        Page.Dispatch=>Waybill.Offers.Length,Page.Arrival=>3,
        Page.Abandon or Page.Exit=>2,_=>1};
    static int Cycle(int selected,int length)=>((selected%length)+length)%length;
    void SetPage(Page next,int selection=0)
    {
        ReleaseControls();
        page=next;row=Cycle(selection,Rows);
        ui.Targets.Clear();ui.Invalidate();
        if(next==Page.Drive&&!qa)Input.MouseMode=Input.MouseModeEnum.Hidden;
    }
    void Open(Page next,int selection=0)
    {
        if(page==next||page==Page.Loading)return;
        if(page==Page.Drive){Remember();profile.Save();}
        history.Push((page,row));
        SetPage(next,selection);
        switch(next){
            case Page.Garage:Showcase(true,driving?car.Build:profile.Unit);break;
            case Page.Shoot:BeginFilm();break;
            case Page.Help:helpSheet=0;break;
            case Page.Dispatch:offer=row;break;
        }
    }
    void Back()
    {
        sound.Button();
        if(history.Count==0){
            if(page==Page.Home)Open(Page.Exit,1);
            else if(page==Page.Drive)Open(Page.Pause);
            return;
        }
        var previous=history.Pop();
        switch(page){
            case Page.Garage:
                if(driving)ExitShowcase();else Showcase(false,profile.Unit);
                break;
            case Page.Shoot:CancelFilm();break;
            case Page.Settings:Configure();Remember();profile.Save();break;
        }
        SetPage(previous.page,previous.selection);
    }
    void InvokeMenu(Choice command)
    {
        switch(command){
            case Choice.Resume:Launch(-1,true);break;
            case Choice.Fresh:RequestTrip(-1);break;
            case Choice.Continue:Back();break;
            case Choice.Jobs:Open(Page.Dispatch);break;
            case Choice.Map:Open(Page.Map,way.Active?0:way.Display);break;
            case Choice.Garage:Open(Page.Garage);break;
            case Choice.Shoot:Open(Page.Shoot);break;
            case Choice.Settings:Open(Page.Settings);break;
            case Choice.Help:Open(Page.Help);break;
            case Choice.Exit:Open(Page.Exit,1);break;
            case Choice.Home:ReturnHome();break;
            case Choice.Retry:RestartSection();break;
        }
    }
    int offer;
    void MoveRow(int direction,bool wheel=false)
    {
        if(page==Page.Help){helpSheet=1-helpSheet;return;}
        if(page is Page.Abandon or Page.Exit){row=1-row;return;}
        int next=row;
        do{
            next=Cycle(next+direction,Rows);
        }while(page==Page.Shoot&&!EnabledOption(next)||page==Page.Garage&&next==1&&LockedTrailer);
        FocusRow(next);
        if(!wheel)sound.Button();
    }
    void FocusRow(int v)
    {
        row=v;
        if(page==Page.Dispatch)offer=v;
    }
    void Accept(bool click=false)
    {
        sound.Button(true);
        switch(page){
            case Page.Home:case Page.Pause:InvokeMenu(MenuItems[row+FirstItem].Action);break;
            case Page.Garage:
                if(click&&row<8)Modify(1);else AcceptTrim();
                break;
            case Page.Shoot:if(click&&row<FilmGo)Modify(1);else Action();break;
            case Page.Dispatch:if(!click)RequestTrip(offer);break;
            case Page.Settings:
                if(row==13)Open(Page.Help);else if(row==14)Open(Page.Credits);else Modify(1);break;
            case Page.Help:case Page.Credits:Back();break;
            case Page.Map:
                if(!way.Active)SelectDestination(row==Route.Stops.Length?-1:row);
                else if(row==0)Back();else{requestedJob=-2;Open(Page.Abandon,1);}
                break;
            case Page.Arrival:
                if(row==0)Back();
                else if(row==1){Back();Open(Page.Dispatch,Cycle(lastJob+1,Waybill.Offers.Length));}
                else ReturnHome();
                break;
            case Page.Exit:
                if(row==0)ShutDown();else Back();
                break;
            case Page.Abandon:
                if(row==1)Back();
                else if(requestedJob==-2){way.Start(-1);car.TakeRamps(false);SelectDestination(-1);}
                else Launch(requestedJob);
                break;
        }
    }
    void Modify(int delta,int pick=-1)
    {
        switch(page){
            case Page.Garage:TrimOption(delta,pick);break;
            case Page.Shoot:FilmOption(delta);break;
            case Page.Settings:Setting(delta);break;
            case Page.Help:helpSheet=1-helpSheet;break;
            case Page.Credits:break;
            default:MoveRow(delta);return;
        }
        sound.Button();
    }
}
