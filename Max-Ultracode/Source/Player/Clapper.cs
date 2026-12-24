using Godot;
using System;
using static System.MathF;
using static Kammweg.Palette;
using static Kammweg.Overlay;
namespace Kammweg;

public partial class Main
{
    static readonly Glyph[] MovieIcons=[Glyph.Pin,Glyph.Cloud,Glyph.Time,Glyph.Van,Glyph.Tank,Glyph.Traffic,
        Glyph.Movie,Glyph.Drive,Glyph.Flag,Glyph.Map,Glyph.Drive,Glyph.Camera,Glyph.Time];
    partial void ShootPage()
    {
        if(peek)return;
        float y=ui.Cy-450,left=36,width=498;
        Shade(0,width);
        Section("Съёмка",width);
        var place=shot.Spot;
        for(int i=0;i<FilmGo;i++){
            string label=place.Wall&&(i is 5 or 8 or 9)?TestLabels[i]:FilmLabels[i];
            string value=i switch{
                0=>place.Name,1=>Atmosphere.Modes[(int)shot.Weather],
                2=>Atmosphere.Times[(int)shot.Time],3=>NameOf(shot.Unit),
                4=>BodyLabels[(int)shot.Unit.Trailer],5=>place.Wall?Trial.Names[(int)shot.Hit]:Flow.Names[shot.Traffic],
                6=>Director.Names[(int)shot.View],8=>place.Wall?Trial.Starts[shot.Launch]:SceneSetup.Rates[shot.StartSpeed],
                9=>place.Wall?Trial.Speeds[shot.Force]+" км/ч":"",
                12=>$"× {Speeds[profile.TimeRate]:0.###}",_=>""};
            bool? toggle=i switch{7=>shot.Auto,9=>place.Wall?null:shot.Ramps,10=>shot.Motion,11=>shot.Clear,_=>null};
            Selector(i,label,value,left,y+222+i*42,width-2*left,42,i==12?185:153,18,MovieIcons[i],toggle,EnabledOption(i));
        }
        Button(left,y+792,width-2*left,"Начать съёмку",FilmGo);
        if(row==FilmGo)ui.Line(left,y+829,width-left-25,y+829,Gold,3);
        BottomBar("Начать съёмку","Пункт","Просмотр");
        ui.Label(place.English+"      /      "+$"{shot.Start/1000:0.0} км",ui.W-36,ui.H-31,17,Snow,ui.Medium,1,411);
        if(previewTime>=0){
            float x=ui.W-239;
            ui.Card(x,31,202,46,C(0x07121d,.85f),7);
            ui.Ring(x+22,54,4.76f,Gold);
            ui.Label("Подготовка кадра",x+40,54,16,Snow,ui.Medium);
        }
    }
}
