shader_type spatial;
render_mode unshaded,skip_vertex_transform,blend_add,depth_draw_never,cull_disabled,shadows_disabled;
global uniform vec4 km_motion;
uniform float energy;
void vertex(){
    vec3 p=(MODELVIEW_MATRIX*vec4(VERTEX,1.)).xyz;
    vec2 n=normalize((MODELVIEW_MATRIX*vec4(NORMAL,0.)).xy);
    float width=UV2.x*2.88+1.6;
    p.xy+=width*vec2(n.y,-n.x)*(UV.x*2.-1.);
    VERTEX=p;
}
void fragment(){
    float x=abs(UV.x*2.-1.);
    float falloff=exp(-28.*x*x)*2.09+exp(-5.3*x*x)*.417;
    vec3 tint=mix(vec3(.519,.65,1.),vec3(1.,.977,.92),exp(-36.*x*x));
    ALBEDO=tint*falloff*UV2.y*km_motion.w*12.18;
    ALPHA=energy;
}
