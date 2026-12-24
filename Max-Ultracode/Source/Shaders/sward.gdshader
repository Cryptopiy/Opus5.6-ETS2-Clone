shader_type spatial;
render_mode cull_disabled, diffuse_lambert;
global uniform vec4 km_motion;
global uniform vec4 km_sun;
global uniform vec4 km_weather;
varying vec3 world_n;
varying float carry;
void vertex(){
    vec3 base=MODEL_MATRIX[3].xyz;
    float d=distance(base,MAIN_CAM_INV_VIEW_MATRIX[3].xyz);
    bool short_turf=UV2.x>.5;
    float presence=1.-(short_turf?smoothstep(14.,33.,d):smoothstep(41.,84.,d));
    vec3 n=normalize(MODEL_NORMAL_MATRIX*NORMAL);
    world_n=n;
    float t=km_motion.x;
    float height=UV.y;
    float edge=dot(base.xz,vec2(.21,.41));
    float wind=sin(edge+t*2.83)+.67*sin(t*3.1-edge*1.94)+.36*sin(t*3.17+VERTEX.x*17.-edge);
    float wt=km_motion.y*height*height*(short_turf?.009:.141);
    VERTEX.xz+=vec2(wind,.69*wind)*wt;
    VERTEX.y*=presence;
    VERTEX.xyz*=step(.001,presence);
    carry=height;
}
void fragment(){
    NORMAL=normalize(mat3(VIEW_MATRIX)*world_n);
    vec3 color=pow(COLOR.rgb,vec3(2.07));
    float shade=.395+.72*carry;
    color=mix(color,vec3(.69,.75,.80),km_weather.y*smoothstep(.15,.55,carry));
    ALBEDO=color*shade*(1.-.29*km_weather.x);
    BACKLIGHT=ALBEDO*(UV2.x>.5?.319:.61+.56*carry);
    ROUGHNESS=.89;
    SPECULAR=.13;
    AO=.22+.78*carry;
    AO_LIGHT_AFFECT=.29;
    EMISSION=ALBEDO*.044*max(0.,-dot(world_n,km_sun.xyz))*km_sun.w;
}
