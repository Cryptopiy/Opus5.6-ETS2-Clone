shader_type spatial;
render_mode blend_premul_alpha,cull_back,depth_draw_opaque;
#include "res://tr_base.gdshaderinc"
#include "res://wreck_web.gdshaderinc"
// Тонированное стекло. COLOR.r: 1 лобовое, .5 боковое, 0 рассеиватель фары. Трещины и осыпание из карты смятия
void vertex(){
 BEND
 if(dent_n>0&&COLOR.r>.75)VERTEX+=web_sag(pp);
}
vec2 crumb(vec2 p){
 // закалённое стекло: x шов между крошками, y случайное число крошки
 vec2 i=floor(p),f=fract(p);float a=9.,b=9.;float id=0.;
 for(int y=-1;y<2;y++)for(int x=-1;x<2;x++){vec2 o=vec2(float(x),float(y));vec2 c=o+vec2(d_h(i+o),d_h(i+o+37.))-f;float r=dot(c,c);if(r<a){b=a;a=r;id=d_h(i+o+71.);}else if(r<b)b=r;}
 return vec2(1.-smoothstep(.02,.12,sqrt(b)-sqrt(a)),id);
}
void fragment(){
 SCAR
 float wind=smoothstep(.75,.95,COLOR.r),lens=1.-smoothstep(.1,.4,COLOR.r);
 vec3 a=gr(pp,on,.29),b=gr(pp,on,2.4);
 vec3 st=streak(pp,on);
 float dusty=(.025+.10*smoothstep(.35,.9,a.r)+smoothstep(.6,.95,st.b)*.06+smoothstep(.6,.8,b.g)*.12)*grime_gain;
 // чистые дуги дворников на лобовом
 if(wind>.5){
  float w=0.;
  for(int i=0;i<2;i++){vec2 q=pp.xy-vec2(.435+(i==0?-.554:.554),2.265);float r=length(q);w=max(w,smoothstep(.90,.86,r)*smoothstep(.16,.20,r)*step(0.,q.y));}
  dusty=mix(dusty*1.5,dusty*.35,w);
 }
 dusty=mix(dusty,.05+.12*b.g,lens);
 float al=mix(mix(.66,.50,wind),.05,lens);
 vec3 body=mix(mix(vec3(.006,.012,.013),vec3(.008,.014,.015),wind),vec3(.05),lens);
 float cr=0.,gone=0.,milk=0.;
 vec3 tilt=vec3(0.);
 if(dent_n>0&&(abs(zone-1.)<.5||abs(zone-11.)<.5)){
  if(wind>.5){
   vec4 w=web_at(pp,smoothstep(3.,14.,length(VERTEX)));
   cr=w.x;gone=w.y;milk=w.z;
   float s=dm(2,3).z;
   tilt=(vec3(d_h(vec2(w.w*91.,1.)),d_h(vec2(w.w*57.,2.)),.5)-.5)*.16*smoothstep(.2,1.,s);
  }else if(lens<.5){
   vec4 s=dm(3,3);
   float k=pp.x<0.?s.x:s.y;
   if(k>0.&&pp.z<-3.36){
    vec2 c=crumb(pp.zy*78.);
    cr=c.x*min(1.,k*3.)*.7;milk=.35*c.y*min(1.,k*3.);
    // по краям в уплотнителе остаются зубцы крошки
    float edge=min(min(UV.x,1.-UV.x)*1.12,min(UV.y,1.-UV.y)*1.12);
    float keep=.012+.050*d_n(pp.zy*7.)+.02*d_n(pp.zy*23.)*c.y;
    gone=step(.30,k)*step(keep,edge-(1.-smoothstep(.3,.6,k))*.7*d_n(pp.zy*4.));
   }
  }else if(mark.y>.15||mark.z>.4)gone=1.;
 }
 if(gone>.5)discard;
 NORMAL=normalize(NORMAL+tilt);
 float f=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),5.);
 float white=clamp(cr*.75+milk*.65,0.,1.);
 al=clamp(al+dusty+f*.55+white,0.,1.);
 vec3 dirtc=vec3(.20,.18,.15);
 ALBEDO=body*al+dirtc*dusty+vec3(.46,.52,.52)*white;
 ALPHA=al;
 METALLIC=0.;
 SPECULAR=mix(.75,.55,lens);
 ROUGHNESS=.025+dusty*.35+white*.45;
 float dr=wet*smoothstep(.45,.8,texture(grime,(abs(on.x)>.6?pp.zy:pp.xy)*2.6).g)*.0016;
 NORMAL=normalize(mix(NORMAL,bump(NORMAL,VERTEX,dr+cr*.0012),1.-smoothstep(2.,9.,length(VERTEX))));
}
