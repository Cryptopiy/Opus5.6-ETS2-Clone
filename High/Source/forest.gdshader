shader_type spatial;
render_mode cull_disabled,diffuse_lambert_wrap;
uniform sampler2D atlas:source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform float snow;
varying float h;
void vertex(){
 h=fract(UV.y*.999);
 vec3 wp=MODEL_MATRIX[3].xyz;
 VERTEX.x+=sin(TIME*1.7+wp.x*.42+wp.z*.24)*h*h*.009;
}
void fragment(){
 vec4 leaf=texture(atlas,vec2(UV.x,1.-UV.y));
 ALPHA=leaf.a;
 ALPHA_SCISSOR_THRESHOLD=.38;
 ALBEDO=mix(leaf.rgb*vec3(.71,.91,.98),vec3(.74,.8,.83),snow*smoothstep(.12,.45,leaf.g))*mix(.39,1.05,h);
 NORMAL=normalize((VIEW_MATRIX*vec4(.08,1.,.04,0.)).xyz);
 ROUGHNESS=.96;
 SPECULAR=.03;
}
