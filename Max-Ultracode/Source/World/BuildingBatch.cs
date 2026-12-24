using System.Collections.Generic;
using Godot;
namespace Kammweg;

public static partial class Town
{
    // One fixed palette per combination of surfaces. UV2 never crosses a triangle edge.
    static readonly string[] masonry=["oak","siding","slate","redroof","shingle","slab","form","planks","plaster","sandstone","brickold","stones"];
    static readonly string[] solid=["plain","black","iron","polished","window","reflector"];
    static void Cladding(Model model,Materials mats)
    {
        List<string> layers=[];
        foreach(string name in masonry)
            if(model.Parts.TryGetValue(name,out var g)&&g.Count>0)layers.Add(name);
        string id="frontage"+string.Join('_',layers);
        if(!mats.Has(id)){
            var mix=mats.Custom(id,"frontage",true);
            for(int i=0;i<8;i++){
                string name=i<layers.Count?layers[i]:"oak";
                mix.SetShaderParameter("paint"+i,mats.Tex(name+".jpg"));
                mix.SetShaderParameter("bump"+i,mats.Tex(name+"_nr.png"));
            }
        }
        void Join(string key,Vector2 channel)
        {
            if(!model.Parts.Remove(key,out var geo)||geo.Count==0)return;
            for(int j=0;j<geo.Count;j++)geo.Data[j]=channel;
            model[id].Append(geo,Transform3D.Identity,Colors.White);
        }
        // Unusual extensions beyond 8 slots can remain independent surfaces.
        for(int i=0;i<layers.Count&&i<8;i++)Join(layers[i],new(i+2,0));
        foreach(string name in solid)
            if(mats.Plain(name) is {} finish)Join(name,finish);
    }
}
