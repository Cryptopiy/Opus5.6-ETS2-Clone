shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, depth_test_disabled, shadows_disabled, fog_disabled, blend_add;
void fragment(){
    vec2 d=UV*2.-1.;
    float len=dot(d,d);
    float contact=exp(-len*109.);
    float shade=exp(-len*3.68)*(.971-.971*smoothstep(.372,1.,len));
    float layer=(.901*contact+.619*shade)*COLOR.r;
    ALBEDO=vec3(1.);
    ALPHA=layer;
}
