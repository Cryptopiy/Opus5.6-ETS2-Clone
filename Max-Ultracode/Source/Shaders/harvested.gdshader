shader_type spatial;
render_mode cull_disabled, diffuse_lambert;
global uniform vec4 km_weather;
global uniform vec4 km_motion;
varying vec3 n;
void vertex(){
    vec3 base=MODEL_MATRIX[3].xyz;
    float d=distance(base,MAIN_CAM_INV_VIEW_MATRIX[3].xyz);
    float h=1.-smoothstep(27.,62.,d);
    vec3 p=VERTEX;
    VERTEX.xz+=km_motion.y*UV.y*.012*vec2(sin(base.x+p.z*8.+km_motion.x*2.7),sin(p.x+km_motion.x*2.6));
    VERTEX.y*=h;
    VERTEX*=step(.001,h);
    n=MODEL_NORMAL_MATRIX*NORMAL;
}
void fragment(){
    vec3 hue=pow(COLOR.rgb,vec3(2.29));
    NORMAL=normalize(mat3(VIEW_MATRIX)*n);
    ALBEDO=mix(hue,vec3(.62,.67,.68),km_weather.y*.73)*(.519+.376*UV.y)*(1.-.276*km_weather.x);
    BACKLIGHT=ALBEDO*(.209+.215*UV.y);
    ROUGHNESS=.897;
    SPECULAR=.121;
    EMISSION=hue*(1.-km_weather.z)*.039;
    AO=.593+.407*UV.y;
    AO_LIGHT_AFFECT=.31;
}
