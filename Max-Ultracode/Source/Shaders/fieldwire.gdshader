shader_type spatial;
render_mode cull_disabled, diffuse_burley, depth_draw_never;
global uniform vec4 km_weather;
varying float distance_to_eye;
void vertex(){
    distance_to_eye=distance((MODEL_MATRIX*vec4(VERTEX,1.)).xyz,MAIN_CAM_INV_VIEW_MATRIX[3].xyz);
}
float strand(float t,float w){
    float across=abs(fract(t+.5)-.5);
    float slope=max(.00001,fwidth(t));
    float high=clamp((w-across)/slope+.5,0.,1.);
    high-=clamp((-w-across)/slope+.5,0.,1.);
    return mix(high,2.*w,smoothstep(.57,1.31,slope));
}
void fragment(){
    vec2 grid=vec2(UV.x*5.,UV.y*6.);
    float line=max(strand(grid.x,.012),strand(grid.y,.014));
    float band=max(strand(UV.y,.006),strand(UV.y*2.,.008));
    ALBEDO=mix(vec3(.061,.053,.041),vec3(.216,.229,.221),line)*(1.-.2*km_weather.x);
    ALPHA=max(line,band)*.93*(1.-smoothstep(68.,148.,distance_to_eye));
    ROUGHNESS=.62;
    METALLIC=.46;
}
