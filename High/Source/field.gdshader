shader_type spatial;
render_mode cull_disabled;
uniform sampler2D grass:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D herbs:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D noise:repeat_enable,filter_linear_mipmap;
uniform float snow;
varying vec3 wp;
void vertex(){wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
void fragment(){
 vec2 p=wp.xz;
 float a=texture(noise,p*vec2(.007,.003)).r;
 vec3 t=texture(herbs,UV*.437).rgb;
 vec3 d=texture(grass,UV*2.33).rgb;
 vec3 turf=mix(vec3(.81,1.,.51)*d,vec3(.74,.867,.48)*t,smoothstep(.22,.82,a)*.57);
 ALBEDO=mix(turf*(.46+.77*a),vec3(.87,.914,.97),snow*(.66+d.g*.42));
 ROUGHNESS=.95;
 SPECULAR=.056;
}
