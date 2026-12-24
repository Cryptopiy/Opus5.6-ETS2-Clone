shader_type spatial;
render_mode cull_disabled,unshaded,depth_draw_never,shadows_disabled;
// Shade under the wreck. It stays on the road and fades when a wheel or the frame lifts off.
uniform float ground=0.;
varying float high;
void vertex(){
    vec4 w=MODEL_MATRIX*vec4(VERTEX,1.);
    high=w.y-ground;w.y=ground+.022;
    VERTEX=(inverse(MODEL_MATRIX)*w).xyz;
}
void fragment(){
    vec2 p=abs(UV*2.-1.);
    float x=1.-smoothstep(.29,1.,p.x*p.x);
    float y=1.-smoothstep(.46,1.,p.y*p.y);
    ALBEDO=vec3(.003,.003,.004);
    ALPHA=x*y*COLOR.r*.74*(1.-smoothstep(.07,.42,high))*smoothstep(-.35,-.02,high);
}
