using Godot;
using System;
using static System.MathF;
namespace Kammweg;

public partial class Main
{
    int iris;
    float ev,focus=6;
    bool grids;
    CameraAttributesPractical glass;
    Viewpoint savedView;
    void OpenFolder()
    {
        if(qa)return;
        string folder=ProjectSettings.GlobalizePath("user://Фотографии");
        System.IO.Directory.CreateDirectory(folder);
        OS.ShellOpen(folder);
    }
    void TogglePhoto()
    {
        if(photo){LeavePhoto();return;}
        photo=true;
        savedView=camera.Kind;
        iris=0;ev=0;grids=false;
        if(!camera.Inside&&!camera.Drone)camera.SetFree(lens.GlobalTransform,lens.Fov);
        ResetFocus();
        Notify("Фоторежим","F5  снимок   ·   F2  убрать интерфейс   ·   F4  вернуться");
    }
    void ResetFocus()
    {
        focus=Math.Clamp(camera.Inside?.84f:lens.GlobalPosition.DistanceTo(camera.Target),.31f,140f);
        ChangeLens();
    }
    void LeavePhoto()
    {
        if(!photo)return;
        lens.Attributes=null;
        photo=false;
        if(camera.Kind!=savedView)camera.Select(savedView);
        messageTime=0;
    }
    void ChangeLens()
    {
        if(!photo)return;
        glass??=new();
        lens.Attributes=glass;
        glass.ExposureMultiplier=Pow(2,ev);
        glass.DofBlurNearEnabled=iris>0&&focus>.42f;
        glass.DofBlurFarEnabled=iris>0;
        glass.DofBlurNearDistance=Max(.05f,focus*.76f);
        glass.DofBlurNearTransition=Max(.09f,focus*.58f);
        glass.DofBlurFarDistance=focus*1.16f;
        glass.DofBlurFarTransition=(iris==1?3.2f:iris==2?1.26f:.81f)*focus;
        glass.DofBlurAmount=iris switch{1=>.027f,2=>.074f,3=>.164f,_=>0f};
    }
    bool PhotoKey(Key k)
    {
        if(!photo)return false;
        switch(k){
            case Key.U:ev=Math.Clamp(ev-.166666f,-2,2);break;
            case Key.I:ev=Math.Clamp(ev+.166666f,-2,2);break;
            case Key.F:iris=(iris+1)%4;break;
            case Key.Y:ResetFocus();break;
            case Key.Bracketleft:focus=Max(.16f,focus*.883f);break;
            case Key.Bracketright:focus=Min(500,focus/.883f);break;
            case Key.G:grids=!grids;break;
            default:return false;
        }
        ChangeLens();return true;
    }
}
