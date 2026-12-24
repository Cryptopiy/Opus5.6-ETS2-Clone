using Godot;
using System;
using static System.MathF;
using static Kammweg.M;
using static Kammweg.Palette;

namespace Kammweg;

public readonly record struct Ground(Vector3 Position,float Forest,float Dry,float Alpine,float Crop)
{
    public Color Tint=>new(Forest,Dry,Alpine,Crop);
}

/// <summary>Continuous ribbons attached to the alignment. Nearby samples use the road right
/// vector. At distance the averaging baseline grows to avoid folding the terrain in bends.</summary>
public sealed partial class Landscape
{
    readonly Route route;
    public const int Block=200;
    public const int Blocks=Route.Len/Block;
    public readonly Crossways Links;
    public Landscape(Route alignment){route=alignment;Links=new(route);Alp.Read();Arable.Read();Linden.Read();}
    public static void Register(Materials mats)
    {
        ShaderMaterial road=mats.Custom("road","road",true);
        road.SetShaderParameter("freight_tex",mats.Tex("loading.png"));
        road.SetShaderParameter("gravel_tex",mats.Tex("pitted.png"));
        road.SetShaderParameter("main_tex",mats.Tex("bitumen.jpg"));
        road.SetShaderParameter("nr_tex",mats.Tex("bitumen_nr.png"));
        road.SetShaderParameter("patch_tex",mats.Tex("mended.jpg"));
        road.SetShaderParameter("grain_tex",mats.Tex("grit.jpg"));
        road.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        road.SetShaderParameter("repair_tex",mats.Tex("repair.png"));
        road.SetShaderParameter("ice_tex",mats.Tex("powder.jpg"));
        var bar=mats.Custom("splice","splice",true);
        bar.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        bar.SetShaderParameter("seal",mats.Tex("pitted.png"));
        bar.SetShaderParameter("oxide",mats.Tex("corten.png"));
        bar.SetShaderParameter("grain_tex",mats.Tex("bitumen.jpg"));
        bar.SetShaderParameter("track_tex",mats.Tex("runmark.png"));
        var land=mats.Custom("earth","land");
        land.SetShaderParameter("wrack",mats.Tex("wrack.png"));
        foreach(string name in new[]{"meadow","scree","woods","drygrass","powder","gravel","leaves","granite","quartz","lichen"})
           land.SetShaderParameter(name+"_tex",mats.Tex(name+".jpg"));
        land.SetShaderParameter("pale_tex",mats.Tex("pegmatite.png"));
        land.SetShaderParameter("lane_tex",Arable.Tracks());
        land.SetShaderParameter("acreages",Arable.Coverage());
        land.SetShaderParameter("linden_tex",mats.Tex("linden.png"));
        land.SetShaderParameter("land_use",Linden.Coverage());
        land.SetShaderParameter("alpway",Linden.TrailMap());
        land.SetShaderParameter("grazed",mats.Tex("matten.png"));
        land.SetShaderParameter("loam_tex",mats.Tex("furrows.png"));
        land.SetShaderParameter("acre_tex",mats.Tex("acre.png"));
        land.SetShaderParameter("paddock_tex",mats.Tex("paddock.png"));
        land.SetShaderParameter("straw_tex",mats.Tex("stubble.png"));
        land.SetShaderParameter("canopy_tex",mats.Tex("forestcover.png"));
        land.SetShaderParameter("strata_tex",mats.Tex("strata.png"));
        land.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
        land.SetShaderParameter("gravel_nr",mats.Tex("gravel_nr.png"));
        land.SetShaderParameter("rock_nr",mats.Tex("quartz_nr.png"));
        // Each survey is 23 MB plus its smaller levels, one thread for each.
        static ImageTexture Field(string name)
        {
            var slope=Godot.FileAccess.GetFileAsBytes($"res://Textures/{name}_slope.dat");
            using var field=Image.CreateFromData(2400,2400,false,Image.Format.Rgba8,slope);
            field.GenerateMipmaps();
            return Larder.Alone(()=>ImageTexture.CreateFromImage(field));
        }
        string[] masses=["mountain","glarus","alpstein","mischabel"];
        var surveys=Array.ConvertAll(masses,name=>System.Threading.Tasks.Task.Run(()=>Field(name)));
        foreach(var name in masses){
            var mass=mats.Custom(name,"ridge");
            mass.SetShaderParameter("alpine",mats.Tex(name=="mountain"?"alpine.jpg":name+".jpg"));
            mass.SetShaderParameter("rock_tex",mats.Tex("granite.jpg"));
            mass.SetShaderParameter("prism",mats.Tex("prism.png"));
            mass.SetShaderParameter("survey",surveys[Array.IndexOf(masses,name)].GetAwaiter().GetResult());
            mass.SetShaderParameter("noise_tex",mats.Tex("noise.png"));
            mass.SetShaderParameter("unit",name is "mountain" or "mischabel"?0f:name=="glarus"?1f:2f);
        }
    }

    static float Wilderness(Vector3 p,float s,float distance)
    {
        float country=1-Route.Alps(s)-Route.Fjord(s)*.78f;
        float stand=Fbm(p,145)*.59f+Fbm(p,46)*.26f+Fbm(p,590)*.15f;
        float forest=S(.30f,.65f,stand+Min(distance,190)*.00023f-country*.085f);
        return forest;
    }
    public static float Village(float s)
    {
        float d=Route.Depth(Route.Streets,s);
        return S(-40,0,d);
    }
    public static bool Field(float s,int side)
    {
        return s>23500&&s<28100 && ((side>0&&s<25650)||(side<0&&s>25750));
    }
    public static float Quay(float s)=>Lerp(43.2f,79.7f,S(13985,14480,s))+
                            12*S(12920,12600,s)-9*S(15150,15560,s);
    public static float Shore(float s)
    {
        return Lerp(1040+414*Sin(s*.0031f)+133*Sin(s*.0081f),1950,Route.Docks(s));
    }
    public Ground Sample(float s,float side)
    {
        return Sample(route.Sample(s),Abs(side),side<0?-1:1);
    }
    public Ground Sample(in Section q,float distance,int sign)
    {
        float s=q.S,d=distance,away=Max(0,d-q.Half);
        Vector3 r=q.R;
        if(d>45){
            float arc=d*1.35f;
            Vector3 baseR=(route.At(s+arc)-route.At(s-arc)).Cross(Y).Normalized();
            r=r.Lerp(baseR,S(45,180,d)).Normalized();
        }
        Vector3 p=q.O+r*sign*d;
        float x=p.X,z=p.Z;
        float coast=Route.Fjord(s),alps=Route.Alps(s),port=Route.Docks(s),urban=Village(s);
        float forest=Wilderness(p,s,d);
        float t=Fbm(p,1860),big=Fbm(p,633),med=Fbm(p,170),small=Fbm(p,36);
        float variation=(t-.5f)*2.8f+(big-.5f)*1.45f;
        float fine=(Fbm(p,8)-.5f)*.41f+(Noise(x*.49f,z*.49f)-.5f)*.08f;
        float rib=1-Abs(Fbm(x/360+med*.47f,z/682+big*.6f)-.5f)*2;
        float crease=Fbm(x/126-z/178,z/84);
        float valley=Sat(alps+coast);
        float shelf=sign>0 ? .4f+.48f*Sin(.00177f*s+.35f) : .39f-.53f*Sin(.00177f*s+.35f);
        if(s>28200)shelf=Lerp(shelf,sign>0?.56f:.20f,S(29200,30000,s));
        float approach=S(670,1100,s)*S(2100,1550,s);
        shelf=Lerp(shelf,sign>0?.65f:-.11f,approach);
        float rock=Sat(shelf*.70f+big*.55f+variation*.35f);
        float plain=(med-.5f)*.164f+(big-.5f)*.122f+(small-.5f)*.105f;
        float baseY=q.P(sign*q.Half).Y;
        float rise=Max(0,away-3.1f);
        float rural=(1-valley)*(1-port);
        float shoulder= -.062f-.38f*S(.7f,3.8f,away)+.26f*S(3.8f,7,away);
        float pastures=plain*Min(85,rise)+(big-.46f)*Min(230,rise)*.28f+(t-.36f)*Min(555,rise)*.29f;
        float lower=rise*(.08f+rock*.39f+plain+(shelf-.42f)*.43f-(.63f-rock)*.49f);
        float mountainSide=sign<0?.69f:1;
        float foot=Min(rise,335)*(.075f+.34f*rock+.14f*rib);
        float peak=foot+(med-.48f)*Min(104,rise)*.62f+(crease-.5f)*Min(rise,58)*.25f;
        peak+=Min(Max(rise-300,0),980)*(.045f+.14f*big+.15f*t);
        float ridge=Lerp(lower,peak*mountainSide,S(110,355,rise));
        // The glacial valley swings underneath the road and out past the ridge
        // pierced by Kellerwand tunnel. Snowy peaks are seen over two timbered spurs.
        float inner=sign<0?S(320,815,s)*S(3580,2500,s):0;
        float clearing=0;
        if(inner>0){
            float bed=(132+38*big+36*med+29*Sin(.0039f*s+1.6f));
            float width=298+72*Sin(.0028f*s-.7f)+51*big;
            float grade=away/width;
            float flank=Max(0,away-width*.86f);
            float across=Sin(.0084f*s-.021f*away+3.1f*med);
            float lift=Min(1.0f,flank*.00122f);
            // Terraces on the sun-facing slope. The ravine is lower and less regular.
            float floor=(21+16*big+9*med)-baseY;
            float drop=Lerp(0,floor,S(-.17f,.99f,grade));
            drop+=S(.01f,.22f,grade)*((crease-.5f)*8+(small-.51f)*4-(1-grade)*9);
            drop+=lift*(bed+45+49*big+38*variation)+
                  S(7,180,flank)*((37+42*rib)*(1-lift)+49*(med-.48f)+14*(crease-.48f)+across*4);
            float comb=Sat(.54f+.36f*(med-.44f)+.22f*(big-.45f)+.3f*across);
            clearing=S(0,56,flank)*S(902,410,flank)*S(.21f,.54f,comb)*S(.19f,.60f,1-forest);
            clearing=Max(clearing,.74f*S(.33f,.98f,grade)*S(1.74f,1.3f,grade));
            clearing=Sat(clearing+.69f*S(.14f,.6f,grade)*S(1.04f,.78f,grade)*comb);
            float glacier=inner*S(2725,1040,away)*S(.3f,22,away);
            drop=Lerp(drop,drop*.35f+ridge*.66f,S(2120,2920,s)*S(0,110,away)*S(415,130,away));
            ridge=Lerp(ridge,Max(13-baseY,drop),glacier);
            forest=Lerp(forest,Sat(forest*1.41f-.18f-.88f*clearing),glacier);
            clearing*=glacier;
        }
        float slope=Lerp(pastures,ridge,alps);
        float nearRoad=Band(s,18300,19300,125)+Band(s,21400,22400,125);
        slope*=1-.88f*nearRoad*S(130,61,d);
        float berm=q.Split*(1-valley)*(.30f+.57f*Sin(.0064f*s))*Min(away,12.5f)*S(1,7,away)*S(65,13,away);
        if(s>15900&&s<23700){
            float open=sign>0 ? Band(s,16350,16870,86)+Band(s,17204,17630,67)+Band(s,19400,20400,174)
                             : Band(s,16831,17356,81)+Band(s,18010,18255,70)+Band(s,21222,21420,151);
            float roll=.236f+.086f*Sin(.01648f*s+.3f*sign);
            berm=Lerp(berm,berm*roll-Sat(open)*Min(1.637f,rise*.0967f),Band(s,16100,23500,192));
        }
        float dry=Sat(.52f+.31f*variation+.85f*(med-.48f)+.29f*(small-.5f)-forest*.30f);
        dry=Sat(dry+.42f*clearing);
        float micro=(small-.5f)*Min(away,10)*(.12f+valley*.14f)+fine;
        float y=baseY+shoulder+slope+berm+micro*S(.55f,5,away);
        float bridge=Route.Depth(Route.Bridges,s),tunnel=Route.Depth(Route.Tunnels,s);
        if(bridge>-130){
            float span=S(-9-Min(110,away),44+Min(120,away),bridge)*S(390,25,away);
            float bed=(q.Area==Region.Alps?48:18)*(1+.11f*Sin(.038f*s));
            y-=span*(bed+Max(0,y-baseY)*.71f);
        }
        if(coast>0){
            float remnant=Band(s,8780,9570,284);
            float cliffs=rise*(.43f+.41f*med+.54f*big+.32f*(crease-.5f));
            float back=Min(away,860)*(.39f+.27f*rib+variation*.32f+.17f*big);
            float left=Lerp(cliffs,back,S(30,380,away))+(small-.5f)*Min(away,55)*.76f;
            left*=.49f+.36f*S(-.92f,.65f,Sin(.00425f*s-.4f));
            left+=S(11,102,away)*((rib-.52f)*31+(crease-.5f)*24+(small-.5f)*15);
            left*=1-.45f*remnant*S(24,184,away);
            float sea= -6+(big-.62f)*9;
            float support=Max(0,away-1.42f);
            float bank=baseY+shoulder+micro*1.45f-Min(support*(.62f+med*.54f+small*.21f+fine*.47f),baseY+5);
            bank+=S(3,19,away)*((crease-.5f)*4.1f+(Fbm(p,5)-.5f)*2.1f);
            float bluff=away-Shore(s);
            float setback=59+66*Sin(.00388f*s)+9*Sin(.015f*s);
            float shoulderHeight=Max(0,bluff+24+42*(med-.45f));
            float spine=Min(910,Max(0,bluff-setback));
            float variation2=.65f+.23f*Sin(s*.0047f+1.25f)+.25f*variation;
            float rockShore=sea+Min(125,shoulderHeight)*(.14f+.18f*med)+
                    spine*variation2*(.22f+.4f*big+.34f*rib+.36f*(med-.53f)+.06f*Sin(s*.013f))+
                    (small-.48f)*11+S(9,280,spine)*((crease-.5f)*44+(small-.46f)*18);
            if(bluff>0)forest=Max(forest,S(-6,88,bluff)*(.66f+.48f*(rib-.34f)));
            float waterLevel=Max(bank,rockShore);
            float land=sign>0?waterLevel:baseY+shoulder+left+micro;
            land=Lerp(land,sea,S(-4-Min(away,54),46,bridge)*S(sign<0?710:1800,0,away));
            y=Lerp(y,land,coast);
            dry*=1-.45f*coast;
        }
        if(tunnel>-255){
            // A rock spur that curls around the approach. At the portal the arch retains the fill.
            float ledge=S(2,7,tunnel);
            float inlet=Min(1.17f*away,168);
            float apron=S(2-inlet,7-inlet*.52f+Min(29,away)*.97f,tunnel);
            float tunnelMass=S(-1-inlet*.33f,105+inlet*.18f,tunnel);
            float h=10.4f*ledge+(50+big*83+med*22)*tunnelMass;
            float wall=baseY+h+Min(away,101)*(.31f+crease*.30f)+(small-.45f)*Min(away,65)*.59f;
            float strength=apron*S(332,36,away);
            if(s<2800){
                float shoulderRock=sign<0?-.44f-.37f*big:.32f+.27f*med;
                float arch=11.6f*ledge+(34+26*big+17*med)*S(3,164,tunnel);
                wall=baseY+arch+shoulderRock*away+Min(1,away*.057f)*((small-.43f)*13+(crease-.41f)*8);
                strength=apron*S(sign<0?264:218,sign<0?90:64,away);
            }
            y=Lerp(y,Max(wall,y),strength);
            forest=Max(forest,strength*.89f);
        }
        if(port>0){
            float dock=baseY-.116f-S(1.7f,9f,away)*.14f;
            if(sign>0){
                float quay=Quay(s);
                dock-=16*S(quay-14,quay-3,away);
                if(away>920){
                    float bank=1850+211*Sin(s*.0046f)+438*(big-.5f)+157*(med-.5f);
                    float crest=.58f+.48f*Sin(s*.0037f)+.23f*Sin(s*.00886f+1.12f);
                    float prominence=58+105*t+78*big+103*(rib-.39f)+43*(med-.5f)+crest*152;
                    dock+=S(bank-23,bank+670,away)*(prominence+69*(crease-.5f)+83*(small-.5f))+
                         S(bank,bank+1260,away)*(.44f+.53f*Sin(s*.0052f))*127;
                    dock-=S(bank+1030,bank+2180,away)*(prominence*.28f+107);
                    forest=Max(forest,S(bank,bank+104,away)*.83f);
                }
            }else{
                dock+=S(133,611,away)*(13+36*big+variation*8);
            }
            y=Lerp(y,dock,Max(port,Band(s,12599,15801,137)));
            forest*=1-port*S(305,144,away);
        }
        // Marshes and exposed riprap where the apron gives way to the water.
        if(sign>0&&s>=15800&&s<16168){
            float wet=S(15800,15819,s)*S(16168,16015,s)*S(492,218,away);
            float reed=25.3f*Sin(.083f*s)+8.7f*Sin(.126f*s+2.3f*small);
            float shore=54+reed+34*(med-.45f)+22*(small-.48f)+.00147f*(s-15830)*(s-15830);
            float head=away-shore;
            float cliff=Lerp(baseY+Min(rise,7)*plain,-8-6*small,S(-19,15,head));
            cliff+=S(1,8,away)*(fine*2.7f+1.65f*(small-.54f)+1.5f*Sin(.065f*away+.023f*s));
            cliff+=shoulder;
            y=Lerp(y,cliff,wet);
            forest=Lerp(forest,.19f+.62f*med,wet);
        }
        if(sign>0&&s>18164&&s<22540){
            var spur=Spur.At(q);
            if(spur.Active){
                float link=S(-146,-101,spur.Depth)*S(spur.Number==2?121:spur.Outer+24,spur.Number==2?99:spur.Outer+4,distance);
                float designed=q.P(distance,-.213f).Y;
                designed-=.46f*S(7,18,away)*S(spur.Center-2,spur.Center-20,distance);
                y=Lerp(y,designed+.11f*fine,link);
                forest*=1-link;
            }
        }
        float crop=0;
        if(urban>0){
            float foundations=urban*S(42,19,away);
            float level=baseY+.085f+S(2,27,away)*Min(.45f,plain*4);
            y=Lerp(y,level,foundations);
            forest*=1-Max(crop,foundations);
        }
        if(away<.5f && bridge<0 && tunnel<0)
            y=Lerp(baseY-.044f,y,S(0,.5f,away));
        if(sign>0&&away>202&&s>5940&&s<13040){
            // A continuous deep bed under the separately tessellated Solvik cliffs.
            float water=S(5970,6970,s)*S(13020,12200,s)*S(202,403,away);
            y=Lerp(y,-24+11*big,water);
        }
        if(sign>0&&s>6050&&s<7110&&away>2){
            // A glacial scoop in the last bend opens the view of the headwater.
            // Keep the crest of the road, and shape the shore independently of
            // the coarse, much longer triangles underneath the sea.
            float shore=123*S(6540,6110,s)+25+7*Sin(.0317f*s)+9*(big-.47f);
            shore+=27*Band(s,6620,6650,51)+54*Band(s,6355,6400,86);
            float across=away/shore;
            float jagged=(small-.5f)*9.13f+(med-.46f)*11+3.1f*(Fbm(p,11)-.54f);
            float wave=.87f*Sin(.51f*away-.071f*s)+1.44f*Sin(.104f*s+.143f*away);
            float rockface=baseY*(1.106f-1.02f*Min(across,1.52f))-.84f;
            rockface+=(jagged+wave)*S(.12f,.61f,across)*S(1.81f,1.09f,across);
            float edge=Lerp(rockface,-21+6*big,S(1.08f,1.65f,across));
            float blend=S(6120,6391,s)*S(7040,6840,s)*S(2,7,away);
            y=Lerp(y,Min(y+.55f,edge),blend);
            forest=Lerp(forest,.18f+.53f*med,blend*S(45,12,away));
        }
        if(s>3694&&s<3958&&away<122){
            float pasture=Band(s,3773,3886,74)*S(118,45,away)*S(.8f,3.8f,away);
            float slopeSide=sign<0?-.021f:.141f;
            float rising=baseY+shoulder*.41f+S(2,11,away)*(away-3)*slopeSide+S(1,21,away)*(.84f*(small-.4f)+1.16f*Sin(.059f*s+.083f*away));
            y=Lerp(y,rising,pasture*(1-urban*.78f*S(39,12,away)));
            dry=Lerp(dry,.22f+.4f*small,pasture);
            forest*=1-pasture;
        }
        if(sign<0&&s<2810){
            Alp.Level(s,d,p,ref y,ref forest,ref dry);
            Alp.Talus(s,d,p,ref y,ref forest);
        }
        if(sign<0&&alps>.002f&&away>620){
            // Preserve a rolling spur at tree height, then descend under the surveyed band.
            float shelfTop=(.57f+.74f*med)*31+34*Fbm(p,366)+18*crease;
            float shelfBase=baseY+82+shelfTop+34*(big-.5f)+67*(rib-.78f);
            float saddle=S(660,1190,away)*alps;
            float hillside=Lerp(shelfBase,86+83*med,S(1100,2260,away));
            y=Lerp(y,Min(y,hillside),saddle);
        }
        if(sign<0&&coast>.002f&&away>808){
            // Flatten the far end of the fjord's landward spur under the Glarus
            // ridges. The distant faces are seen from the reverse side at the pass.
            float high=315+115*(big-.49f)+147*(rib-.66f)+68*(med-.48f);
            float track=high+141*Sin(.00587f*s+.00271f*away)*S(882,1480,away);
            float ledge=Lerp(track,107+71*big,S(1190,2600,away));
            y=Lerp(y,Min(y,ledge),S(861,1768,away)*coast);
        }
        if(s>970&&s<2300&&d<742)Kesselbach.Carve(p,ref y,ref crop,ref forest);
        if(s>16060&&s<23585)Arable.Level(s,d,sign,away,baseY,big,med,small,ref y,ref forest,ref dry);
        if(s>23588&&s<27981)Linden.Meadow(s,d,sign,away,urban,baseY,big,med,small,ref y,ref forest,ref dry,ref crop);
        if(s>15530&&s<23798&&away>19){
            float soilCut=0;
            Links.Grade(s,p,ref y,ref forest,ref dry,ref soilCut);
            if(s>16030&&s<23580)crop=soilCut;
        }
        p.Y=y;
        // The narrow road is 8.8 m wide, but the tunnel interior widens to 10.18 m.
        // Leave lateral room for the footway at the cut, including on banked curves.
        if(tunnel> -3&&away<4.2f){
            float outerWall=s<2600?10.74f:5.09f;
            float lateral=sign*q.R.Dot(p-q.O);
            float rebate=Math.Clamp(outerWall+.34f-lateral,0,2.1f)*S(-3,0,tunnel)*S(4.2f,1.6f,away);
            p+=q.R*(sign*rebate);
        }
        return new(p,Sat(forest),Sat(dry),Sat(valley),Sat(crop));
    }
    internal static readonly float[][] Edges=[
        [0,.49f,1.12f,1.74f,2.4f,3.36f,4.7f,6,7.7f,9.5f,12,15,19,23,27,32,38,45,54,64,78,94,112],
        [112,127,142,158,174,192,212,234,258,283,311,342,375,410,450,494,540,590,650,713,780,850],
        [850,875,900,925,952,981,1010,1041,1072,1103,1138,1173,1210,1250,1290,1330,1370,1410,1450,1500,1550,1600,1650,1720,1790,1870,1950,2040,2140,2260,2390,2540,2700,2900,3150,3500,3900,4280]
    ];
    // The braided watercourse and close banks need shorter triangles than the hills.
    // Preserve all vertices along the boundary to stitch to the regular quadrangles.
    static float[] Subdivide(float[] ring)
    {
        System.Collections.Generic.List<float> edges=[ring[0]];
        for(int i=1;i<ring.Length;i++){
            int n=(int)Ceiling((ring[i]-ring[i-1])/(ring[i]<539?2.94f:ring[i]<=780?3.81f:12.6f));
            for(int j=1;j<=n;j++)edges.Add(j==n?ring[i]:Lerp(ring[i-1],ring[i],(float)j/n));
        }
        return edges.ToArray();
    }
    static readonly float[][] Watercourse=[Subdivide(Edges[0]),Subdivide(Edges[1])];
    static readonly float[] Farmland=FieldRing();
    static float[] FieldRing(){
        System.Collections.Generic.List<float> edges=[112];
        for(int i=1;i<Edges[1].Length;i++){
            float a=Edges[1][i-1],b=Edges[1][i];
            int count=(int)Ceiling((b-a)/(a<348?5.95f:a<739?7.46f:11.54f));
            for(int j=1;j<=count;j++)edges.Add(j==count?b:Lerp(a,b,j/(float)count));
        }
        return edges.ToArray();
    }
    static readonly float[][] Floodplain=[CutBank(Edges[0],.836f),CutBank(Farmland,2.14f)];
    static float[] CutBank(float[] ring,float unit)
    {
        System.Collections.Generic.List<float> edges=[ring[0]];
        for(int i=1;i<ring.Length;i++){
            int n=(int)Ceiling((ring[i]-ring[i-1])/(ring[i]<490?unit:4.71f));
            for(int j=1;j<=n;j++)edges.Add(j==n?ring[i]:Lerp(ring[i-1],ring[i],(float)j/n));
        }
        return edges.ToArray();
    }
    public static bool FloodBlock(int block)=>block>=123&&block<=129;
    public static bool DetailBlock(int block)=>block>=4&&block<=13;
    public static bool FarmlandBlock(int block)=>block>=80&&block<=140;
    public static float[] Ring(int block,int band)=>FloodBlock(block)&&band>=0&&band<2?Floodplain[band]:FarmlandBlock(block)&&band==1?Farmland:DetailBlock(block)&&band>=0&&band<2?Watercourse[band]:Edges[Math.Max(0,band)];
    public static int Step(int block,int band)=>FloodBlock(block)&&band>=0&&band<2?2:band==0?2:band==1?DetailBlock(block)||FarmlandBlock(block)?4:8:band<0?8:20;
    public Model Soil(int block,int band)
    {
        Model model=new();
        var surf=model["earth"];
        int stride=Step(block,band);
        var edge=Ring(block,band);
        bool dense=(DetailBlock(block)||FloodBlock(block))&&band>=0&&band<2||FarmlandBlock(block)&&band==1;
        int start=block*Block;
        for(int sign=-1;sign<=1;sign+=2){
            for(int s=start;s<=start+Block;s+=stride){
                var q=route.Sample(s);
                for(int j=0;j<edge.Length;j++){
                    float d=edge[j]+q.Half;
                    var g=Sample(q,d,sign);
                    float v=edge[j];
                    var p=g.Position;
                    if(dense&&(s==800||s==2800||s==16000||s==28200||FloodBlock(block)&&(s==24600||s==26000))){
                        var old=FloodBlock(block)&&band==1?Farmland:Edges[band];
                        int idx=Array.BinarySearch(old,v);
                        if(idx<0){
                            int k0=~idx-1;
                            var g0=Sample(q,old[k0]+q.Half,sign);
                            var g1=Sample(q,old[k0+1]+q.Half,sign);
                            p=g0.Position.Lerp(g1.Position,(v-old[k0])/(old[k0+1]-old[k0]));
                        }
                    }
                    if(j==edge.Length-1 && band<2||dense&&band==1&&j==0){
                        int frequency=band<=0||j==0?8:20;
                        int dt=s%frequency;
                        if(dt!=0){
                            Section q0=route.Sample(s-dt),q1=route.Sample(s+frequency-dt);
                            p=Sample(q0,v+q0.Half,sign).Position.Lerp(Sample(q1,v+q1.Half,sign).Position,dt/(float)frequency);
                        }
                    }
                    var verge=Route.Depth(Route.Tunnels,s);
                    if(verge>-1)v+=12*S(-1,4,verge);
                    if(s>1590&&s<1980)v+=S(-4,7,Route.Depth(Route.Bridges,s))*S(8,3,v)*28;
                    int k=surf.Vert(p,Y,new(s,-sign*d),g.Tint,new(v,s));
                    if(s>start&&j>0)surf.Grid(k-edge.Length-1,k-edge.Length,k,k-1,sign<0);
                }
            }
        }
        if(band<0){
            // A simplified centre keeps the corridor continuous when its near
            // meshes are out of memory. Edges match the full-detail strips.
            for(int s=start;s<start+Block;s+=8){
                var a=route.Sample(s);
                var b=route.Sample(s+8);
                var x0=Sample(a,a.Half,-1).Position;
                var x1=Sample(b,b.Half,-1).Position;
                var y0=Sample(a,a.Half,1).Position;
                var y1=Sample(b,b.Half,1).Position;
                float overlap=Route.Depth(Route.Tunnels,s+4);
                if(overlap> -12||Route.Depth(Route.Bridges,s+4)>-16){
                    int k=surf.Vert(x0,Y,new(x0.X,x0.Z),new Color(.83f,.31f,1,0),new(65,s));
                    surf.Vert(y0,Y,new(y0.X,y0.Z),new Color(.77f,.41f,1,0),new(65,s));
                    surf.Vert(y1,Y,new(y1.X,y1.Z),new Color(.91f,.38f,1,0),new(65,s+8));
                    surf.Vert(x1,Y,new(x1.X,x1.Z),new Color(.85f,.37f,1,0),new(65,s+8));
                    surf.Grid(k,k+1,k+2,k+3);
                }
                if(overlap<8){
                    var deck=model["plain"];
                    for(int side=-1;side<=1;side+=2){
                        Vector3 l=a.P(side*a.Half),r=b.P(side*b.Half);
                        deck.Quad(l,r,r-Y*1.94f,l-Y*1.94f,0x655f59,side*a.R);
                        deck.Beam(l+Y*.45f,r+Y*.45f,.13f,.61f,0x8b8881);
                    }
                    deck.Quad(a.P(-a.Half),a.P(a.Half),b.P(b.Half),b.P(-b.Half),0x554f4b,Y);
                }
            }
        }
        if(band==0){
            for(int s=start;s<start+Block;s+=2){
                float bridge=Route.Depth(Route.Bridges,s+1);
                float tunnel=Route.Depth(Route.Tunnels,s+1);
                if(bridge>=-2||tunnel>=7){
                    var a=route.Sample(s);var b=route.Sample(s+2);
                    var l0=Sample(a,a.Half,-1).Position;var r0=Sample(a,a.Half,1).Position;
                    var l1=Sample(b,b.Half,-1).Position;var r1=Sample(b,b.Half,1).Position;
                    var v=new Color(.8f,.44f,1,0);
                    if(bridge>=-2&&s>=1600&&s<=1970){
                        for(int j=0;j<=10;j++){
                            float across=(j-5)*.2f;
                            int side=across<0?-1:1;
                            var g0=Sample(a,a.Half*Abs(across),side);
                            var g1=Sample(b,b.Half*Abs(across),side);
                            int t=surf.Vert(g0.Position,Y,new(g0.Position.X,g0.Position.Z),g0.Tint,new(38,s));
                            surf.Vert(g1.Position,Y,new(g1.Position.X,g1.Position.Z),g1.Tint,new(38,s+2));
                            if(j>0)surf.Grid(t-2,t,t+1,t-1);
                        }
                        continue;
                    }
                    float x=tunnel>=0?11:35;
                    if(tunnel>=7){
                        for(int j=0;j<=8;j++){
                            float u=j*.125f;
                            Vector3 Crown(Vector3 left,Vector3 right){
                                var pos=left.Lerp(right,u);
                                float n=.66f+.38f*Fbm(pos,12)+.44f*(Fbm(pos,3)-.47f);
                                pos.Y+=Sin(PI*u)*n*3.1f;
                                return pos;
                            }
                            var f0=Crown(l0,r0);var f1=Crown(l1,r1);
                            x=55;
                            int t=surf.Vert(f0,Y,new(f0.X,f0.Z),v,new(x,s));
                            surf.Vert(f1,Y,new(f1.X,f1.Z),v,new(x,s+2));
                            if(j>0)surf.Grid(t-2,t,t+1,t-1);
                        }
                        continue;
                    }
                    int k=surf.Vert(l0,Y,new(l0.X,l0.Z),v,new(x,s));
                    surf.Vert(r0,Y,new(r0.X,r0.Z),v,new(x,s));
                    surf.Vert(r1,Y,new(r1.X,r1.Z),v,new(x,s+2));
                    surf.Vert(l1,Y,new(l1.X,l1.Z),v,new(x,s+2));
                    surf.Grid(k,k+1,k+2,k+3);
                }
            }
        }
        surf.SmoothNormals();
        return model;
    }
    public Model Tarmac(int block)
    {
        Model m=new();
        var surf=m["road"];
        const int half=ContactPatch.HalfRows;
        int n=2*half+1;
        int rows=0;
        void Lay(float s,float reduce=0){
            var q=route.Sample(s);
            float tunnel=S(-2,19,Route.Depth(Route.Tunnels,q.S));
            Color data=new(q.Split,q.Extra,Route.Fjord(q.S),1-tunnel);
            for(int i=-half;i<=half;i++){
                float d=q.Half*i/half;
                var p=ContactPatch.Ribbon(q,i,s)-q.U*reduce;
                int k=surf.Vert(p,q.U,new Vector2(d,s),data,new(q.Width,q.Half));
                if(rows>0 && i!=-half)surf.Grid(k-n-1,k-n,k,k-1);
                if(rows>0&&Abs(i)==half){
                    var a=surf.Points[k-n];
                    m["plain"].Quad(a,p,p-.35f*Y,a-.35f*Y,0x625e54,Sign(i)*q.R,.972f,.348f);
                }
            }
            rows++;
        }
        for(int j=0;j<=Block;j+=2){
            int s=block*Block+j;
            bool seam=Route.Expansion(s)<.1f;
            if(seam&&j>0)Lay(s-.284f);
            Lay(s,seam?.128f:0);
            if(seam&&j<Block)Lay(s+.284f);
        }
        return m;
    }
}
