shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
#include "res://Shaders/returnbeam.gdshaderinc"
global uniform vec4 km_weather;
global uniform vec4 km_motion;
global uniform vec4 km_lamps;
global uniform vec4 km_front;
uniform sampler2D flecks:filter_linear_mipmap,repeat_enable;
varying vec3 world;
varying vec3 local;
void vertex(){
    local=VERTEX;
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
    vec3 rgb=pow(COLOR.rgb,vec3(2.2));
    vec2 sample_st=vec2(local.x+.764*local.z,-local.y+.183*local.z);
    vec3 g=texture(flecks,sample_st*5.961).rgb;
    float age=.091+.217*g.r+smoothstep(.627,.824,g.g)*.42;
    vec2 coord=sample_st*159.;
    float detail=1.-smoothstep(.326,1.61,length(fwidth(coord)));
    coord.x+=floor(coord.y)*.5;
    vec2 cell=fract(coord)-.5;
    float lattice=length(cell);
    float rim=1.-smoothstep(.329,.421,lattice);
    ALBEDO=mix(rgb,vec3(.144,.119,.078),age*.553)*(1.+detail*(rim-.528)*.452);
    vec3 n=mat3(INV_VIEW_MATRIX)*NORMAL;
    vec3 eye=mat3(INV_VIEW_MATRIX)*VIEW;
    float back=sheeting(world,n,eye,km_lamps,km_front.xyz);
    float dark=max(km_weather.z,km_motion.z);
    float spangle=1.+detail*(.57*(rim-.45)+4.22*exp(-162.*dot(cell+.128,cell+.128)));
    float v=back*(.26+dark*1.41+km_weather.w*.159);
    vec3 colour=rgb*vec3(1.,.966,.82);
    EMISSION=colour*(.008+v*(1.-age)*spangle);
    ROUGHNESS=.381+.19*age-.17*km_weather.x;
    SPECULAR=.337;
    METALLIC=.095;
}
