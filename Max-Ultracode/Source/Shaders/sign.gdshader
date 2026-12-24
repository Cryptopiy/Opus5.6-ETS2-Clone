shader_type spatial;
render_mode diffuse_burley;
uniform sampler2D artwork : source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D noise_tex : filter_linear_mipmap,repeat_enable;
#include "res://Shaders/returnbeam.gdshaderinc"
global uniform vec4 km_weather;
global uniform vec4 km_motion;
global uniform vec4 km_lamps;
global uniform vec4 km_front;
void fragment(){
    vec4 ink=texture(artwork,UV);
    vec3 wear=texture(noise_tex,UV*144.).rgb;
    ALBEDO=ink.rgb*(.78+wear.g*.22)*pow(COLOR.rgb,vec3(2.2));
    ALPHA=ink.a;
    ALPHA_SCISSOR_THRESHOLD=.46;
    float d=length(VERTEX);
    float retro=pow(max(0.,dot(NORMAL,VIEW)),6.)*(1.-smoothstep(80.,225.,d));
    vec3 from=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz-km_lamps.xyz;
    float incident=smoothstep(.73,.982,dot(normalize(from),km_front.xyz));
    float strength=min(1.,km_lamps.w)*incident*max(.14,km_weather.z+.61*km_motion.z+.25*km_weather.w);
    vec3 n=mat3(INV_VIEW_MATRIX)*NORMAL;
    vec3 eye=mat3(INV_VIEW_MATRIX)*VIEW;
    float return_gain=sheeting(from+km_lamps.xyz,n,eye,km_lamps,km_front.xyz);
    float forward=return_gain*(.164+.876*km_weather.z+.55*km_motion.z);
    EMISSION=ALBEDO*(.023+retro*(.453*strength+.039*km_weather.z)+forward);
    ROUGHNESS=.52-.14*km_weather.x;
    SPECULAR=.29;
}
