shader_type spatial;
render_mode cull_disabled;
uniform sampler2D paint:source_color,repeat_disable,filter_linear_mipmap_anisotropic;
global uniform vec4 km_weather;
void fragment(){
    vec4 ink=texture(paint,UV);
    vec3 n=ink.rgb*pow(COLOR.rgb,vec3(2.2));
    ALBEDO=n*(1.-km_weather.x*.161);
    ALPHA=ink.a;
    ALPHA_SCISSOR_THRESHOLD=.36;
    ROUGHNESS=.84-.24*km_weather.x;
    SPECULAR=.21;
}
