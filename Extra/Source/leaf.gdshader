shader_type spatial;
render_mode cull_disabled,diffuse_lambert_wrap;
uniform sampler2D atlas : source_color,filter_linear_mipmap_anisotropic;
uniform float snow;
uniform float wind;
uniform bool grass;
uniform float origin;
uniform float clock;
varying vec3 tone;
void vertex(){
 vec3 wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
 wp.z-=origin;
 float sway=sin(wp.x*.37+wp.z*.11+clock*1.6)+cos(wp.z*.51+clock);
 VERTEX.x+=(grass?.075:.006)*sway*wind*pow(1.-UV.y,2.);
 tone=COLOR.rgb*mix(vec3(.58,.61,.66),vec3(1.08,1.075,.97),smoothstep(.12,.98,1.-UV.y));
}
void fragment(){
 vec4 t=texture(atlas,UV);
 ALPHA=t.a;ALPHA_SCISSOR_THRESHOLD=.37;
 vec3 col=mix(t.rgb,vec3(dot(t.rgb,vec3(.24,.65,.11))),.23)*tone*(grass?1.32:.81);
 ALBEDO=mix(col,vec3(.68,.75,.86),snow*smoothstep(.055,.185,t.g));
 ROUGHNESS=1.;
 SPECULAR=.04;
 NORMAL=normalize((VIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz+NORMAL*(FRONT_FACING?.32:-.32));
}

