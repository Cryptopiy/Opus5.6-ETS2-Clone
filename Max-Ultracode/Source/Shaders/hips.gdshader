shader_type spatial;
render_mode diffuse_burley;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
global uniform vec3 km_lens;
#include "sway.gdshaderinc"
varying float up;
void vertex(){
    vec3 o=MODEL_MATRIX[3].xyz;
    float phase=o.x*.19+o.z*.087+km_motion.x*1.74;
    float gust=sin(phase)+sin(.62*phase+km_motion.x*.45)*.7;
    // UV and UV2 store the flower stalk and its spring strength.
    vec3 centre=vec3(UV,UV2.x);
    float r=crown_range(o,length(MODEL_MATRIX[0].xyz));
    float size=COLOR.a<.84?1.-smoothstep(8.,15.,r):1.-smoothstep(18.,37.,r);
    VERTEX=mix(centre,VERTEX,size)+deflect(centre,UV2.y,gust,phase);
    up=(MODEL_NORMAL_MATRIX*NORMAL).y;
}
void fragment(){
    vec3 red=pow(COLOR.rgb,vec3(1.63))*vec3(1.31,1.04,1.);
    float wet=km_weather.x;
    float snow=km_weather.y*smoothstep(.35,.91,up);
    ALBEDO=mix(red*(1.-.171*wet),vec3(.69,.73,.77),snow);
    SPECULAR=.447+.125*wet;
    ROUGHNESS=.421-.19*wet+.26*snow;
    AO=.831;
    EMISSION=ALBEDO*(1.-km_weather.z)*.186;
}
