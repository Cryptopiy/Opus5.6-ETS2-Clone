shader_type spatial;
render_mode diffuse_burley;
global uniform vec4 km_weather;
uniform sampler2D kiln:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
void fragment(){
    vec2 p=UV;
    vec3 n=texture(noise_tex,p/2.63).rgb;
    vec3 paint=texture(kiln,p).rgb;
    vec2 dd=vec2(.0029,.0);
    float v1=texture(kiln,p-dd.xy).g;
    float v2=texture(kiln,p+dd.xy).g;
    float v3=texture(kiln,p-dd.yx).g;
    float v4=texture(kiln,p+dd.yx).g;
    float fade=1.-smoothstep(8.,65.,length(VERTEX));
    vec3 a=paint*pow(COLOR.rgb,vec3(2.2));
    ALBEDO=mix(a,dot(a,vec3(.34,.44,.22))*vec3(1.,.92,.76),.2)*(.72+.58*n.r)*(1.-.33*km_weather.x);
    NORMAL_MAP=vec3(.5+clamp(vec2(v2-v1,v3-v4)*1.61,vec2(-.49),vec2(.49)),1.);
    NORMAL_MAP_DEPTH=fade*.67;
    ROUGHNESS=.89-.27*km_weather.x;
    SPECULAR=.21;
}
