shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
void fragment(){
    vec2 k=UV*2.-1.;
    float d=dot(k,k);
    ALPHA=.424*pow(max(0.,1.-d),3.);
    ALBEDO=vec3(.012,.009,.006);
}
