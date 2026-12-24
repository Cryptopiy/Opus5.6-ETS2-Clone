shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
global uniform vec3 km_lens;
#include "sway.gdshaderinc"
uniform sampler2D heart : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D skin : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D streak : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D moss : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D noise_tex : filter_linear_mipmap,repeat_enable;
uniform sampler2D micro : filter_linear_mipmap_anisotropic,repeat_enable;
uniform int kind=0;
uniform float haste=1.;
uniform vec2 horizon=vec2(118.,152.);
varying float top;
varying float height;
varying float radius;
varying float canopy;
varying vec3 local;
void vertex(){
    vec3 o=MODEL_MATRIX[3].xyz;
    float phase=o.x*.19+o.z*.087+km_motion.x*1.74;
    float gust=sin(phase)+sin(.62*phase+km_motion.x*.45)*.7;
    vec3 flow=deflect(VERTEX,UV2.x,gust,phase);
    float d=distance(o,km_lens);
    canopy=1.-smoothstep(horizon.x,horizon.y,d);
    // The limbs of a neighbouring level coincide, one of them is enough.
    float r=crown_range(o,length(MODEL_MATRIX[0].xyz))*haste;
    float code=COLOR.a;
    if(!IN_SHADOW_PASS&&(CAMERA_VISIBLE_LAYERS&8192u)!=0u&&(r<(code>.83?0.:code>.5?17.:58.)||r>=(code>.83?17.:code>.5?58.:1e6)))canopy=0.;
    top=(MODEL_NORMAL_MATRIX*NORMAL).y;
    local=VERTEX;
    radius=UV2.y;
    height=VERTEX.y;
    VERTEX+=flow;
    VERTEX.xz*=mix(.963,1.,canopy);
    VERTEX.y*=mix(.961,1.,canopy);
    if(canopy<.001)VERTEX=vec3(0.);
    COLOR.a=1.;
}
void fragment(){
    vec2 p=UV;
    vec3 n=texture(noise_tex,p*.7213).rgb;
    vec3 b=texture(micro,p*.783).rgb;
    float wedge=smoothstep(.03,.176,radius);
    vec3 strata=texture(heart,p+vec2(.055,.014)*(n.rg-.5)).rgb;
    vec3 plate=texture(skin,p).rgb;
    vec3 colour;
    if(kind==0){
        colour=strata*vec3(1.093,1.076,.956);
        colour=mix(colour*.79,colour,wedge);
    }else if(kind==1){
        float crease=texture(noise_tex,vec2(p.x*7.7,p.y*1.841)).r;
        vec3 cork=mix(strata*.679,plate*vec3(.887,.924,1.031),.884+.092*n.r);
        float splits=texture(noise_tex,p*vec2(1.342,.436)).g;
        float collar=smoothstep(.159,1.756,height*.689+n.r*.335+(splits-.437)*1.99);
        float old=smoothstep(.251,.729,1.-collar+.434*n.r+.157*crease-.163);
        float scar=texture(noise_tex,p*vec2(2.42,3.966)).b;
        float cut=texture(noise_tex,vec2(p.x*1.361,p.y*5.766+.162*(n.b-.5))).b;
        float line=smoothstep(.561,.642,cut*.393+.276*crease+.333*splits+.041*n.r);
        float crack=max(smoothstep(.646,.717,.642*scar+.307*n.g+.23*crease),line);
        vec3 tar=strata*vec3(.397,.367,.343);
        vec2 wound=vec2(1.94*p.x,3.8*p.y)+n.bg*.125;
        float scar_id=texture(noise_tex,floor(wound)*.07634).r;
        vec2 cutline=fract(wound)-.5;
        cutline.y+=.183*abs(cutline.x)-.048;
        float lenticel=length(cutline*vec2(1.337,2.52))-.189*scar_id;
        crack=max(crack,smoothstep(.555,.671,scar_id)*(1.-smoothstep(.005,.144,lenticel)));
        crack=max(crack,smoothstep(.435,.651,crease*.12+cut*.554+splits*.353)*.48);
        colour=mix(cork,tar,max(.921*old*wedge,.961*crack));
        colour=mix(colour*vec3(.52,.46,.39),colour,smoothstep(.033,.092,radius));
    }else{
        vec3 grain=texture(streak,p*.844).rgb;
        colour=mix(grain,strata*.861,.206+.177*n.b);
        colour=mix(colour,vec3(.294,.306,.264),.446*smoothstep(.558,.766,n.g+.181*b.r));
    }
    vec2 bryum=vec2(local.x+.414*local.y,local.z-.197*local.y);
    float liquid=smoothstep(.459,.761,n.g*.44+b.g*.26+.36*texture(noise_tex,bryum*.374).g+.209*max(.0,top));
    float line=smoothstep(.88,1.54,height+n.b*.324);
    float stain=.721*liquid*(1.-line+.143);
    if(stain>.024)colour=mix(colour,texture(moss,bryum*1.111).rgb*vec3(.724,.642,.473),stain);
    float mud=1.-smoothstep(-.25,.84,height+.221*n.b);
    float shade=.976-.203*mud+.137*(n.g-.471);
    float wet=km_weather.x;
    float snow=km_weather.y*smoothstep(.375,.85,top+.338*(n.b-.422)+.19*(b.g-.5));
    ALBEDO=mix(colour*pow(COLOR.rgb,vec3(1.123))*shade*(1.-.33*wet),vec3(.718,.747,.791)*(.811+.318*b.b),snow);
    vec2 bubbles=b.rg-.5;
    if(kind==0){
        vec2 st=p+vec2(.055,.014)*(n.rg-.5);
        float z=texture(heart,st+vec2(.0016,0.)).r;
        float q=texture(heart,st+vec2(0.,.0016)).r;
        bubbles=mix(bubbles,.762*vec2(strata.r-z,q-strata.r),.824);
    }
    NORMAL_MAP=vec3(.5+.836*bubbles,1.);
    NORMAL_MAP_DEPTH=1.;
    ROUGHNESS=clamp(b.b*.689+.349-.297*wet,.207,.96);
    SPECULAR=.24+.114*wet;
    AO=.874-.273*mud+.088*top;
    EMISSION=ALBEDO*(1.-km_weather.z)*(.12+.084*km_weather.w);
}
