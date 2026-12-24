shader_type spatial;
render_mode diffuse_burley;
// small parts of traffic vehicles in one surface: colour and metalness come from the vertices
instance uniform vec3 tone:source_color=vec3(.4,.42,.44);
uniform float water=0.;
varying float body;
void vertex(){body=UV2.x;}
void fragment(){
 vec3 c=mix(COLOR.rgb,tone,step(.5,body));
 ALBEDO=c;METALLIC=COLOR.a*.9;
 ROUGHNESS=mix(mix(.82,.30,COLOR.a),.34,step(.5,body))-water*.2;
 SPECULAR=.45;
}
