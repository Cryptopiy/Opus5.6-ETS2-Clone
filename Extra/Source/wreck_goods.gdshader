shader_type spatial;
#include "res://tr_base.gdshaderinc"
// Груз. COLOR.a >.78 картонная коробка (UV грани 0..1), .70 пластиковая бочка, .55 мешок
void vertex(){BEND}
void fragment(){
 SCAR
 vec3 c=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 vec3 a=gr(pp,on,.9),b=gr(pp,on,4.1);
 float card=step(.78,COLOR.a),sackw=step(COLOR.a,.62);
 float id=fract(COLOR.a*137.);
 float near=1.-smoothstep(2.,8.,length(VERTEX));
 float r=.55,h=0.;
 if(card>.5){
  vec2 e=min(UV,1.-UV);
  float edge=min(e.x,e.y);
  c*=.82+.30*a.r;
  c*=mix(.45,1.,smoothstep(.0,.035,edge));
  c=mix(c,c*1.25,(1.-smoothstep(.015,.05,edge))*smoothstep(.45,.75,b.r)*.5);
  float tape=1.-smoothstep(.060,.066,abs(UV.x-.5));
  bool top=abs(on.y)>.6;
  tape*=top?1.:smoothstep(.72,.74,1.-UV.y)+smoothstep(.72,.74,UV.y);
  c=mix(c,mix(c*.80,vec3(.42,.30,.17),.35),tape*.75);
  r=mix(.78,.28,tape);
  // наклейка со штрихкодом и печать
  vec2 q=(UV-vec2(.12+.5*id,.18))/vec2(.26,.30);
  if(!top&&q.x>0.&&q.x<1.&&q.y>0.&&q.y<1.){
   float bar=step(.5,d_h(vec2(floor(q.x*34.),id*50.)))*step(.45,q.y)*step(q.y,.85)*step(.08,q.x)*step(q.x,.92);
   float txt=step(.45,d_h(floor(q*vec2(16.,14.))+id*20.))*step(q.y,.36)*step(.1,q.y);
   c=mix(vec3(.66),vec3(.03),max(bar,txt*.8)*near+.3*(1.-near));
   r=.45;
  }else if(!top&&id>.45){
   vec2 u=(UV-vec2(.60,.56))/vec2(.24,.30);
   float ar=step(abs(u.x-.5),.5*u.y)*step(u.y,.45)*step(0.,u.y)+step(abs(u.x-.5),.13)*step(.45,u.y)*step(u.y,1.);
   if(u.x>0.&&u.x<1.)c=mix(c,vec3(.035,.05,.08),ar*.75);
  }
  h=texture(grime,vec2(pp.x+pp.z,pp.y*9.)*2.).r*.0004;
 }else if(sackw>.5){
  c*=.75+.4*a.r;
  vec2 w=vec2(UV.x*150.,UV.y*60.);
  float wv=sin(w.x*3.1416)*sin(w.y*3.1416);
  h=wv*.0006*near+b.r*.004+a.r*.012;
  float mk=smoothstep(.10,.08,abs(UV.y-.62))*step(.18,fract(UV.x*2.))*step(fract(UV.x*2.),.62);
  c=mix(c,vec3(.10,.17,.30),mk*step(.3,d_h(floor(vec2(UV.x*44.,UV.y*30.))))*.7);
  r=.72;
 }else{
  c*=.86+.22*a.r;
  h=a.r*.0014;
  r=.30+.15*b.r;
 }
 float dirt=smoothstep(.5,.85,b.g*(.5+a.r))*.35+mark.z*.4;
 ALBEDO=mix(c,vec3(.16,.14,.115),dirt*.6);
 ROUGHNESS=mix(r,.8,dirt)*mix(1.,.55,wet*(1.-card*.5));
 SPECULAR=.45;
 NORMAL=normalize(mix(NORMAL,bump(NORMAL,VERTEX,h),near));
}
