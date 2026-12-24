shader_type spatial;
render_mode cull_disabled;
void vertex(){
 vec3 p=MODEL_MATRIX[3].xyz;
 VERTEX.x+=UV.y*(.037*sin(p.z*1.6+TIME*3.1)+.022*sin(p.z*.12+TIME*2.7));
}
void fragment(){
 NORMAL=normalize((VIEW_MATRIX*vec4(.07,1.,.04,0.)).xyz);
 ALBEDO=mix(vec3(.073,.089,.02),vec3(.39,.335,.121),UV.x)*(.37+.85*UV.y);
 SPECULAR=.03;
 ROUGHNESS=1.;
}
