using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Kammweg.M;
namespace Kammweg;

public partial class Main
{
    readonly HashSet<Key> keys=[];
    bool drag,mouseLock;
    Vector2 lastPointer;
    bool Down(Key k)=>keys.Contains(k);
    float KeyAxis(Key positive,Key negative)=>(Down(positive)?1:0)-(Down(negative)?1:0);
    void LostFocus()
    {
        if(quit!=0||qa)return;
        ReleaseControls();
        if(running&&page==Page.Drive&&!(photo||frozen))Open(Page.Pause);
    }
    void ReleaseControls()
    {
        keys.Clear();
        drag=mouseLock=peek=false;
        if(!qa)Input.MouseMode=Input.MouseModeEnum.Visible;
        camera?.ClearInput();
        if(sound!=null)sound.Horn=false;
    }
    DriverInput ReadPedals()
    {
        bool ctrl=!camera.Drone;
        float gas=Down(Key.Up)||ctrl&&Down(Key.W)?1:0;
        float brake=Down(Key.Down)||ctrl&&Down(Key.S)?1:0;
        bool hold=Down(Key.Space);
        float steer=Math.Clamp(KeyAxis(Key.Left,Key.Right)+(ctrl?KeyAxis(Key.A,Key.D):0),-1f,1f);
        if(car.Autodrive&&(gas>0||brake>0||hold||steer!=0)){
            car.Pilot(false);
            Notify("Ручное управление");
        }
        return new(gas,brake,steer,hold);
    }
    void ListenMotion(float dt)
    {
        camera.ClearInput();
        camera.CloseUp=Down(Key.Z);
        camera.Window=Down(Key.X);
        camera.Rearward=Down(Key.C);
        camera.Arrow=new(KeyAxis(Key.Kp6,Key.Kp4),KeyAxis(Key.Kp2,Key.Kp8));
        if(camera.Drone){
            camera.Multiplier=Down(Key.Shift)?3.4f:Down(Key.Ctrl)?.21f:1;
            camera.Movement=V(KeyAxis(Key.D,Key.A),KeyAxis(Key.E,Key.Q),KeyAxis(Key.S,Key.W));
            camera.Twist=KeyAxis(Key.Comma,Key.Period);
        }else if(camera.Inside)camera.Elevate=KeyAxis(Key.Pageup,Key.Pagedown);
    }
    public override void _Input(InputEvent e)
    {
        if(!running||!player||quit>0||qa&&!artificial)return;
        if(e is InputEventKey k){
            Key key=k.PhysicalKeycode==Key.None?k.Keycode:k.PhysicalKeycode;
            if(!k.Pressed){keys.Remove(key);return;}
            if(k.Echo&&(page==Page.Drive||key is not (Key.Up or Key.Down or Key.Right or Key.Left or Key.A or Key.D)))return;
            if(k.AltPressed&&key==Key.F4){ShutDown();return;}
            keys.Add(key);
            if(key==Key.F11){Full(!profile.Fullscreen);profile.Save();return;}
            if(key==Key.F5){TakePhoto();return;}
            if(page==Page.Drive)OnRoadKey(key,k.CtrlPressed||Down(Key.Ctrl),k.ShiftPressed||Down(Key.Shift));
            else MenuKey(key);
            return;
        }
        if(e is InputEventMouseMotion motion){
            lastPointer=motion.Position;
            if(page==Page.Drive){
                if(drag||mouseLock)camera.Mouse(motion.Relative);
                return;
            }
            if(drag){
                if(page==Page.Garage)stage.Drag(motion.Relative);
                if(page==Page.Shoot)camera.Mouse(motion.Relative);
                return;
            }
            if(ui.At(lastPointer) is {} target&&target.Row>=0&&target.Row<Rows&&target.Row!=row&&page!=Page.Dispatch)
                FocusRow(target.Row);
            return;
        }
        if(e is InputEventMouseButton m){
            lastPointer=m.Position;
            var button=m.ButtonIndex;
            if(button==MouseButton.Left){
                if(!m.Pressed){
                    drag=false;
                    if(!qa&&page==Page.Drive&&!mouseLock)Input.MouseMode=Input.MouseModeEnum.Hidden;
                    return;
                }
                if(page==Page.Drive){
                    drag=true;
                    if(!qa)Input.MouseMode=Input.MouseModeEnum.Captured;
                }else if(ui.At(m.Position) is {} target)Click(target);
                else if(page is Page.Garage or Page.Shoot)drag=true;
                return;
            }
            if(!m.Pressed)return;
            if(button==MouseButton.Right){
                if(page!=Page.Drive)Back();
                else ToggleMouse();
            }else if(button==MouseButton.Middle){
                if(page==Page.Garage)stage.Home();else camera.Centre();
            }else if(button is MouseButton.WheelDown or MouseButton.WheelUp){
                int d=button==MouseButton.WheelUp?1:-1;
                float n=d*Max(.02f,m.Factor);
                if(page==Page.Drive){
                    if(m.ShiftPressed)CameraStep(d);
                    else camera.Optical(n,m.CtrlPressed);
                }else if(ui.At(m.Position) is {} item&&item.Row>=0){
                    FocusRow(item.Row);
                    if(page is Page.Garage or Page.Shoot or Page.Settings)Modify(d);
                    else MoveRow(-d,true);
                }else if(page==Page.Garage)stage.Wheel(n);
                else if(page==Page.Shoot)camera.Optical(n,m.CtrlPressed);
                else MoveRow(-d,true);
            }
        }
    }
    void ToggleMouse()
    {
        mouseLock=!mouseLock;
        if(!qa)Input.MouseMode=mouseLock?Input.MouseModeEnum.Captured:Input.MouseModeEnum.Hidden;
        Notify(mouseLock?"Обзор мышью":"Обзор с зажатой ЛКМ","Средняя кнопка  ·  вернуть взгляд",1.3f);
    }
    void Click(Hotspot hit)
    {
        if(hit.Row==-1){Back();return;}
        if(hit.Row==-2){Accept();return;}
        if(hit.Row==-3){Open(Page.Help);return;}
        if(hit.Row==-4){FrameGarage(1);return;}
        if(hit.Row==-5){peek=!peek;return;}
        if(hit.Row==-6){helpSheet=1-helpSheet;return;}
        if(hit.Row==-7){Open(Page.Credits);return;}
        if(hit.Row<0||hit.Row>=Rows)return;
        FocusRow(hit.Row);
        if(hit.Delta!=0||hit.Pick>=0)Modify(hit.Delta,hit.Pick);else Accept(true);
    }
    void FrameGarage(int step)
    {
        stage.Framing=Cycle(stage.Framing+step,GarageViews.Length);stage.Home();sound.Button();
    }
    void MenuKey(Key key)
    {
        if(key==Key.Escape){
            if(page==Page.Shoot&&peek){peek=false;return;}
            Back();return;
        }
        if(key is Key.Enter or Key.KpEnter){Accept();return;}
        if(key==Key.Space){
            switch(page){
                case Page.Shoot:peek=!peek;return;
                case Page.Garage:FrameGarage(1);return;
                case Page.Settings:Accept();return;
            }
        }
        if(key==Key.F1){
            if(page==Page.Help)Back();else Open(Page.Help);
            return;
        }
        if(key==Key.F3&&page==Page.Shoot||key==Key.G&&page==Page.Garage||
           key==Key.J&&page==Page.Dispatch||key==Key.M&&page==Page.Map){Back();return;}
        if(page is Page.Home or Page.Pause){
            if(key==Key.G){Open(Page.Garage);return;}
            if(key==Key.J&&!car.InTest){Open(Page.Dispatch);return;}
            if(key==Key.F3){Open(Page.Shoot);return;}
        }
        if(key is Key.Up or Key.W)MoveRow(-1);
        if(key is Key.Down or Key.S or Key.Tab)MoveRow(1);
        if(key is Key.Left or Key.A)Modify(-1);
        if(key is Key.Right or Key.D)Modify(1);
        if(key==Key.Home&&page==Page.Garage){stage.Framing=0;stage.Home();}
        if(key==Key.Delete&&page==Page.Map&&!way.Active)SelectDestination(-1);
        if(key==Key.F12)OpenFolder();
    }
}
