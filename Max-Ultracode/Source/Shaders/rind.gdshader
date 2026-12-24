shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
global uniform vec3 km_lens;
#include "sway.gdshaderinc"
uniform sampler2D paint : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D bump : filter_linear_mipmap_anisotropic, repeat_enable;
varying float shade;
uniform sampler2D flakes : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D noise_tex : filter_linear_mipmap,repeat_enable;
varying float up;
varying float sapwood;
void vertex(){
    vec3 o=MODEL_MATRIX[3].xyz;
    float phase=o.x*.19+o.z*.087+km_motion.x*1.74;
    float gust=sin(phase)+sin(.62*phase+km_motion.x*.45)*.7;
    vec3 shift=deflect(VERTEX,UV2.x,gust,phase);
    VERTEX+=shift;
    float d=distance(o,km_lens);
    float close=1.-smoothstep(97.,140.,d);
    VERTEX.xz*=mix(.958,1.,close);
    VERTEX.y*=mix(.949,1.,close);
    if(close<.005)VERTEX=vec3(0.);
    shade=.891-.266*smoothstep(3.,8.,VERTEX.y)+.246*smoothstep(11.,16.,VERTEX.y);
    sapwood=UV2.y>1.?.339+.611*(UV2.y-1.):0.;
    up=(MODEL_NORMAL_MATRIX*NORMAL).y;
}
void fragment(){
    vec3 col=texture(paint,UV).rgb;
    vec3 nr=texture(bump,UV).rgb;
    // Rosy inner scales are interspersed with cooler islands of thick bark.
    if(sapwood>0.){
        vec3 scales=texture(flakes,UV*.944).rgb;
        float crack=texture(noise_tex,UV*.63).r;
        vec3 warm=scales*vec3(1.05,.86,.63);
        vec3 grey=mix(scales,vec3(dot(scales,vec3(.29,.54,.17))),.63)*vec3(.94,.958,.97);
        float glow=smoothstep(.331,.737,.547*sapwood+.657*crack+.87*(scales.r-scales.g));
        col=mix(col*vec3(.807,.867,.894),mix(grey,warm,glow),.843*sapwood+.061);
        nr.rg+=.21*(texture(noise_tex,UV*9.5).rg-.5);
    }
    float wet=km_weather.x;
    float snow=km_weather.y*smoothstep(.33,.9,up+.31*(nr.g-.5));
    ALBEDO=mix(col*pow(COLOR.rgb,vec3(1.71))*1.48*(1.-.27*wet),vec3(.69,.73,.77)*(.67+.33*nr.b),snow);
    NORMAL_MAP=vec3(nr.rg,1.);
    NORMAL_MAP_DEPTH=1.12;
    ROUGHNESS=clamp(nr.b*(1.-.48*wet)+.137+snow*.2,.21,.97);
    SPECULAR=.26+.067*wet;
    AO=shade;
    EMISSION=ALBEDO*(1.-km_weather.z)*.217;
}
