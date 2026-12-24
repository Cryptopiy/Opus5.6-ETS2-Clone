shader_type spatial;
render_mode cull_disabled,unshaded,blend_mix,depth_draw_never,shadows_disabled;
global uniform vec4 km_weather;
global uniform vec4 km_sun;
varying float occupancy;
varying float edge;
varying float glow;
void vertex(){
    vec3 n=normalize(mat3(MODEL_MATRIX)*NORMAL);
    vec3 p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    vec3 axis=normalize(cross(n,CAMERA_POSITION_WORLD-p));
    vec3 screen=(VIEW_MATRIX*vec4(p,1.)).xyz;
    float pixel=max(.0001,-screen.z)*2./(PROJECTION_MATRIX[1][1]*VIEWPORT_SIZE.y);
    float radius=max(pixel*.84,.144);
    occupancy=clamp(.17/radius,.102,.946);
    VERTEX+=transpose(mat3(MODEL_MATRIX))*axis*UV.x*radius;
    edge=UV.x;
    glow=dot(axis,km_sun.xyz);
}
void fragment(){
    vec3 steel=mix(vec3(.056,.067,.067),vec3(.373,.396,.397),step(0.,glow*edge));
    float irradiance=.29+km_sun.w*.168+.12*abs(glow);
    ALBEDO=steel*irradiance*(1.-.86*km_weather.z);
    ALPHA=occupancy*(1.-smoothstep(.59,1.,abs(edge)));
}
