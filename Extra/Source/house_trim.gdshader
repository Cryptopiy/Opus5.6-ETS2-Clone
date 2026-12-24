shader_type spatial;
// Мелкие детали. COLOR.rgb цвет, COLOR.a вид: 0 камень/раствор, .25 крашеное дерево, .5 обожжённая глина, .75 металл, 1 ткань/пластик. UV метры, вдоль V волокно
#include "res://house_common.gdshaderinc"
uniform sampler2D wood:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D grit:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform float wet;
uniform float snow;
varying float h;
void vertex(){h=VERTEX.y;}
void fragment(){
 float k=floor(COLOR.a*4.+.5);
 float wo=lum(texture(wood,UV*vec2(1.1,.7)).rgb),gr=lum(texture(grit,UV*1.3).rgb);
 float mid=fbm3(UV*3.1+h);
 vec3 c=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 c=mix(vec3(lum(c)),c,.80);
 float ro=.86,me=0.;
 vec3 n=NORMAL;
 float up=(INV_VIEW_MATRIX*vec4(n,0.)).y;
 if(k<.5){
  c*=mix(.62,1.28,smoothstep(.12,.40,gr))*mix(.78,1.12,mid);
  float stain=smoothstep(.55,.8,tn(vec2(UV.x*11.,UV.y*1.3))*.6+mid*.4);
  c=mix(c,c*vec3(.42,.41,.38),stain*.6);
  c=mix(c,vec3(.10,.11,.045),smoothstep(.58,.78,mid+max(0.,-up)*.05)*.32);
 }else if(k<1.5){
  float worn=smoothstep(.60,.74,mid*.75+.25*(1.-wo*2.));
  c*=mix(.86,1.06,smoothstep(.04,.24,wo))*mix(.86,1.04,mid);
  worn*=.12+.6*(1.-smoothstep(.1,.9,h));
  c=mix(c,vec3(.16,.135,.105)*(.5+2.*wo),worn*.5);
  ro=mix(.46,.85,worn);
 }else if(k<2.5){
  c*=mix(.58,1.35,smoothstep(.12,.40,gr))*mix(.72,1.16,mid);
  c=mix(c,vec3(.05,.045,.04),smoothstep(.62,.85,mid)*.5);
 }else if(k<3.5){
  float ox=smoothstep(.55,.78,mid);
  c*=mix(.8,1.1,gr*2.);c=mix(c,c*vec3(.62,.60,.56)+vec3(.02,.012,.006),ox*.6);
  ro=mix(.40,.68,ox);me=.55*(1.-ox*.6);
 }else{c*=mix(.86,1.08,mid);ro=.62;}
 c*=mix(1.,.62,(1.-smoothstep(.0,.55,h+(mid-.5)*.4))*step(k,2.5));
 float cap=snow*smoothstep(.45,.75,up);
 c*=mix(1.,.60,wet*float(k<.5||k==2.));
 ALBEDO=mix(c,vec3(.80,.85,.92),cap);
 ROUGHNESS=mix(ro,ro*.55,wet);METALLIC=me*(1.-cap);SPECULAR=.38;
 vec2 g=vec2(dFdx(wo),dFdy(wo))*step(k,1.5)*step(.5,k)+vec2(dFdx(gr),dFdy(gr))*step(k,.5);
 NORMAL=normalize(n+vec3(-g,0.)*1.2);
}
