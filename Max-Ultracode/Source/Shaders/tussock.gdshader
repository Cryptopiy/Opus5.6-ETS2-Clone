shader_type spatial;
render_mode cull_disabled,diffuse_lambert;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
varying vec3 vnormal;
void vertex(){
    vec3 pivot=MODEL_MATRIX[3].xyz;
    vnormal=MODEL_NORMAL_MATRIX*NORMAL;
    float grow=1.-smoothstep(42.,94.,distance(pivot,MAIN_CAM_INV_VIEW_MATRIX[3].xyz));
    float wind=sin(pivot.z*1.3+pivot.x*.89+km_motion.x*3.1)+.52*cos(VERTEX.z*2.7+km_motion.x*4.);
    VERTEX.xz+=UV.y*UV.y*wind*km_motion.y*vec2(.064,.037);
    VERTEX*=grow;
}
void fragment(){
    NORMAL=normalize(mat3(VIEW_MATRIX)*vnormal);
    vec3 colour=pow(COLOR.rgb,vec3(2.18))*(.42+.5*UV.y);
    ALBEDO=mix(colour*(1.-.16*km_weather.x),vec3(.41,.44,.47),km_weather.y*.84);
    BACKLIGHT=ALBEDO*.50;
    ROUGHNESS=.84;
    SPECULAR=.17;
}
