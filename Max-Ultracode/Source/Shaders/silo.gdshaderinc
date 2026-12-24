uniform sampler2D salt : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D wear : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D beads : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D noise_tex : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D backdrop : filter_linear,repeat_disable;
uniform sampler2D starboard : filter_linear,repeat_disable;
uniform sampler2D fore : filter_linear,repeat_disable;
uniform sampler2D port : filter_linear,repeat_disable;
uniform mat4 to_back;
uniform mat4 to_right;
uniform mat4 to_front;
uniform mat4 to_left;
uniform float filmed=0.;
global uniform vec4 km_weather;
global uniform vec4 km_motion;
#ifdef WRECK
#define WIDE .45
#define SMALL .06
#include "res://Shaders/crease.gdshaderinc"
#endif
varying vec3 loc;
varying vec3 shell;
void vertex(){
#ifdef WRECK
    loc=CUSTOM0.xyz;lost=CUSTOM0.w;
#else
    loc=VERTEX;
#endif
    shell=NORMAL;
}
// Project the reflected ray into overlapping views. The first intersection
// with the road plane stands in for a far-field sample on downward rays.
vec4 radiance(sampler2D capture,mat4 camera,vec3 p,float spread){
    vec3 other=(camera*vec4(p,1.)).xyz;
    vec2 sample_uv=.5+vec2(.4375,-.5)*other.xy/max(.016,-other.z);
    vec2 att=smoothstep(vec2(.0),vec2(.072,.154),.5-abs(sample_uv-.5));
    float amount=att.x*att.y*step(.01,-other.z);
    if(amount<.00014)return vec4(0.);
    vec3 c=texture(capture,sample_uv).rgb;
    vec2 delta=vec2(.813,.912)*spread;
    vec3 a=texture(capture,sample_uv+delta).rgb;
    vec3 b=texture(capture,sample_uv-delta).rgb;
    vec3 d=texture(capture,sample_uv+vec2(delta.x,-delta.y)).rgb;
    vec3 e=texture(capture,sample_uv+vec2(-delta.x,delta.y)).rgb;
    c=c*.411+(a+b+d+e)*.14725;
    return vec4(c,1.)*amount;
}
void fragment(){
    vec3 n=normalize(shell);
    float cap=smoothstep(.15,.83,abs(n.z));
    float face=smoothstep(.031,.28,abs(n.y));
    vec2 uv=vec2(mix(loc.z,loc.x,cap),-loc.y+.42*loc.x*face*(1.-cap));
    vec3 broad=texture(noise_tex,uv*vec2(.688,.288)).rgb;
    vec3 cloud=texture(noise_tex,uv*vec2(1.82,.64)).rgb;
    vec3 dust=texture(wear,uv*vec2(1.347,1.083)).rgb;
    vec3 grind=texture(noise_tex,uv*vec2(1.,9.77)).rgb;
    vec3 drops=texture(beads,uv*.879).rgb;
    float rain=km_weather.w;
    float wet=km_weather.x;
    float gap=.732*uv.x+.28;
    float spots=texture(salt,vec2(gap,clamp(.895-.47*(loc.y-1.157),.01,.99))).r;
    float low=1.-smoothstep(1.38,2.41,loc.y+.332*(broad.g-.49));
    float fleck=smoothstep(.673,.823,.72*cloud.b+.23*dust.r+.26*broad.g);
    float drag=smoothstep(.527,.827,dust.g+.173*cloud.r+.097*grind.r);
    float scale=clamp(.022+.048*drag+.32*fleck+.13*low*cloud.r+.031*dust.r+.644*sqrt(spots),.0,.831);
    float bead=rain*smoothstep(.24,.83,drops.b);
    vec3 base=pow(COLOR.rgb,vec3(2.2));
    vec3 color=mix(base,vec3(.143,.126,.108)*(.57+.873*broad.g),scale*(1.-.33*wet));
    float scratch=smoothstep(.47,.81,dust.b+.168*grind.b);
    color=mix(color,vec3(.728,.725,.701),.461*scratch);
    float rough=.126+.044*grind.g+.049*drag+.394*scale+.117*scratch-.032*wet;
    float ice=smoothstep(.55,.849,n.y)*km_weather.y;
    ALBEDO=mix(color,vec3(.661,.656,.65),ice);
    ROUGHNESS=mix(max(.083,rough),.77,ice);
    METALLIC=(.968-.702*scale)*(1.-ice);
    SPECULAR=.484;
    AO=.073+.927*COLOR.a;
    AO_LIGHT_AFFECT=.19;
    vec2 bump=.0049*(cloud.rg-.5)+.0017*(grind.bg-.5)+.0062*(broad.rg-.5);
    bump+=rain*.413*(drops.rg-.5)+.036*scale*(dust.rg-.5);
    vec3 side=normalize(cross(abs(n.y)>.9?vec3(.0,.0,1.):vec3(.0,1.,.0),n));
    vec3 warped=normalize(n+bump.x*side+bump.y*cross(n,side));
    NORMAL=normalize(mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX)*warped);
#ifdef WRECK
    if(lost>.004){
        // Polished steel does not flake. It keeps white stress lines and scratches along the folds.
        vec3 way=buckled(loc+berth,mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX),NORMAL);float jump;
        float ridge=ease(.02,.0,crease(loc+berth,normalize(way+vec3(0.,0.,1e-4)),jump))*ease(.05,.4,lost);
        float rub=ease(.5,.72,grind.g+.25*(dust.r-.5))*ease(.1,.5,lost);
        ALBEDO=mix(ALBEDO,vec3(.62,.61,.59),.35*rub+.25*ridge*ease(.2,.8,jump));ROUGHNESS+=.16*rub+.12*ridge;
        AO*=1.-.3*ridge;
    }
#endif
    RADIANCE=vec4(.0);
    if(filmed>.001){
        vec3 world=mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL);
        vec3 dir=transpose(mat3(MODEL_MATRIX))*world;
        float range=mix(22.,15.,cap);
        float dist=dir.y<-.01?min(range,max(.1,-loc.y/dir.y)):range;
        vec3 p=loc+dir*dist;
        float spread=.00152+.0071*rough+.003*scale;
        vec4 sum=radiance(backdrop,to_back,p,spread)+radiance(fore,to_front,p,spread)
                +radiance(starboard,to_right,p,spread)+radiance(port,to_left,p,spread);
        vec3 c=sum.rgb/max(.001,sum.a);
        c=clamp(c,vec3(.0),vec3(1.));
        vec3 corrected=c*(.726+.691*c);
        float glow=1.-.343*km_weather.z;
        RADIANCE=vec4(corrected*glow,filmed*min(1.,sum.a)*(1.-ice)*(.954-.229*scale));
    }
}
