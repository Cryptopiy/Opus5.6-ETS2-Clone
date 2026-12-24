shader_type spatial;
render_mode cull_disabled, diffuse_burley;
global uniform vec4 km_weather;
uniform sampler2D clay:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D gravel_nr:repeat_enable,filter_linear_mipmap;
varying vec3 wp;
varying vec3 wn;
void vertex(){
    float d=distance(MODEL_MATRIX[3].xyz,MAIN_CAM_INV_VIEW_MATRIX[3].xyz);
    VERTEX.y-=.53*smoothstep(42.,86.,d);
    wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    wn=MODEL_NORMAL_MATRIX*NORMAL;
}
void fragment(){
    vec3 n=normalize(wn+vec3(0.,.383,0.));
    vec2 uv=vec2(wp.x+wp.y*.817,wp.z+wp.y*.374);
    vec3 tawny=texture(clay,uv*.48).rgb;
    float snow=km_weather.y*smoothstep(.12,.7,n.y+.21*UV.y);
    ALBEDO=mix(tawny*vec3(1.,.992,1.083)*COLOR.rgb*(1.-.41*km_weather.x),vec3(.47,.51,.513),snow);
    EMISSION=ALBEDO*(1.-km_weather.z)*.331;
    BACKLIGHT=ALBEDO*.184;
    vec3 rough=texture(gravel_nr,uv*.942).rgb;
    NORMAL=mat3(VIEW_MATRIX)*normalize(n+vec3(rough.r-.5,.19*(rough.b-.5),rough.g-.5));
    ROUGHNESS=.86-.32*km_weather.x;
    SPECULAR=.146+.24*km_weather.x;
    AO=.612+.372*UV.y;
    AO_LIGHT_AFFECT=.31;
}
