shader_type spatial;
render_mode diffuse_lambert_wrap;
// Люди. COLOR.rgb цвет, COLOR.a вид: 0 кожа, .25 ткань, .5 волосы, .75 обувь/пластик, 1 световозвращающая лента
#include "res://house_common.gdshaderinc"
uniform sampler2D weave:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D grit:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform float wet;
uniform float snow;
varying vec3 p;
void vertex(){p=VERTEX;}
float fold(vec2 q){return tn(q*vec2(9.,13.))*.6+tn(q*vec2(21.,27.)+5.)*.4;}
void fragment(){
 float k=floor(COLOR.a*4.+.5);
 vec3 c=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 if(k>.5&&k<1.5&&max(c.r,max(c.g,c.b))<.35)c=mix(vec3(lum(c)),c,.72);
 vec2 q=vec2(p.x+p.z*.8,p.y);
 float ro=.9,sp=.2;
 vec3 n=NORMAL;
 if(k<.5){
  float m=tn(q*46.);
  c*=mix(.90,1.08,m);
  ro=.52;sp=.36;
  SSS_STRENGTH=.12;
 }else if(k<1.5){
  float f=fold(q);
  float w=lum(texture(weave,q*9.).rgb);
  c*=mix(.86,1.05,smoothstep(.2,.8,f))*mix(.88,1.10,smoothstep(.1,.5,w));
  vec2 e=vec2(.004,0.);
  vec3 v=(INV_VIEW_MATRIX*vec4(1.,0.,0.,0.)).xyz;
  float gx=fold(q+e.xy*2.)-f,gy=fold(q+e.yx*2.)-f;
  n=normalize(n-vec3(gx*v.x,gy,0.)*4.2);
  RIM=.18;RIM_TINT=.7;
 }else if(k<2.5){
  float s=tn(vec2(q.x*260.,q.y*16.));
  c*=mix(.55,1.35,s);ro=.55;sp=.4;
 }else if(k<3.5){
  c*=mix(.75,1.12,lum(texture(grit,q*3.).rgb)*2.);ro=.5;sp=.4;
 }else{
  float s=step(.5,fract(q.y*160.));c*=mix(.9,1.05,s);ro=.35;sp=.8;
  // лента отвечает фарам: яркость растёт, когда смотрим вдоль света камеры
  EMISSION=c*.05;
 }
 float foot=1.-smoothstep(.0,.35,p.y);
 ALBEDO=c*(1.-wet*.35*step(.5,k))*mix(1.,.8,foot);
 ROUGHNESS=mix(ro,ro*.6,wet);SPECULAR=sp;NORMAL=n;
}
