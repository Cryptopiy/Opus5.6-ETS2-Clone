using Godot;
using System;
using System.Globalization;
using IO=System.IO;
namespace Kammweg;

public partial class Main
{
    // At most one private test process drives these events. No global input or screen capture.
    string[] commands;
    bool artificial;
    void SetupTest()
    {
        if(!qa)return;
        commands=options.Arg("keys","Wait").Split(',');
    }
    void RunTestInput()
    {
        if(step>=commands.Length||commands[step]=="")return;
        if(options.Has("listen")&&step==0&&frame==6)sound.Capture(IO.Path.ChangeExtension(options.Arg("shot"),"wav"));
        artificial=true;
        foreach(var part in commands[step].Split('.',StringSplitOptions.RemoveEmptyEntries)){
            var phase=part.Split('@',2);
            if((phase.Length>1?int.Parse(phase[0]):2)!=frame)continue;
            var count=phase[^1].Split('*',2);
            if(count[0]=="Wait")continue;
            var parts=count[0].Split(':');
            static int N(string s)=>int.Parse(s,CultureInfo.InvariantCulture);
            if(parts.Length==3){
                var pos=new Vector2(N(parts[1]),N(parts[2]));
                if(parts[0]=="move"||parts[0]=="drag"){
                    using var motion=new InputEventMouseMotion{Position=pos,Relative=parts[0]=="move"?pos-lastPointer:pos};
                    _Input(motion);
                }else{
                    var id=parts[0] switch{"wheel"=>MouseButton.WheelUp,"right"=>MouseButton.Right,_=>MouseButton.Left};
                    using var click=new InputEventMouseButton{ButtonIndex=id,Position=pos,Pressed=parts[0]!="lift"};
                    _Input(click);if(parts[0]=="press")continue;click.Pressed=false;_Input(click);
                }
                continue;
            }
            int times=count.Length>1?N(count[1]):1;
            var code=Enum.Parse<Key>(parts[^1],true);
            using var k=new InputEventKey{PhysicalKeycode=code,Keycode=code};
            for(int i=0;i<times;i++){
                if(parts[0]!="release"){k.Pressed=true;_Input(k);}
                if(parts[0]!="hold"){k.Pressed=false;_Input(k);}
            }
        }
        artificial=false;
    }
    void EndTestFrame()
    {
        if(step>=commands.Length||frame<(int)ViewArg("frames",42))return;
        string path=options.Arg("shot");
        if(step>0)path=IO.Path.ChangeExtension(path,null)+"-"+step+".png";
        var ok=CaptureFrame(path);
        string hub=InCab&&!stageDriving?$"  hub={lens.UnprojectPosition(cab.HubPosition)}":"";
        GD.Print($"Play {step} {ok} {page} {row} {camera.Kind} {garage.Tractor} {garage.Trailer} {air.Mode} {air.Time} s={station:F1} v={car.Speed:F1} {way.Index}/{way.Target}/{way.Remaining:F1} pilot={car.Autodrive} {car.ImpactSpeed*3.6f:F1} km/h impact  contacts={car.Contacts+car.Scrapes}   {Engine.GetFramesPerSecond()} fps{hub}");
        if(++step==commands.Length)ShutDown();
        frame=0;
    }
}
