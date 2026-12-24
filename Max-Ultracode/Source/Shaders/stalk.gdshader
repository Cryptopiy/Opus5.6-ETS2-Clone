shader_type spatial;
render_mode cull_disabled, diffuse_burley;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
global uniform vec4 km_sun;
uniform sampler2D seed : source_color,repeat_disable,filter_linear_mipmap_anisotropic;
uniform sampler2D acre_tex : source_color,repeat_disable,filter_linear_mipmap;
#include "floorlight.gdshaderinc"
uniform bool cobs=false;
uniform bool full=false;
uniform bool blade=false;
varying vec3 world_n;
varying float fade;
varying vec3 tint;
varying float nearby;
varying float sun;
varying float height;
varying vec2 site;
void vertex(){
    vec3 base=MODEL_MATRIX[3].xyz;
    vec3 p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    float h=max(0.,VERTEX.y);
    site=p.xz;
    height=clamp(h*(cobs?.46:1.),0.,1.);
    float d=distance(base,MAIN_CAM_INV_VIEW_MATRIX[3].xyz);
    float v=fract(sin(dot(base.xz,vec2(.179,2.45)))*109.1);
    float exposure=full?smoothstep(42.,65.,d+v*5.):smoothstep(65.,267.,d+v*19.);
    if(blade)exposure=smoothstep(25.,103.,d+v*11.);
    nearby=full?1.:1.-smoothstep(8.,128.,d);
    tint=COLOR.rgb;
    if(!full){
        ivec3 idx=ivec3(round(COLOR.rgb*255.));
        int code=(idx.x<<16)|(idx.y<<8)|idx.z;
        vec2 st=(vec2(code&4095,(code>>12)&1023)+.5)/vec2(4096.,1024.);
        tint=textureLod(acre_tex,st,1.39).rgb;
    }
    if(cobs&&!full)h*=.7+.3*smoothstep(17.,48.,d+v*5.);
    float wind=km_motion.y;
    float phase=p.x*.591+p.z*.117+km_motion.x*2.7;
    float wave=.11+.36*sin(phase)+.417*sin(.55*phase+.61*p.z+km_motion.x*.6);
    float flutter=sin(p.z*3.2+p.x*4.+p.y*.41+km_motion.x*4.33);
    vec3 force=vec3(wave,.17*flutter,.46*wave+.19*flutter)*wind*.093;
    VERTEX.y=min(0.,VERTEX.y)+h*(1.-exposure*.893);
    VERTEX+=force*height*(cobs?1.64:1.04);
    fade=1.-exposure;
    world_n=normalize(MODEL_NORMAL_MATRIX*NORMAL);
    sun=clamp(.17+UV2.x*.83+.042*flutter+.056*wave,.22,1.32);
}
void fragment(){
    vec4 leaf=texture(seed,UV,blade?-1.31:-.654);
    vec3 c=leaf.rgb;
    if(cobs){
        c.r=min(c.r,.11+c.g*1.52);
        c.g=min(c.g,.076+c.r*1.573);
        c=c*vec3(.69,.764,.62);
    }else{
        c=c*vec3(.72,.69,.661);
    }
    float core=smoothstep(.04,.77,height);
    vec3 body=(cobs?vec3(.69,.748,.38):vec3(.77,.68,.478));
    if(!full){
        float ink=dot(leaf.rgb,vec3(.21,.57,.22));
        float dry=mix(.73,1.12,smoothstep(.32,.68,ink));
        vec3 broad=tint*dry;
        c=mix(broad,mix(c*body,tint,.29),nearby);
    }else c*=pow(COLOR.rgb,vec3(1.48));
    c*=mix(1.,sun*mix(.571,1.10,core),.42+.58*nearby);
    if(blade)c*=1.171;
    c=mix(c,vec3(.596,.594,.61),km_weather.y*smoothstep(.67,1.,height));
    ALPHA=leaf.a*fade;
    if(!cobs){
        float width=fract(UV.x*4.);
        float hsh=fract(sin(dot(floor(site*40.),vec2(23.51,13.418)))*342.515);
        float edge=smoothstep(.062,.21,min(width,1.-width)+.095*(hsh-.5));
        if(!blade){
            ALPHA*=.23+.769*edge;
            ALPHA*=smoothstep(.303,.88,leaf.a);
            float stripe=sin(UV.x*1737.+2.7*UV.y);
            ALPHA*=.93+nearby*(.121*stripe+.095*hsh);
        }
    }
    ALPHA_SCISSOR_THRESHOLD=blade?.235:.37+(.1-.1*height);
    NORMAL=normalize(mat3(VIEW_MATRIX)*world_n);
    c*=1.-grove_light(site)*vec3(.406,.374,.283);
    ALBEDO=c*(1.-km_weather.x*.226);
    ROUGHNESS=.854;
    SPECULAR=.15;
    BACKLIGHT=c*vec3(.88,.77,.58)*(.116+.461*nearby);
    AO=.39+.61*core;
    AO_LIGHT_AFFECT=.52;
}
