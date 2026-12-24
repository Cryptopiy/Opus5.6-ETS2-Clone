shader_type spatial;
global uniform float zero_z;
render_mode specular_schlick_ggx;
uniform sampler2D ripple:repeat_enable,filter_linear_mipmap;
uniform float wind=1.;
uniform float rain=0.;
varying vec3 wp;
void vertex(){wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;wp.z-=zero_z;}
float h(vec2 p,float t){
 return texture(ripple,p*.0061+t*vec2(.0021,.0034)).r*1.6+texture(ripple,p.yx*.019-t*vec2(.0052,.0031)).r*.7+texture(ripple,(p*mat2(vec2(.8,-.6),vec2(.6,.8)))*.057+t*vec2(.012,.017)).r*.28;
}
void fragment(){
 float d=length(VERTEX);
 float e=max(.35,d*.004);
 vec2 p=wp.xz;
 float c=h(p,TIME),a=h(p+vec2(e,0.),TIME),b=h(p+vec2(0.,e),TIME);
 vec2 g=vec2(c-a,c-b)/e*wind*1.15*mix(1.,.45,smoothstep(80.,900.,d));
 g+=(vec2(texture(ripple,p*.31+TIME*.05).r,texture(ripple,p.yx*.29-TIME*.06).r)-.5)*.12*wind*(1.-smoothstep(10.,90.,d));
 NORMAL=normalize((VIEW_MATRIX*vec4(g.x,1.,g.y,0.)).xyz);
 float gust=texture(ripple,p*.0013+TIME*.0011).r;
 ALBEDO=mix(vec3(.012,.032,.036),vec3(.02,.052,.056),gust);
 ROUGHNESS=mix(.07,.2,smoothstep(.35,.65,gust))+rain*.12;
 SPECULAR=.45;METALLIC=0.;
}
