uniform sampler2D noise_tex : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D dust : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D salt : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D film : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D grain : filter_linear_mipmap_anisotropic,repeat_enable;
uniform vec3 paint : source_color = vec3(.32,.43,.63);
uniform vec4 finish=vec4(.242,.378,.99,.596);
uniform float lower=0.;
uniform float grind=0.;
#ifdef WRECK
#include "res://Shaders/crease.gdshaderinc"
#endif
global uniform vec4 km_weather;
global uniform vec4 km_motion;
varying vec3 p;
varying vec3 n;
varying vec3 side;
varying vec3 vertical;
void vertex(){
#ifdef WRECK
    // The pattern of dirt stays on the metal while the metal moves.
    p=CUSTOM0.xyz;
    lost=CUSTOM0.w;
#else
    p=VERTEX;
#endif
    n=NORMAL;
    vec3 dir=abs(NORMAL.y)<.8?vec3(.0,1.,.0):vec3(.0,.0,1.);
    vec3 t=normalize(cross(NORMAL,dir));
    side=mat3(MODELVIEW_MATRIX)*t;
    vertical=mat3(MODELVIEW_MATRIX)*cross(t,NORMAL);
}
// Independent projections keep fine markings intact over compound radii.
vec3 layers(sampler2D pattern,vec3 w,vec3 loc){
    return w.x*texture(pattern,loc.zy).rgb+w.y*texture(pattern,loc.xz).rgb+w.z*texture(pattern,loc.xy).rgb;
}
float spatter(vec3 loc,vec3 weights){
    vec2 h=vec2(loc.x+loc.z*.117,loc.z+loc.x*.083);
    float y=clamp(.992-(loc.y-.217)*.549,.008,.991);
    return dot(weights,vec3(texture(salt,vec2(.604*h.y+.067,y)).r,
        texture(salt,loc.xz*vec2(.589,.274)+.61).r,texture(salt,vec2(.662*h.x+.208,y)).r));
}
void fragment(){
    vec3 w=pow(abs(n),vec3(4.));
    w/=max(dot(w,vec3(1.)),.001);
    float z=p.y+lower;
    vec3 P=p*vec3(1.,-1.,1.);
    vec3 spatters=layers(noise_tex,w,P*vec3(.642,.51,.876));
    vec3 flakes=layers(noise_tex,w,P*5.853);
    vec3 soil=P*vec3(.652,.42,.651);
    vec3 dried=w.x*texture(dust,soil.zy).rgb+w.y*texture(dust,soil.xz).rgb+w.z*texture(dust,soil.xy).rgb;
    vec3 enamel=layers(grain,w,P*1.217);
    vec3 drops=layers(film,w,P*1.6025);
    float wet=km_weather.x;
    float rain=km_weather.w;
    float age=finish.z;
    float low=1.-smoothstep(.072,1.375,z+.61*(spatters.r-.53));
    float ledge=smoothstep(.03,.89,max(.0,n.y));
    float drag=smoothstep(.42,.731,enamel.g*.57+spatters.r*.26+spatters.g*.147);
    float grainy=smoothstep(.636,.902,.67*enamel.r+.266*flakes.b+.104*spatters.r);
    float accent=1.-COLOR.a;
    float scuff=smoothstep(.226,.86,enamel.b);
    float saltmask=spatter(p+vec3(.0,lower,.0),w);
    saltmask+=.57*spatter(p*vec3(-1.628,1.327,1.583)+vec3(2.2,lower+.18,.153),w);
    float speck=smoothstep(.674,.87,spatters.b+.226*(spatters.g-.41));
    float trailer=smoothstep(3.21,6.45,p.z);
    float chalk=clamp((pow(max(.000001,saltmask),.50+.32*trailer)*(1.21-.331*trailer)+grainy*.24*low+speck*.22)*age,0.,.98);
    float throw_dust=low*(.039+.243*spatters.g+.197*spatters.r)+.107*speck;
    float streak=(.094+.11*low+.079*ledge)*drag+.183*grainy*low;
    float mud=age*(1.-.19*trailer)*(throw_dust+streak+accent*.114+ledge*(.011+.083*enamel.b));
    mud=clamp(mud,0.,.81);
    vec3 stain=mix(vec3(.149,.114,.081),dried,.407)*mix(.83,1.126,spatters.b);
    vec3 color=pow(COLOR.rgb,vec3(2.2))*paint*(.955+.094*flakes.r);
    float pale=smoothstep(.37,.84,color.g);
    vec3 throw_colour=mix(vec3(.313,.225,.129),vec3(.092,.061,.037),pale)*(.55+enamel.r+.211*spatters.b);
    float bead=clamp(rain*1.25,0.,1.)*(.44+.56*drag+.36*ledge);
    float moist=wet*(.37+.63*ledge+.25*drag);
    float puddle=clamp(drops.b*bead,0.,1.);
    float frost=km_weather.y*smoothstep(.54,.941,n.y+.16*(spatters.g-.47));
    ALBEDO=mix(color,stain*(1.-.44*wet),mud*(1.-wet*.35));
    ALBEDO=mix(ALBEDO,throw_colour*(1.-wet*.483),chalk);
    ALBEDO=mix(ALBEDO,vec3(.51,.47,.41),scuff*(.043+.17*low)*age);
    METALLIC=finish.g*(1.-.38*pale)*(1.-mud*.84)*(1.-chalk*.83);
    float skin=finish.r+.026*spatters.r+.286*mud+.176*chalk+.052*(flakes.b-.5)+.07*drag;
    ROUGHNESS=clamp(skin-.102*moist-.195*puddle,.075,.968);
    ALBEDO=mix(ALBEDO,vec3(.677,.706,.748)*(.593+spatters.r*.76),frost);
    ROUGHNESS=mix(ROUGHNESS,.819,frost);
    AO=.119+.881*COLOR.a;
    AO_LIGHT_AFFECT=.19;
    ALBEDO*=.71+.29*AO;
    SPECULAR=.419+.207*puddle;
    CLEARCOAT=mix(finish.a,1.,.761*puddle+.135*moist)*(1.-mud*.73)*(1.-chalk*.694)*(1.-frost);
    CLEARCOAT_ROUGHNESS=.211-.086*moist+.131*drag;
    vec2 normalSlope=(flakes.rg-.5)*(.043+.174*mud+.193*chalk)+(drops.rg-.5)*bead*.993;
    if(grind>.1){
        vec2 plane=vec2(dot(p.zx,w.xz)+p.x*w.y,-z+w.y*p.z);
        vec3 spun=texture(noise_tex,plane*vec2(.638,15.77)).rgb;
        vec3 lines=texture(grain,plane*vec2(.642,4.114)).rgb;
        float scrape=smoothstep(.329,.682,lines.b+.18*lines.r+.087*spun.b);
        float gouge=clamp(scrape*(.35+spatters.r+spatters.g),.0,1.);
        float grime=clamp(chalk+.83*mud,.0,1.);
        ALBEDO=mix(ALBEDO,vec3(.62,.599,.553),gouge*(.59-.33*grime));
        ALBEDO*=.862+.298*spun.r;
        METALLIC=finish.g*(1.-grime)+.074*grime;
        ROUGHNESS=clamp(ROUGHNESS+.124*spun.g-.083*lines.r+.122*gouge,.131,.885);
        normalSlope.y+=.043*(spun.b-.5)+.113*(lines.b-.11);
    }
    NORMAL=normalize(NORMAL+side*normalSlope.x+vertical*normalSlope.y);
#ifdef WRECK
    // Back of the panels and what stood hidden behind them: black plastic and stone-chip coat.
    if(!FRONT_FACING||COLOR.r+COLOR.g+COLOR.b<.012){
        ALBEDO=mix(vec3(.036,.038,.041)*(.7+.6*flakes.r),vec3(.12,.105,.085),.22*spatters.g*(1.-wet));
        METALLIC=0.;CLEARCOAT=0.;ROUGHNESS=.62+.2*flakes.g;SPECULAR=.35;AO=max(AO,.55);
    }else if(lost>.004){
        mat3 axes=mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX);
        crumple(p+berth,axes,noise_tex,ALBEDO,NORMAL,ROUGHNESS,METALLIC,CLEARCOAT,AO,km_weather);
    }
#endif
}
