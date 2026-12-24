shader_type spatial;
render_mode cull_disabled;
uniform sampler2D cliff:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D noise:repeat_enable,filter_linear_mipmap;
uniform float snowline;
varying vec3 world;
varying vec3 n;
void vertex(){world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;n=MODEL_NORMAL_MATRIX*NORMAL;}
void fragment(){
 vec2 t=vec2(world.x+.62*world.z,world.y)*.006;
 float a=texture(noise,t*.36).r;
 float r=texture(cliff,t).g;
 float h=world.y+175.*a+110.*r+abs(n.y)*220.;
 vec3 stone=vec3(.23,.27,.3)*(.12+r*2.7+a*.35);
 vec3 woods=vec3(.049,.091,.068)*(.6+a);
 ALBEDO=mix(mix(woods,stone,smoothstep(290.,550.,h)),vec3(.9,.95,1.),smoothstep(snowline,snowline+43.,h));
 ROUGHNESS=1.;SPECULAR=.08;
}
