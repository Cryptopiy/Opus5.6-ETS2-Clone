shader_type spatial;
render_mode unshaded, shadows_disabled,depth_draw_never,cull_disabled;
void fragment(){
 vec2 a=abs(UV-.5)*2.;
 ALBEDO=vec3(.004,.003,.006);
 ALPHA=(1.-smoothstep(.59,.98,a.x))*(1.-smoothstep(.73,1.,a.y))*.69;
}
