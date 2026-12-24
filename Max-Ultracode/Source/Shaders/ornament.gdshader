shader_type spatial;
render_mode cull_disabled;
uniform sampler2D paint:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform float glow;
uniform float rough=.64;
global uniform vec4 km_weather;
void fragment(){
    vec3 c=texture(paint,UV).rgb*pow(COLOR.rgb,vec3(2.1));
    ALBEDO=c*(1.-km_weather.x*.31);
    ROUGHNESS=rough-.13*km_weather.x;
    EMISSION=c*glow*km_weather.z;
}
