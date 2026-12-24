shader_type spatial;
render_mode cull_back,depth_draw_opaque,specular_schlick_ggx;
// Стёкла и колпаки фар: тонировка, чёрная шелкография по краю, нити обогрева, капли, трещины
#include "res://car_base.gdshaderinc"
uniform sampler2D grain:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2DArray nmap:filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2DArray smap:filter_linear_mipmap_anisotropic,repeat_disable;
uniform float wet=0.;
uniform float snow=0.;
varying vec3 p;
varying vec3 on;
varying flat int code;
// COLOR.r вид: 0 окно, 0.5 колпак фары; .g обогрев; .b козырёк; .a тонировка. UV2.x слой*4+вид, -1 без карты: тогда UV.x расстояние до края
void vertex(){p=VERTEX;on=NORMAL;code=int(round(UV2.x));VERTEX=body_at(p);NORMAL=crush_n(p,NORMAL);}
void fragment(){
 float px=max(length(dFdx(p)),length(dFdy(p)));vec3 n=normalize(on+vec3(0.,1e-6,0.));vec4 tone=clamp(COLOR,0.,1.);float edge;
 if(code>=0){
  int v=code&3;float layer=float(code>>2);vec2 e=texture(nmap,vec3(UV,layer)).rg;float c=sqrt(max(1.-dot(e,e),0.)),sx=p.x<0.?-1.:1.;
  n=v==0?vec3(c*sx,e.y,e.x):(v==1?vec3(e.x*sx,c,e.y):vec3(e.x*sx,e.y,v==2?-c:c));edge=texture(smap,vec3(UV,layer)).r*.040;
 }else edge=UV.x;
 bool lamp=tone.r>.25;
 float w=hit_w(p),hv=w*clamp(length(hit_d.xyz)*2.4,0.,1.),web=0.;
 if(w>0.){
  // сетка трещин из точки удара, сильный удар выбивает кусками
  vec3 d=p-hit_p.xyz;float r=length(d),a=atan(d.y,abs(n.x)>.6?d.z:d.x);
  float c1=abs(fract(a*2.9+cn3(p*7.)*1.4)-.5)*2.,c2=abs(fract(r*9.+cn3(p*6.)*1.6)-.5)*2.,c3=abs(cn3(p*38.)-.5)*2.,c4=abs(cn3(p*17.+5.)-.5)*2.;
  float t=.05+px*4.;web=max(max(1.-smoothstep(t*.5,t*1.4,1.-c1),1.-smoothstep(t*.7,t*2.,1.-c2)),max(1.-smoothstep(t*.6,t*1.8,c3),1.-smoothstep(t*.5,t*1.6,c4)));
  web*=smoothstep(.10,.45,hv);
  float cell=ch3(floor(p*9.+cn3(p*11.)*1.3));
  if(hv>(lamp?.12:.30)&&cell<(hv-(lamp?.10:.28))*(lamp?3.:1.7))discard;
 }
 vec3 no=hit_p.w>0.?crush_n(p,n):n;
 float dz=0.;
 if(wet>.05&&snow<.5){vec3 dp=abs(n.y)>.75?drops(p.xz,0.,0.,px):(abs(n.x)>.6?drops(p.zy,1.,0.,px):drops(p.xy,1.,0.,px));dp*=wet;
  no=normalize(no-(abs(n.y)>.75?vec3(dp.x,0.,dp.y):(abs(n.x)>.6?vec3(0.,dp.y,dp.x):vec3(dp.x,dp.y,0.)))*.6);dz=dp.z;}
 vec3 vn=normalize((VIEW_MATRIX*MODEL_MATRIX*vec4(no,0.)).xyz);
 float nv=clamp(dot(vn,VIEW),0.,1.),fr=pow(max(1.-nv,0.),4.);
 float n1=texture(grain,vec2(p.x+p.z,p.y)*vec2(.8,1.1)).r,n2=texture(grain,vec2(p.x+p.z,p.y*.4)*3.).g;
 NORMAL=vn;METALLIC=0.;LIGHT_VERTEX=VERTEX+vn*.045;
 if(lamp){
  // прозрачный поликарбонат: блик, грань по краю, лёгкая пыль
  float lip=1.-smoothstep(.0,.007,edge);
  ALBEDO=mix(vec3(.02),vec3(.72,.76,.82)*.4,lip*.4)+web*.5;ALPHA=clamp(.05+tone.a+.80*fr+.20*lip+.05*n1*n2+web*.5+dz*.10,0.,1.);
  ROUGHNESS=.03+.10*n1*(1.-wet);SPECULAR=.75;
 }else{
  float f=tone.g>.5?.026:.012,rim=1.-smoothstep(f-px,f+px,edge);
  vec2 q=vec2(p.x+p.z,p.y)*95.;float g=length(fract(q)-.5),fade=smoothstep(.002,.006,px);
  rim=max(rim,mix(1.-smoothstep(.28,.36,g+(edge-f)*16.),.35,fade)*(1.-smoothstep(f+.004,f+.020,edge)));
  float y=p.y/.028,fy=fwidth(y),wire=tone.g*mix(smoothstep(.93-fy,.93+fy,abs(fract(y)-.5)*2.),.07,smoothstep(.4,1.2,fy))*step(.05,edge);
  float dust=clamp(.03+.14*n1*n2,0.,.2)*(1.-wet*.8);
  float ice=snow*clamp((1.-smoothstep(.012,.026+.013*n1,edge))*.80+.07*n2*n1,0.,.80);
  vec3 col=mix(vec3(.006,.010,.010),vec3(.008),rim);col=mix(col,vec3(.16,.145,.12),dust*.35);col=mix(col,vec3(.10,.07,.05),wire*.5);
  col=mix(col,vec3(.75,.80,.85),ice);col=mix(col,vec3(.62,.70,.72),web*.75);
  ALBEDO=col;float a=max(tone.a,tone.b*.90);
  ALPHA=clamp(max(max(mix(a,1.,rim),wire*.55),max(ice,web*.9))+.70*fr+dust*.2,0.,1.);
  ROUGHNESS=mix(.022,.10,rim)+dust*.3+ice*.6+web*.3;SPECULAR=.85;
 }
}
