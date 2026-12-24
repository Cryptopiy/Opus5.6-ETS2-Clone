shader_type spatial;
render_mode diffuse_burley;
uniform sampler2D paint:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D bump:repeat_enable,filter_linear_mipmap_anisotropic;
global uniform vec4 km_weather;
varying vec3 world_p;
varying float up;
void vertex(){
    world_p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    up=(MODEL_NORMAL_MATRIX*NORMAL).y;
}
void fragment(){
    vec3 grit=texture(paint,UV).rgb;
    vec3 nr=texture(bump,UV).rgb;
    vec3 stain=texture(paint,UV*vec2(.68,.27)+.013*world_p.xz).rgb;
    vec3 fade=vec3(.454)+.316*grit+.18*stain;
    float rain=km_weather.x*clamp(up+.25,.13,1.);
    float frost=smoothstep(.35,.91,up)*km_weather.y;
    ALBEDO=mix(fade*pow(COLOR.rgb,vec3(2.2))*(1.-.24*rain),vec3(.71,.74,.77)*(.67+.9*nr.b),frost);
    NORMAL_MAP=vec3(nr.rg,1.);
    NORMAL_MAP_DEPTH=.36;
    ROUGHNESS=clamp(.65+.25*nr.b-.32*rain,.33,.96);
    SPECULAR=.13+.22*rain;
}
