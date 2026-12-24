using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
namespace Kammweg;

/// <summary>Binds surface programs of one kind into common volumes. The renderer compiles every
/// spatial shader in 28 variants of two stages, tens of megabytes each, and nearly all of that is
/// its own lighting code. A volume holds that code once. The material chooses its page with one
/// uniform, so the pictures stay exactly the same.
/// Bound together are only programs that agree in render modes and in everything that decides
/// about passes: transparency, discarded pixels, screen and depth pictures.</summary>
public static class Folio
{
    const string Key="km_page";
    const int MostPages=28,MostImages=120;
    // Programs with a light function of their own, and those whose dented twin the crash model looks up
    // by the name of the file.
    static readonly HashSet<string> open=["trim","ridge","crag","highcoast","fleet",
        "coach","curtain","emit","lamp_bowl","silo","corten","undercar"];
    static readonly HashSet<string> panes=["fleetpane","shopwindow","shades"];
    // Closed bodies and faces that nobody can walk around look the same from both sides. As few of them
    // as there are, they may also do without the common depth program.
    static readonly HashSet<string> closed=["boxwood","horology","lcd","mesh","ornament","wreckpool"];
    // These fill most of the picture. A shared program keeps the registers of its heaviest page for every
    // pixel, so the wide surfaces stay among themselves, each group around the one that costs most anyway.
    static readonly Dictionary<string,string> wide=new(){
        ["road"]="road",["basin"]="road",["dwelling"]="road",["frontage"]="road",["iso"]="road",["zinc"]="road",
        ["land"]="land",["schist"]="land",["drain"]="land",["punched"]="land",
        ["leaves"]="leaf",["gras"]="leaf",["farleaf"]="leaf",["fresco"]="leaf",
        ["coastal"]="grove",["sylvan"]="grove",
        ["surface"]="wall",["slipform"]="wall",["laminated"]="pane",["sidelight"]="pane"};
    sealed class Uniform
    {
        public string Name,Type,Array,Hint,Default,Slot;
        public string Shape=>Type+Array+Hint;
        public bool Image=>Type.Contains("sampler");
    }
    sealed class Program
    {
        public string Name,Trait;
        public readonly HashSet<string> Modes=[];
        public readonly List<string> Globals=[];
        public readonly List<Uniform> Uniforms=[];
        // Values of single nodes. The game sets them by name, so they keep their names and places.
        public readonly List<(string Name,string Place,string Line)> Instances=[];
        public readonly List<(string Name,string Type,bool Flat)> Varyings=[];
        public readonly List<(string[] Names,string Text)> Constants=[];
        public readonly List<(string Name,string Head,string Body)> Functions=[];
        public bool Alone;
        /// <summary>Pictures sampled for one pixel, helpers included. All pages of a volume take the
        /// registers of the heaviest one, so light and heavy programs do not share if there is a choice.</summary>
        public int Weight()
        {
            var known=new Dictionary<string,int>();
            int Of(string name)
            {
                if(known.TryGetValue(name,out int n))return n;
                known[name]=0;
                string body=Functions.Find(x=>x.Name==name).Body;
                if(body==null)return 0;
                int sum=0;
                foreach(Match m in call.Matches(body))sum+=m.Groups[1].Value.StartsWith("texture",StringComparison.Ordinal)||m.Groups[1].Value=="texelFetch"?1:Of(m.Groups[1].Value);
                return known[name]=sum;
            }
            return Of("fragment");
        }
    }
    static readonly Regex call=new(@"\b([A-Za-z_]\w*)\s*\(",RegexOptions.Compiled);
    sealed class Volume
    {
        public readonly List<Program> Pages=[];
        public readonly Dictionary<string,Uniform> Uniforms=[];
        public readonly Dictionary<string,(string Place,string Line)> Instances=[];
        public string Code;public Shader Shader;public bool Failed;
        public int Images=>Uniforms.Values.Count(u=>u.Image);
        public bool Accepts(Program p)
        {
            if(Pages.Count>=MostPages)return false;
            int more=0;
            foreach(var u in p.Uniforms){
                if(!Uniforms.TryGetValue(u.Slot,out var known))more+=u.Image?1:0;
                else if(known.Shape!=u.Shape)return false;
            }
            int nodes=Instances.Count;
            foreach(var (name,place,line) in p.Instances){
                if(Instances.TryGetValue(name,out var known)){if(known.Line!=line)return false;continue;}
                if(place!=""&&Instances.Values.Any(x=>x.Place==place)||Uniforms.ContainsKey(name))return false;
                nodes++;
            }
            if(Pages.Exists(q=>q.Uniforms.Exists(u=>p.Instances.Exists(x=>x.Name==u.Slot)))||p.Uniforms.Exists(u=>Instances.ContainsKey(u.Slot)))return false;
            // Values without a place of their own take the first ones in the order of their lines.
            var all=Instances.Values.Select(x=>x.Place).Concat(p.Instances.Where(x=>!Instances.ContainsKey(x.Name)).Select(x=>x.Place)).ToList();
            int free=all.Count(x=>x=="");
            if(free>0&&all.Exists(x=>x!=""&&int.Parse(x)<free))return false;
            return Images+more<=MostImages&&nodes<=14;
        }
        public void Take(Program p){Pages.Add(p);foreach(var u in p.Uniforms)Uniforms.TryAdd(u.Slot,u);foreach(var (name,place,line) in p.Instances)Instances.TryAdd(name,(place,line));}
    }
    static Task<Dictionary<string,(Volume,int)>> work;
    public static string Summary{get;private set;}="";
    public static void Begin(bool on)=>work=on?Task.Run(Compose):Task.FromResult(new Dictionary<string,(Volume,int)>());

    /// <summary>A material for this program, or null when the program keeps a file of its own.</summary>
    public static ShaderMaterial Material(string file,string key)
    {
        if(work==null)Begin(true);
        if(!work.Result.TryGetValue(file,out var place)||place.Item1.Failed)return null;
        var (volume,page)=place;
        if(volume.Shader==null){
            volume.Shader=new Shader{Code=Salt==0?volume.Code:Salted(volume.Code),ResourceName=string.Join('+',volume.Pages.Select(p=>p.Name))};
            var list=RenderingServer.GetShaderParameterList(volume.Shader.GetRid());
            if(list.Count==0&&RenderingServer.GetRenderingDevice()!=null){
                GD.PushWarning("Volume ",volume.Shader.ResourceName," does not compile, its programs stay separate");
                volume.Failed=true;return null;
            }
        }
        var m=new ShaderMaterial{Shader=volume.Shader,ResourceName=key};
        m.SetShaderParameter(Key,page);
        // A shared name can have another value on another page when nothing sets it.
        foreach(var u in volume.Pages[page].Uniforms){
            if(u.Slot!=u.Name)twins.Add(new(m,u.Name,u.Slot));
            else if(!u.Image&&u.Default!=volume.Uniforms[u.Slot].Default)m.SetShaderParameter(u.Name,Value(u));
        }
        return m;
    }
    // Pictures that two programs of a volume sample in different ways have a slot under a second
    // name. The game sets them by the first name, once, when it registers the material.
    readonly record struct Twin(ShaderMaterial Owner,string Name,string Slot);
    static readonly List<Twin> twins=[];
    static int settled;
    /// <summary>Hand new pictures over to their slots. Called every frame, works only after a registration.</summary>
    public static void Settle()
    {
        for(;settled<twins.Count;settled++){
            var t=twins[settled];
            t.Owner.SetShaderParameter(t.Slot,t.Owner.GetShaderParameter(t.Name));
        }
    }
    /// <summary>Local QA only: names whose picture was changed after the hand over.</summary>
    internal static string Audit()
    {
        string text="";
        for(int i=0;i<settled;i++)if(!twins[i].Owner.GetShaderParameter(twins[i].Name).Equals(twins[i].Owner.GetShaderParameter(twins[i].Slot))
            &&twins[i].Owner.GetShaderParameter(twins[i].Name).AsGodotObject()!=twins[i].Owner.GetShaderParameter(twins[i].Slot).AsGodotObject())text+=" "+twins[i].Owner.ResourceName+"."+twins[i].Name;
        return text;
    }
    internal static string Path(Material m)=>m is ShaderMaterial s&&s.Shader is {} code?code.ResourcePath is {Length:>0} p?System.IO.Path.GetFileNameWithoutExtension(p):code.ResourceName:null;

    static readonly Regex word=new(@"(?<![\w.])[A-Za-z_]\w*",RegexOptions.Compiled);
    static readonly Regex uniformForm=new(@"^uniform\s+(\w+)\s+(\w+)\s*(\[[^\]]*\])?\s*(:[^=]*)?(=.*)?$",RegexOptions.Compiled|RegexOptions.Singleline);
    static readonly Regex varyingForm=new(@"^varying\s+(flat\s+|smooth\s+)?(\w+)\s+(\w+)$",RegexOptions.Compiled);
    static readonly Regex nodeForm=new(@"^instance\s+uniform\s+\w+\s+(\w+)",RegexOptions.Compiled);
    static readonly Regex functionForm=new(@"^(\w+)\s+(\w+)\s*\(",RegexOptions.Compiled);
    static readonly Regex locals=new(@"\b(?:float|int|uint|bool|[biu]?vec[234]|mat[234])\s+([A-Za-z_]\w*)",RegexOptions.Compiled);
    static readonly HashSet<string> usual=["blend_mix","depth_draw_opaque","cull_back","specular_schlick_ggx","diffuse_lambert"];
    // Clear coat, normal maps, light through leaves and moved vertices have neutral values. A page
    // without them only pays for a few idle instructions, and these programs cover little of the picture.
    static readonly string[] traits=["ALPHA","ALPHA_SCISSOR_THRESHOLD","ALPHA_HASH_SCALE","ALPHA_ANTIALIASING_EDGE","DEPTH",
        "ANISOTROPY","SSS_STRENGTH","BENT_NORMAL_MAP","LIGHT_VERTEX","discard"];

    /// <summary>Local QA only. Programs that no driver has ever seen, for timing the very first start.</summary>
    public static int Salt;
    internal static string Salted(string code)=>Regex.Replace(code,@"void\s+fragment\s*\(\s*\)\s*\{",m=>m.Value+$"float km_salt=UV.x*{Salt}.0e-9;if(km_salt>1e30)discard;");
    /// <param name="all">Take every branch of the preprocessor, for questions about a program that keeps
    /// its own file. Such a program cannot be bound.</param>
    internal static string Read(string path,int depth=0,bool all=false,Dictionary<string,string> defined=null)
    {
        if(depth>8)throw new InvalidOperationException("Nested includes "+path);
        defined??=new(StringComparer.Ordinal);
        var text=new StringBuilder();
        // The wreck shares its files with the whole vehicle: one name switches lines on or off.
        var gates=new Stack<(bool Outer,bool Open)>();bool live=true;
        foreach(string raw in Godot.FileAccess.GetFileAsString(path).Split('\n')){
            string line=raw.TrimStart('\uFEFF').TrimEnd('\r');
            string bare=line.TrimStart();
            if(bare.StartsWith('#')){
                var part=bare.Split((char[])[' ','\t'],StringSplitOptions.RemoveEmptyEntries);
                if(all&&part[0]!="#include")continue;
                switch(part[0]){
                    case "#ifdef" or "#ifndef":{bool open=defined.ContainsKey(part[1])==(part[0]=="#ifdef");gates.Push((live,open));live&=open;break;}
                    case "#else":{var g=gates.Pop();gates.Push((g.Outer,!g.Open));live=g.Outer&&!g.Open;break;}
                    case "#endif":live=gates.Pop().Outer;break;
                    case "#include":
                        if(!live)break;
                        string target=bare.Split('"')[1];
                        text.Append(Read(target.StartsWith("res://",StringComparison.Ordinal)?target:"res://Shaders/"+target,depth+1,all,defined)).Append('\n');
                        break;
                    case "#define" when part.Length<=3&&!part[1].Contains('('):if(live)defined[part[1]]=part.Length==3?part[2]:"";break;
                    default:throw new InvalidOperationException("Preprocessor in "+path);
                }
                continue;
            }
            if(!live)continue;
            foreach(var (name,value) in defined)if(value!=""&&line.Contains(name))line=Regex.Replace(line,$@"\b{name}\b",value);
            int cut=line.IndexOf("//",StringComparison.Ordinal);
            text.Append(cut>=0?line[..cut]:line).Append('\n');
        }
        return Regex.Replace(text.ToString(),@"/\*.*?\*/","",RegexOptions.Singleline);
    }
    /// <summary>How a program meets the light: s stands there solid, m moves its vertices, c is cut out
    /// of a picture, b is transparent and leaves no shade.</summary>
    public static char Shade(string file)=>shades.GetOrAdd(file,static f=>{
        string code=Read("res://Shaders/"+f+".gdshader",0,true);
        if(Regex.IsMatch(code,@"\bdiscard\b|\bALPHA_SCISSOR|\bALPHA_HASH"))return 'c';
        if(Regex.IsMatch(code,@"\bALPHA\b|\bblend_add\b|\bblend_mul\b|\bdepth_draw_never\b"))return 'b';
        return Regex.IsMatch(code,@"\bVERTEX(\.\w+)?\s*[+\-*/]?=(?!=)|\bPOSITION\b|\bcull_front\b")?'m':'s';
    });
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string,char> shades=new(StringComparer.Ordinal);
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string,bool> sheets=new(StringComparer.Ordinal);
    public static bool TwoSided(string file)=>sheets.GetOrAdd(file,static f=>Read("res://Shaders/"+f+".gdshader",0,true).Contains("cull_disabled"));
    static Program Parse(string name,string code)
    {
        var p=new Program{Name=name};
        int start=0,curly=0,round=0;
        for(int i=0;i<code.Length;i++){
            char c=code[i];
            if(c=='(')round++;else if(c==')')round--;
            else if(c=='{')curly++;
            else if(c=='}'){
                if(--curly==0&&round==0){Item(code[start..(i+1)].Trim());start=i+1;}
            }else if(c==';'&&curly==0&&round==0){Item(code[start..i].Trim());start=i+1;}
        }
        void Item(string text)
        {
            if(text.Length==0)return;
            string first=word.Match(text).Value;
            switch(first){
                case "shader_type":if(!text.EndsWith("spatial",StringComparison.Ordinal))p.Alone=true;return;
                case "render_mode":foreach(string mode in text["render_mode".Length..].Split(','))if(!usual.Contains(mode.Trim()))p.Modes.Add(mode.Trim());return;
                case "group_uniforms":return;
                case "global":p.Globals.Add(Regex.Replace(text,@"\s+"," "));return;
                case "struct":p.Alone=true;return;
                case "instance":{
                    var m=nodeForm.Match(text);
                    if(!m.Success){p.Alone=true;return;}
                    p.Instances.Add((m.Groups[1].Value,Regex.Match(text,@"instance_index\s*\(\s*(\d+)").Groups[1].Value,Regex.Replace(text,@"\s+"," ")));
                    return;
                }
                case "uniform":{
                    var m=uniformForm.Match(text);
                    if(!m.Success){p.Alone=true;return;}
                    string Tidy(string s)=>Regex.Replace(s,@"\s+","");
                    p.Uniforms.Add(new(){Type=m.Groups[1].Value,Name=m.Groups[2].Value,Array=Tidy(m.Groups[3].Value),Hint=Hints(Tidy(m.Groups[4].Value)),Default=Tidy(m.Groups[5].Value)});
                    return;
                }
                case "varying":{
                    var m=varyingForm.Match(text);
                    if(!m.Success){p.Alone=true;return;}
                    p.Varyings.Add((m.Groups[3].Value,m.Groups[2].Value,m.Groups[1].Value.StartsWith("flat",StringComparison.Ordinal)));
                    return;
                }
                case "const":{
                    var names=new List<string>();int depth=0;string head=Regex.Replace(text,@"^const\s+\w+\s+","");
                    foreach(string part in SplitTop(head))names.Add(word.Match(part).Value);
                    p.Constants.Add((names.ToArray(),text+";"));_=depth;return;
                }
            }
            var f=functionForm.Match(text);
            int open=text.IndexOf('{');
            if(!f.Success||open<0){p.Alone=true;return;}
            string id=f.Groups[2].Value;
            if(p.Functions.Exists(x=>x.Name==id))p.Alone=true;
            p.Functions.Add((id,text[..open].Trim(),text[(open+1)..^1]));
        }
        string Of(string id)=>p.Functions.Find(x=>x.Name==id).Body??"";
        string vertex=Of("vertex"),fragment=Of("fragment");
        if(p.Functions.Exists(x=>x.Name=="light"))p.Alone=true;
        var used=new HashSet<string>(word.Matches(fragment).Select(m=>m.Value));
        // Panes show what is behind them and what they reflect, hardly any light of their own.
        if(panes.Contains(name))p.Modes.Add("diffuse_burley");
        if(closed.Contains(name))p.Modes.Add("cull_disabled");
        // Without light it does not matter how a program would have taken it.
        if(p.Modes.Contains("unshaded"))p.Modes.RemoveWhere(m=>m.StartsWith("diffuse_",StringComparison.Ordinal)||m.StartsWith("specular_",StringComparison.Ordinal)||m is "shadows_disabled" or "ambient_light_disabled");
        var trait=new List<string>(p.Modes.Order(StringComparer.Ordinal));
        foreach(string t in traits)if(used.Contains(t))trait.Add(t);
        // Solid bodies share one plain program for the depth and for every shadow as long as nothing in
        // their own program can move a vertex.
        if(!p.Modes.Contains("unshaded")&&!trait.Exists(t=>t.StartsWith("ALPHA",StringComparison.Ordinal)||t=="discard")&&(closed.Contains(name)||Written("VERTEX",vertex)))trait.Add("moving");
        // Blended surfaces never write depth, whether they say so or not, and may be cut out freely.
        if(trait.Contains("ALPHA")&&!trait.Exists(t=>t.StartsWith("ALPHA_",StringComparison.Ordinal))&&!p.Modes.Contains("depth_prepass_alpha")&&!p.Modes.Contains("depth_draw_always")){
            p.Modes.Add("depth_draw_never");
            if(!trait.Contains("depth_draw_never"))trait.Add("depth_draw_never");
            trait.Remove("discard");trait.Sort(StringComparer.Ordinal);
        }
        bool Written(string id,string body)=>Regex.IsMatch(body,@"(?<![\w.])"+id+@"(\.\w+|\[[^\]]*\])*\s*([-+*/]|<<|>>)?=(?!=)")
            ||p.Functions.Exists(x=>Regex.IsMatch(x.Head,@"\b(inout|out)\b")&&Regex.IsMatch(body,@"\b"+x.Name+@"\s*\((?>[^()]+|\((?<d>)|\)(?<-d>))*?(?<![\w.])"+id+@"\b"));
        if(p.Modes.Contains("unshaded")&&used.Contains("NORMAL"))trait.Add("normal");
        foreach(string t in new[]{"POSITION","MODELVIEW_MATRIX","PROJECTION_MATRIX","Z_CLIP_SCALE"})if(Written(t,vertex))trait.Add("v:"+t);
        foreach(var u in p.Uniforms)foreach(string h in new[]{"hint_screen_texture","hint_depth_texture","hint_normal_roughness_texture"})if(u.Hint.Contains(h))trait.Add(h);
        if(p.Instances.Count>0)trait.Add(p.Instances.TrueForAll(x=>x.Place!="")||p.Instances.TrueForAll(x=>x.Place=="")?"instance":"instance "+p.Name);
        p.Trait=string.Join(' ',trait);
        return p;
    }
    static string Hints(string text)=>text.Length<2?"":":"+string.Join(',',SplitTop(text[1..]).Order(StringComparer.Ordinal));
    static IEnumerable<string> SplitTop(string text)
    {
        int depth=0,from=0;
        for(int i=0;i<text.Length;i++){
            if(text[i] is '(' or '{' or '[')depth++;else if(text[i] is ')' or '}' or ']')depth--;
            else if(text[i]==','&&depth==0){yield return text[from..i];from=i+1;}
        }
        yield return text[from..];
    }
    static string Rename(string text,Dictionary<string,string> names)
        =>names.Count==0?text:word.Replace(text,m=>names.TryGetValue(m.Value,out var other)?other:m.Value);

    static Dictionary<string,(Volume,int)> Compose()
    {
        var shelf=new Dictionary<string,(Volume,int)>();
        try{
            var files=new SortedSet<string>(StringComparer.Ordinal);
            foreach(string f in DirAccess.GetFilesAt("res://Shaders")){
                string file=f.EndsWith(".remap",StringComparison.Ordinal)?f[..^6]:f;
                if(file.EndsWith(".gdshader",StringComparison.Ordinal))files.Add(file[..^9]);
            }
            var kinds=new SortedDictionary<string,List<Volume>>(StringComparer.Ordinal);
            var pages=new List<Program>();
            foreach(string name in files){
                // The dented twins are loaded by the crash model itself.
                if(open.Contains(name)||name.EndsWith("wreck",StringComparison.Ordinal))continue;
                try{
                    var p=Parse(name,Read("res://Shaders/"+name+".gdshader"));
                    if(wide.TryGetValue(name,out var group))p.Trait+=" "+group;
                    if(!p.Alone)pages.Add(p);
                }
                catch(Exception e){GD.Print("Program ",name," stays separate: ",e.Message);}
            }
            // One name, several kinds of value: numbers keep the name, then the most frequent way to sample.
            foreach(var same in pages.SelectMany(p=>p.Uniforms).GroupBy(u=>u.Name)){
                var shapes=same.GroupBy(u=>u.Shape).OrderBy(g=>g.First().Image).ThenByDescending(g=>g.Count()).ThenBy(g=>g.Key,StringComparer.Ordinal).ToList();
                for(int i=0;i<shapes.Count;i++)foreach(var u in shapes[i])u.Slot=i>0&&u.Image?u.Name+"_s"+i:u.Name;
            }
            foreach(var p in pages.Select(p=>(p,w:p.Weight())).OrderBy(x=>x.w).ThenBy(x=>x.p.Name,StringComparer.Ordinal).Select(x=>x.p)){
                if(!kinds.TryGetValue(p.Trait,out var set))kinds[p.Trait]=set=[];
                var home=set.Find(v=>v.Accepts(p));
                if(home==null)set.Add(home=new());
                home.Take(p);
            }
            int volumes=0;
            foreach(var set in kinds.Values)foreach(var volume in set){
                if(Footprint.On)GD.Print("Volume of ",volume.Pages.Count,", ",volume.Images," pictures: ",string.Join(' ',volume.Pages.Select(p=>p.Name+":"+p.Weight()))," | ",volume.Pages[0].Trait);
                if(volume.Pages.Count<2)continue;
                volume.Code=Print(volume);volumes++;
                for(int i=0;i<volume.Pages.Count;i++)shelf[volume.Pages[i].Name]=(volume,i);
            }
            Summary=$"{files.Count} programs, {shelf.Count} of them in {volumes} volumes, {files.Count-shelf.Count+volumes} to compile";
        }catch(Exception e){GD.PushWarning("Programs are not bound: ",e.Message);shelf.Clear();}
        return shelf;
    }
    /// <summary>Local QA only: the bound sources as files.</summary>
    internal static void Dump(string folder)
    {
        System.IO.Directory.CreateDirectory(folder);
        foreach(var volume in work.Result.Values.Select(x=>x.Item1).Distinct())
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder,volume.Pages[0].Name+".gdshader"),"// "+string.Join(' ',volume.Pages.Select(p=>p.Name))+" | "+volume.Pages[0].Trait+"\n"+volume.Code);
    }
    static string Print(Volume volume)
    {
        var text=new StringBuilder("shader_type spatial;\n");
        var modes=volume.Pages[0].Modes;
        if(modes.Count>0)text.Append("render_mode ").Append(string.Join(',',modes.Order(StringComparer.Ordinal))).Append(";\n");
        foreach(string g in volume.Pages.SelectMany(p=>p.Globals).Distinct().Order(StringComparer.Ordinal))text.Append(g).Append(";\n");
        text.Append("uniform int ").Append(Key).Append("=0;\n");
        foreach(var x in volume.Instances.Values)text.Append(x.Line).Append(";\n");
        foreach(var u in volume.Uniforms.Values)text.Append("uniform ").Append(u.Type).Append(' ').Append(u.Slot).Append(u.Array).Append(u.Hint).Append(u.Default).Append(";\n");
        var slots=new HashSet<string>();
        var known=new Dictionary<string,string>();
        var helpers=new StringBuilder();
        var stage=new Dictionary<string,StringBuilder>{["vertex"]=new(),["fragment"]=new()};
        var reserved=new HashSet<string>(volume.Uniforms.Keys);reserved.UnionWith(volume.Instances.Keys);
        foreach(var p in volume.Pages)foreach(var f in p.Functions)if(f.Name is not ("vertex" or "fragment"))reserved.Add(f.Name);
        for(int i=0;i<volume.Pages.Count;i++){
            var p=volume.Pages[i];
            var names=new Dictionary<string,string>();
            var own=new HashSet<string>(p.Uniforms.Select(u=>u.Name));own.UnionWith(p.Instances.Select(x=>x.Name));
            // Whatever another page calls a uniform or a function may be a local name here.
            foreach(var f in p.Functions)if(!volume.Uniforms.ContainsKey(f.Name))own.Add(f.Name);
            foreach(string other in reserved)if(!own.Contains(other))names[other]=other+"_k"+i;
            foreach(var u in p.Uniforms)if(u.Slot!=u.Name)names[u.Name]=u.Slot;
            var count=new Dictionary<string,int>();
            foreach(var (name,type,flat) in p.Varyings){
                string kind=(flat?"kf_":"kv_")+type;int n=count.GetValueOrDefault(kind);count[kind]=n+1;
                string slot=kind+"_"+n;names[name]=slot;
                if(slots.Add(slot))text.Append("varying ").Append(flat?"flat ":"").Append(type).Append(' ').Append(slot).Append(";\n");
            }
            foreach(var (constants,line) in p.Constants){
                foreach(string c in constants)names[c]=c+"_k"+i;
                helpers.Append(Rename(line,names)).Append('\n');
            }
            foreach(var (name,head,body) in p.Functions){
                if(name is "vertex" or "fragment")continue;
                string id=names.GetValueOrDefault(name,name);
                // A parameter may bear the name of a varying or uniform that the file declares further down.
                var local=locals.Matches(head[head.IndexOf('(')..]+body).Select(m=>m.Groups[1].Value)
                    .Where(x=>p.Varyings.Exists(v=>v.Name==x)||p.Uniforms.Exists(u=>u.Name==x)||p.Instances.Exists(u=>u.Name==x)).ToHashSet();
                string Whole()
                {
                    var map=names;
                    if(local.Count>0){map=new(names);foreach(string x in local)map[x]=x+"_k"+i;}
                    return Rename(head,map)+"{"+Rename(body,map)+"}\n";
                }
                string copy=Whole();
                if(known.TryGetValue(id,out var old)){
                    if(old==copy)continue;
                    id=names[name]=name+"_k"+i;copy=Whole();
                }
                known[id]=copy;helpers.Append(copy);
            }
            foreach(var (name,code) in stage){
                string body=p.Functions.Find(x=>x.Name==name).Body;
                if(string.IsNullOrWhiteSpace(body))continue;
                code.Append(code.Length>0?"else ":"").Append("if(").Append(Key).Append("==").Append(i).Append("){").Append(Rename(body,names)).Append("}\n");
            }
        }
        text.Append(helpers);
        foreach(var (name,code) in stage)if(code.Length>0)text.Append("void ").Append(name).Append("(){\n").Append(code).Append("}\n");
        return text.ToString();
    }
    static Variant Value(Uniform u)
    {
        string s=u.Default.TrimStart('=');
        var numbers=Regex.Matches(s,@"(?<![\w])[-+]?(\d+\.?\d*|\.\d+)([eE][-+]?\d+)?").Select(m=>float.Parse(m.Value,System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        float At(int i)=>numbers.Length==0?0:numbers.Length==1?numbers[0]:i<numbers.Length?numbers[i]:0;
        return u.Type switch{
            "float"=>At(0),"int"=>(int)At(0),"bool"=>s=="true",
            "vec2"=>new Vector2(At(0),At(1)),"vec3"=>u.Hint.Contains("source_color")?new Color(At(0),At(1),At(2)):new Vector3(At(0),At(1),At(2)),
            "vec4"=>u.Hint.Contains("source_color")?new Color(At(0),At(1),At(2),At(3)):new Vector4(At(0),At(1),At(2),At(3)),
            _=>default};
    }
}
