shader_type spatial;
render_mode cull_disabled;
// Чайки: COLOR.r доля размаха, COLOR.g фаза, COLOR.b светлое брюхо
varying float tone;
void vertex(){
 float ph=COLOR.g*37.;
 float glide=smoothstep(-.35,.45,sin(TIME*.55+ph));
 float flap=sin(TIME*7.5+ph)*mix(.10,1.,glide);
 VERTEX.y+=COLOR.r*COLOR.r*(.34*flap+.10)-.05*flap*(1.-COLOR.r);
 VERTEX+=vec3(sin(TIME*.31+ph)*2.6,sin(TIME*.43+ph*2.)*1.1,cos(TIME*.27+ph)*2.2);
 tone=COLOR.b;
}
void fragment(){
 ALBEDO=mix(vec3(.055,.058,.064),vec3(.30,.31,.32),tone);
 ROUGHNESS=.9;SPECULAR=.1;
}
