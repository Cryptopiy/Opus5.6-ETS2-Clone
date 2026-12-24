using Godot;
using System;
using System.Collections.Generic;
using static Kammweg.Palette;

namespace Kammweg;

/// <summary>One material registry for mesh baking, streamed scenery and the vehicle workshop.</summary>
public sealed partial class Materials
{
    readonly Dictionary<string,Material> library =new();
    public readonly HashSet<string> Tangents=new();
    readonly Dictionary<string,Texture2D> textures =new();
    readonly Dictionary<string,Shader> shaders =new();
    // Terrain workers look materials up while the cab of another truck registers its own.
    public Material this[string id] {
        get{lock(library)return library.TryGetValue(id,out var m)?m:throw new KeyNotFoundException("Material "+id);}
        set{lock(library)library[id]=value;}
    }
    public bool Has(string key){lock(library)return library.ContainsKey(key);}
    public bool Bumpy(string key){lock(library)return Tangents.Contains(key);}
    public Texture2D Tex(string name)
    {
        if(textures.TryGetValue(name,out var texture))return texture;
        string path=name.StartsWith("res://")?name:"res://Textures/"+name;
        long mark=Footprint.Clock();
        texture=Larder.Take<Texture2D>(path);
        Footprint.Tally("pictures",mark);
        if(texture==null)throw new Exception("Texture "+path);
        textures[name]=texture;
        return texture;
    }
    public ShaderMaterial Custom(string key,string file,bool tangents=false)
    {
        long mark=Footprint.Clock();
        var m=Folio.Material(file,key);
        if(m==null){
            if(!shaders.TryGetValue(file,out var shader)){
                shader=Larder.Take<Shader>("res://Shaders/"+file+".gdshader");
                if(shader==null)throw new Exception("Shader "+file);
                if(Folio.Salt!=0)try{shader=new Shader{Code=Folio.Salted(Folio.Read("res://Shaders/"+file+".gdshader"))};}catch(InvalidOperationException){}
                shaders[file]=shader;
            }
            m=new(){Shader=shader,ResourceName=key};
        }
        this[key]=m;Footprint.Tally("programs",mark);
        lock(library)origins[key]=file;
        if(tangents)lock(library)Tangents.Add(key);
        return m;
    }
    readonly Dictionary<string,string> origins=[];
    public bool TwoSided(string key)
    {
        string file;
        lock(library)file=origins.GetValueOrDefault(key);
        return file!=null?Folio.TwoSided(file):this[key] is BaseMaterial3D{CullMode:BaseMaterial3D.CullModeEnum.Disabled};
    }
    /// <summary>The program file behind a registered material, bound into a volume or not.</summary>
    public string File(string key){lock(library)return origins.GetValueOrDefault(key);}
    /// <summary>s solid, m moving, c cut out, b transparent, see Folio.Shade.</summary>
    public char Shade(string key)
    {
        string file;
        lock(library)file=origins.GetValueOrDefault(key);
        if(file!=null)return Folio.Shade(file);
        return this[key] is not BaseMaterial3D m?'c':m.Transparency==BaseMaterial3D.TransparencyEnum.Disabled?'s':m.Transparency==BaseMaterial3D.TransparencyEnum.Alpha?'b':'c';
    }
    public ShaderMaterial ShaderMat(string name)=>(ShaderMaterial)this[name];
    /// <summary>Plain vertex colour. The same picture as a StandardMaterial3D, but as a page of the volumes.</summary>
    public ShaderMaterial Standard(string key,float rough=.68f,float metal=0,bool twoSides=false,float alpha=1)
    {
        var m=Custom(key,alpha<.999f?"plainglass":twoSides?"plainsheet":"plainwork");
        m.SetShaderParameter(Word.Of("plain_finish"),new Vector2(rough,metal));
        if(alpha<.999f)m.SetShaderParameter(Word.Of("plain_alpha"),alpha);
        lock(library)plain[key]=new(rough,metal);
        return m;
    }
    readonly Dictionary<string,Vector2> plain=[];
    /// <summary>Roughness and metal of a plain material, null for all others.</summary>
    public Vector2? Plain(string key){lock(library)return plain.TryGetValue(key,out var x)?x:null;}
    public ShaderMaterial SurfaceMap(string key,string tex,float brightness=1,float normal=.85f,float rough=1)
    {
        var m=Custom(key,"surface",true);
        m.SetShaderParameter(Word.Of("paint"),Tex(tex+".jpg"));
        m.SetShaderParameter(Word.Of("bump"),Tex(tex+"_nr.png"));
        m.SetShaderParameter(Word.Of("levels"),new Vector3(brightness,normal,rough));
        return m;
    }
    public ShaderMaterial Finish(string key,float rough,float metal,float grime,float bump,float coat=0)
    {
        var m=Custom(key,"finish");
        m.SetShaderParameter(Word.Of("noise_tex"),Tex("noise.png"));
        m.SetShaderParameter(Word.Of("rust_tex"),Tex("oxidation.jpg"));
        m.SetShaderParameter(Word.Of("finish"),new Vector4(rough,metal,grime,bump));
        m.SetShaderParameter(Word.Of("coat"),coat);
        return m;
    }
    public ShaderMaterial Emit(string key,float energy,float lit=1f,float ignoreSun=0f)
    {
        var m=Custom(key,"emit");
        m.SetShaderParameter(Word.Of("energy"),energy);
        m.SetShaderParameter(Word.Of("lit"),lit);
        m.SetShaderParameter(Word.Of("independent"),ignoreSun);
        return m;
    }
    public void Lights(string key,float lit)=>ShaderMat(key).SetShaderParameter(Word.Of("lit"),lit);
    public Materials()
    {
        Custom("glare","glare");
        Custom("contact_foot","footing");
        Standard("plain",.76f); Standard("double",.77f,0,true);
        Standard("iron",.55f,.52f);Standard("black",.62f,.07f);
        // Bodies that only leave a shade have points and nothing else. These two programs ask for no more.
        Custom("umbra","rearview");Custom("umbra_open","airframe");
        Standard("polished",.21f,.73f);
        Standard("glass",.115f,.37f,true,.39f);
        Standard("window",.2f,.37f);
        Custom("reflector","retro").SetShaderParameter(Word.Of("flecks"),Tex("noise.png"));
        Finish("steel",.41f,.62f,.13f,.28f);
        Finish("galva",.49f,.65f,.73f,.48f);
        Finish("rail",.56f,.58f,.79f,.54f).SetShaderParameter(Word.Of("cab_floor"),-500f);
        Finish("lacquer",.236f,.4f,.20f,.065f,.8f);
        Finish("chrome",.145f,.91f,.08f,.1f,.42f);
        Finish("alloy",.315f,.72f,.24f,.27f);
        Finish("poly",.60f,.07f,.13f,.37f);
        Finish("rubber",.77f,.045f,.32f,.58f);
        Finish("cloth",.9f,.015f,.22f,.72f);
        Finish("leather",.53f,.025f,.055f,.45f);
        Finish("enamel",.39f,.21f,.4f,.14f,.22f);
        foreach(var name in new[]{"form","floor","slab","pavement","stones","plaster","planks","siding","oak","brick","sandstone","brickold","slate","redroof","shingle","pine","bark","metal","hide","pebbles","granite","quartz","lichen","gravel","woods","meadow"})SurfaceMap(name,name);
        SurfaceMap("applewood","oak",1.48f,1.08f,1.09f);
        Emit("red",1.3f);Emit("marker",1.58f);Emit("white",2.5f);
        Emit("street_lamp",4.2f,0);Emit("tunnel_lamp",5.2f);Emit("room",1.3f,0);
    }
}
