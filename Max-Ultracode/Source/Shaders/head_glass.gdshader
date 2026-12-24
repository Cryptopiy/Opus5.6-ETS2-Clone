shader_type spatial;
render_mode blend_mix, depth_draw_never, diffuse_burley, specular_schlick_ggx;
global uniform vec4 km_weather;
uniform sampler2D debris : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D film : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D grime : filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 p;
varying vec3 dx;
varying vec3 dy;
void vertex(){
    p=VERTEX;
    dx=mat3(MODELVIEW_MATRIX)*vec3(1.,.0,.0);
    dy=mat3(MODELVIEW_MATRIX)*vec3(.0,1.,.0);
}
void fragment(){
    vec2 co=vec2(p.x+p.z*.083,-p.y);
    vec3 chips=texture(debris,vec2(.662*co.x+.208,.992-(p.y-.217)*.549)).rgb;
    vec3 streaks=texture(grime,co*2.731).rgb;
    vec3 water=texture(film,co*1.6025).rgb;
    float rain=clamp(km_weather.w*1.113,0.,1.);
    float chalk=clamp(sqrt(chips.r)*.99,0.,1.);
    float w=water.b*rain;
    float scuff=smoothstep(.35,.91,streaks.b);
    float spec=pow(1.-max(.0,dot(NORMAL,VIEW)),3.);
    vec2 ripple=vec2(.014*(streaks.g-.48),.007*(streaks.r-.48))+(water.rg-.5)*rain;
    NORMAL=normalize(NORMAL+dx*ripple.x+dy*ripple.y);
    ALBEDO=mix(pow(COLOR.rgb,vec3(2.2)),vec3(.303,.232,.15),chalk);
    ROUGHNESS=clamp(.092+.26*chalk+.173*scuff+.051*streaks.r-.054*w,.063,.76);
    SPECULAR=.61;
    METALLIC=.19;
    CLEARCOAT=.44;
    CLEARCOAT_ROUGHNESS=.085;
    ALPHA=clamp(.139+.105*streaks.g+.41*spec+.458*chalk+.23*w+.078*scuff,.105,.884);
}
