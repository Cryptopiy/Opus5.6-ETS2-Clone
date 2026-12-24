shader_type spatial;
render_mode diffuse_burley;
uniform sampler2D albedo:source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D bumps:hint_normal,filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D arm:source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D arm_n:hint_normal,filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D pores:repeat_enable,filter_linear_mipmap_anisotropic;
void fragment(){
 // the map holds only the hand region of the body atlas
 vec2 u=(UV-vec2(.34,.78))/vec2(.44,.22);
 vec2 w=(UV-vec2(0.,.12))/vec2(.78,.14);
 bool on_arm=UV.y<.5;
 vec3 c=on_arm?texture(arm,w).rgb:texture(albedo,u).rgb;
 float p1=texture(pores,UV*vec2(46.,9.)).r,p2=texture(pores,UV*vec2(150.,28.)+.3).r;
 c=mix(vec3(dot(c,vec3(.3,.55,.15))),c,1.08)*vec3(.80,.74,.70)*mix(.93,1.05,p1);
 vec3 n=on_arm?texture(arm_n,w).xyz:texture(bumps,u).xyz;
 n.xy+=vec2(p2-.5,p1-.5)*.05;
 ALBEDO=c;NORMAL_MAP=n;NORMAL_MAP_DEPTH=1.5;
 ROUGHNESS=mix(.42,.60,p2);SPECULAR=.45;
 SSS_STRENGTH=.0;
 BACKLIGHT=vec3(.20,.055,.03);
 // shadow side of skin stays warm
 EMISSION=vec3(0.);
 AO=.82;AO_LIGHT_AFFECT=.1;
}
